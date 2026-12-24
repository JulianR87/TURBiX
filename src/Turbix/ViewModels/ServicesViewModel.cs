using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Media;
using Turbix.Core;
using Turbix.Localization;
using Turbix.Views;

namespace Turbix.ViewModels
{
    /// <summary>Un servicio de otro programa. Usa la misma fila que los programas de inicio.</summary>
    public sealed class ServiceItemViewModel : ObservableObject
    {
        private readonly Action<ServiceItemViewModel, bool> _toggle;

        public ServiceItemViewModel(ThirdPartyService model, ImageSource icon, Action<ServiceItemViewModel, bool> toggle)
        {
            Model = model;
            Icon = icon;
            _toggle = toggle;
        }

        public ThirdPartyService Model { get; }
        public ImageSource Icon { get; }
        public bool HasIcon => Icon != null;
        public string Name => Model.DisplayName;
        public bool IsProtected => Model.Lock != ServiceLock.None;
        public bool CanToggle => !IsProtected;
        public string StateText => L.T(Model.IsAutomatic ? "services.state.auto" : "services.state.manual");

        public string ProtectedText
        {
            get
            {
                switch (Model.Lock)
                {
                    case ServiceLock.Hardware: return L.T("services.lock.hardware");
                    case ServiceLock.Needed: return L.T("services.lock.needed");
                    default: return L.T("common.security");
                }
            }
        }

        public string Detail
        {
            get
            {
                var parts = new List<string>();
                if (Model.Publisher != null) parts.Add(Model.Publisher);
                if (Model.Description != null) parts.Add(Model.Description.Replace("\r", " ").Replace("\n", " "));
                return parts.Count > 0 ? string.Join("  ·  ", parts) : Model.ServiceName;
            }
        }

        public string Help
        {
            get
            {
                string text = Model.Description != null ? Model.Description + "\n\n" : "";
                text += L.F("services.help.file", Model.ServiceName, Model.FilePath) + "\n\n";
                switch (Model.Lock)
                {
                    case ServiceLock.Security: return text + L.T("services.help.security");
                    case ServiceLock.Hardware: return text + L.T("services.help.hardware");
                    case ServiceLock.Needed: return text + L.T("services.help.needed");
                    default: return text + L.T("services.help.canDisable");
                }
            }
        }

        public bool IsEnabled
        {
            get => Model.IsAutomatic;
            set { if (value != Model.IsAutomatic) _toggle(this, value); }
        }

        public void Refresh()
        {
            OnPropertyChanged(nameof(IsEnabled));
            OnPropertyChanged(nameof(StateText));
        }
    }

    /// <summary>Parte de <see cref="MainViewModel"/> para los servicios de otros programas (Rendimiento › Inicio de Windows).</summary>
    public sealed partial class MainViewModel
    {
        public ObservableCollection<ServiceItemViewModel> ServiceItems { get; } = new ObservableCollection<ServiceItemViewModel>();
        public bool HasServiceItems => ServiceItems.Count > 0;

        private string _servicesSummary = "";
        private BackupSession _servicesSession;

        public string ServicesSummary { get => _servicesSummary; private set => Set(ref _servicesSummary, value); }

        /// <summary>Servicios que siguen en manual por un cambio sin revertir, con el valor que tenían.</summary>
        private Dictionary<string, BackupEntry> ServicesChanged()
        {
            var result = new Dictionary<string, BackupEntry>(StringComparer.OrdinalIgnoreCase);
            foreach (var e in Backups.Where(b => !b.IsReverted).SelectMany(b => b.Session.Entries))
                if (e.Type == "Service" && e.OldStart == ServiceOps.Automatic && !result.ContainsKey(e.Name)) result[e.Name] = e;
            return result;
        }

        private async Task LoadServicesAsync()
        {
            try
            {
                var changed = ServicesChanged().Keys.ToList();
                var data = await Task.Run(() => ThirdPartyServices.List(new HashSet<string>(changed, StringComparer.OrdinalIgnoreCase))
                    .Select(s => new { Service = s, Icon = LoadIcon(s.FilePath) }).ToList());
                ServiceItems.Clear();
                foreach (var d in data) ServiceItems.Add(new ServiceItemViewModel(d.Service, d.Icon, ToggleService));
                UpdateServicesSummary();
            }
            catch (Exception ex)
            {
                Logger.Warn(L.F("services.log.readError", ex.Message));
                ServicesSummary = L.T("services.readError");
            }
            OnPropertyChanged(nameof(HasServiceItems));
        }

        /// <summary>Se muestra arriba, junto al total de programas: la lista de servicios queda más abajo.</summary>
        public string ServicesNote => ServiceItems.Count == 0 ? "" : "  ·  " + L.P("startup.summary.services", ServiceItems.Count);

        private void UpdateServicesSummary()
        {
            OnPropertyChanged(nameof(ServicesNote));
            ServicesSummary = ServiceItems.Count == 0 ? L.T("services.none")
                : L.P("services.summary", ServiceItems.Count(s => s.Model.IsAutomatic));
        }

        private void ToggleService(ServiceItemViewModel item, bool automatic)
        {
            string name = item.Model.ServiceName;
            try
            {
                if (automatic)
                {
                    bool delayed = ServicesChanged().TryGetValue(name, out var old) && old.OldDelayed;
                    ThirdPartyServices.SetAutomatic(name, delayed);
                }
                else
                {
                    if (_servicesSession == null) _servicesSession = BackupStore.NewSession("services.session", 1);
                    ThirdPartyServices.SetManual(name, _servicesSession);
                    LoadBackups();
                }
                item.Model.IsAutomatic = automatic;
                Logger.Success(L.F(automatic ? "services.log.auto" : "services.log.manual", item.Name));
            }
            catch (Exception ex)
            {
                Logger.Warn(L.F("startup.log.toggleError", item.Name, ex.Message));
                Dialogs.Show(L.T("startup.toggleError.title"), L.F("startup.toggleError.text", item.Name, ex.Message), DialogKind.Warning);
            }
            item.Refresh();
            UpdateServicesSummary();
        }
    }
}
