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
        /// <summary>Rejects memory-store access after its owner has disposed it.</summary>
        private void Check() { if (_disposed) throw new ObjectDisposedException(nameof(SettingsMemoryStore)); }
        /// <summary>Reads the requested owned value through this implementation&apos;s path and type checks without changing it.</summary>
        /// <param name="path">Explicit destination or lookup path interpreted by this owner&apos;s documented asset or filesystem contract.</param>
        /// <returns>The byte[] result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public byte[] Read(string path) { Check(); return _files.TryGetValue(path, out var bytes) ? (byte[])bytes.Clone() : null; }
        /// <summary>Writes the explicitly selected owned value through this implementation&apos;s validation and storage boundary.</summary>
        /// <param name="path">Explicit destination or lookup path interpreted by this owner&apos;s documented asset or filesystem contract.</param>
        /// <param name="bytes">Caller-supplied byte[] input selecting the bytes for this operation.</param>
        /// <param name="expectedHash">Caller-supplied string input selecting the expected hash for this operation.</param>
        /// <param name="validate">Caller-supplied Action&lt;byte[]&gt; input selecting the validate for this operation.</param>
        public void Write(string path, byte[] bytes, string expectedHash, Action<byte[]> validate)
        { Check(); if (SettingsFileStore.Hash(Read(path)) != expectedHash) throw new IOException("The preview document changed; refresh its transaction."); var copy = (byte[])bytes.Clone(); validate(copy); _files[path] = copy; }
        /// <summary>Lists the owned in-memory preset identities without changing their stored contents.</summary>
        /// <returns>The IEnumerable&lt;string&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IEnumerable<string> PresetFiles() { Check(); return _files.Keys.Where(path => path.StartsWith("Presets/", StringComparison.Ordinal)).ToArray(); }
        /// <summary>Deletes only the explicitly selected owned settings entry through this store's supported boundary.</summary>
        /// <param name="path">Explicit destination or lookup path interpreted by this owner&apos;s documented asset or filesystem contract.</param>
        /// <param name="expectedHash">Caller-supplied string input selecting the expected hash for this operation.</param>
        public void Delete(string path, string expectedHash) { Check(); if (SettingsFileStore.Hash(Read(path)) != expectedHash) throw new IOException("The preview document changed."); _files.Remove(path); }
        /// <summary>Lists retained in-memory prior file versions for the requested Settings document.</summary>
        /// <returns>The IEnumerable&lt;string&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IEnumerable<string> BackupFiles() { Check(); return Array.Empty<string>(); }
        /// <summary>Explicitly selects a retained Settings document version through this store's existing recovery contract.</summary>
        /// <param name="path">Explicit destination or lookup path interpreted by this owner&apos;s documented asset or filesystem contract.</param>
        /// <param name="bytes">Caller-supplied byte[] input selecting the bytes for this operation.</param>
        /// <param name="expectedHash">Caller-supplied string input selecting the expected hash for this operation.</param>
        /// <param name="validate">Caller-supplied Action&lt;byte[]&gt; input selecting the validate for this operation.</param>
        public void Recover(string path, byte[] bytes, string expectedHash, Action<byte[]> validate) => Write(path, bytes, expectedHash, validate);
        /// <summary>Releases this owner&apos;s subscriptions, views and disposable resources; repeated cleanup retains unrelated state.</summary>
        public void Dispose() { _disposed = true; _files.Clear(); }
    }
}
