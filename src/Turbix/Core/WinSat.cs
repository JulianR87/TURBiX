using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Management;
using System.Xml;
using Microsoft.Win32;
using Turbix.Localization;

namespace Turbix.Core
{
    /// <summary>Estado que informa Windows en Win32_WinSAT.WinSATAssessmentState.</summary>
    public enum WinSatState { Unknown = 0, Valid = 1, HardwareChanged = 2, NotAvailable = 3, Invalid = 4 }

    /// <summary>Lo que se puede medir por separado. «Games» es una prueba de TURBiX, el resto son de Windows.</summary>
    public enum WinSatPart { Cpu, Memory, Graphics, Games, Disk }

    /// <summary>La última evaluación guardada por Windows. Una nota en 0 significa «sin dato».</summary>
    public sealed class WinSatResult
    {
        public WinSatState State { get; set; }
        public double Cpu { get; set; }
        public double Memory { get; set; }
        public double Graphics { get; set; }
        public double Disk { get; set; }

        /// <summary>Fecha de la última evaluación completa.</summary>
        public DateTime? When { get; set; }

        /// <summary>Componentes medidos por separado después de la última evaluación completa, con su fecha.</summary>
        public Dictionary<WinSatPart, DateTime> Single { get; } = new Dictionary<WinSatPart, DateTime>();

        /// <summary>Gráfica que se evaluó y velocidades medidas (MB/s), 0 si Windows no las guardó.</summary>
        public string Adapter { get; set; }
        public double MemorySpeed { get; set; }
        public double DiskRead { get; set; }
        public double DiskRandomRead { get; set; }

        private double[] Scores => new[] { Cpu, Memory, Graphics, Disk };

        /// <summary>Hay alguna nota, aunque falten componentes por medir.</summary>
        public bool HasAny => Scores.Any(s => s > 0);

        /// <summary>Están las cuatro notas de Windows: sin todas no hay puntuación base.</summary>
        public bool HasAll => Scores.All(s => s > 0);

        /// <summary>
        /// Puntuación base: la nota más baja, igual que en Windows 7. No se usa WinSPRLevel porque incluye la nota
        /// de juegos (D3DScore), que desde Windows 8.1 es un 9,9 fijo: Windows ya no hace esa prueba.
        /// </summary>
        public double Base => HasAll ? Scores.Min() : 0;
    }

    public sealed class WinSatRun
    {
        public bool Ok { get; set; }
        public string Error { get; set; }
    }

    /// <summary>
    /// Índice de experiencia de Windows: la herramienta WinSAT sigue incluida en Windows 10 y 11, aunque ya no
    /// tenga pantalla propia. Aquí se leen sus notas (clase WMI Win32_WinSAT) y se le pide una evaluación nueva.
    /// </summary>
    public static class WinSat
    {
        private const string Key = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\WinSAT";
        private const int TimeoutMinutes = 15;

        private static string Tool => Path.Combine(Environment.SystemDirectory, "WinSAT.exe");

        public static bool ToolExists
        {
            get { try { return File.Exists(Tool); } catch { return false; } }
        }

        public static WinSatResult Read()
        {
            var r = new WinSatResult { State = WinSatState.NotAvailable };
            try
            {
                using (var s = new ManagementObjectSearcher("SELECT * FROM Win32_WinSAT"))
                using (var all = s.Get())
                {
                    foreach (ManagementObject o in all)
                    {
                        using (o)
                        {
                            r.State = (WinSatState)Convert.ToInt32(o["WinSATAssessmentState"] ?? 0);
                            if (r.State != WinSatState.Valid && r.State != WinSatState.HardwareChanged) break;
                            r.Cpu = Score(o["CPUScore"]);
                            r.Memory = Score(o["MemoryScore"]);
                            r.Graphics = Score(o["GraphicsScore"]);
                            r.Disk = Score(o["DiskScore"]);
                        }
                        break;
                    }
                }
            }
            catch
            {
                // Windows sin esta clase (algunas ediciones recortadas): quedan las notas por componente, si hay.
            }

            long time = Number("TimeLastFormalAssessment");
            try { if (time > 0) r.When = DateTime.FromFileTime(time); } catch { }
            r.Adapter = Text("PrimaryAdapterString");
            r.MemorySpeed = Number("MemoryThroughputMBS");
            r.DiskRead = Number("SequentialReadDiskScore") / 1024.0;     // Windows las guarda en KB/s
            r.DiskRandomRead = Number("RandomReadDiskScore") / 1024.0;

            foreach (var part in new[] { WinSatPart.Cpu, WinSatPart.Memory, WinSatPart.Graphics, WinSatPart.Disk }) ReadSingle(r, part);
            return r;
        }

        // ------------------------------------------------------------------ un solo componente

        private static string Store => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Performance\WinSAT\DataStore");

        /// <summary>Comando, archivo de resultado y nota de cada componente. El tiempo es solo para la barra de avance.</summary>
        private static void Describe(WinSatPart part, out string command, out string file, out string score, out int seconds)
        {
            switch (part)
            {
                case WinSatPart.Cpu: command = "cpuformal"; file = "Cpu"; score = "CpuScore"; seconds = 80; break;
                case WinSatPart.Memory: command = "memformal"; file = "Mem"; score = "MemoryScore"; seconds = 10; break;
                case WinSatPart.Graphics: command = "dwmformal"; file = "DWM"; score = "GraphicsScore"; seconds = 15; break;
                case WinSatPart.Disk: command = "diskformal"; file = "Disk"; score = "DiskScore"; seconds = 15; break;
                default: throw new ArgumentOutOfRangeException(nameof(part));
            }
        }

        /// <summary>El resultado más reciente de un componente («… Cpu.Assessment (Recent).WinSAT.xml»), o null.</summary>
        private static FileInfo NewestFile(string component)
        {
            try
            {
                return new DirectoryInfo(Store).GetFiles("* " + component + ".Assessment*.xml")
                    .OrderByDescending(f => f.LastWriteTimeUtc).FirstOrDefault();
            }
            catch
            {
                return null;   // sin carpeta o sin acceso
            }
        }

        /// <summary>
        /// Si el componente se midió solo después de la última evaluación completa, su nota está en su propio archivo:
        /// Windows no siempre la pasa a Win32_WinSAT hasta la siguiente evaluación completa.
        /// </summary>
        private static void ReadSingle(WinSatResult r, WinSatPart part)
        {
            Describe(part, out _, out string component, out string scoreName, out _);
            var file = NewestFile(component);
            if (file == null || (r.When.HasValue && file.LastWriteTime <= r.When.Value.AddSeconds(3))) return;
            try
            {
                var xml = new XmlDocument { XmlResolver = null };
                xml.Load(file.FullName);
                double score = Score(XmlNumber(xml, "/WinSAT/WinSPR/" + scoreName));
                if (score <= 0) return;
                switch (part)
                {
                    case WinSatPart.Cpu: r.Cpu = score; break;
                    case WinSatPart.Graphics: r.Graphics = score; break;
                    case WinSatPart.Memory:
                        r.Memory = score;
                        r.MemorySpeed = XmlNumber(xml, "/WinSAT/Metrics/MemoryMetrics/Bandwidth");
                        break;
                    case WinSatPart.Disk:
                        r.Disk = score;
                        r.DiskRead = XmlNumber(xml, "/WinSAT/Metrics/DiskMetrics/AvgThroughput[@kind='Sequential Read']");
                        r.DiskRandomRead = XmlNumber(xml, "/WinSAT/Metrics/DiskMetrics/AvgThroughput[@kind='Random Read']");
                        break;
                }
                r.Single[part] = file.LastWriteTime;
            }
            catch
            {
                // archivo a medias o dañado: vale la nota de la evaluación completa
            }
        }

        private static double XmlNumber(XmlDocument xml, string path) =>
            double.TryParse(xml.SelectSingleNode(path)?.InnerText, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) ? v : 0;

        /// <summary>Mide un solo componente con la herramienta de Windows.</summary>
        public static WinSatRun RunPart(WinSatPart part, IProgress<ProgressInfo> progress, string status)
        {
            Describe(part, out string command, out string component, out _, out int seconds);
            var before = NewestFile(component)?.LastWriteTimeUtc ?? DateTime.MinValue;
            var run = Execute(command, seconds, progress, status, 100);
            // Que termine «bien» no alcanza: tiene que haber dejado un resultado nuevo.
            if (run.Ok && (NewestFile(component)?.LastWriteTimeUtc ?? DateTime.MinValue) <= before)
                return new WinSatRun { Error = L.T("winsat.error.noData") };
            return run;
        }

        // ------------------------------------------------------------------ gráficos de juegos (prueba de TURBiX)

        /// <summary>
        /// Nota de la prueba 3D propia (<see cref="GpuBench"/>) en la escala de WinSAT. Cada vez que se duplican los FPS
        /// suma 0,8. Punto de apoyo medido: RTX 3060, unos 500 FPS = 8,0. Con esa curva una gráfica integrada básica
        /// queda cerca de 4 y las más potentes llegan al tope. Es una escala de TURBiX, no de Windows.
        /// </summary>
        public static double GamesScore(double fps)
        {
            if (fps <= 0) return 0;
            double s = 8.0 + 0.8 * Math.Log(fps / 500.0, 2);
            return Math.Round(Math.Max(1.0, Math.Min(9.9, s)), 1, MidpointRounding.AwayFromZero);
        }

        /// <summary>
        /// Pide a Windows una evaluación completa. «-restart clean» obliga a repetir todas las pruebas, sin él
        /// reutiliza las anteriores. Necesita permisos de administrador y el equipo enchufado.
        /// </summary>
        public static WinSatRun Run(IProgress<ProgressInfo> progress) =>
            Execute("formal -restart clean", 100, progress, L.T("winsat.busy.status"), 90);

        private static WinSatRun Execute(string args, int seconds, IProgress<ProgressInfo> progress, string status, double span)
        {
            var psi = new ProcessStartInfo(Tool, args)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            };
            using (var p = new Process { StartInfo = psi })
            {
                // La salida se descarta, pero hay que leerla para que la herramienta no se quede esperando.
                p.OutputDataReceived += (s, e) => { };
                p.ErrorDataReceived += (s, e) => { };
                p.Start();
                p.BeginOutputReadLine();
                p.BeginErrorReadLine();

                var sw = Stopwatch.StartNew();
                while (!p.WaitForExit(1000))
                {
                    if (sw.Elapsed.TotalMinutes > TimeoutMinutes)
                    {
                        try { p.Kill(); } catch { }
                        return new WinSatRun { Error = L.T("winsat.error.timeout") };
                    }
                    // WinSAT no informa un porcentaje: la barra avanza según lo que suele tardar.
                    progress.Report(new ProgressInfo(span * 0.95 * (1 - Math.Exp(-1.5 * sw.Elapsed.TotalSeconds / seconds)), status));
                }
                if (p.ExitCode == 0) return new WinSatRun { Ok = true };

                // Windows deja el motivo, ya en el idioma del sistema.
                string why = string.Join(" ", new[] { Text("LastExitCodeCantMsg"), Text("LastExitCodeWhyMsg") }
                    .Where(t => !string.IsNullOrWhiteSpace(t)));
                return new WinSatRun { Error = why.Length > 0 ? why : L.F("winsat.error.code", p.ExitCode) };
            }
        }

        private static double Score(object value)
        {
            double d = value == null ? 0 : Convert.ToDouble(value);
            return d >= 1 && d < 10 ? (double)Math.Round(Math.Round((decimal)d, 2), 1, MidpointRounding.AwayFromZero) : 0;
        }

        private static object Value(string name)
        {
            try { return RegistryHelper.GetValue(RegistryHive.LocalMachine, Key, name, out _); }
            catch { return null; }
        }

        private static string Text(string name) => (Value(name) as string)?.Trim();

        private static long Number(string name)
        {
            var v = Value(name);
            if (v is int i) return (uint)i;
            return v is long l ? l : 0;
        }
    }
}
