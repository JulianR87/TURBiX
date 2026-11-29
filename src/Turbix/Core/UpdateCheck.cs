using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;
using System.Threading.Tasks;
using Turbix.Localization;

namespace Turbix.Core
{
    public enum UpdateStatus { UpToDate, Available, Failed }

    public sealed class UpdateResult
    {
        public UpdateStatus Status { get; set; }
        public string Version { get; set; }
        public string Url { get; set; }
        public List<ChangelogItem> Notes { get; } = new List<ChangelogItem>();
    }

    /// <summary>
    /// Búsqueda de versiones nuevas. Es lo ÚNICO de TURBiX que usa Internet y solo corre si la persona lo activó en
    /// Ajustes (o si pulsa «Buscar ahora»). Hace dos lecturas HTTPS a GitHub, sin enviar nada del equipo:
    ///   1. la última publicación del repositorio (número de versión y enlace),
    ///   2. el historial de cambios en el idioma de la interfaz, para mostrar qué trae.
    /// Nunca descarga ni instala nada: solo informa y abre la página de la descarga.
    /// </summary>
    public static class UpdateCheck
    {
        public const string Setting = "CheckUpdates";
        public const string SeenSetting = "UpdateSeen";

        private const string Repo = "JulianR87/TURBiX";
        private const string ReleasesPage = "https://github.com/" + Repo + "/releases";
        private const int TimeoutMs = 8000, MaxBytes = 512 * 1024;

        [DataContract]
        private sealed class Release
        {
            [DataMember(Name = "tag_name")] public string Tag { get; set; }
            [DataMember(Name = "html_url")] public string Url { get; set; }
            [DataMember(Name = "prerelease")] public bool Prerelease { get; set; }
            [DataMember(Name = "draft")] public bool Draft { get; set; }
        }

        public static Task<UpdateResult> CheckAsync() => Task.Run(() => Check());

        private static UpdateResult Check()
        {
            try
            {
                try { ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12; } catch { }

                string json = Download("https://api.github.com/repos/" + Repo + "/releases/latest");
                Release rel;
                using (var ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                    rel = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(ms);

                if (rel == null || rel.Draft || rel.Prerelease || !TryParse(rel.Tag, out Version latest))
                    return new UpdateResult { Status = UpdateStatus.Failed };

                string current = AppInfo.Version;
                if (!TryParse(current, out Version mine) || latest <= mine)
                    return new UpdateResult { Status = UpdateStatus.UpToDate, Version = current };

                var result = new UpdateResult
                {
                    Status = UpdateStatus.Available,
                    Version = latest.ToString(),
                    Url = rel.Url != null && rel.Url.StartsWith("https://github.com/" + Repo + "/", StringComparison.OrdinalIgnoreCase)
                        ? rel.Url : ReleasesPage,
                };
                LoadNotes(result, mine, latest);
                return result;
            }
            catch (Exception ex)
            {
                Logger.Warn(L.F("update.log.failed", ex.Message));
                return new UpdateResult { Status = UpdateStatus.Failed };
            }
        }

        /// <summary>Las novedades de las versiones posteriores a la instalada. Si no se pueden leer, el aviso sale sin ellas.</summary>
        private static void LoadNotes(UpdateResult result, Version mine, Version latest)
        {
            try
            {
                string lang = L.Lang;
                string path = lang == L.Source ? "CHANGELOG.md" : "src/Turbix/Changelog/" + lang + ".md";
                string md = Download("https://raw.githubusercontent.com/" + Repo + "/main/" + path);
                foreach (var release in Changelog.Parse(md, AppInfo.Version))
                    if (TryParse(release.Version, out Version v) && v > mine && v <= latest)
                        result.Notes.AddRange(release.Items);
            }
            catch (Exception ex)
            {
                Logger.Warn(L.F("update.log.notesFailed", ex.Message));
            }
        }

        private static string Download(string url)
        {
            var req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = req.ReadWriteTimeout = TimeoutMs;
            req.UserAgent = "TURBiX";   // GitHub exige uno; no lleva datos de la persona ni del equipo
            req.Accept = "application/vnd.github+json, text/plain";
            req.AllowAutoRedirect = true;
            using (var resp = (HttpWebResponse)req.GetResponse())
            using (var stream = resp.GetResponseStream())
            {
                var buffer = new byte[16 * 1024];
                var ms = new MemoryStream();
                int n;
                while ((n = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    ms.Write(buffer, 0, n);
                    if (ms.Length > MaxBytes) throw new IOException("response too large");
                }
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        private static bool TryParse(string text, out Version version)
        {
            version = null;
            if (string.IsNullOrWhiteSpace(text)) return false;
            text = text.Trim().TrimStart('v', 'V');
            var parts = text.Split('.');
            if (parts.Length < 2 || parts.Length > 4) return false;
            if (parts.Length == 2) text += ".0";
            return Version.TryParse(text, out version);
        }
    }
}
