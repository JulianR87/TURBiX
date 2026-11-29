using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Turbix.Core
{
    /// <summary>Una carpeta o un archivo grande dentro del árbol analizado.</summary>
    public sealed class SpaceNode
    {
        public string Name { get; set; }
        public string Path { get; set; }
        public bool IsFolder { get; set; }
        public long Size { get; set; }

        /// <summary>Archivos dentro de la carpeta, contando subcarpetas.</summary>
        public long FileCount { get; set; }

        /// <summary>Tamaño sumado de los archivos chicos de esta carpeta, que no se guardan uno por uno.</summary>
        public long SmallFilesSize { get; set; }
        public long SmallFilesCount { get; set; }

        /// <summary>Windows no dejó leer la carpeta (o parte de ella): su tamaño real es mayor.</summary>
        public bool Incomplete { get; set; }

        public SpaceNode Parent { get; set; }
        public List<SpaceNode> Children { get; } = new List<SpaceNode>();
    }

    /// <summary>
    /// Mide cuánto ocupa cada carpeta de un disco. Solo lee: no abre, mueve ni borra archivos.
    ///
    /// - No sigue enlaces ni puntos de unión (se contarían dos veces o harían un bucle).
    /// - Los archivos «solo en la nube» (OneDrive sin descargar) cuentan 0: no ocupan sitio en el disco.
    /// - Se usa el tamaño de cada archivo, no el espacio real asignado: en carpetas con archivos comprimidos
    ///   o con enlaces duros (la carpeta de Windows) el total sale algo mayor que el real.
    /// </summary>
    public static class SpaceScan
    {
        /// <summary>Los archivos más chicos que esto no se listan uno por uno (se suman en un solo renglón).</summary>
        public const long BigFile = 1024 * 1024;

        private const FileAttributes CloudOnly =
            FileAttributes.Offline | (FileAttributes)0x00040000 | (FileAttributes)0x00400000;

        public static SpaceNode Scan(string root, IProgress<ProgressInfo> progress)
        {
            var info = new DirectoryInfo(root);
            var node = new SpaceNode { Name = root, Path = info.FullName, IsFolder = true };

            // El avance se calcula con las carpetas del primer nivel: no se sabe de antemano cuántos archivos hay.
            List<FileSystemInfo> top;
            try { top = info.EnumerateFileSystemInfos().ToList(); }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException)
            {
                node.Incomplete = true;
                return node;
            }

            int i = 0;
            foreach (var entry in top)
            {
                i++;
                progress?.Report(new ProgressInfo(100.0 * i / Math.Max(1, top.Count), entry.FullName));
                Add(node, entry);
            }
            Sort(node);
            return node;
        }

        private static void Add(SpaceNode parent, FileSystemInfo entry)
        {
            FileAttributes attr;
            try { attr = entry.Attributes; }
            catch { return; }
            if ((attr & FileAttributes.ReparsePoint) != 0 && (attr & FileAttributes.Directory) != 0) return;

            if ((attr & FileAttributes.Directory) != 0)
            {
                var child = new SpaceNode { Name = entry.Name, Path = entry.FullName, IsFolder = true, Parent = parent };
                try
                {
                    foreach (var sub in ((DirectoryInfo)entry).EnumerateFileSystemInfos()) Add(child, sub);
                }
                catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException || ex is System.Security.SecurityException)
                {
                    child.Incomplete = true;
                }
                parent.Children.Add(child);
                parent.Size += child.Size;
                parent.FileCount += child.FileCount;
                if (child.Incomplete) parent.Incomplete = true;
                return;
            }

            long size;
            try { size = (attr & CloudOnly) != 0 ? 0 : ((FileInfo)entry).Length; }
            catch { return; }
            parent.Size += size;
            parent.FileCount++;
            if (size >= BigFile)
            {
                parent.Children.Add(new SpaceNode { Name = entry.Name, Path = entry.FullName, Size = size, FileCount = 1, Parent = parent });
            }
            else
            {
                parent.SmallFilesSize += size;
                parent.SmallFilesCount++;
            }
        }

        private static void Sort(SpaceNode node)
        {
            node.Children.Sort((a, b) => b.Size.CompareTo(a.Size));
            foreach (var c in node.Children)
                if (c.IsFolder) Sort(c);
        }
    }
}
