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
    /// <summary>Un componente evaluado por Windows, con su nota.</summary>
    public sealed class WinSatRowViewModel
    {
        public WinSatPart Part { get; set; }
        public string Name { get; set; }
        public string Glyph { get; set; }
        public string What { get; set; }
        public string Detail { get; set; }
        public string Help { get; set; }
        public double Score { get; set; }
        public bool HasScore => Score > 0;
        public bool HasDetail => !string.IsNullOrEmpty(Detail);
        public string ScoreText => HasScore ? Score.ToString("0.0", L.Culture) : "—";
        public string Rating { get; set; }

        /// <summary>«High», «Mid», «Low» o «None»: el color de la valoración.</summary>
        public string Level { get; set; }

        /// <summary>Se puede medir en este equipo (las de Windows necesitan WinSAT, la de juegos no).</summary>
        public bool CanMeasure { get; set; }

        /// <summary>Es la nota que fija la puntuación base.</summary>
        public bool IsLowest { get; set; }
    }

    /// <summary>Parte de <see cref="MainViewModel"/> para la página «Índice de Windows» (ver <see cref="WinSat"/>).</summary>
    public sealed partial class MainViewModel
    {
        private WinSatResult _winSat = new WinSatResult { State = WinSatState.NotAvailable };

        public ObservableCollection<WinSatRowViewModel> WinSatRows { get; } = new ObservableCollection<WinSatRowViewModel>();
        public ICommand RunWinSatCommand { get; private set; }
        public ICommand MeasureWinSatCommand { get; private set; }

        /// <summary>Última prueba de la gráfica: la de esta página o la de Benchmark, que es la misma.</summary>
        private BenchRun _winSatGames;

        public bool WinSatAvailable { get; } = WinSat.ToolExists;
        public bool HasWinSat => _winSat.HasAll;
        public bool WinSatHardwareChanged => _winSat.State == WinSatState.HardwareChanged;
        public string WinSatBaseText => HasWinSat ? _winSat.Base.ToString("0.0", L.Culture) : "—";
        public string WinSatBaseRating => HasWinSat ? RatingOf(_winSat.Base) : string.Empty;
        public string WinSatEmptyText => L.T(!WinSatAvailable ? "winsat.missing" : _winSat.HasAny ? "winsat.partial" : "winsat.empty");
        public string WinSatRunText => L.T(HasWinSat ? "winsat.runAgain" : "winsat.run");
        public string WinSatDateText => _winSat.When.HasValue ? L.F("winsat.date", _winSat.When.Value.ToString("g", L.Culture)) : string.Empty;

        /// <summary>Qué componente fija la nota y, si es baja, por dónde conviene empezar.</summary>
        public string WinSatSummary
        {
            get
            {
                if (!HasWinSat) return string.Empty;
                string text = L.F("winsat.lowest", string.Join(", ", WinSatRows.Where(r => r.IsLowest).Select(r => r.Name)));
                return _winSat.Base < 5 ? text + " " + L.T("winsat.lowest.upgrade") : text;
            }
        }

        private void InitWinSat()
        {
            RunWinSatCommand = new RelayCommand(async () => await RunWinSatAsync(), () => !IsBusy && WinSatAvailable);
            MeasureWinSatCommand = new RelayCommand(async p => await MeasureWinSatAsync(((WinSatRowViewModel)p).Part),
                p => !IsBusy && p is WinSatRowViewModel r && r.CanMeasure);
        }

        private async Task RefreshWinSatAsync()
        {
            _winSat = await Task.Run(() => WinSat.Read());
            string adapter = string.IsNullOrEmpty(_winSat.Adapter) ? GpuName : _winSat.Adapter;
            SystemInfo.GetMemory(out ulong ram, out _);
            string memory = FileCleaner.FormatSize((long)ram);
            if (_winSat.MemorySpeed > 0) memory += "  ·  " + L.F("bench.unit.gbs", (_winSat.MemorySpeed / 1024).ToString("N1", L.Culture));
            string disk = _winSat.DiskRead > 0 && _winSat.DiskRandomRead > 0
                ? L.F("winsat.disk.detail", Math.Round(_winSat.DiskRead).ToString("N0", L.Culture), Math.Round(_winSat.DiskRandomRead).ToString("N0", L.Culture))
                : null;

            if (!Settings.Disabled) _winSatGames = BenchStore.Load(BenchStore.Games) ?? _benchLast;
            double fps = _winSatGames?.Get("gpu.fps") ?? 0;
            string games = fps <= 0 ? L.T("winsat.games.pending") : string.Join("  ·  ", new[]
            {
                _winSatGames.Gpu, L.F("bench.unit.fps", fps.ToString(fps >= 100 ? "N0" : "N1", L.Culture)), L.T("winsat.games.source"),
            }.Where(t => !string.IsNullOrEmpty(t)));

            WinSatRows.Clear();
            AddWinSatRow(WinSatPart.Cpu, "\uE950", L.T("winsat.cpu"), L.T("winsat.cpu.what"), CpuName, L.T("winsat.cpu.help"), _winSat.Cpu);
            AddWinSatRow(WinSatPart.Memory, "\uE964", L.T("winsat.memory"), L.T("winsat.memory.what"), memory, L.T("winsat.memory.help"), _winSat.Memory);
            AddWinSatRow(WinSatPart.Graphics, "\uE7F4", L.T("winsat.graphics"), L.T("winsat.graphics.what"), adapter, L.T("winsat.graphics.help"), _winSat.Graphics);
            AddWinSatRow(WinSatPart.Games, "\uE7FC", L.T("winsat.games"), L.T("winsat.games.what"), games, L.T("winsat.games.help"), WinSat.GamesScore(fps));
            AddWinSatRow(WinSatPart.Disk, "\uEDA2", L.T("winsat.disk"), L.T("winsat.disk.what"), disk, L.T("winsat.disk.help"), _winSat.Disk);
            foreach (var name in new[]
            {
                nameof(HasWinSat), nameof(WinSatHardwareChanged), nameof(WinSatBaseText), nameof(WinSatBaseRating),
                nameof(WinSatEmptyText), nameof(WinSatRunText), nameof(WinSatDateText), nameof(WinSatSummary),
            }) OnPropertyChanged(name);
        }

        private void AddWinSatRow(WinSatPart part, string glyph, string name, string what, string detail, string help, double score)
        {
            if (_winSat.Single.TryGetValue(part, out var when))
                detail = (string.IsNullOrEmpty(detail) ? "" : detail + "  ·  ") + when.ToString("g", L.Culture);
            WinSatRows.Add(new WinSatRowViewModel
            {
                Part = part, CanMeasure = part == WinSatPart.Games || WinSatAvailable,
                Glyph = glyph, Name = name, What = what, Detail = detail, Help = help, Score = score,
                Rating = score > 0 ? RatingOf(score) : L.T("winsat.rating.none"),
                Level = score <= 0 ? "None" : score >= 7 ? "High" : score >= 4 ? "Mid" : "Low",
                IsLowest = part != WinSatPart.Games && score > 0 && score <= _winSat.Base,
            });
        }

        /// <summary>La palabra la pone TURBiX (Windows solo da el número); la ayuda de la página lo explica.</summary>
        private static string RatingOf(double score)
        {
            if (score >= 8.5) return L.T("winsat.rating.excellent");
            if (score >= 7) return L.T("winsat.rating.veryGood");
            if (score >= 5.5) return L.T("winsat.rating.good");
            if (score >= 4) return L.T("winsat.rating.fair");
            return L.T("winsat.rating.low");
        }

        /// <summary>Prueba 3D de TURBiX. Devuelve el motivo si no se pudo medir, o null si salió bien.</summary>
        private string MeasureGames()
        {
            var r = GpuBench.RunInChildProcess();
            if (!r.Ok)
            {
                if (r.Error != null) Logger.Warn(L.F("bench.log.gpuError", r.Error));
                return L.T("bench.note.gpu");
            }
            if (r.Software) return L.T("bench.note.gpuSoftware");
            SaveGames(r);
            return null;
        }

        /// <summary>Guarda la medida de la gráfica. También la llama Benchmark, que hace la misma prueba.</summary>
        private void SaveGames(GpuBenchResult r)
        {
            var run = new BenchRun { Date = DateTime.Now.ToString("o"), Version = AppInfo.Version, Gpu = r.Adapter };
            run.Set("gpu.fps", r.Fps);
            _winSatGames = run;
            if (!Settings.Disabled) BenchStore.Save(BenchStore.Games, run);
        }

        /// <summary>WinSAT se niega a medir con batería: mejor decirlo antes de empezar.</summary>
        private static bool OnBattery()
        {
            if (System.Windows.Forms.SystemInformation.PowerStatus.PowerLineStatus != System.Windows.Forms.PowerLineStatus.Offline) return false;
            Dialogs.Show(L.T("winsat.battery.title"), L.T("winsat.battery.text"), DialogKind.Info);
            return true;
        }

        /// <summary>Mide un solo componente, sin tocar las notas de los demás.</summary>
        public async Task MeasureWinSatAsync(WinSatPart part)
        {
            if (IsBusy || (part != WinSatPart.Games && OnBattery())) return;
            string name = WinSatRows.First(r => r.Part == part).Name, error;
            try
            {
                error = await RunBusyAsync(L.F("winsat.part.busy", name), p =>
                {
                    string status = L.T("winsat.part.status");
                    if (part != WinSatPart.Games)
                    {
                        var run = WinSat.RunPart(part, p, status);
                        return run.Ok ? null : run.Error + "\n\n" + L.T("winsat.error.hint");
                    }
                    p.Report(new ProgressInfo(40, status));
                    return MeasureGames();
                });
            }
            catch (Exception ex)
            {
                error = ex.Message;
            }
            await RefreshWinSatAsync();
            if (error == null)
            {
                Logger.Success(L.F("winsat.log.part", name, WinSatRows.First(r => r.Part == part).ScoreText));
                return;
            }
            Logger.Warn(L.F("winsat.log.error", error.Replace("\n\n", " ")));
            Dialogs.Show(L.T("winsat.error.title"), error, DialogKind.Warning);
        }

        private async Task RunWinSatAsync()
        {
            if (IsBusy || OnBattery()) return;
            if (!Dialogs.Confirm(L.T("winsat.confirm.title"), L.T("winsat.confirm.text"), L.T("winsat.confirm.button"))) return;

            WinSatRun run;
            string gamesError = null;
            try
            {
                run = await RunBusyAsync(L.T("winsat.busy"), p =>
                {
                    var result = WinSat.Run(p);
                    p.Report(new ProgressInfo(92, L.T("winsat.busy.games")));
                    gamesError = MeasureGames();
                    return result;
                });
            }
            catch (Exception ex)
            {
                run = new WinSatRun { Error = ex.Message };
            }
            await RefreshWinSatAsync();
            if (run.Ok && HasWinSat)
            {
                Logger.Success(L.F("winsat.log.done", WinSatBaseText));
                if (gamesError != null) Dialogs.Show(L.T("winsat.games.error"), gamesError, DialogKind.Warning);
                return;
            }
            string error = run.Error ?? L.T("winsat.error.noData");
            Logger.Warn(L.F("winsat.log.error", error));
            Dialogs.Show(L.T("winsat.error.title"), error + "\n\n" + L.T("winsat.error.hint"), DialogKind.Warning);
        }
    }
}
