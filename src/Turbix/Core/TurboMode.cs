using System;
using System.Runtime.InteropServices;

namespace Turbix.Core
{
    public sealed class TurboResult
    {
        /// <summary>Se cambió el plan de energía (false si «Alto rendimiento» ya estaba activo).</summary>
        public bool PlanChanged { get; set; }

        /// <summary>Memoria liberada al activar (0 si no hacía falta: solo se libera con la RAM casi llena).</summary>
        public long FreedBytes { get; set; }
    }

    /// <summary>
    /// Modo turbo: mientras está activo, Windows usa el plan de energía «Alto rendimiento». Al desactivarlo
    /// (o al cerrar TURBiX) vuelve el plan que había antes. Es temporal a propósito: el ajuste permanente
    /// está en el catálogo de juegos y gasta batería todo el día.
    ///
    /// El plan anterior se guarda en las preferencias: si TURBiX se cierra a la fuerza con el modo turbo
    /// activo, <see cref="Recover"/> lo devuelve la próxima vez que se abre.
    /// </summary>
    public static class TurboMode
    {
        private const string PreviousPlanSetting = "TurboPrevPlan";

        /// <summary>Por encima de este uso de RAM, al activar también se libera memoria.</summary>
        public const int MemoryThreshold = 80;

        private static string _previousPlan;

        public static bool IsActive { get; private set; }

        /// <summary>
        /// false en equipos sin el plan «Alto rendimiento» (muchos portátiles con Modern Standby solo traen
        /// «Equilibrado»): ahí el modo turbo no tiene nada que cambiar.
        /// </summary>
        public static bool IsAvailable
        {
            get
            {
                try { return PowerOps.Exists(PowerOps.HighPerformance); }
                catch { return false; }
            }
        }

        public static TurboResult Start()
        {
            var result = new TurboResult();
            if (IsActive) return result;

            string current = PowerOps.GetActive();
            if (!string.Equals(current, PowerOps.HighPerformance, StringComparison.OrdinalIgnoreCase))
            {
                PowerOps.SetActive(PowerOps.HighPerformance);
                _previousPlan = current;
                if (!string.IsNullOrEmpty(current)) Settings.SetString(PreviousPlanSetting, current);
                result.PlanChanged = true;
            }
            IsActive = true;

            // Vaciar la memoria «en espera» justo al abrir un juego le quita la caché que está usando para cargar:
            // solo se hace cuando de verdad falta memoria.
            try
            {
                SystemInfo.GetMemory(out ulong total, out ulong avail);
                if (total > 0 && 100.0 * (total - avail) / total >= MemoryThreshold)
                    result.FreedBytes = MemoryOps.Clean().FreedBytes;
            }
            catch
            {
                // liberar memoria es un extra: si falla, el modo turbo sigue activo
            }
            return result;
        }

        /// <summary>Devuelve el plan anterior. true si se cambió algo.</summary>
        public static bool Stop()
        {
            if (!IsActive) return false;
            IsActive = false;
            return RestorePlan(_previousPlan);
        }

        /// <summary>Al abrir TURBiX: si la vez anterior se cerró a la fuerza con el modo turbo activo, vuelve el plan guardado.</summary>
        public static bool Recover()
        {
            if (IsActive) return false;
            string saved = Settings.GetString(PreviousPlanSetting);
            return !string.IsNullOrEmpty(saved) && RestorePlan(saved);
        }

        private static bool RestorePlan(string plan)
        {
            _previousPlan = null;
            Settings.Delete(PreviousPlanSetting);
            if (string.IsNullOrEmpty(plan)) return false;
            try
            {
                // Si el usuario eligió otro plan mientras tanto, se respeta su elección.
                if (!PowerOps.IsActive(PowerOps.HighPerformance) || !PowerOps.Exists(plan)) return false;
                PowerOps.SetActive(plan);
                return true;
            }
            catch
            {
                return false;
            }
        }

        // ------------------------------------------------------------------ detección

        /// <summary>
        /// true si hay un juego o programa a pantalla completa en primer plano. Es la misma consulta que usa
        /// Windows para decidir si muestra o no las notificaciones.
        /// </summary>
        public static bool FullScreenAppRunning()
        {
            try
            {
                if (SHQueryUserNotificationState(out int state) != 0) return false;
                return state == QUNS_BUSY || state == QUNS_RUNNING_D3D_FULL_SCREEN;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>true si el equipo funciona con batería (en un PC de escritorio siempre es false).</summary>
        public static bool OnBattery()
        {
            try
            {
                return System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus ==
                       System.Windows.Forms.PowerLineStatus.Offline;
            }
            catch
            {
                return false;
            }
        }

        private const int QUNS_BUSY = 2;
        private const int QUNS_RUNNING_D3D_FULL_SCREEN = 3;

        [DllImport("shell32.dll")]
        private static extern int SHQueryUserNotificationState(out int state);
    }
}
