using System;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows.Threading;
using Turbix.Core;
using Turbix.Localization;
using Turbix.Views;

namespace Turbix.ViewModels
{
    /// <summary>Parte de <see cref="MainViewModel"/> para el modo turbo (ver <see cref="TurboMode"/>).</summary>
    public sealed partial class MainViewModel
    {
        private const string TurboAutoSetting = "TurboAuto";

        // Lecturas seguidas (una cada 5 s) antes de activar o desactivar solo: evita saltos al cambiar de
        // ventana un momento con Alt+Tab o al ver un vídeo corto a pantalla completa.
        private const int TurboOnAfter = 2, TurboOffAfter = 6;

        private DispatcherTimer _turboTimer;
        private bool _turboActive, _turboAuto, _turboByAuto, _turboSuppressed, _turboChanging;
        private int _fullScreenHits, _windowedHits;
        private string _turboStatus;

        public ICommand ToggleTurboCommand { get; private set; }

        /// <summary>false si este equipo no tiene el plan «Alto rendimiento».</summary>
        public bool TurboAvailable { get; private set; }

        public string TurboStatus { get => _turboStatus; private set => Set(ref _turboStatus, value); }
        public string TurboButtonText => L.T(_turboActive ? "turbo.button.off" : "turbo.button.on");

        public bool TurboActive
        {
            get => _turboActive;
            set
            {
                if (value == _turboActive) return;
                var _ = SetTurboAsync(value, false);
            }
        }

        /// <summary>Activar el modo turbo solo al detectar un juego o programa a pantalla completa.</summary>
        public bool TurboAuto
        {
            get => _turboAuto;
            set
            {
                if (!Set(ref _turboAuto, value)) return;
                Settings.SetBool(TurboAutoSetting, value);
                Logger.Info(L.T(value ? "turbo.log.autoOn" : "turbo.log.autoOff"));
                _fullScreenHits = _windowedHits = 0;
                _turboSuppressed = false;
                if (value) _turboTimer.Start(); else _turboTimer.Stop();
            }
        }

        private void InitTurbo()
        {
            TurboAvailable = TurboMode.IsAvailable;
            _turboStatus = L.T(TurboAvailable ? "turbo.status.off" : "turbo.unavailable");
            ToggleTurboCommand = new RelayCommand(() => TurboActive = !TurboActive, () => TurboAvailable && !_turboChanging);

            _turboTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
            _turboTimer.Tick += async (s, e) => await TurboTickAsync();
            if (!TurboAvailable) return;

            try
            {
                if (TurboMode.Recover()) Logger.Info(L.T("turbo.log.recovered"));
            }
            catch
            {
                // sin plan que devolver: nada que hacer
            }
            _turboAuto = Settings.GetBool(TurboAutoSetting, false);
            if (_turboAuto) _turboTimer.Start();
        }

        private async Task TurboTickAsync()
        {
            if (!_turboAuto || _turboChanging) return;
            if (TurboMode.FullScreenAppRunning())
            {
                _windowedHits = 0;
                if (_turboActive || _turboSuppressed) return;
                // Con batería no se activa solo: gastaría más justo cuando menos conviene.
                if (++_fullScreenHits >= TurboOnAfter && !TurboMode.OnBattery()) await SetTurboAsync(true, true);
            }
            else
            {
                _fullScreenHits = 0;
                _turboSuppressed = false;
                if (_turboActive && _turboByAuto && ++_windowedHits >= TurboOffAfter) await SetTurboAsync(false, true);
            }
        }

        private async Task SetTurboAsync(bool on, bool automatic)
        {
            if (!TurboAvailable || _turboChanging || on == _turboActive) return;
            _turboChanging = true;
            try
            {
                if (on)
                {
                    var result = await Task.Run(() => TurboMode.Start());
                    _turboByAuto = automatic;
                    string when = DateTime.Now.ToString("t", L.Culture);
                    TurboStatus = L.F(automatic ? "turbo.status.onAuto" : "turbo.status.on", when);
                    Logger.Success(L.T(automatic ? "turbo.log.onAuto" : "turbo.log.on"));
                    if (result.FreedBytes > 0) Logger.Info(L.F("turbo.log.freed", FileCleaner.FormatSize(result.FreedBytes)));
                    // Cuando se activa solo hay un juego en pantalla: no se le pone un aviso encima.
                    if (!automatic)
                        Notifications.Show(new ToastMessage
                        {
                            Kind = ToastKind.Success,
                            Glyph = "",
                            Title = L.T("turbo.toast.on.title"),
                            Text = L.T(result.PlanChanged ? "turbo.toast.on.text" : "turbo.toast.on.textAlready"),
                        });
                }
                else
                {
                    bool restored = await Task.Run(() => TurboMode.Stop());
                    // Si lo apaga el usuario con el juego todavía abierto, no se vuelve a activar solo hasta que salga.
                    _turboSuppressed = !automatic && _turboAuto;
                    _windowedHits = _fullScreenHits = 0;
                    TurboStatus = L.T("turbo.status.off");
                    Logger.Info(L.T(automatic ? "turbo.log.offAuto" : "turbo.log.off"));
                    if (!automatic)
                        Notifications.Show(new ToastMessage
                        {
                            Kind = ToastKind.Info,
                            Glyph = "",
                            Title = L.T("turbo.toast.off.title"),
                            Text = L.T(restored ? "turbo.toast.off.text" : "turbo.toast.off.textKept"),
                        });
                }
            }
            catch (Exception ex)
            {
                Logger.Warn(L.F("turbo.log.error", ex.Message));
                if (!automatic) Dialogs.Show(L.T("turbo.error.title"), ex.Message, DialogKind.Warning);
            }
            finally
            {
                _turboChanging = false;
                _turboActive = TurboMode.IsActive;
                OnPropertyChanged(nameof(TurboActive));
                OnPropertyChanged(nameof(TurboButtonText));
                CommandManager.InvalidateRequerySuggested();
            }
        }

        /// <summary>«Modo turbo» desde el menú del icono junto al reloj.</summary>
        public void ToggleTurboFromTray()
        {
            if (TurboAvailable) TurboActive = !TurboActive;
        }

        /// <summary>Al salir de TURBiX (o al apagar): Windows vuelve a su plan de energía.</summary>
        public void ShutdownTurbo()
        {
            _turboTimer?.Stop();
            try
            {
                if (TurboMode.Stop()) Logger.Info(L.T("turbo.log.off"));
            }
            catch
            {
                // se recupera la próxima vez que se abra TURBiX
            }
        }
    }
}
