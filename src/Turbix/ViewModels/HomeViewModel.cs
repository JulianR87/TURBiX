using System;
using System.Collections.Generic;
using System.Linq;
using Turbix.Core;
using Turbix.Localization;
using Turbix.Tweaks;

namespace Turbix.ViewModels
{
    /// <summary>
    /// Parte de <see cref="MainViewModel"/> para la página «Inicio»: monitor en vivo (procesador y memoria),
    /// estado de los ajustes de rendimiento y qué incluye la optimización rápida.
    /// </summary>
    public sealed partial class MainViewModel
    {
        /// <summary>Lecturas que entran en los gráficos (una cada 2 s: dos minutos).</summary>
        public const int MonitorPoints = 60;

        private readonly CpuMeter _cpuMeter = new CpuMeter();
        private readonly List<double> _cpuSamples = new List<double>();
        private readonly List<double> _ramSamples = new List<double>();
        private IList<double> _cpuHistory = new double[0], _ramHistory = new double[0];
        private double _cpuPercent;
        private bool _hasCpu;

        private void InitHome()
        {
            _quickPrivacy = Settings.GetBool("QuickPrivacy", true);
            _quickCleanup = Settings.GetBool("QuickCleanup", true);
            _quickPerformance = Settings.GetBool("QuickPerformance", true);
            _quickWindows = Settings.GetBool("QuickWindows", true);
            _cpuMeter.Sample();   // primera lectura: la siguiente ya puede comparar
        }

        // ================================================================== monitor en vivo

        public IList<double> CpuHistory { get => _cpuHistory; private set => Set(ref _cpuHistory, value); }
        public IList<double> RamHistory { get => _ramHistory; private set => Set(ref _ramHistory, value); }
        public double CpuPercent { get => _cpuPercent; private set => Set(ref _cpuPercent, value); }
        public string CpuPercentText => _hasCpu ? L.F("unit.percent", Math.Round(_cpuPercent)) : "…";

        /// <summary>Una lectura de procesador y memoria. La llama la ventana cada 2 s mientras se ve «Inicio».</summary>
        public void SampleMonitor()
        {
            double cpu = _cpuMeter.Sample();
            if (cpu >= 0)
            {
                _hasCpu = true;
                CpuPercent = cpu;
                OnPropertyChanged(nameof(CpuPercentText));
                CpuHistory = Push(_cpuSamples, cpu);
            }

            SystemInfo.GetMemory(out ulong total, out ulong avail);
            if (total > 0)
            {
                ulong used = total - avail;
                RamPercent = 100.0 * used / total;
                RamText = L.F("main.ram", FileCleaner.FormatSize((long)used), FileCleaner.FormatSize((long)total));
                OnPropertyChanged(nameof(RamPercentText));
                RamHistory = Push(_ramSamples, RamPercent);
            }
        }

        private static IList<double> Push(List<double> samples, double value)
        {
            samples.Add(value);
            if (samples.Count > MonitorPoints) samples.RemoveAt(0);
            return samples.ToArray();   // lista nueva: así el gráfico se entera del cambio
        }

        // ================================================================== estado de rendimiento

        private double _perfScore;
        private string _perfSummary = L.T("main.checking");
        private string _perfReviewPage = "performance-gaming";

        /// <summary>Porcentaje de ajustes recomendados de «Juegos» y «Ajustes de Windows» que están activos.</summary>
        public double PerfScore { get => _perfScore; private set => Set(ref _perfScore, value); }
        public string PerfScoreText => L.F("unit.percent", Math.Round(_perfScore));
        public string PerfSummary { get => _perfSummary; private set => Set(ref _perfSummary, value); }

        /// <summary>A dónde lleva «Revisar ajustes»: a la lista que todavía tiene recomendados sin aplicar.</summary>
        public string PerfReviewPage { get => _perfReviewPage; private set => Set(ref _perfReviewPage, value); }

        private void UpdatePerfScore()
        {
            bool Counts(TweakItemViewModel t) =>
                t.Model.Recommended && t.State != TweakState.NotApplicable && t.State != TweakState.Unknown;
            double Done(IEnumerable<TweakItemViewModel> list) =>
                list.Sum(t => t.State == TweakState.Applied ? 1.0 : t.State == TweakState.Partial ? 0.5 : 0.0);

            var gaming = GamingTweaks.Where(Counts).ToList();
            var windows = WindowsTweaks.Where(Counts).ToList();
            int total = gaming.Count + windows.Count;
            if (total == 0) return;

            PerfScore = 100.0 * (Done(gaming) + Done(windows)) / total;
            int applied = gaming.Concat(windows).Count(t => t.State == TweakState.Applied);
            PerfSummary = L.P("home.perf.summary", total, applied);
            PerfReviewPage = gaming.Any(t => t.State != TweakState.Applied) || windows.All(t => t.State == TweakState.Applied)
                ? "performance-gaming"
                : "tools-windows";
            OnPropertyChanged(nameof(PerfScoreText));
        }

        // ================================================================== qué incluye la optimización rápida

        private bool _quickPrivacy = true, _quickCleanup = true, _quickPerformance = true, _quickWindows = true;

        public bool QuickPrivacy { get => _quickPrivacy; set => SetQuick(ref _quickPrivacy, value, "QuickPrivacy"); }
        public bool QuickCleanup { get => _quickCleanup; set => SetQuick(ref _quickCleanup, value, "QuickCleanup"); }
        public bool QuickPerformance { get => _quickPerformance; set => SetQuick(ref _quickPerformance, value, "QuickPerformance"); }
        public bool QuickWindows { get => _quickWindows; set => SetQuick(ref _quickWindows, value, "QuickWindows"); }

        public bool QuickAnything => _quickPrivacy || _quickCleanup || _quickPerformance || _quickWindows;

        private void SetQuick(ref bool field, bool value, string setting)
        {
            if (field == value) return;
            field = value;
            Settings.SetBool(setting, value);
            OnPropertyChanged(setting);
            System.Windows.Input.CommandManager.InvalidateRequerySuggested();
        }
    }
}
