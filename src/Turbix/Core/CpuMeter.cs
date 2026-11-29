using System;
using System.Runtime.InteropServices;

namespace Turbix.Core
{
    /// <summary>
    /// Uso del procesador (todos los núcleos) entre dos lecturas, con GetSystemTimes: sin contadores de
    /// rendimiento ni WMI, que tardan en arrancar y pueden estar dañados en algunos equipos.
    /// </summary>
    public sealed class CpuMeter
    {
        private ulong _idle, _total;
        private bool _hasSample;

        /// <summary>Porcentaje 0–100 desde la lectura anterior, o -1 si todavía no hay con qué comparar.</summary>
        public double Sample()
        {
            try
            {
                if (!GetSystemTimes(out var idleFt, out var kernelFt, out var userFt)) return -1;
                // El tiempo de núcleo ya incluye el tiempo inactivo.
                ulong idle = ToUlong(idleFt), total = ToUlong(kernelFt) + ToUlong(userFt);
                double result = -1;
                if (_hasSample && total > _total)
                {
                    double busy = 1.0 - (double)(idle - _idle) / (total - _total);
                    result = Math.Max(0, Math.Min(100, busy * 100));
                }
                _idle = idle;
                _total = total;
                _hasSample = true;
                return result;
            }
            catch
            {
                return -1;
            }
        }

        private static ulong ToUlong(FILETIME ft) => ((ulong)ft.High << 32) | ft.Low;

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME
        {
            public uint Low;
            public uint High;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);
    }
}
