using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Turbix.Core;
using Turbix.Localization;
using Turbix.Views;

namespace Turbix.ViewModels
{
    /// <summary>Un disco que se puede elegir para la prueba de velocidad.</summary>
    public sealed class BenchDriveViewModel : ObservableObject
    {
        private bool _isSelected;
        public string Root { get; set; }
        public string Name { get; set; }
        public bool IsSelected { get => _isSelected; set => Set(ref _isSelected, value); }
    }

    /// <summary>Un renglón de resultados: una medida, con la referencia, el último valor y la diferencia.</summary>
    public sealed class BenchRowViewModel
    {
        public string Name { get; set; }
        public string Help { get; set; }
        public string BaselineText { get; set; }
        public string LastText { get; set; }
        public string ChangeText { get; set; }

        /// <summary>«Better», «Worse», «Same» o «None» (sin referencia con la que comparar).</summary>
        public string ChangeKind { get; set; }
    }

    public sealed class BenchGroupViewModel
    {
        public string Name { get; set; }
        public string Glyph { get; set; }
        public string Detail { get; set; }
        public bool HasDetail => !string.IsNullOrEmpty(Detail);
        public List<BenchRowViewModel> Rows { get; } = new List<BenchRowViewModel>();
    }

    /// <summary>Parte de <see cref="MainViewModel"/> para la página «Benchmark» (ver <see cref="Bench"/>).</summary>
    public sealed partial class MainViewModel
    {
        private BenchRun _benchLast, _benchBaseline;
        private bool _benchCpu = true, _benchMemory = true, _benchDisk = true, _benchGpu = true, _benchSystem = true;
        private string _benchLastText, _benchBaselineText;

        public ObservableCollection<BenchDriveViewModel> BenchDrives { get; } = new ObservableCollection<BenchDriveViewModel>();
        public ObservableCollection<BenchGroupViewModel> BenchGroups { get; } = new ObservableCollection<BenchGroupViewModel>();

        public ICommand RunBenchCommand { get; private set; }
        public ICommand SetBenchBaselineCommand { get; private set; }
        public ICommand ClearBenchBaselineCommand { get; private set; }

        public bool BenchCpu { get => _benchCpu; set { if (Set(ref _benchCpu, value)) CommandManager.InvalidateRequerySuggested(); } }
        public bool BenchMemory { get => _benchMemory; set { if (Set(ref _benchMemory, value)) CommandManager.InvalidateRequerySuggested(); } }
        public bool BenchDisk { get => _benchDisk; set { if (Set(ref _benchDisk, value)) CommandManager.InvalidateRequerySuggested(); } }
        public bool BenchGpu { get => _benchGpu; set { if (Set(ref _benchGpu, value)) CommandManager.InvalidateRequerySuggested(); } }
        public bool BenchSystem { get => _benchSystem; set { if (Set(ref _benchSystem, value)) CommandManager.InvalidateRequerySuggested(); } }

        public bool HasBenchResults => _benchLast != null;
        public bool HasBenchBaseline => _benchBaseline != null;
        public bool HasBenchDrives => BenchDrives.Count > 1;
        public string BenchLastText { get => _benchLastText; private set => Set(ref _benchLastText, value); }
        public string BenchBaselineText { get => _benchBaselineText; private set => Set(ref _benchBaselineText, value); }

        private void InitBench()
        {
            RunBenchCommand = new RelayCommand(async () => await RunBenchAsync(),
                () => !IsBusy && (_benchCpu || _benchMemory || _benchDisk || _benchGpu || _benchSystem));
            SetBenchBaselineCommand = new RelayCommand(SetBenchBaseline, () => !IsBusy && _benchLast != null);
            ClearBenchBaselineCommand = new RelayCommand(ClearBenchBaseline, () => !IsBusy && _benchBaseline != null);

            string system = null;
            try { system = SystemInfo.SystemDrive.RootDirectory.FullName; } catch { }
            try
            {
                foreach (var d in DriveInfo.GetDrives())
                {
                    try
                    {
                        if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                        string root = d.RootDirectory.FullName;
                        BenchDrives.Add(new BenchDriveViewModel
                        {
                            Root = root, Name = d.Name.TrimEnd('\\'),
                            IsSelected = string.Equals(root, system, StringComparison.OrdinalIgnoreCase),
                        });
                    }
                    catch
                    {
                        // disco no disponible
                    }
                }
            }
            catch
            {
                // sin lista de discos: la prueba de disco avisará
            }
            if (BenchDrives.Count > 0 && !BenchDrives.Any(d => d.IsSelected)) BenchDrives[0].IsSelected = true;

            if (!Settings.Disabled)
            {
                _benchLast = BenchStore.Load(BenchStore.Last);
                _benchBaseline = BenchStore.Load(BenchStore.Baseline);
            }
            RefreshBenchView();
        }

        public async Task RunBenchAsync()
        {
            if (IsBusy) return;
            bool cpu = _benchCpu, memory = _benchMemory, disk = _benchDisk, gpu = _benchGpu, system = _benchSystem;
            string drive = BenchDrives.FirstOrDefault(d => d.IsSelected)?.Root;
            if (disk && drive == null) disk = false;

            var run = new BenchRun { Date = DateTime.Now.ToString("o"), Version = AppInfo.Version };
            var notes = new List<string>();
            try
            {
                await RunBusyAsync(L.T("bench.busy"), p =>
                {
                    int stages = (system ? 3 : 0) + (cpu ? 2 : 0) + (memory ? 1 : 0) + (disk ? 4 : 0) + (gpu ? 1 : 0), stage = 0;
                    Action<string> step = text => p.Report(new ProgressInfo(100.0 * stage++ / Math.Max(1, stages), text));

                    // Primero la foto del sistema en reposo, antes de que las demás pruebas ocupen memoria.
                    if (system) Bench.RunSystemSnapshot(run, step);
                    if (cpu) Bench.RunCpu(run, step);
                    if (memory) Bench.RunMemory(run, step);
                    if (disk)
                    {
                        try
                        {
                            DiskBench.Run(run, drive, step);
                            run.Drive = drive.TrimEnd('\\');
                        }
                        catch (Exception ex)
                        {
                            notes.Add(L.F("bench.note.disk", ex.Message));
                        }
                    }
                    if (gpu)
                    {
                        step(L.T("bench.step.gpu"));
                        var r = GpuBench.RunInChildProcess();
                        if (!r.Ok) notes.Add(L.T("bench.note.gpu"));
                        else if (r.Software) notes.Add(L.T("bench.note.gpuSoftware"));
                        else
                        {
                            run.Set("gpu.fps", r.Fps);
                            run.Gpu = r.Adapter;
                            SaveGames(r);
                        }
                        if (!r.Ok && r.Error != null) Logger.Warn(L.F("bench.log.gpuError", r.Error));
                    }
                    if (system) Bench.RunSystemResponse(run, step);
                    return true;
                });
            }
            catch (Exception ex)
            {
                Logger.Error(ex.Message);
                Dialogs.Show(L.T("main.error.title"), ex.Message, DialogKind.Error);
                return;
            }

            // Lo que no se midió esta vez se conserva de la pasada anterior, para no perderlo de la tabla.
            if (_benchLast != null)
            {
                foreach (var old in _benchLast.Values)
                    if (run.Get(old.Id) == null && !WasRequested(old.Id, cpu, memory, disk, gpu, system)) run.Set(old.Id, old.Value);
                if (run.Drive == null && !disk) run.Drive = _benchLast.Drive;
                if (run.Gpu == null && !gpu) run.Gpu = _benchLast.Gpu;
            }
            _benchLast = run;
            if (!Settings.Disabled) BenchStore.Save(BenchStore.Last, run);
            Logger.Success(L.P("bench.log.done", run.Values.Count));
            RefreshBenchView();
            RefreshLiveInfo();
            await RefreshWinSatAsync();   // la prueba de la gráfica es la misma que usa «Índice de Windows»
            if (notes.Count > 0)
                Dialogs.Show(L.T("bench.notes.title"), string.Join("\n\n", notes), DialogKind.Warning);
        }

        private static bool WasRequested(string id, bool cpu, bool memory, bool disk, bool gpu, bool system)
        {
            string group = Bench.Metrics.FirstOrDefault(m => m.Id == id)?.Group;
            switch (group)
            {
                case Bench.GroupCpu: return cpu;
                case Bench.GroupMemory: return memory;
                case Bench.GroupDisk: return disk;
                case Bench.GroupGpu: return gpu;
                case Bench.GroupSystem: return system;
                default: return true;
            }
        }

        private void SetBenchBaseline()
        {
            if (_benchLast == null) return;
            if (_benchBaseline != null &&
                !Dialogs.Confirm(L.T("bench.baseline.replace.title"), L.T("bench.baseline.replace.text"), L.T("bench.baseline.replace.button"))) return;
            _benchBaseline = _benchLast;
            if (!Settings.Disabled) BenchStore.Save(BenchStore.Baseline, _benchBaseline);
            Logger.Info(L.T("bench.log.baseline"));
            RefreshBenchView();
        }

        private void ClearBenchBaseline()
        {
            _benchBaseline = null;
            BenchStore.Delete(BenchStore.Baseline);
            RefreshBenchView();
        }

        private void RefreshBenchView()
        {
            BenchGroups.Clear();
            var groups = new[]
            {
                new { Id = Bench.GroupSystem, Glyph = "", Detail = (string)null },
                new { Id = Bench.GroupCpu, Glyph = "", Detail = CpuName == "…" ? null : CpuName },
                new { Id = Bench.GroupMemory, Glyph = "", Detail = (string)null },
                new { Id = Bench.GroupDisk, Glyph = "", Detail = _benchLast?.Drive == null ? null : L.F("space.drive", _benchLast.Drive) },
                new { Id = Bench.GroupGpu, Glyph = "", Detail = _benchLast?.Gpu },
            };
            foreach (var g in groups)
            {
                var vm = new BenchGroupViewModel { Name = L.T("bench.group." + g.Id), Glyph = g.Glyph, Detail = g.Detail };
                // Dos discos o dos gráficas distintos no se comparan entre sí.
                bool comparable = _benchBaseline != null &&
                    (g.Id != Bench.GroupDisk || string.Equals(_benchBaseline.Drive, _benchLast?.Drive, StringComparison.OrdinalIgnoreCase)) &&
                    (g.Id != Bench.GroupGpu || string.Equals(_benchBaseline.Gpu, _benchLast?.Gpu, StringComparison.OrdinalIgnoreCase));
                foreach (var m in Bench.Metrics.Where(x => x.Group == g.Id))
                {
                    double? last = _benchLast?.Get(m.Id), baseline = comparable ? _benchBaseline.Get(m.Id) : null;
                    if (last == null && baseline == null) continue;
                    var row = new BenchRowViewModel
                    {
                        Name = L.T("bench.metric." + m.Id),
                        Help = L.T("bench.metric." + m.Id + ".help"),
                        LastText = last.HasValue ? Bench.Format(m, last.Value) : "—",
                        BaselineText = baseline.HasValue ? Bench.Format(m, baseline.Value) : "—",
                        ChangeText = "—",
                        ChangeKind = "None",
                    };
                    if (last.HasValue && baseline.HasValue && baseline.Value > 0)
                    {
                        double pct = 100.0 * (last.Value - baseline.Value) / baseline.Value;
                        if (Math.Abs(pct) < m.Noise)
                        {
                            row.ChangeKind = "Same";
                            row.ChangeText = L.T("bench.change.same");
                        }
                        else
                        {
                            row.ChangeKind = (pct > 0) == m.HigherIsBetter ? "Better" : "Worse";
                            row.ChangeText = (pct > 0 ? "+" : "−") + L.F("unit.percent", Math.Abs(pct).ToString(Math.Abs(pct) >= 10 ? "N0" : "N1", L.Culture));
                        }
                    }
                    vm.Rows.Add(row);
                }
                if (vm.Rows.Count > 0) BenchGroups.Add(vm);
            }

            BenchLastText = _benchLast == null ? null : _benchLast.When.ToString("g", L.Culture);
            BenchBaselineText = _benchBaseline == null ? L.T("bench.baseline.none") : _benchBaseline.When.ToString("g", L.Culture);
            OnPropertyChanged(nameof(HasBenchResults));
            OnPropertyChanged(nameof(HasBenchBaseline));
            OnPropertyChanged(nameof(HasBenchDrives));
            CommandManager.InvalidateRequerySuggested();
        }
    }
}
