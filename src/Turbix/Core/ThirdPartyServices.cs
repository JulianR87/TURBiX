using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.ServiceProcess;
using System.Text;
using Microsoft.Win32;
using Turbix.Localization;

namespace Turbix.Core
{
    /// <summary>Por qué un servicio se muestra pero no se puede cambiar.</summary>
    public enum ServiceLock { None, Security, Hardware, Needed }

    public sealed class ThirdPartyService
    {
        public string ServiceName { get; set; }
        public string DisplayName { get; set; }
        public string Description { get; set; }
        public string Publisher { get; set; }
        public string FilePath { get; set; }

        /// <summary>Arranca con Windows. Si no, Turbix lo pasó a manual.</summary>
        public bool IsAutomatic { get; set; }
        public ServiceLock Lock { get; set; }
    }

    /// <summary>
    /// Servicios de otros programas que arrancan con Windows (actualizadores, ayudantes, lanzadores).
    ///
    /// Apagar uno lo pasa a «Manual», nunca a «Deshabilitado»: su programa todavía puede arrancarlo. No se detiene en el
    /// momento, el cambio vale desde el próximo inicio. No se listan los servicios de Microsoft ni nada que esté dentro
    /// de la carpeta de Windows, y quedan bloqueados los de seguridad, los de controladores y los que otro necesita.
    /// </summary>
    public static class ThirdPartyServices
    {
        private const string ServicesKey = @"SYSTEM\CurrentControlSet\Services";
        public const int Manual = 3;

        /// <summary>Fabricantes de antivirus y protección (comienzo del nombre de la empresa).</summary>
        private static readonly string[] SecurityVendors =
        {
            "ESET", "Kaspersky", "AO Kaspersky", "Bitdefender", "Avast", "AVG", "Gen Digital", "NortonLifeLock", "Symantec", "Norton",
            "McAfee", "Trellix", "Musarubra", "Malwarebytes", "Sophos", "Trend Micro", "F-Secure", "WithSecure", "Avira", "Panda",
            "G DATA", "CrowdStrike", "Sentinel", "Webroot", "Comodo", "Xcitium", "Check Point", "Cylance", "Palo Alto", "Fortinet",
            "Doctor Web", "Qihoo", "360", "Emsisoft", "Carbon Black", "Cisco", "Acronis",
        };

        /// <summary>Fabricantes de componentes: sus servicios acompañan a un controlador (gráfica, audio, red, panel táctil).</summary>
        private static readonly string[] HardwareVendors =
        {
            "NVIDIA", "Advanced Micro Devices", "AMD", "Intel", "Realtek", "Synaptics", "ELAN", "Alps", "Conexant", "Qualcomm",
            "Broadcom", "MediaTek", "Cirrus", "Wacom", "Goodix", "Waves", "Dolby", "DTS", "VMware", "Oracle and/or its affiliates", "QEMU", "Red Hat",
        };

        /// <param name="changedByTurbix">Servicios que Turbix pasó a manual y no se revirtieron: se siguen mostrando.</param>
        public static List<ThirdPartyService> List(ICollection<string> changedByTurbix)
        {
            var result = new List<ThirdPartyService>();
            var protectedFolders = SecurityProductFolders();
            string windows = WithSlash(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            using (var root = RegistryHelper.OpenBase(RegistryHive.LocalMachine))
            using (var services = root.OpenSubKey(ServicesKey))
            {
                if (services == null) return result;
                foreach (string name in services.GetSubKeyNames())
                {
                    try
                    {
                        using (var key = services.OpenSubKey(name))
                        {
                            var s = Read(name, key, windows, protectedFolders, changedByTurbix);
                            if (s != null) result.Add(s);
                        }
                    }
                    catch
                    {
                        // Un servicio ilegible no impide mostrar los demás.
                    }
                }
            }
            return result.OrderBy(s => s.DisplayName, StringComparer.Create(L.Culture, true)).ToList();
        }

        private static ThirdPartyService Read(string name, RegistryKey key, string windows, List<string> protectedFolders,
            ICollection<string> changedByTurbix)
        {
            if (key == null) return null;
            int type = ToInt(key.GetValue("Type")), start = ToInt(key.GetValue("Start"));
            // 0x10 y 0x20: programas. El resto son controladores; 0x40, servicios que Windows crea para cada usuario.
            if ((type & 0x30) == 0 || (type & 0x40) != 0) return null;
            bool auto = start == ServiceOps.Automatic;
            if (!auto && !(start == Manual && changedByTurbix.Contains(name))) return null;

            string path = StartupManager.ExtractPath(Convert.ToString(key.GetValue("ImagePath")));
            if (path == null) return null;
            if (path.StartsWith(@"\??\", StringComparison.Ordinal)) path = path.Substring(4);
            // Una ruta relativa es relativa a la carpeta de Windows. Si el archivo ya no está, no arranca nada.
            if (!Path.IsPathRooted(path) || path.StartsWith(@"\", StringComparison.Ordinal)) return null;
            path = Path.GetFullPath(path);
            if (path.StartsWith(windows, StringComparison.OrdinalIgnoreCase) || !File.Exists(path)) return null;

            var version = FileVersionInfo.GetVersionInfo(path);
            string publisher = (version.CompanyName ?? "").Trim();
            if (publisher.StartsWith("Microsoft", StringComparison.OrdinalIgnoreCase)) return null;

            var s = new ThirdPartyService
            {
                ServiceName = name, FilePath = path, IsAutomatic = auto,
                Publisher = publisher.Length > 0 ? publisher : null,
                DisplayName = Text(key.GetValue("DisplayName")) ?? name,
                Description = Text(key.GetValue("Description")),
            };
            // LaunchProtected: Windows solo se lo permite a los antivirus.
            if (ToInt(key.GetValue("LaunchProtected")) != 0 || Is(SecurityVendors, publisher) ||
                protectedFolders.Any(f => path.StartsWith(f, StringComparison.OrdinalIgnoreCase)))
                s.Lock = ServiceLock.Security;
            else if (Is(HardwareVendors, publisher)) s.Lock = ServiceLock.Hardware;
            else if (auto && HasAutomaticDependents(name)) s.Lock = ServiceLock.Needed;
            return s;
        }

        /// <summary>Si otro servicio automático depende de este, Windows lo arranca igual: cambiarlo no serviría.</summary>
        private static bool HasAutomaticDependents(string name)
        {
            try
            {
                using (var sc = new ServiceController(name))
                {
                    foreach (var d in sc.DependentServices)
                        using (d)
                            if (ServiceOps.GetStartInfo(d.ServiceName)?.Start <= ServiceOps.Automatic) return true;
                }
            }
            catch
            {
                // sin acceso al administrador de servicios: se deja cambiar
            }
            return false;
        }

        /// <summary>Carpetas de los antivirus y cortafuegos que Windows tiene registrados en su Centro de seguridad.</summary>
        private static List<string> SecurityProductFolders()
        {
            var folders = new List<string>();
            foreach (string cls in new[] { "AntiVirusProduct", "FirewallProduct", "AntiSpywareProduct" })
            {
                try
                {
                    using (var search = new ManagementObjectSearcher(@"root\SecurityCenter2", "SELECT * FROM " + cls))
                    using (var found = search.Get())
                    {
                        foreach (ManagementObject product in found)
                        using (product)
                        {
                            foreach (string property in new[] { "pathToSignedProductExe", "pathToSignedReportingExe" })
                            {
                                string exe = Environment.ExpandEnvironmentVariables(Convert.ToString(product[property]).Trim('"'));
                                if (!Path.IsPathRooted(exe)) continue;   // Defender: «windowsdefender://»
                                string folder = Path.GetDirectoryName(exe);
                                if (!string.IsNullOrEmpty(folder)) folders.Add(WithSlash(folder));
                            }
                        }
                    }
                }
                catch
                {
                    // El Centro de seguridad no existe en algunas ediciones: queda la lista de fabricantes.
                }
            }
            return folders;
        }

        /// <summary>Cambia el arranque del servicio, guardando antes el valor original en la sesión.</summary>
        public static void SetManual(string name, BackupSession session)
        {
            var info = ServiceOps.GetStartInfo(name);
            if (info == null || info.Start != ServiceOps.Automatic) return;
            BackupEntry added = null;
            if (!session.Entries.Any(e => e.Type == "Service" && e.Name == name))
            {
                added = new BackupEntry { Type = "Service", Name = name, OldStart = info.Start, OldDelayed = info.Delayed };
                BackupStore.Add(session, added);
            }
            try
            {
                ServiceOps.SetStartType(name, Manual, false);
            }
            catch
            {
                if (added != null) BackupStore.Discard(session, added);
                throw;
            }
        }

        /// <summary>Devuelve el arranque automático, con el mismo retraso que tenía antes del cambio.</summary>
        public static void SetAutomatic(string name, bool delayed) => ServiceOps.SetStartType(name, ServiceOps.Automatic, delayed);

        // ------------------------------------------------------------------ utilidades

        private static bool Is(string[] vendors, string publisher) =>
            vendors.Any(v => publisher.StartsWith(v, StringComparison.OrdinalIgnoreCase) &&
                             (publisher.Length == v.Length || !char.IsLetterOrDigit(publisher[v.Length])));

        private static string WithSlash(string folder) => folder.TrimEnd('\\') + "\\";

        private static int ToInt(object value)
        {
            try { return value == null ? 0 : Convert.ToInt32(value); }
            catch { return 0; }
        }

        /// <summary>Algunos textos son una referencia a un archivo («@C:\...\x.dll,-101»): se pide el texto real.</summary>
        private static string Text(object value)
        {
            string s = Convert.ToString(value)?.Trim();
            if (string.IsNullOrEmpty(s)) return null;
            if (s[0] != '@') return s;
            var sb = new StringBuilder(1024);
            return SHLoadIndirectString(s, sb, sb.Capacity, IntPtr.Zero) == 0 && sb.Length > 0 ? sb.ToString().Trim() : null;
        }

        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int SHLoadIndirectString(string source, StringBuilder output, int size, IntPtr reserved);
    }
}
