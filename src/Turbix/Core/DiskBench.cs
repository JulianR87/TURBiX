using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using Turbix.Localization;

namespace Turbix.Core
{
    /// <summary>
    /// Velocidad de un disco con un archivo temporal: lectura y escritura seguidas (bloques de 1 MB) y
    /// salteadas (bloques de 4 KB, de a una). Se salta la caché de Windows para medir el disco y no la memoria.
    ///
    /// El archivo se abre con «borrar al cerrar»: aunque TURBiX se cierre a la fuerza, no queda en el disco.
    /// </summary>
    public static class DiskBench
    {
        private const int Block = 1024 * 1024, Small = 4096;
        private const int RandomMs = 3000, SequentialMaxMs = 12000, SequentialPasses = 3;

        /// <summary>Espacio libre mínimo para probar un disco (el archivo ocupa mucho menos).</summary>
        public const long MinFree = 600L * 1024 * 1024;

        public static void Run(BenchRun run, string driveRoot, Action<string> status)
        {
            var drive = new DriveInfo(driveRoot);
            long free = drive.AvailableFreeSpace;
            if (free < MinFree) throw new IOException(L.F("bench.disk.noSpace", driveRoot.TrimEnd('\\')));
            long size = free > 4L * 1024 * 1024 * 1024 ? 256L * Block : 64L * Block;

            string path = PickFile(driveRoot);
            IntPtr buffer = VirtualAlloc(IntPtr.Zero, (UIntPtr)Block, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
            if (buffer == IntPtr.Zero) throw new Win32Exception();
            try
            {
                // Datos sin patrón: algunos SSD comprimen o descartan los bloques de ceros y saldrían cifras irreales.
                var noise = new byte[Block];
                new Random(4711).NextBytes(noise);
                Marshal.Copy(noise, 0, buffer, Block);

                using (var file = CreateFile(path, GENERIC_READ | GENERIC_WRITE, 0, IntPtr.Zero, CREATE_ALWAYS,
                           FILE_FLAG_NO_BUFFERING | FILE_FLAG_WRITE_THROUGH | FILE_FLAG_DELETE_ON_CLOSE, IntPtr.Zero))
                {
                    if (file.IsInvalid) throw new Win32Exception();

                    // En un disco rápido una pasada dura décimas de segundo y varía mucho: se hacen varias y vale la mejor.
                    // ---- escritura seguida
                    status(L.T("bench.step.diskSeqWrite"));
                    var sw = new Stopwatch();
                    var total = Stopwatch.StartNew();
                    double best = 0;
                    for (int pass = 0; pass < SequentialPasses; pass++)
                    {
                        Seek(file, 0);
                        long written = 0;
                        sw.Restart();
                        while (written < size && sw.ElapsedMilliseconds < SequentialMaxMs)
                        {
                            if (!WriteFile(file, buffer, Block, out int n, IntPtr.Zero) || n != Block) throw new Win32Exception();
                            written += n;
                        }
                        FlushFileBuffers(file);
                        sw.Stop();
                        best = Math.Max(best, written / sw.Elapsed.TotalSeconds / Block);
                        size = written;   // en un disco lento el archivo queda más chico
                        if (total.ElapsedMilliseconds > SequentialMaxMs) break;
                    }
                    run.Set("disk.seqWrite", best);

                    // ---- lectura seguida
                    status(L.T("bench.step.diskSeqRead"));
                    total.Restart();
                    best = 0;
                    for (int pass = 0; pass < SequentialPasses; pass++)
                    {
                        Seek(file, 0);
                        long read = 0;
                        sw.Restart();
                        while (read < size)
                        {
                            if (!ReadFile(file, buffer, Block, out int n, IntPtr.Zero) || n == 0) throw new Win32Exception();
                            read += n;
                        }
                        sw.Stop();
                        best = Math.Max(best, read / sw.Elapsed.TotalSeconds / Block);
                        if (total.ElapsedMilliseconds > SequentialMaxMs) break;
                    }
                    run.Set("disk.seqRead", best);

                    // ---- salteadas de 4 KB
                    long slots = size / Small;
                    var rnd = new Random(99);
                    status(L.T("bench.step.diskRndRead"));
                    long ops = 0;
                    sw.Restart();
                    while (sw.ElapsedMilliseconds < RandomMs)
                    {
                        Seek(file, (long)(rnd.NextDouble() * slots) * Small);
                        if (!ReadFile(file, buffer, Small, out int n, IntPtr.Zero) || n != Small) throw new Win32Exception();
                        ops++;
                    }
                    sw.Stop();
                    run.Set("disk.rndRead", ops * (double)Small / sw.Elapsed.TotalSeconds / Block);

                    status(L.T("bench.step.diskRndWrite"));
                    ops = 0;
                    sw.Restart();
                    while (sw.ElapsedMilliseconds < RandomMs)
                    {
                        Seek(file, (long)(rnd.NextDouble() * slots) * Small);
                        if (!WriteFile(file, buffer, Small, out int n, IntPtr.Zero) || n != Small) throw new Win32Exception();
                        ops++;
                    }
                    sw.Stop();
                    run.Set("disk.rndWrite", ops * (double)Small / sw.Elapsed.TotalSeconds / Block);
                }
            }
            finally
            {
                VirtualFree(buffer, UIntPtr.Zero, MEM_RELEASE);
                try { if (File.Exists(path)) File.Delete(path); } catch { }
            }
        }

        /// <summary>Primera carpeta del disco donde se puede crear el archivo de prueba.</summary>
        private static string PickFile(string driveRoot)
        {
            string name = "turbix-bench-" + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
            var candidates = new[] { AppPaths.Root, Path.GetTempPath(), driveRoot };
            foreach (var dir in candidates)
            {
                try
                {
                    if (!string.Equals(Path.GetPathRoot(Path.GetFullPath(dir)), driveRoot, StringComparison.OrdinalIgnoreCase)) continue;
                    Directory.CreateDirectory(dir);
                    string probe = Path.Combine(dir, name);
                    using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
                    return probe;
                }
                catch
                {
                    // sin permiso en esa carpeta: se prueba la siguiente
                }
            }
            throw new IOException(L.F("bench.disk.noAccess", driveRoot.TrimEnd('\\')));
        }

        private static void Seek(SafeFileHandle file, long position)
        {
            if (!SetFilePointerEx(file, position, out _, 0)) throw new Win32Exception();
        }

        private const uint GENERIC_READ = 0x80000000, GENERIC_WRITE = 0x40000000, CREATE_ALWAYS = 2;
        private const uint FILE_FLAG_NO_BUFFERING = 0x20000000, FILE_FLAG_WRITE_THROUGH = 0x80000000, FILE_FLAG_DELETE_ON_CLOSE = 0x04000000;
        private const uint MEM_COMMIT = 0x1000, MEM_RESERVE = 0x2000, MEM_RELEASE = 0x8000, PAGE_READWRITE = 0x04;

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern SafeFileHandle CreateFile(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool WriteFile(SafeFileHandle file, IntPtr buffer, int count, out int written, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ReadFile(SafeFileHandle file, IntPtr buffer, int count, out int read, IntPtr overlapped);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetFilePointerEx(SafeFileHandle file, long distance, out long newPosition, uint method);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool FlushFileBuffers(SafeFileHandle file);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAlloc(IntPtr address, UIntPtr size, uint type, uint protect);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool VirtualFree(IntPtr address, UIntPtr size, uint type);
    }
}
