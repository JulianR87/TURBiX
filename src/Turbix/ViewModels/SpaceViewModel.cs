using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using Turbix.Core;
using Turbix.Localization;
using Turbix.Views;

namespace Turbix.ViewModels
{
    /// <summary>Un disco que se puede analizar.</summary>
    public sealed class SpaceDriveViewModel
    {
        public string Root { get; set; }
        public string Title { get; set; }
        public string Detail { get; set; }
        public double UsedPercent { get; set; }
        public ICommand ScanCommand { get; set; }
    }

    /// <summary>Un renglón del explorador de espacio: carpeta, archivo grande o el resumen de archivos chicos.</summary>
    public sealed class SpaceItemViewModel
    {
        public string Name { get; set; }
        public string Detail { get; set; }
        public string SizeText { get; set; }
        public string PercentText { get; set; }
        public double Percent { get; set; }
        public string Glyph { get; set; }
        public bool IsFolder { get; set; }
        public bool HasDetail => !string.IsNullOrEmpty(Detail);

        /// <summary>false en el renglón de resumen: no es un archivo que se pueda mostrar.</summary>
        public bool CanReveal { get; set; }
        public ICommand OpenCommand { get; set; }
        public ICommand RevealCommand { get; set; }
    }

    /// <summary>Parte de <see cref="MainViewModel"/> para Limpieza › Espacio en disco (ver <see cref="SpaceScan"/>).</summary>
    public sealed partial class MainViewModel
    {
        private const int SpaceMaxRows = 300;

        private SpaceNode _spaceNode;
        private string _spacePath, _spaceSummary;

        public ObservableCollection<SpaceDriveViewModel> SpaceDrives { get; } = new ObservableCollection<SpaceDriveViewModel>();
        public ObservableCollection<SpaceItemViewModel> SpaceItems { get; } = new ObservableCollection<SpaceItemViewModel>();

        public ICommand SpaceUpCommand { get; private set; }
        public ICommand SpaceRevealCommand { get; private set; }
        public ICommand RefreshSpaceDrivesCommand { get; private set; }

        public bool HasSpaceScan => _spaceNode != null;
        public string SpacePath { get => _spacePath; private set => Set(ref _spacePath, value); }
        public string SpaceSummary { get => _spaceSummary; private set => Set(ref _spaceSummary, value); }

        private void InitSpace()
        {
            SpaceUpCommand = new RelayCommand(() => ShowSpaceNode(_spaceNode?.Parent), () => _spaceNode?.Parent != null);
            SpaceRevealCommand = new RelayCommand(() => OpenFolderIfExists(_spaceNode?.Path), () => _spaceNode != null);
            RefreshSpaceDrivesCommand = new RelayCommand(LoadSpaceDrives);
            LoadSpaceDrives();
        }

        private void LoadSpaceDrives()
        {
            SpaceDrives.Clear();
            DriveInfo[] drives;
            try { drives = DriveInfo.GetDrives(); }
            catch { return; }
            foreach (var d in drives)
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady || d.TotalSize <= 0) continue;
                    string root = d.RootDirectory.FullName;
                    long used = d.TotalSize - d.AvailableFreeSpace;
                    SpaceDrives.Add(new SpaceDriveViewModel
                    {
                        Root = root,
                        Title = L.F("space.drive", d.Name.TrimEnd('\\')),
                        Detail = L.F("space.drive.detail", FileCleaner.FormatSize(d.AvailableFreeSpace), FileCleaner.FormatSize(d.TotalSize)),
                        UsedPercent = 100.0 * used / d.TotalSize,
                        ScanCommand = new RelayCommand(async () => await ScanSpaceAsync(root), () => !IsBusy),
                    });
                }
                catch
                {
                    // disco que dejó de estar disponible mientras se leía
                }
            }
        }

        /// <summary>Mide las carpetas de <paramref name="root"/> (un disco o cualquier carpeta). Solo lee.</summary>
        public async Task ScanSpaceAsync(string root)
        {
            if (IsBusy || string.IsNullOrEmpty(root)) return;
            SpaceNode result;
            try
            {
                result = await RunBusyAsync(L.F("space.busy", root.TrimEnd('\\')), p => SpaceScan.Scan(root, p));
            }
            catch (Exception ex)
            {
                Logger.Warn(L.F("space.log.error", ex.Message));
                Dialogs.Show(L.T("main.error.title"), ex.Message, DialogKind.Error);
                return;
            }
            Logger.Info(L.F("space.log.done", root.TrimEnd('\\'), FileCleaner.FormatSize(result.Size)));
            ShowSpaceNode(result);
            LoadSpaceDrives();
        }

        private void ShowSpaceNode(SpaceNode node)
        {
            if (node == null) return;
            _spaceNode = node;
            SpaceItems.Clear();
            long total = Math.Max(1, node.Size);

            foreach (var child in node.Children.Take(SpaceMaxRows))
            {
                var c = child;
                var item = new SpaceItemViewModel
                {
                    Name = c.Name,
                    IsFolder = c.IsFolder,
                    Glyph = c.IsFolder ? "" : "",
                    SizeText = FileCleaner.FormatSize(c.Size),
                    Percent = 100.0 * c.Size / total,
                    PercentText = L.F("unit.percent", Math.Round(100.0 * c.Size / total)),
                    CanReveal = true,
                    RevealCommand = new RelayCommand(() => RevealInExplorer(c.Path)),
                };
                if (c.IsFolder)
                {
                    item.Detail = L.P("space.files", c.FileCount);
                    if (c.Incomplete) item.Detail += "  ·  " + L.T("space.incomplete");
                    item.OpenCommand = new RelayCommand(() => ShowSpaceNode(c));
                }
                SpaceItems.Add(item);
            }

            // Lo que no se lista uno por uno: archivos chicos y, si la carpeta es enorme, los que no entraron.
            long restSize = node.SmallFilesSize, restCount = node.SmallFilesCount;
            foreach (var child in node.Children.Skip(SpaceMaxRows))
            {
                restSize += child.Size;
                restCount += child.IsFolder ? child.FileCount : 1;
            }
            if (restCount > 0)
                SpaceItems.Add(new SpaceItemViewModel
                {
                    Name = L.P(node.Children.Count > SpaceMaxRows ? "space.otherFiles" : "space.smallFiles", restCount),
                    Glyph = "",
                    SizeText = FileCleaner.FormatSize(restSize),
                    Percent = 100.0 * restSize / total,
                    PercentText = L.F("unit.percent", Math.Round(100.0 * restSize / total)),
                });

            SpacePath = node.Path;
            SpaceSummary = FileCleaner.FormatSize(node.Size) + "  ·  " + L.P("space.files", node.FileCount) +
                           (node.Incomplete ? "  ·  " + L.T("space.incomplete") : string.Empty);
            OnPropertyChanged(nameof(HasSpaceScan));
            CommandManager.InvalidateRequerySuggested();
        }

        private static void OpenFolderIfExists(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
            }
            catch (Exception ex)
            {
                Logger.Warn(ex.Message);
            }
        }

        /// <summary>Abre el Explorador con el archivo o la carpeta ya seleccionados.</summary>
        private static void RevealInExplorer(string path)
        {
            try
            {
                if (File.Exists(path) || Directory.Exists(path)) Process.Start("explorer.exe", "/select,\"" + path + "\"");
            }
            catch (Exception ex)
            {
                Logger.Warn(ex.Message);
            }
        }
    }
}
