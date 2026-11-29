// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Security.Cryptography;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    /// <summary>Optional scoped preset-history enumeration for explicit recovery.</summary>
    public interface ISettingsPresetHistory
    {
        /// <summary>Lists backup filenames belonging only to the supplied stable custom identity.</summary>
        /// <param name="id">Stable owner-qualified identity.</param>
        /// <returns>The preset backups result described above.</returns>
        IEnumerable<string> PresetBackups(Guid id);
    }
    /// <summary>Injectable scoped file boundary. Expected hashes include explicit expected absence.</summary>
    public interface ISettingsFileStore : IDisposable
    {
        bool ReadOnly { get; }
        string Root { get; }
        /// <summary>Reads a bounded owned document, or null when absent.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <returns>The observed effective owner value.</returns>
        byte[] Read(string relativePath);
        /// <summary>Promotes a validated candidate only against the acknowledged target fingerprint.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <param name="expectedHash">Fingerprint of the exact bytes previously reviewed.</param>
        /// <param name="validate">Document validator invoked before promotion.</param>
        void Write(string relativePath, byte[] bytes, string expectedHash, Action<byte[]> validate);
        /// <summary>Streams only managed preset filenames without loading the entire library.</summary>
        /// <returns>The preset files result described above.</returns>
        IEnumerable<string> PresetFiles();
        /// <summary>Deletes one exact file only when its acknowledged fingerprint still matches.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <param name="expectedHash">Fingerprint of the exact bytes previously reviewed.</param>
        void Delete(string relativePath, string expectedHash);
        /// <summary>Lists validated-history candidates for explicit recovery.</summary>
        /// <returns>The backup files result described above.</returns>
        IEnumerable<string> BackupFiles();
        /// <summary>Explicit recovery replacement preserves the exact old bytes and never deletes first.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <param name="expectedHash">Fingerprint of the exact bytes previously reviewed.</param>
        /// <param name="validate">Document validator invoked before promotion.</param>
        void Recover(string relativePath, byte[] bytes, string expectedHash, Action<byte[]> validate);
    }
    /// <summary>Windows single-writer store with contained paths, validated backups and guarded replacement.</summary>
    public sealed class SettingsFileStore : ISettingsFileStore, ISettingsPresetHistory
    {
        private readonly int _maximumBytes, _backupCount;
        private FileStream _lease;
        private bool _disposed;
        // Test-only fault injection is internal and unset in ordinary construction. It cannot be selected by file data.
        internal Action BeforePromotion = null;
        public bool ReadOnly { get; private set; }
        public string Root { get; }
        /// <summary>Opens a dedicated settings root and tries an exclusive framework writer lease. Does not create preference XML.</summary>
        /// <param name="root">Explicit filesystem or visual root owned by the caller.</param>
        /// <param name="maximumBytes">Maximum document byte count.</param>
        /// <param name="backupCount">Number of validated historical versions retained.</param>
        public SettingsFileStore(string root, int maximumBytes = 8 * 1024 * 1024, int backupCount = 3)
        {
            Root = Path.GetFullPath(root); _maximumBytes = maximumBytes; _backupCount = backupCount;
            if (backupCount < 1 || maximumBytes < 1024) throw new ArgumentOutOfRangeException(nameof(backupCount));
            Guard(Root); Directory.CreateDirectory(Root); Guard(Root);
            try { _lease = new FileStream(Resolve("Writer.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None); }
            catch (IOException) { ReadOnly = true; }
            catch (UnauthorizedAccessException) { ReadOnly = true; }
        }
        /// <summary>Reads at most the configured per-file limit, rejecting path escapes and reparse points.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <returns>The observed effective owner value.</returns>
        public byte[] Read(string relativePath)
        {
            Check(); string path = Resolve(relativePath); if (!File.Exists(path)) return null;
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            {
                if (stream.Length > _maximumBytes) throw new InvalidDataException("Settings file exceeds the configured byte limit.");
                var bytes = new byte[(int)stream.Length]; int offset = 0;
                while (offset < bytes.Length) { int read = stream.Read(bytes, offset, bytes.Length - offset); if (read == 0) throw new IOException("File changed during reading; retry after the external editor finishes."); offset += read; }
                if (stream.ReadByte() != -1) throw new IOException("File grew during reading; retry after the external editor finishes.");
                return bytes;
            }
        }
        /// <summary>Streams managed preset paths with stable GUID names, rejecting unsafe aliases.</summary>
        /// <returns>The preset files result described above.</returns>
        public IEnumerable<string> PresetFiles()
        {
            Check(); string directory = Resolve("Presets"); if (!Directory.Exists(directory)) yield break;
            foreach (string path in Directory.EnumerateFiles(directory, "*.xml"))
            { Guard(path); if (Guid.TryParse(Path.GetFileNameWithoutExtension(path), out var id) && id != Guid.Empty) yield return "Presets/" + Path.GetFileName(path); }
        }
        /// <summary>Removes a selected preset from the library while preserving the actual removed bytes outside backup rotation.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <param name="expectedHash">Fingerprint of the exact bytes previously reviewed.</param>
        public void Delete(string relativePath, string expectedHash)
        {
            Check(); if (ReadOnly) throw new IOException("Settings are read-only.");
            if (!relativePath.StartsWith("Presets/", StringComparison.Ordinal) || !Guid.TryParse(Path.GetFileNameWithoutExtension(relativePath), out var id) || id == Guid.Empty || relativePath != "Presets/" + id.ToString("D") + ".xml") throw new IOException("Only an exact custom preset path may be deleted.");
            if (Hash(Read(relativePath)) != expectedHash) throw new IOException("The preset changed externally; review it before deleting.");
            string path = Resolve(relativePath); if (!File.Exists(path)) return;
            string retained = "Recovery/" + id.ToString("D") + ".deleted." + Guid.NewGuid().ToString("N") + ".xml";
            string destination = Resolve(retained); Directory.CreateDirectory(Path.GetDirectoryName(destination)); Guard(destination); Guard(path);
            File.Move(path, destination);
            if (Hash(Read(retained)) != expectedHash)
            {
                // Move is atomic, but it is not compare-and-swap. Preserve and, if still absent, restore the actual raced bytes.
                if (!File.Exists(path)) { Guard(path); File.Copy(destination, path, false); }
                throw new IOException("The preset changed during deletion. Its actual bytes were preserved at " + retained + "; review the library before retrying.");
            }
        }
        /// <summary>Streams only this store's backup paths for caller validation.</summary>
        /// <returns>The backup files result described above.</returns>
        public IEnumerable<string> BackupFiles()
        {
            Check(); string directory = Resolve("Backups"); if (!Directory.Exists(directory)) yield break;
            foreach (string path in Directory.EnumerateFiles(directory, "CurrentSettings.xml.*.xml").OrderByDescending(path => path, StringComparer.Ordinal)) { Guard(path); yield return "Backups/" + Path.GetFileName(path); }
        }
        /// <summary>Replaces one acknowledged current document after explicit recovery; its original survives outside backup rotation.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <param name="expectedHash">Fingerprint of the exact bytes previously reviewed.</param>
        /// <param name="validate">Document validator invoked before promotion.</param>
        public void Recover(string relativePath, byte[] bytes, string expectedHash, Action<byte[]> validate)
        {
            Check(); if (ReadOnly) throw new IOException("Settings are read-only.");
            if (relativePath != "CurrentSettings.xml" && !(relativePath.StartsWith("Presets/", StringComparison.Ordinal) && Guid.TryParse(Path.GetFileNameWithoutExtension(relativePath), out var presetId) && presetId != Guid.Empty && relativePath == "Presets/" + presetId.ToString("D") + ".xml")) throw new IOException("Recovery is scoped to current settings or one exact custom preset.");
            validate(bytes); string path = Resolve(relativePath);
            if (Hash(Read(relativePath)) != expectedHash) throw new IOException("The recovery source changed; review again.");
            string operation = Guid.NewGuid().ToString("N"); string temporary = Resolve(operation + ".recovery-pending");
            string original = Resolve("Recovery/" + operation + ".original.xml"); Directory.CreateDirectory(Path.GetDirectoryName(original)); Guard(original);
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            validate(Read(Path.GetRelativePath(Root, temporary))); Guard(path); Guard(original);
            if (Hash(Read(relativePath)) != expectedHash) throw new IOException("Recovery source changed before replacement; candidate retained.");
            if (expectedHash == null) File.Move(temporary, path);
            else { File.Replace(temporary, path, original); if (Hash(Read(Path.GetRelativePath(Root, original))) != expectedHash) throw new IOException("Concurrent external edit preserved in Recovery. Review before proceeding."); }
            if (Hash(Read(relativePath)) != Hash(bytes)) throw new IOException("Recovery readback changed externally; review required.");
        }
        /// <summary>Flushes a validated adjacent candidate, then atomically replaces or creates without delete-then-write.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <param name="expectedHash">Fingerprint of the exact bytes previously reviewed.</param>
        /// <param name="validate">Document validator invoked before promotion.</param>
        public void Write(string relativePath, byte[] bytes, string expectedHash, Action<byte[]> validate)
        {
            Check(); if (ReadOnly) throw new IOException("Settings are read-only because another process or permission policy owns the writer lease.");
            if (bytes == null || bytes.Length > _maximumBytes) throw new InvalidDataException("Candidate exceeds the configured byte limit.");
            validate(bytes);
            string path = Resolve(relativePath); Directory.CreateDirectory(Path.GetDirectoryName(path)); Guard(path);
            byte[] previous = Read(relativePath);
            if (Hash(previous) != expectedHash) throw new IOException("Settings changed externally. Review the external file before saving.");
            if (previous != null) validate(previous);
            string operation = Guid.NewGuid().ToString("N");
            string temporary = path + "." + operation + ".pending";
            string backup = Resolve("Backups/" + Path.GetFileName(relativePath) + "." + DateTime.UtcNow.Ticks + "." + operation + ".xml");
            if (previous != null) { Directory.CreateDirectory(Path.GetDirectoryName(backup)); Guard(backup); }
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            validate(Read(Path.GetRelativePath(Root, temporary)));
            Guard(path); Guard(temporary); Guard(backup);
            if (Hash(Read(relativePath)) != expectedHash) throw new IOException("External edit detected before promotion; candidate and original preserved for review.");
            BeforePromotion?.Invoke();
            if (previous == null) File.Move(temporary, path);
            else
            {
                File.Replace(temporary, path, backup);
                if (Hash(Read(Path.GetRelativePath(Root, backup))) != expectedHash)
                {
                    string recovery = Resolve("Recovery/" + operation + ".external.xml"); Directory.CreateDirectory(Path.GetDirectoryName(recovery)); Guard(recovery);
                    File.Copy(backup, recovery, false);
                    throw new IOException("An external editor raced file replacement. The actually replaced bytes are preserved in Recovery; review is required.");
                }
            }
            if (Hash(Read(relativePath)) != Hash(bytes)) throw new IOException("Saved-file readback changed externally; review is required.");
            // Prune only validated normal backups for this exact owned filename. Recovery files are never pruned.
            string backups = Resolve("Backups");
            if (Directory.Exists(backups))
                foreach (string old in Directory.EnumerateFiles(backups, Path.GetFileName(relativePath) + ".*.xml").OrderByDescending(value => value, StringComparer.Ordinal).Skip(_backupCount))
                {
                    try { Guard(old); validate(Read(Path.GetRelativePath(Root, old))); File.Delete(old); }
                    catch (Exception error) { ForgeLog.Warning("Current settings were saved and verified; an older backup was retained because cleanup failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Settings"); }
                }
        }
        /// <summary>Preserves exact damaged or migration bytes under a generated recovery identity.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <returns>The preserve result described above.</returns>
        public string Preserve(string relativePath)
        {
            Check(); if (ReadOnly) throw new IOException("A writer lease is required for recovery.");
            byte[] bytes = Read(relativePath); if (bytes == null) return null;
            string relative = "Recovery/" + Guid.NewGuid().ToString("N") + ".xml"; string path = Resolve(relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)); Guard(path);
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) { stream.Write(bytes, 0, bytes.Length); stream.Flush(true); }
            if (Hash(Read(Path.GetRelativePath(Root, path))) != Hash(bytes)) throw new IOException("Recovery copy could not be verified.");
            return relative;
        }
        /// <summary>Enumerates only this preset's normal history; each consumer still validates identity and content.</summary>
        /// <param name="id">Stable owner-qualified identity.</param>
        /// <returns>The preset backups result described above.</returns>
        public IEnumerable<string> PresetBackups(Guid id)
        {
            Check(); if (id == Guid.Empty) throw new ArgumentException("Default has no editable history.");
            string directory = Resolve("Backups"); if (!Directory.Exists(directory)) yield break;
            foreach (string path in Directory.EnumerateFiles(directory, id.ToString("D") + ".xml.*.xml").OrderByDescending(path => path, StringComparer.Ordinal))
            { Guard(path); yield return "Backups/" + Path.GetFileName(path); }
        }
        /// <summary>Resolves only contained relative paths; user-visible preset names never enter this method.</summary>
        /// <param name="relativePath">Managed path relative to the configured settings root.</param>
        /// <returns>The resolve result described above.</returns>
        public string Resolve(string relativePath)
        {
            if (string.IsNullOrWhiteSpace(relativePath) || Path.IsPathRooted(relativePath) || relativePath.Contains(":") || relativePath.Split('/', '\\').Any(part => part == ".." || part == "." || part.EndsWith(" ") || part.EndsWith("."))) throw new IOException("Unsafe settings path.");
            foreach (string part in relativePath.Split('/', '\\'))
            {
                string name = part.Split('.')[0].ToUpperInvariant();
                if (part.Length == 0 || part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || name == "CON" || name == "PRN" || name == "AUX" || name == "NUL" || (name.Length == 4 && (name.StartsWith("COM", StringComparison.Ordinal) || name.StartsWith("LPT", StringComparison.Ordinal)) && name[3] >= '1' && name[3] <= '9'))
                    throw new IOException("Reserved or invalid Windows settings path.");
            }
            string path = Path.GetFullPath(Path.Combine(Root, relativePath));
            if (!path.StartsWith(Root.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) throw new IOException("Path escapes the settings root.");
            Guard(path); return path;
        }
        /// <summary>Computes a byte fingerprint; null denotes an absent document.</summary>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <returns>The hash result described above.</returns>
        public static string Hash(byte[] bytes)
        { if (bytes == null) return null; using (var algorithm = SHA256.Create()) return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", ""); }
        /// <summary>Rejects unsafe filesystem traversal through reparse points.</summary>
        /// <param name="path">The resolved path being checked.</param>
        private static void Guard(string path)
        {
            for (string current = Path.GetFullPath(path); current != null; current = Path.GetDirectoryName(current))
                if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0) throw new IOException("Settings paths cannot cross symbolic links or junctions.");
        }
        /// <summary>Rejects file-store access after the owned store has been disposed.</summary>
        private void Check() { if (_disposed) throw new ObjectDisposedException(nameof(SettingsFileStore)); }
        /// <summary>Releases this process's writer lease without deleting preferences.</summary>
        public void Dispose() { if (_disposed) return; _disposed = true; _lease?.Dispose(); _lease = null; }
    }
}
