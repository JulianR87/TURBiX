using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Turbix.Localization;

namespace Turbix.Core
{
    /// <summary>
    /// Guarda en un archivo la lista de programas y de apps de Microsoft Store, para tenerla a mano al formatear o
    /// cambiar de equipo. Solo escribe el archivo que elige el usuario.
    /// </summary>
    public static class ProgramsExport
    {
        /// <summary>Escribe la lista y devuelve cuántos programas y apps contiene.</summary>
        public static int Save(string path)
        {
            var programs = ProgramsOps.List();
            var store = new List<StoreApp>();
            try { store = AppxOps.ListStoreApps(); }
            catch (Exception ex) { Logger.Warn(L.F("apps.store.log.readError", ex.Message)); }   // la lista de programas sirve igual

            bool csv = string.Equals(Path.GetExtension(path), ".csv", StringComparison.OrdinalIgnoreCase);
            // Con marca de UTF-8: sin ella, Excel muestra mal los acentos y el cirílico.
            File.WriteAllText(path, csv ? Csv(programs, store) : PlainText(programs, store), new UTF8Encoding(true));
            return programs.Count + store.Count;
        }

        private static string Csv(List<InstalledProgram> programs, List<StoreApp> store)
        {
            // Excel separa las columnas con el signo de la configuración regional («;» en español, «,» en inglés).
            string separator = L.Culture.TextInfo.ListSeparator;
            var sb = new StringBuilder();
            void Row(params string[] cells) => sb.Append(string.Join(separator, cells.Select(Cell))).Append("\r\n");

            Row(L.T("apps.export.col.name"), L.T("apps.export.col.publisher"), L.T("apps.export.col.version"),
                L.T("apps.export.col.size"), L.T("apps.export.col.date"), L.T("apps.export.col.type"));
            foreach (var p in programs)
                Row(p.Name, p.Publisher, p.Version, p.SizeBytes > 0 ? (p.SizeBytes / 1048576.0).ToString("0.0", L.Culture) : "",
                    p.InstallDate?.ToString("d", L.Culture), L.T("apps.export.type.program"));
            foreach (var a in store)
                Row(a.Name, a.Publisher, a.Version, "", "", L.T("apps.export.type.store"));
            return sb.ToString();
        }

        private static string Cell(string value)
        {
            string s = (value ?? "").Replace("\r", " ").Replace("\n", " ");
            // Un nombre que empieza así sería una fórmula para Excel: el apóstrofo la deja como texto.
            if (s.Length > 0 && "=+-@\t".IndexOf(s[0]) >= 0) s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        private static string PlainText(List<InstalledProgram> programs, List<StoreApp> store)
        {
            var sb = new StringBuilder();
            sb.Append(L.F("apps.export.heading", DateTime.Now.ToString("d", L.Culture))).Append("\r\n");
            void Section(string title, IEnumerable<string> lines)
            {
                sb.Append("\r\n").Append(title).Append("\r\n");
                foreach (string line in lines) sb.Append("[ ] ").Append(line).Append("\r\n");
            }
            Section(L.P("apps.export.section.programs", programs.Count), programs.Select(p => Line(p.Name, p.Version, p.Publisher)));
            if (store.Count > 0)
                Section(L.P("apps.export.section.store", store.Count), store.Select(a => Line(a.Name, a.Version, a.Publisher)));
            return sb.ToString();
        }

        private static string Line(string name, string version, string publisher) =>
            name + (string.IsNullOrEmpty(version) || name.Contains(version) ? "" : " " + version) +
            (string.IsNullOrEmpty(publisher) ? "" : " (" + publisher + ")");
    }
}
