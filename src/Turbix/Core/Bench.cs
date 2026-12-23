using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Threading;
using Turbix.Localization;

namespace Turbix.Core
{
    /// <summary>Un valor medido. <see cref="Id"/> identifica la prueba (ver <see cref="Bench.Metrics"/>).</summary>
    [DataContract]
    public sealed class BenchValue
    {
        [DataMember] public string Id { get; set; }
        [DataMember] public double Value { get; set; }
    }

    /// <summary>Una pasada de pruebas, con lo necesario para compararla con otra.</summary>
    [DataContract]
    public sealed class BenchRun
    {
        [DataMember] public string Date { get; set; }
        [DataMember] public string Version { get; set; }
        [DataMember] public List<BenchValue> Values { get; set; } = new List<BenchValue>();

        /// <summary>Disco medido («C:») y gráfica usada: dos pasadas solo se comparan si coinciden.</summary>
        [DataMember] public string Drive { get; set; }
        [DataMember] public string Gpu { get; set; }

        public DateTime When => DateTime.TryParse(Date, System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.RoundtripKind, out var d) ? d : DateTime.MinValue;

        public double? Get(string id)
        {
            var v = Values?.FirstOrDefault(x => x.Id == id);
            return v == null ? (double?)null : v.Value;
        }

        public void Set(string id, double value)
        {
            Values.RemoveAll(x => x.Id == id);
            Values.Add(new BenchValue { Id = id, Value = value });
        }
    }

    public enum BenchUnit { Points, GbPerSec, MbPerSec, Nanoseconds, Fps, Milliseconds, Bytes, Count, FilesPerSec }

    public sealed class BenchMetric
    {
        public string Id { get; set; }
        public string Group { get; set; }
        public BenchUnit Unit { get; set; }
        public bool HigherIsBetter { get; set; }

        /// <summary>Diferencia (en %) por debajo de la cual dos resultados se consideran iguales: es la variación normal entre pasadas.</summary>
        public double Noise { get; set; } = 3;
    }

    /// <summary>
    /// Pruebas de rendimiento propias, sin programas externos. Miden lo mismo cada vez para poder comparar
    /// «antes» y «después» en el mismo equipo. Los puntos no son comparables con los de otros programas.
    /// </summary>
    public static class Bench
    {
        public const string GroupCpu = "cpu", GroupMemory = "memory", GroupDisk = "disk", GroupGpu = "gpu", GroupSystem = "system";

        public static readonly IReadOnlyList<BenchMetric> Metrics = new List<BenchMetric>
        {
            new BenchMetric { Id = "cpu.single", Group = GroupCpu, Unit = BenchUnit.Points, HigherIsBetter = true },
            new BenchMetric { Id = "cpu.multi", Group = GroupCpu, Unit = BenchUnit.Points, HigherIsBetter = true },
            new BenchMetric { Id = "mem.copy", Group = GroupMemory, Unit = BenchUnit.GbPerSec, HigherIsBetter = true, Noise = 5 },
            new BenchMetric { Id = "mem.latency", Group = GroupMemory, Unit = BenchUnit.Nanoseconds, Noise = 5 },
            new BenchMetric { Id = "disk.seqRead", Group = GroupDisk, Unit = BenchUnit.MbPerSec, HigherIsBetter = true, Noise = 8 },
            new BenchMetric { Id = "disk.seqWrite", Group = GroupDisk, Unit = BenchUnit.MbPerSec, HigherIsBetter = true, Noise = 8 },
            new BenchMetric { Id = "disk.rndRead", Group = GroupDisk, Unit = BenchUnit.MbPerSec, HigherIsBetter = true, Noise = 8 },
            new BenchMetric { Id = "disk.rndWrite", Group = GroupDisk, Unit = BenchUnit.MbPerSec, HigherIsBetter = true, Noise = 8 },
            new BenchMetric { Id = "gpu.fps", Group = GroupGpu, Unit = BenchUnit.Fps, HigherIsBetter = true },
            new BenchMetric { Id = "sys.ram", Group = GroupSystem, Unit = BenchUnit.Bytes, Noise = 3 },
            new BenchMetric { Id = "sys.processes", Group = GroupSystem, Unit = BenchUnit.Count, Noise = 2 },
            new BenchMetric { Id = "sys.threads", Group = GroupSystem, Unit = BenchUnit.Count, Noise = 3 },
            new BenchMetric { Id = "sys.services", Group = GroupSystem, Unit = BenchUnit.Count, Noise = 0.5 },
            new BenchMetric { Id = "sys.launch", Group = GroupSystem, Unit = BenchUnit.Milliseconds, Noise = 10 },
            new BenchMetric { Id = "sys.files", Group = GroupSystem, Unit = BenchUnit.FilesPerSec, HigherIsBetter = true, Noise = 15 },
        };

        public static string Format(BenchMetric m, double v)
        {
            var c = L.Culture;
            switch (m.Unit)
            {
                case BenchUnit.Points: return L.F("bench.unit.points", Math.Round(v).ToString("N0", c));
                case BenchUnit.GbPerSec: return L.F("bench.unit.gbs", v.ToString("N1", c));
                case BenchUnit.MbPerSec: return L.F("bench.unit.mbs", v.ToString(v >= 100 ? "N0" : "N1", c));
                case BenchUnit.Nanoseconds: return L.F("bench.unit.ns", v.ToString("N1", c));
                case BenchUnit.Fps: return L.F("bench.unit.fps", v.ToString(v >= 100 ? "N0" : "N1", c));
                case BenchUnit.Milliseconds: return L.F("bench.unit.ms", v.ToString("N1", c));
                case BenchUnit.Bytes: return FileCleaner.FormatSize((long)v);
                case BenchUnit.FilesPerSec: return L.F("bench.unit.files", Math.Round(v).ToString("N0", c));
                default: return Math.Round(v).ToString("N0", c);
            }
        }

        // ================================================================== procesador

        private const int CpuMs = 3000;

        /// <summary>
        /// Trabajo fijo que mezcla enteros (generar y resumir un bloque de datos) y coma flotante (un fractal).
        /// Devuelve cuántas vueltas completas entran en el tiempo dado.
        /// </summary>
        private static long CpuWork(int ms)
        {
            var buffer = new byte[32 * 1024];
            uint x = 2463534242, sink = 0;
            long units = 0;
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                for (int i = 0; i < buffer.Length; i++)
                {
                    x ^= x << 13; x ^= x >> 17; x ^= x << 5;
                    buffer[i] = (byte)x;
                }
                uint h = 2166136261;
                for (int i = 0; i < buffer.Length; i++) h = (h ^ buffer[i]) * 16777619;

                double acc = 0;
                for (int py = 0; py < 24; py++)
                {
                    for (int px = 0; px < 24; px++)
                    {
                        double cr = -2.0 + px * 0.11, ci = -1.2 + py * 0.1, zr = 0, zi = 0;
                        int k = 0;
                        while (k < 48 && zr * zr + zi * zi < 4)
                        {
                            double t = zr * zr - zi * zi + cr;
                            zi = 2 * zr * zi + ci;
                            zr = t;
                            k++;
                        }
                        acc += k;
                    }
                }
                sink ^= h + (uint)acc;
                units++;
            }
            GC.KeepAlive(sink);
            return units;
        }

        private static double CpuScore(int threads)
        {
            long total = 0;
            var list = new List<Thread>();
            for (int i = 0; i < threads; i++)
            {
                var t = new Thread(() => Interlocked.Add(ref total, CpuWork(CpuMs))) { IsBackground = true };
                list.Add(t);
            }
            foreach (var t in list) t.Start();
            foreach (var t in list) t.Join();
            // Escala para que un núcleo actual quede en torno a mil puntos.
            return total / (CpuMs / 1000.0) / 8.0;
        }

        public static void RunCpu(BenchRun run, Action<string> status)
        {
            CpuWork(200);   // calentar: que el código ya esté compilado al empezar a contar
            status(L.T("bench.step.cpuSingle"));
            run.Set("cpu.single", CpuScore(1));
            status(L.T("bench.step.cpuMulti"));
            run.Set("cpu.multi", CpuScore(Math.Max(1, Environment.ProcessorCount)));
        }

        // ================================================================== memoria

        public static void RunMemory(BenchRun run, Action<string> status)
        {
            status(L.T("bench.step.memory"));
            SystemInfo.GetMemory(out _, out ulong avail);
            // Con poca memoria libre se usan bloques chicos: la prueba no debe mandar el equipo al archivo de paginación.
            int mb = avail > 2048UL * 1024 * 1024 ? 64 : avail > 768UL * 1024 * 1024 ? 16 : 4;
            int size = mb * 1024 * 1024;

            var src = new byte[size];
            var dst = new byte[size];
            for (int i = 0; i < size; i += 4096) { src[i] = (byte)i; dst[i] = 1; }   // que Windows asigne las páginas de verdad

            long copied = 0;
            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < 1500)
            {
                Buffer.BlockCopy(src, 0, dst, 0, size);
                copied += size;
            }
            sw.Stop();
            run.Set("mem.copy", copied / sw.Elapsed.TotalSeconds / (1024.0 * 1024 * 1024));
            src = dst = null;
            GC.Collect();

            // Latencia: recorrer una lista enlazada desordenada, cada salto cae en una posición impredecible.
            int n = size / 4;
            var next = new int[n];
            for (int i = 0; i < n; i++) next[i] = i;
            var rnd = new Random(12345);
            for (int i = n - 1; i > 0; i--)
            {
                int j = rnd.Next(i);   // Sattolo: un único ciclo que pasa por todas las posiciones
                int tmp = next[i]; next[i] = next[j]; next[j] = tmp;
            }
            const int Steps = 8000000;
            int p = 0;
            sw.Restart();
            for (int i = 0; i < Steps; i++) p = next[p];
            sw.Stop();
            GC.KeepAlive(p);
            run.Set("mem.latency", sw.Elapsed.TotalMilliseconds * 1000000.0 / Steps);
            next = null;
            GC.Collect();
        }

        // ================================================================== sistema

        /// <summary>Foto del sistema en reposo: se toma antes que el resto para que las otras pruebas no la alteren.</summary>
        public static void RunSystemSnapshot(BenchRun run, Action<string> status)
        {
            status(L.T("bench.step.system"));
            SystemInfo.GetMemory(out ulong total, out ulong avail);
            if (total > 0) run.Set("sys.ram", total - avail);

            int processes = 0, threads = 0;
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    processes++;
                    threads += proc.Threads.Count;
                }
                catch
                {
                    // el proceso terminó mientras se contaba
                }
                finally
                {
                    proc.Dispose();
                }
            }
            if (processes > 0)
            {
                run.Set("sys.processes", processes);
                run.Set("sys.threads", threads);
            }

            try
            {
                int running = 0;
                foreach (var svc in System.ServiceProcess.ServiceController.GetServices())
                {
                    try { if (svc.Status == System.ServiceProcess.ServiceControllerStatus.Running) running++; }
                    catch { }
                    finally { svc.Dispose(); }
                }
                run.Set("sys.services", running);
            }
            catch
            {
                // sin acceso al administrador de servicios: la métrica queda sin dato
            }
        }

        /// <summary>Respuesta del sistema: cuánto tarda en abrir un programa y en crear, leer y borrar archivos chicos.</summary>
        public static void RunSystemResponse(BenchRun run, Action<string> status)
        {
            status(L.T("bench.step.launch"));
            try
            {
                string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
                var times = new List<double>();
                for (int i = 0; i < 14; i++)
                {
                    var sw = Stopwatch.StartNew();
                    using (var p = Process.Start(new ProcessStartInfo(cmd, "/c exit") { CreateNoWindow = true, UseShellExecute = false }))
                        p.WaitForExit(10000);
                    sw.Stop();
                    if (i >= 2) times.Add(sw.Elapsed.TotalMilliseconds);   // las dos primeras calientan la caché
                }
                times.Sort();
                run.Set("sys.launch", times[times.Count / 2]);
            }
            catch
            {
                // sin dato
            }

            status(L.T("bench.step.files"));
            string dir = Path.Combine(Path.GetTempPath(), "turbix-bench-" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                Directory.CreateDirectory(dir);
                var data = new byte[4096];
                new Random(7).NextBytes(data);
                const int Files = 400;
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < Files; i++) File.WriteAllBytes(Path.Combine(dir, i + ".tmp"), data);
                for (int i = 0; i < Files; i++) File.ReadAllBytes(Path.Combine(dir, i + ".tmp"));
                for (int i = 0; i < Files; i++) File.Delete(Path.Combine(dir, i + ".tmp"));
                sw.Stop();
                run.Set("sys.files", Files / sw.Elapsed.TotalSeconds);
            }
            catch
            {
                // sin dato
            }
            finally
            {
                try { Directory.Delete(dir, true); } catch { }
            }
        }
    }

    /// <summary>Guarda la última pasada y la de referencia en la carpeta de datos de TURBiX.</summary>
    public static class BenchStore
    {
        private static string Folder => Path.Combine(AppPaths.Root, "Benchmarks");
        private static string FileOf(string name) => Path.Combine(Folder, name + ".json");

        public const string Last = "last", Baseline = "baseline", Games = "winsat-games";

        public static BenchRun Load(string name)
        {
            try
            {
                string path = FileOf(name);
                if (!File.Exists(path)) return null;
                using (var fs = File.OpenRead(path))
                    return (BenchRun)new DataContractJsonSerializer(typeof(BenchRun)).ReadObject(fs);
            }
            catch
            {
                return null;
            }
        }

        public static void Save(string name, BenchRun run)
        {
            try
            {
                Directory.CreateDirectory(Folder);
                using (var fs = File.Create(FileOf(name)))
                    new DataContractJsonSerializer(typeof(BenchRun)).WriteObject(fs, run);
            }
            catch (Exception ex)
            {
                Logger.Warn(L.F("bench.log.saveError", ex.Message));
            }
        }

        public static void Delete(string name)
        {
            try { File.Delete(FileOf(name)); } catch { }
        }
    }
}
