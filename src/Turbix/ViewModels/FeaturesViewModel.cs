using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Turbix.Core;
using Turbix.Localization;
using Turbix.Views;

namespace Turbix.ViewModels
{
    /// <summary>Una característica de Windows, con su interruptor.</summary>
    public sealed class FeatureViewModel : ObservableObject
    {
        private readonly Action<FeatureViewModel, bool> _toggle;

        public FeatureViewModel(WindowsFeature model, Action<FeatureViewModel, bool> toggle)
        {
            Model = model;
            _toggle = toggle;
        }

        public WindowsFeature Model { get; }
        public string Name => Model.Info.Name;
        public string Summary => Model.Info.Summary;
        public string Warning => Model.Info.Warning;
        public bool HasWarning => !string.IsNullOrEmpty(Warning);
        public bool IsOptional => !Model.Info.Recommended && !Model.Info.OnDemand;
        public bool CanToggle => Model.State != FeatureState.Pending;

        public string StateText => Model.State == FeatureState.Pending ? L.T("features.state.pending")
            : L.T(Model.State == FeatureState.On ? "common.state.enabled" : "common.state.disabled");

        public string Help
        {
            get
            {
                string text = Model.Info.Help;
                if (HasWarning) text += "\n\n⚠ " + Warning;
                if (Model.NeedsDownload) text += "\n\n" + L.T("features.help.download");
                return text;
            }
        }

        public bool IsEnabled
        {
            get => Model.State == FeatureState.On;
            set { if (value != IsEnabled) _toggle(this, value); }
        }

        /// <summary>Refleja el estado real después de intentar el cambio (o de cancelarlo).</summary>
        public void Refresh()
        {
            OnPropertyChanged(nameof(IsEnabled));
            OnPropertyChanged(nameof(CanToggle));
            OnPropertyChanged(nameof(StateText));
        }
    }

    /// <summary>Parte de <see cref="MainViewModel"/> para Aplicaciones › Características de Windows.</summary>
    public sealed partial class MainViewModel
    {
        /// <summary>Componentes antiguos o de nicho, que se pueden apagar.</summary>
        public ObservableCollection<FeatureViewModel> OldFeatures { get; } = new ObservableCollection<FeatureViewModel>();

        /// <summary>Componentes que vienen apagados y algunos programas piden.</summary>
        public ObservableCollection<FeatureViewModel> OnDemandFeatures { get; } = new ObservableCollection<FeatureViewModel>();

        public ICommand RefreshFeaturesCommand { get; private set; }
        public ICommand DisableOldFeaturesCommand { get; private set; }

        private bool _featuresLoaded, _isLoadingFeatures;
        private string _featuresSummary = L.T("features.loading");
        private BackupSession _featuresSession;

        public bool IsLoadingFeatures
        {
            get => _isLoadingFeatures;
            private set { if (Set(ref _isLoadingFeatures, value)) CommandManager.InvalidateRequerySuggested(); }
        }

        public string FeaturesSummary { get => _featuresSummary; private set => Set(ref _featuresSummary, value); }
        public bool HasOldFeatures => OldFeatures.Count > 0;
        public bool HasOnDemandFeatures => OnDemandFeatures.Count > 0;

        private List<FeatureViewModel> FeaturesToDisable =>
            OldFeatures.Where(f => f.Model.Info.Recommended && f.Model.State == FeatureState.On).ToList();

        public string DisableOldFeaturesText => L.P("features.disableButton", FeaturesToDisable.Count);

        private void InitFeatures()
        {
            RefreshFeaturesCommand = new RelayCommand(async () => await RefreshFeaturesAsync(), () => !IsBusy && !IsLoadingFeatures);
            DisableOldFeaturesCommand = new RelayCommand(async () => await ChangeFeaturesAsync(FeaturesToDisable, false),
                () => !IsBusy && !IsLoadingFeatures && FeaturesToDisable.Count > 0);
        }

        /// <summary>DISM tarda unos segundos: la lista se lee la primera vez que se abre la pestaña.</summary>
        public async void EnsureFeaturesLoaded()
        {
            if (!_featuresLoaded) await RefreshFeaturesAsync();
        }

        public async Task RefreshFeaturesAsync()
        {
            if (IsLoadingFeatures) return;
            _featuresLoaded = true;
            IsLoadingFeatures = true;
            FeaturesSummary = L.T("features.loading");
            try
            {
                var list = await Task.Run(() => WindowsFeatures.List());
                OldFeatures.Clear();
                OnDemandFeatures.Clear();
                foreach (var f in list)
                    (f.Info.OnDemand ? OnDemandFeatures : OldFeatures).Add(new FeatureViewModel(f, ToggleFeature));
                UpdateFeaturesSummary();
            }
            catch (Exception ex)
            {
                _featuresLoaded = false;   // al volver a la pestaña se intenta de nuevo
                Logger.Warn(L.F("features.log.readError", ex.Message));
                FeaturesSummary = L.T("features.readError");
            }
            finally
            {
                IsLoadingFeatures = false;
                OnPropertyChanged(nameof(HasOldFeatures));
                OnPropertyChanged(nameof(HasOnDemandFeatures));
            }
        }

        private void UpdateFeaturesSummary()
        {
            var all = OldFeatures.Concat(OnDemandFeatures).ToList();
            int pending = all.Count(f => f.Model.State == FeatureState.Pending);
            FeaturesSummary = all.Count == 0 ? L.T("features.summary.none")
                : L.P("features.summary.on", all.Count(f => f.Model.State == FeatureState.On)) +
                  (pending > 0 ? "  ·  " + L.P("features.summary.pending", pending) : "");
            OnPropertyChanged(nameof(DisableOldFeaturesText));
            CommandManager.InvalidateRequerySuggested();
        }

        private async void ToggleFeature(FeatureViewModel feature, bool on)
        {
            if (!IsBusy && !IsLoadingFeatures) await ChangeFeaturesAsync(new List<FeatureViewModel> { feature }, on);
            feature.Refresh();
        }

        private async Task ChangeFeaturesAsync(List<FeatureViewModel> features, bool on)
        {
            if (features.Count == 0) return;
            string title = features.Count == 1
                ? L.F(on ? "features.confirm.on.title" : "features.confirm.off.title", features[0].Name)
                : L.T("features.confirm.many.title");
            var parts = new List<string>();
            if (features.Count > 1) parts.Add(string.Join("\n", features.Select(f => "•  " + f.Name)));
            var warnings = on ? new List<string>()
                : features.Where(f => f.HasWarning).Select(f => features.Count == 1 ? f.Warning : "•  " + f.Name + ": " + f.Warning).ToList();
            if (warnings.Count > 0) parts.Add(string.Join("\n", warnings));
            if (on && features.Any(f => f.Model.NeedsDownload)) parts.Add(L.T("features.confirm.download"));
            parts.Add(L.T(on ? "features.confirm.on.text" : "features.confirm.off.text"));
            if (!Dialogs.Confirm(title, string.Join("\n\n", parts), L.T(on ? "features.turnOn" : "features.turnOff"))) return;

            // Los cambios de una misma apertura de Turbix van a una sola copia, en vez de llenar «Restaurar» de copias de uno.
            var session = _featuresSession ?? (_featuresSession = BackupStore.NewSession("features.session", features.Count));
            var failed = new List<string>();
            bool restart = false;
            try
            {
                await RunBusyAsync(L.T(on ? "features.busy.on" : "features.busy.off"), p =>
                {
                    for (int i = 0; i < features.Count; i++)
                    {
                        var f = features[i];
                        double from = 100.0 * i / features.Count;
                        p.Report(new ProgressInfo(from, f.Name));
                        try
                        {
                            bool pending = WindowsFeatures.Change(f.Model, on, session,
                                pct => p.Report(new ProgressInfo(from + pct / features.Count, f.Name)));
                            f.Model.State = pending ? FeatureState.Pending : on ? FeatureState.On : FeatureState.Off;
                            restart |= pending;
                            Logger.Success(L.F(on ? "features.log.on" : "features.log.off", f.Name));
                        }
                        catch (Exception ex)
                        {
                            failed.Add(f.Name + ": " + ex.Message);
                            Logger.Warn(L.F("features.log.failed", f.Name, ex.Message));
                        }
                    }
                    return true;
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex.Message);
                failed.Add(ex.Message);
            }

            LoadBackups();
            foreach (var f in features) f.Refresh();
            UpdateFeaturesSummary();
            string text = failed.Count > 0
                ? L.T("features.done.failed") + "\n\n" + string.Join("\n", failed.Select(f => "•  " + f))
                : L.T(on ? "features.done.on" : "features.done.off");
            if (restart) text += "\n\n" + L.T("features.done.restart");
            Dialogs.Show(L.T(failed.Count > 0 ? "features.done.titleWarn" : "features.done.title"), text,
                failed.Count > 0 ? DialogKind.Warning : DialogKind.Success);
        }

        /// <summary>Tras revertir una copia, las listas pueden haber cambiado y los próximos cambios van a una copia nueva.</summary>
        private async Task OnBackupRevertedAsync()
        {
            _featuresSession = _servicesSession = null;
            await LoadServicesAsync();
            if (_featuresLoaded) await RefreshFeaturesAsync();
        }
    }
}
