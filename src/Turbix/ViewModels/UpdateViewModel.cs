using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using Turbix.Core;
using Turbix.Localization;
using Turbix.Views;

namespace Turbix.ViewModels
{
    /// <summary>
    /// Aviso de versión nueva. Opcional y apagado por defecto: es lo único de TURBiX que usa Internet
    /// (ver Core/UpdateCheck.cs). Solo informa, nunca descarga ni instala.
    /// </summary>
    public sealed partial class MainViewModel
    {
        private const int MaxNotes = 6, MaxNoteChars = 170;
        private bool _checkUpdates, _checkingUpdate;
        private string _updateStatus = "";

        public ICommand CheckUpdateNowCommand { get; private set; }

        private void InitUpdates()
        {
            _checkUpdates = Settings.GetBool(UpdateCheck.Setting, false);
            CheckUpdateNowCommand = new RelayCommand(async () => await CheckUpdateNowAsync(), () => !_checkingUpdate);
        }

        public bool CheckUpdates
        {
            get => _checkUpdates;
            set
            {
                if (!Set(ref _checkUpdates, value)) return;
                Settings.SetBool(UpdateCheck.Setting, value);
                OnPropertyChanged(nameof(InternetNote));
                Logger.Info(L.T(value ? "update.log.on" : "update.log.off"));
            }
        }

        /// <summary>Línea de la barra lateral: dice la verdad sobre el uso de Internet.</summary>
        public string InternetNote => L.T(_checkUpdates ? "common.internetUpdates" : "common.noInternet");

        public string UpdateStatusText
        {
            get => _updateStatus;
            private set => Set(ref _updateStatus, value);
        }

        public void StartUpdateCheck() { var _ = AutoCheckUpdateAsync(); }

        /// <summary>Al abrir TURBiX, si la persona lo activó. Avisa una sola vez por versión.</summary>
        private async Task AutoCheckUpdateAsync()
        {
            if (!_checkUpdates) return;
            await Task.Delay(4000);   // que la ventana cargue primero
            var result = await UpdateCheck.CheckAsync();
            if (result.Status != UpdateStatus.Available) return;
            Logger.Info(L.F("update.log.found", result.Version));
            if (Settings.GetString(UpdateCheck.SeenSetting) == result.Version) return;
            Settings.SetString(UpdateCheck.SeenSetting, result.Version);

            var window = Application.Current?.MainWindow;
            if (window != null && window.IsVisible && window.WindowState != WindowState.Minimized && !Dialogs.IsOpen)
                ShowUpdateDialog(result);
            else   // TURBiX junto al reloj: un aviso discreto, sin abrir ventanas encima de lo que la persona esté haciendo
                Notifications.Show(new ToastMessage
                {
                    Title = L.T("update.title"),
                    Text = L.F("update.toast", result.Version),
                    Kind = ToastKind.Info,
                    Glyph = "",
                });
        }

        /// <summary>«Buscar ahora» en Ajustes: funciona aunque la búsqueda automática esté apagada, porque la persona la pidió.</summary>
        private async Task CheckUpdateNowAsync()
        {
            _checkingUpdate = true;
            UpdateStatusText = L.T("update.checking");
            CommandManager.InvalidateRequerySuggested();
            try
            {
                var result = await UpdateCheck.CheckAsync();
                switch (result.Status)
                {
                    case UpdateStatus.Available:
                        UpdateStatusText = L.F("update.status.available", result.Version);
                        Logger.Info(L.F("update.log.found", result.Version));
                        ShowUpdateDialog(result);
                        break;
                    case UpdateStatus.UpToDate:
                        UpdateStatusText = L.F("update.status.upToDate", result.Version);
                        break;
                    default:
                        UpdateStatusText = L.T("update.status.failed");
                        break;
                }
            }
            finally
            {
                _checkingUpdate = false;
                CommandManager.InvalidateRequerySuggested();
            }
        }

        /// <summary>El texto del aviso: la versión y, debajo, las novedades en el idioma de la interfaz.</summary>
        internal static string BuildUpdateText(UpdateResult result)
        {
            var text = new StringBuilder();
            text.Append(L.F("update.text", result.Version, AppInfo.Version));
            if (result.Notes.Count > 0)
            {
                text.Append("\n\n").Append(L.T("update.notes"));
                int shown = 0;
                foreach (var item in result.Notes)
                {
                    if (shown == MaxNotes) break;
                    string line = item.HasText ? (item.Title ?? "").TrimEnd('.', ' ') + ". " + item.Text : item.Title;
                    line = (line ?? "").Trim();
                    if (line.Length > MaxNoteChars)
                    {
                        int cut = line.LastIndexOf(' ', MaxNoteChars);
                        line = line.Substring(0, cut > MaxNoteChars / 2 ? cut : MaxNoteChars).TrimEnd(' ', ',', ';', ':') + "…";
                    }
                    text.Append("\n• ").Append(line);
                    shown++;
                }
                if (result.Notes.Count > shown) text.Append("\n").Append(L.F("update.more", result.Notes.Count - shown));
            }
            else
                text.Append("\n\n").Append(L.T("update.noNotes"));
            return text.ToString();
        }

        private static void ShowUpdateDialog(UpdateResult result)
        {
            if (!Dialogs.Confirm(L.T("update.title"), BuildUpdateText(result), L.T("update.open"), L.T("update.later"))) return;
            try { Process.Start(new ProcessStartInfo(result.Url) { UseShellExecute = true }); }
            catch (Exception ex) { Logger.Warn(L.F("update.log.openFailed", ex.Message)); }
        }
    }
}
