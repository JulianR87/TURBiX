using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Turbix.Localization;

namespace Turbix.Core
{
    public enum FeatureState { Off, On, Pending }

    /// <summary>Una característica de Windows de la lista de Turbix.</summary>
    public sealed class FeatureInfo
    {
        /// <summary>Parte de la clave de sus textos: features.item.&lt;Key&gt;.name, .summary, .help y .warning (opcional).</summary>
        public string Key { get; set; }

        /// <summary>
        /// Nombres que puede tener según la versión de Windows, por orden de preferencia. Las «capacidades» se escriben
        /// sin versión («MathRecognizer»): Windows les agrega «~~~~0.0.1.0» y ese final puede cambiar.
        /// </summary>
        public string[] Names { get; set; }

        /// <summary>true = componente antiguo o de nicho: se sugiere apagarlo.</summary>
        public bool Recommended { get; set; }

        /// <summary>true = viene apagada y se enciende solo si un programa la pide.</summary>
        public bool OnDemand { get; set; }

        public string Name => L.T("features.item." + Key + ".name");
        public string Summary => L.T("features.item." + Key + ".summary");
        public string Help => L.T("features.item." + Key + ".help");
        public string Warning => L.Has("features.item." + Key + ".warning") ? L.T("features.item." + Key + ".warning") : null;
    }

    /// <summary>Una característica tal como está en este equipo.</summary>
    public sealed class WindowsFeature
    {
        public FeatureInfo Info { get; set; }

        /// <summary>Nombre completo que entiende DISM («MathRecognizer~~~~0.0.1.0», «SMB1Protocol»).</summary>
        public string DismName { get; set; }
        public bool IsCapability { get; set; }
        public FeatureState State { get; set; }

        /// <summary>Sus archivos no están en el equipo: para activarla, Windows los descarga de Windows Update.</summary>
        public bool NeedsDownload { get; set; }
    }

    /// <summary>
    /// Características opcionales de Windows («Activar o desactivar las características de Windows» y «Características
    /// opcionales» de Configuración), con DISM, la herramienta incluida en Windows.
    ///
    /// Solo se ofrece una lista corta y conocida. Nunca: .NET Framework 4, el Explorador, Internet Explorer (lo usa el
    /// modo IE de Edge en empresas), VBScript (lo usan instaladores), «Imprimir en PDF», reconocimiento facial, idiomas
    /// ni nada de seguridad. Lo que se apaga se vuelve a encender desde el mismo sitio o desde «Restaurar».
    /// </summary>
    public static class WindowsFeatures
    {
        private const int RestartRequired = 3010;

        public static readonly IReadOnlyList<FeatureInfo> Catalog = new List<FeatureInfo>
        {
            // ------------------------------------------------------------ componentes antiguos o de nicho
            Item("smb1", true, false, "SMB1Protocol"),
            Item("powershell2", true, false, "MicrosoftWindowsPowerShellV2Root"),
            Item("xpsWriter", true, false, "Printing-XPSServices-Features"),
            Item("xpsViewer", true, false, "XPS.Viewer"),
            Item("mathInput", true, false, "MathRecognizer"),
            Item("stepsRecorder", true, false, "App.StepsRecorder"),
            Item("workFolders", true, false, "WorkFolders-Client"),
            Item("internetPrinting", false, false, "Printing-Foundation-InternetPrinting-Client"),
            Item("faxScan", false, false, "Print.Fax.Scan"),
            Item("mediaPlayer", false, false, "WindowsMediaPlayer", "Media.WindowsMediaPlayer"),
            Item("wordpad", false, false, "Microsoft.Windows.WordPad"),
            Item("powershellIse", false, false, "Microsoft.Windows.PowerShell.ISE"),
            Item("vmPlatform", false, false, "VirtualMachinePlatform"),

            // ------------------------------------------------------------ para encender solo si hacen falta
            Item("netfx3", false, true, "NetFx3"),
            Item("directPlay", false, true, "DirectPlay"),
            Item("sandbox", false, true, "Containers-DisposableClientVM"),
        };

        private static FeatureInfo Item(string key, bool recommended, bool onDemand, params string[] names) =>
            new FeatureInfo { Key = key, Recommended = recommended, OnDemand = onDemand, Names = names };

        // ------------------------------------------------------------------ lectura

        /// <summary>
        /// Características de la lista que existen en este Windows. Necesita permisos de administrador (DISM los exige).
        /// «/LimitAccess» impide que DISM consulte Windows Update solo para listar.
        /// </summary>
        public static List<WindowsFeature> List()
        {
#if PREVIEW
            // La vista previa corre sin permisos de administrador y DISM los exige: datos de ejemplo para las capturas.
            if (!SystemInfo.IsAdministrator())
                return Catalog.Select(i => Read(i, i.Names[0], false, i.OnDemand || i.Key == "xpsViewer" ? "Disabled" : "Enabled")).ToList();
#endif
            var features = ParseTable(Query("/Get-Features /Format:Table"));
            var capabilities = ParseTable(Query("/Get-Capabilities /LimitAccess /Format:Table"));
            var result = new List<WindowsFeature>();
            foreach (var info in Catalog)
            {
                foreach (string name in info.Names)
                {
                    var candidates = capabilities.Where(c => IsVersionOf(c.Key, name)).Select(c => Read(info, c.Key, true, c.Value)).ToList();
                    if (features.TryGetValue(name, out string state)) candidates.Insert(0, Read(info, name, false, state));
                    // De una capacidad puede haber varias versiones: manda la que está puesta.
                    var found = candidates.FirstOrDefault(c => c.State != FeatureState.Off) ?? candidates.FirstOrDefault();
                    if (found == null) continue;
                    result.Add(found);
                    break;   // los demás nombres son el mismo componente en otras versiones de Windows
                }
            }
            return result;
        }

        private static bool IsVersionOf(string identity, string name) =>
            identity.StartsWith(name + "~", StringComparison.OrdinalIgnoreCase);

        private static WindowsFeature Read(FeatureInfo info, string name, bool capability, string state) => new WindowsFeature
        {
            Info = info, DismName = name, IsCapability = capability, State = ParseState(state),
            NeedsDownload = capability || state.IndexOf("Payload Removed", StringComparison.OrdinalIgnoreCase) >= 0,
        };

        /// <summary>Estados que escribe DISM en inglés. «Pending» = ya se cambió y falta reiniciar.</summary>
        internal static FeatureState ParseState(string state)
        {
            if (state.IndexOf("Pending", StringComparison.OrdinalIgnoreCase) >= 0) return FeatureState.Pending;
            return state.Equals("Enabled", StringComparison.OrdinalIgnoreCase) || state.Equals("Installed", StringComparison.OrdinalIgnoreCase)
                ? FeatureState.On : FeatureState.Off;
        }

        private static readonly Regex Row = new Regex(@"^\s*(\S+)\s*\|\s*(\S.*?)\s*$", RegexOptions.Compiled);

        /// <summary>Filas «nombre | estado» de las tablas de DISM (la cabecera y los guiones no coinciden con ninguna búsqueda).</summary>
        internal static Dictionary<string, string> ParseTable(string output)
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string line in output.Split('\n'))
            {
                var m = Row.Match(line);
                if (m.Success) result[m.Groups[1].Value] = m.Groups[2].Value;
            }
            return result;
        }

        private static string Query(string args)
        {
            var output = new StringBuilder();
            int code = Run(args, line => output.Append(line).Append('\n'));
            if (code != 0) throw new InvalidOperationException(Failure(code, output.ToString()));
            return output.ToString();
        }

        // ------------------------------------------------------------------ cambios

        /// <summary>Apaga o enciende guardando antes el estado original en la sesión. Devuelve true si falta reiniciar.</summary>
        public static bool Change(WindowsFeature feature, bool on, BackupSession session, Action<double> progress)
        {
            string type = feature.IsCapability ? "Capability" : "Feature";
            // Al volver a encender se usa lo que había antes de apagarla, si hay una copia que lo diga.
            string parts = on && !feature.IsCapability ? SavedParts(feature.DismName) : null;
            BackupEntry added = null;
            // Dentro de una misma sesión solo cuenta el primer estado: es el original.
            if (!session.Entries.Any(e => e.Type == type && e.Name == feature.DismName))
            {
                added = new BackupEntry { Type = type, Name = feature.DismName, Existed = !on };
                if (!on && !feature.IsCapability) added.OldString = string.Join(",", PartsOn(feature.DismName));
                BackupStore.Add(session, added);
            }
            bool restart;
            try
            {
                restart = Set(feature.DismName, feature.IsCapability, on, progress);
            }
            catch
            {
                if (added != null) BackupStore.Discard(session, added);
                throw;
            }
            if (on && !feature.IsCapability) restart |= MatchParts(feature.DismName, parts);
            return restart;
        }

        /// <summary>Devuelve una característica al estado guardado en la copia.</summary>
        public static void Restore(BackupEntry entry)
        {
            bool capability = entry.Type == "Capability";
            Set(entry.Name, capability, entry.Existed, null);
            if (entry.Existed && !capability) MatchParts(entry.Name, entry.OldString);
        }

        // Algunas características tienen partes (SMB 1.0: cliente, servidor y limpieza automática). Al encender la
        // principal, Windows enciende todas, también las que estaban apagadas: el servidor de SMB 1.0 viene apagado de
        // fábrica y dejarlo encendido sería menos seguro que no haber tocado nada.

        private static Dictionary<string, string> Parts(string dismName)
        {
            string prefix = dismName.EndsWith("Root", StringComparison.Ordinal) ? dismName.Substring(0, dismName.Length - 4) : dismName;
            return ParseTable(Query("/Get-Features /Format:Table"))
                .Where(f => f.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(f => f.Key, f => f.Value, StringComparer.OrdinalIgnoreCase);
        }

        /// <summary>«Enabled» o «Enable Pending».</summary>
        private static bool IsOn(string state) => state.StartsWith("Enable", StringComparison.OrdinalIgnoreCase);

        private static IEnumerable<string> PartsOn(string dismName) => Parts(dismName).Where(p => IsOn(p.Value)).Select(p => p.Key);

        private static string SavedParts(string dismName) => BackupStore.List()
            .Where(s => string.IsNullOrEmpty(s.Reverted)).SelectMany(s => s.Entries)
            .FirstOrDefault(e => e.Type == "Feature" && e.Name == dismName && e.Existed && !string.IsNullOrEmpty(e.OldString))?.OldString;

        /// <param name="wanted">Partes que deben quedar encendidas, separadas por comas. null: lo que trae Windows de fábrica.</param>
        private static bool MatchParts(string dismName, string wanted)
        {
            var parts = Parts(dismName);
            if (parts.Count < 2) return false;
            var keep = string.IsNullOrEmpty(wanted)
                ? new HashSet<string>(parts.Keys.Where(k => k != "SMB1Protocol-Server" && IsOn(parts[k])), StringComparer.OrdinalIgnoreCase)
                : new HashSet<string>(wanted.Split(','), StringComparer.OrdinalIgnoreCase);
            bool restart = false;
            foreach (var p in parts.Where(p => p.Key != dismName && IsOn(p.Value) != keep.Contains(p.Key)))
                restart |= Set(p.Key, false, keep.Contains(p.Key), null);
            return restart;
        }

        /// <summary>Enciende o apaga una característica. Devuelve true si Windows pide reiniciar para terminar.</summary>
        public static bool Set(string dismName, bool capability, bool on, Action<double> progress)
        {
            string args = capability
                ? (on ? "/Add-Capability" : "/Remove-Capability") + " /CapabilityName:" + Safe(dismName)
                // «/All» activa también los componentes de los que depende (DirectPlay cuelga de «Componentes heredados»).
                : (on ? "/Enable-Feature /All" : "/Disable-Feature") + " /FeatureName:" + Safe(dismName);
            var output = new StringBuilder();
            int code = Run(args + " /NoRestart", line =>
            {
                var m = Percent.Match(line);
                if (m.Success)
                {
                    if (double.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out double pct))
                        progress?.Invoke(Math.Min(100, pct));
                    return;
                }
                output.Append(line).Append('\n');
            });
            if (code != 0 && code != RestartRequired) throw new InvalidOperationException(Failure(code, output.ToString()));
            return code == RestartRequired;
        }

        private static readonly Regex Percent = new Regex(@"(\d{1,3}(?:\.\d+)?)\s*%", RegexOptions.Compiled);
        private static readonly Regex ValidName = new Regex(@"^[\w.~-]+$", RegexOptions.Compiled);

        /// <summary>El nombre puede venir de una copia de seguridad: nada que no parezca un nombre llega a la línea de comandos.</summary>
        private static string Safe(string dismName)
        {
            if (string.IsNullOrEmpty(dismName) || !ValidName.IsMatch(dismName)) throw new ArgumentException(dismName);
            return dismName;
        }

        /// <summary>Sin conexión, Windows no puede traer los archivos: se explica en lugar de mostrar un código.</summary>
        private static string Failure(int code, string output)
        {
            switch (unchecked((uint)code))
            {
                case 0x800F081F: case 0x800F0906: case 0x800F0907: case 0x800F0950: case 0x800F0954:
                case 0x8024402C: case 0x8024401C: case 0x80072EE7: case 0x80072EFD: case 0x80072EE2:
                    return L.T("features.error.download");
            }
            string hex = code > 0 && code < 0x10000 ? code.ToString() : "0x" + code.ToString("X8");
            Logger.Info("   DISM " + hex + ": " + string.Join(" ", output.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0)));
            return L.F("features.error.code", hex);
        }

        private static int Run(string args, Action<string> onLine)
        {
            string dism = Path.Combine(Environment.SystemDirectory, "dism.exe");
            var psi = new ProcessStartInfo(dism, "/Online /English " + args)
            {
                UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true,
            };
            using (var proc = new Process { StartInfo = psi })
            {
                // Las dos salidas llegan por hilos distintos.
                var sync = new object();
                DataReceivedEventHandler read = (s, e) => { if (e.Data != null) lock (sync) onLine(e.Data); };
                proc.OutputDataReceived += read;
                proc.ErrorDataReceived += read;
                proc.Start();
                proc.BeginOutputReadLine();
                proc.BeginErrorReadLine();
                proc.WaitForExit();
                return proc.ExitCode;
            }
        }
    }
}
