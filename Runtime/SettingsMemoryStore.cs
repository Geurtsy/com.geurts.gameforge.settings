// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Geurts.GameForge.Settings
{
    /// <summary>Isolated transaction storage for previews and tests. It never creates a directory, watcher, lock or native dialog.</summary>
    public sealed class SettingsMemoryStore : ISettingsFileStore
    {
        private readonly Dictionary<string, byte[]> _files = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        private bool _disposed;
        public bool ReadOnly => false;
        public string Root => "memory://settings-preview";
        private void Check() { if (_disposed) throw new ObjectDisposedException(nameof(SettingsMemoryStore)); }
        public byte[] Read(string path) { Check(); return _files.TryGetValue(path, out var bytes) ? (byte[])bytes.Clone() : null; }
        public void Write(string path, byte[] bytes, string expectedHash, Action<byte[]> validate)
        { Check(); if (SettingsFileStore.Hash(Read(path)) != expectedHash) throw new IOException("The preview document changed; refresh its transaction."); var copy = (byte[])bytes.Clone(); validate(copy); _files[path] = copy; }
        public IEnumerable<string> PresetFiles() { Check(); return _files.Keys.Where(path => path.StartsWith("Presets/", StringComparison.Ordinal)).ToArray(); }
        public void Delete(string path, string expectedHash) { Check(); if (SettingsFileStore.Hash(Read(path)) != expectedHash) throw new IOException("The preview document changed."); _files.Remove(path); }
        public IEnumerable<string> BackupFiles() { Check(); return Array.Empty<string>(); }
        public void Recover(string path, byte[] bytes, string expectedHash, Action<byte[]> validate) => Write(path, bytes, expectedHash, validate);
        public void Dispose() { _disposed = true; _files.Clear(); }
    }
}
