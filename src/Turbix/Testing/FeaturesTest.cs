#if SELFTEST
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using Turbix.Core;

namespace Turbix.Testing
{
    /// <summary>
    /// Prueba en la máquina virtual de características de Windows, servicios de otros programas, lista de programas y
    /// disco por proceso. «TURBiX.exe --selftest-features carpeta», tres veces con un reinicio entre cada una:
    ///   fase 1: foto, apaga lo recomendado y pasa un servicio de prueba a manual.
    ///   fase 2: comprueba que sigue apagado y lo revierte todo.
    ///   fase 3: compara con la foto.
    /// Solo existe en la compilación de autoprueba.
    /// </summary>
    internal static class FeaturesTest
    {
        private const string TestService = "TurbixTestService";
        private static StreamWriter _out;
        private static int _fails;

        public static int Run(string dir)
        {
            Directory.CreateDirectory(dir);
            string phaseFile = Path.Combine(dir, "phase.txt");
            int phase = File.Exists(phaseFile) ? int.Parse(File.ReadAllText(phaseFile)) : 1;
            using (_out = new StreamWriter(Path.Combine(dir, "report.txt"), true, new UTF8Encoding(true)) { AutoFlush = true })
            {
                _out.WriteLine("==== FASE " + phase);
                try
                {
                    if (phase == 1) Phase1(dir);
                    else if (phase == 2) Phase2();
                    else Phase3(dir);
                }
                catch (Exception ex)
                {
                    Check(false, ex.ToString());
                }
                _out.WriteLine("---- fallos: " + _fails);
            }
            File.WriteAllText(phaseFile, (phase + 1).ToString());
            return _fails;
        }

        private static void Check(bool ok, string text)
        {
            if (!ok) _fails++;
            _out.WriteLine((ok ? "OK    " : "FALLO ") + text);
        }

        /// <summary>Estado de todas las características y capacidades de Windows, no solo las de la lista.</summary>
        private static string[] Photo()
        {
            string Run(string args)
            {
                var psi = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "dism.exe"), "/Online /English /Format:Table " + args)
                    { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
                using (var p = Process.Start(psi)) return p.StandardOutput.ReadToEnd();
            }
            return WindowsFeatures.ParseTable(Run("/Get-Features")).Concat(WindowsFeatures.ParseTable(Run("/Get-Capabilities /LimitAccess")))
                .Select(f => f.Key + "=" + f.Value).OrderBy(x => x, StringComparer.Ordinal).ToArray();
        }

        private static void Phase1(string dir)
        {
            // Disco por proceso: 64 MB escritos directo al disco tienen que verse en el contador propio.
            int pid = Process.GetCurrentProcess().Id;
            var before = ProcessOps.Take();
            string file = Path.Combine(dir, "disk.tmp");
            using (var fs = new FileStream(file, FileMode.Create, FileAccess.Write, FileShare.None, 1 << 20, FileOptions.WriteThrough))
                for (int i = 0; i < 64; i++) fs.Write(new byte[1 << 20], 0, 1 << 20);
            File.Delete(file);
            var after = ProcessOps.Take();
            long delta = after.Processes.Single(p => p.Pid == pid).DiskBytes - before.Processes.Single(p => p.Pid == pid).DiskBytes;
            Check(after.DiskIsExact, "contador exacto de disco disponible");
            Check(delta >= 64L << 20 && delta < 80L << 20, "disco por proceso: escritos 64 MB, contados " + (delta >> 20) + " MB");

            foreach (string ext in new[] { "csv", "txt" })
                Check(ProgramsExport.Save(Path.Combine(dir, "programas." + ext)) > 0, "lista de programas ." + ext);

            string exe = typeof(FeaturesTest).Assembly.Location;
            using (var p = Process.Start(new ProcessStartInfo("sc.exe", $"create {TestService} binPath= \"\\\"{exe}\\\" --x\" start= delayed-auto")
                       { UseShellExecute = false, CreateNoWindow = true })) p.WaitForExit();
            var services = ThirdPartyServices.List(new string[0]);
            foreach (var s in services) _out.WriteLine($"      servicio {s.ServiceName} · {s.Publisher} · {s.Lock}");
            Check(services.Any(s => s.ServiceName == TestService && s.Lock == ServiceLock.None), "el servicio de prueba aparece y se puede cambiar");
            ThirdPartyServices.SetManual(TestService, BackupStore.NewSession("services.session", 1));
            Check(ServiceOps.GetStartInfo(TestService).Start == ThirdPartyServices.Manual, "servicio en manual");
            Check(ThirdPartyServices.List(new[] { TestService }).Any(s => s.ServiceName == TestService && !s.IsAutomatic), "sigue en la lista para volver a encenderlo");

            File.WriteAllLines(Path.Combine(dir, "photo.txt"), Photo());
            var list = WindowsFeatures.List();
            foreach (var f in list) _out.WriteLine($"      {f.Info.Key} · {f.DismName} · {f.State} · descarga={f.NeedsDownload}");
            var session = BackupStore.NewSession("features.session", 1);
            foreach (var f in list.Where(f => f.Info.Recommended && f.State == FeatureState.On))
            {
                double last = -1;
                var watch = Stopwatch.StartNew();
                bool restart = WindowsFeatures.Change(f, false, session, p => last = p);
                Check(last >= 99, $"apagada {f.DismName} en {watch.Elapsed.TotalSeconds:0} s, reiniciar={restart}, avance={last}");
            }
        }

        private static void Phase2()
        {
            foreach (var f in WindowsFeatures.List().Where(f => f.Info.Recommended)) Check(f.State == FeatureState.Off, "sigue apagada " + f.DismName);
            foreach (var s in BackupStore.List().Where(s => string.IsNullOrEmpty(s.Reverted)))
            {
                foreach (var e in s.Entries) _out.WriteLine($"      copia: {e.Type} {e.Name} [{e.OldString}]");
                var r = BackupStore.Revert(s, new Progress<ProgressInfo>());
                Check(r[1] == 0, $"revertir «{s.DisplayLabel}»: {r[0]} bien, {r[1]} con error");
            }
            var service = ServiceOps.GetStartInfo(TestService);
            Check(service.Start == ServiceOps.Automatic && service.Delayed, "servicio otra vez automático con retraso");
        }

        private static void Phase3(string dir)
        {
            var photo = File.ReadAllLines(Path.Combine(dir, "photo.txt"));
            var now = Photo();
            var changes = photo.Except(now).Select(x => "antes " + x).Concat(now.Except(photo).Select(x => "ahora " + x)).ToList();
            Check(changes.Count == 0, "Windows quedó igual que en la foto (" + photo.Length + " componentes)");
            foreach (string c in changes) _out.WriteLine("      " + c);
        }
    }
}
#endif
