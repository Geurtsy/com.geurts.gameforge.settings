// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    public sealed partial class SettingsService : IForgeSettingsPresets, IForgeSettingsPresetRecovery
    {
        /// <summary>Streams metadata into one requested page, including exactly one protected Default.</summary>
        /// <param name="search">Case-insensitive library search text.</param>
        /// <param name="offset">Number of matching results to skip.</param>
        /// <param name="count">Maximum number of results to return.</param>
        /// <returns>The list presets result described above.</returns>
        public IReadOnlyList<ForgeSettingsPreset> ListPresets(string search, int offset, int count)
        {
            CheckThread(); if (offset < 0 || count < 1 || count > 1000) throw new ArgumentOutOfRangeException(nameof(count), "Request between 1 and 1000 visible rows; library count is unlimited.");
            return Array.AsReadOnly(EnumeratePresets().Where(preset => string.IsNullOrEmpty(search) || preset.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0).Skip(offset).Take(count).ToArray());
        }
        /// <summary>Streams the protected Default and stored preset metadata, with actionable unreadable entries.</summary>
        /// <returns>The available preset rows in library order.</returns>
        private IEnumerable<ForgeSettingsPreset> EnumeratePresets()
        {
            yield return new ForgeSettingsPreset(Guid.Empty, "Default", "The game's current authored defaults", true);
            if (_store == null) yield break;
            foreach (string file in _store.PresetFiles())
            {
                ForgeSettingsPreset metadata; string fingerprint = null;
                try
                {
                    byte[] bytes = _store.Read(file);
                    fingerprint = SettingsFileStore.Hash(bytes);
                    metadata = Metadata(DecodePreset(file, bytes), fingerprint);
                }
                catch (Exception error) { metadata = new ForgeSettingsPreset(Guid.Parse(Path.GetFileNameWithoutExtension(file)), "Unreadable preset", "Repair or restore this file before using it.", false, error.Message, fingerprint); }
                yield return metadata;
            }
        }
        /// <summary>Captures an explicit selection. Category selection is expanded by the caller into stable IDs.</summary>
        /// <param name="name">Player-visible preset name, independent of its filename.</param>
        /// <param name="description">Explanation presented to the author or player.</param>
        /// <param name="settingIds">Snapshot of explicitly selected stable identities.</param>
        /// <param name="source">Whether to capture pending desired configuration or observed applied values.</param>
        /// <returns>The create preset result described above.</returns>
        public ForgeSettingsPreset CreatePreset(string name, string description, IEnumerable<string> settingIds, FORGE_PRESET_SOURCE source = FORGE_PRESET_SOURCE.PENDING_CONFIGURATION)
        {
            CheckMutable(); RequireWritable(); ValidatePresetName(name);
            var document = new SettingsDocument { GameId = _options.GameId, IsPreset = true, Name = name, Description = description ?? "", CaptureSource = source == FORGE_PRESET_SOURCE.PENDING_CONFIGURATION ? "PendingConfiguration" : "AppliedSettings", Revision = 1, WriterSession = _writer };
            foreach (string id in settingIds.Distinct(StringComparer.Ordinal))
            {
                if (!_entries.TryGetValue(id, out var entry)) throw new ArgumentException("Unknown selected setting: " + id);
                if (!entry.Definition.PresetEligible) throw new InvalidOperationException("Not eligible for presets: " + id);
                bool pending = source == FORGE_PRESET_SOURCE.PENDING_CONFIGURATION;
                var value = pending ? entry.Pending ?? entry.Committed : entry.Effective;
                if (value == null) throw new InvalidOperationException("Effective value is unknown: " + id);
                document.Values.Add(id, new SettingsStoredValue(entry.Definition.Owner, entry.Definition.Version, value, pending && (entry.Pending == null ? entry.FollowsDefault : entry.PendingDefault)));
            }
            ValidateStored(document); WritePreset(document, null); Notify(); return Metadata(document);
        }
        /// <summary>Stages only a preset's members. Unavailable saved values are retained and reported.</summary>
        /// <param name="id">Stable preset GUID; the empty GUID identifies protected Default where supported.</param>
        /// <param name="expectedFingerprint">Fingerprint of the selected document version.</param>
        /// <returns>The stage preset result described above.</returns>
        public IReadOnlyList<string> StagePreset(Guid id, string expectedFingerprint = null)
        {
            CheckMutable(); var messages = new List<string>();
            if (id == Guid.Empty) { foreach (var entry in _entries.Values) { entry.Pending = entry.Definition.Default; entry.PendingDefault = true; } Notify(); return messages.AsReadOnly(); }
            var document = ReadPreset(PresetPath(id), expectedFingerprint); ValidateStored(document);
            foreach (var pair in document.Values)
            {
                if (!_entries.TryGetValue(pair.Key, out var entry)) { messages.Add(pair.Key + ": provider is absent; preset entry retained."); continue; }
                entry.Pending = pair.Value.FollowsDefault ? entry.Definition.Default : pair.Value.Value; entry.PendingDefault = pair.Value.FollowsDefault;
                string reason = Availability(entry); if (reason != null) messages.Add(pair.Key + ": " + reason);
            }
            Notify(); return messages.AsReadOnly();
        }
        /// <summary>Renames metadata in the same stable file; never overwrites another name.</summary>
        /// <param name="id">Stable preset GUID; the empty GUID identifies protected Default where supported.</param>
        /// <param name="name">Player-visible preset name, independent of its filename.</param>
        /// <param name="description">Explanation presented to the author or player.</param>
        /// <param name="expectedFingerprint">Fingerprint of the selected document version.</param>
        public void RenamePreset(Guid id, string name, string description, string expectedFingerprint = null)
        {
            CheckMutable(); RequireWritable(); RequireCustom(id); ValidatePresetName(name, id);
            string path = PresetPath(id); byte[] previous = _store.Read(path); CheckPresetFingerprint(previous, expectedFingerprint); var document = DecodePreset(path, previous);
            document.Name = name; document.Description = description ?? ""; document.Revision = checked(document.Revision + 1); document.WriterSession = _writer;
            WritePreset(document, SettingsFileStore.Hash(previous)); Notify();
        }
        /// <summary>Duplicates a custom preset with a new identity and a distinct name.</summary>
        /// <param name="id">Stable preset GUID; the empty GUID identifies protected Default where supported.</param>
        /// <param name="name">Player-visible preset name, independent of its filename.</param>
        /// <param name="expectedFingerprint">Fingerprint of the selected document version.</param>
        /// <returns>The duplicate preset result described above.</returns>
        public ForgeSettingsPreset DuplicatePreset(Guid id, string name, string expectedFingerprint = null)
        { CheckMutable(); RequireCustom(id); return ImportPreset(ExportPreset(id, expectedFingerprint), name); }
        /// <summary>Deletes only the selected custom file after caller-confirmed consent.</summary>
        /// <param name="id">Stable preset GUID; the empty GUID identifies protected Default where supported.</param>
        /// <param name="confirmed">Whether the player explicitly confirmed the operation.</param>
        /// <param name="expectedFingerprint">Fingerprint of the selected document version.</param>
        public void DeletePreset(Guid id, bool confirmed, string expectedFingerprint = null)
        {
            CheckMutable(); RequireCustom(id); if (!confirmed) return; RequireWritable();
            string path = PresetPath(id); byte[] bytes = _store.Read(path); CheckPresetFingerprint(bytes, expectedFingerprint); _store.Delete(path, SettingsFileStore.Hash(bytes)); Notify();
        }
        /// <summary>Imports validated data under a fresh identity; foreign game files remain rejected.</summary>
        /// <param name="bytes">Bounded document bytes.</param>
        /// <param name="name">Player-visible preset name, independent of its filename.</param>
        /// <returns>The import preset result described above.</returns>
        public ForgeSettingsPreset ImportPreset(byte[] bytes, string name)
        {
            CheckMutable(); RequireWritable();
            var document = _codec.Decode(bytes, _options.GameId, true); ValidateStored(document);
            if (string.IsNullOrWhiteSpace(name)) name = document.Name;
            ValidatePresetName(name);
            document.Id = Guid.NewGuid(); document.Name = name; document.Revision = 1; document.WriterSession = _writer;
            WritePreset(document, null); Notify(); return Metadata(document);
        }
        /// <summary>Returns a bounded, validated preset export without selecting an arbitrary disk destination.</summary>
        /// <param name="id">Stable preset GUID; the empty GUID identifies protected Default where supported.</param>
        /// <param name="expectedFingerprint">Fingerprint of the selected document version.</param>
        /// <returns>The export preset result described above.</returns>
        public byte[] ExportPreset(Guid id, string expectedFingerprint = null)
        { CheckThread(); RequireCustom(id); return _codec.Encode(ReadPreset(PresetPath(id), expectedFingerprint)); }
        /// <summary>Reads a preset, verifies its expected file version and checks its stable identity.</summary>
        /// <param name="path">The store-relative preset path.</param>
        /// <param name="expectedFingerprint">The file version selected by the caller, when known.</param>
        /// <returns>The validated preset document.</returns>
        private SettingsDocument ReadPreset(string path, string expectedFingerprint = null)
        {
            if (_store == null) throw new InvalidOperationException("Storage is not configured.");
            byte[] bytes = _store.Read(path) ?? throw new FileNotFoundException("Preset is missing.");
            CheckPresetFingerprint(bytes, expectedFingerprint); return DecodePreset(path, bytes);
        }
        /// <summary>Rejects an operation when the selected preset has changed since review.</summary>
        /// <param name="bytes">The current exact file bytes.</param>
        /// <param name="expected">The reviewed file fingerprint, when required.</param>
        private static void CheckPresetFingerprint(byte[] bytes, string expected)
        { if (expected != null && SettingsFileStore.Hash(bytes) != expected) throw new InvalidOperationException("This preset changed outside the game. Refresh and select it again before using or modifying it."); }
        /// <summary>Decodes a preset and validates its identity against the chosen filename.</summary>
        /// <param name="path">The scoped path of the stored preset.</param>
        /// <param name="bytes">The preset's encoded document.</param>
        /// <returns>The validated same-game preset.</returns>
        private SettingsDocument DecodePreset(string path, byte[] bytes)
        {
            var document = _codec.Decode(bytes, _options.GameId, true);
            if (document.Id != Guid.Parse(Path.GetFileNameWithoutExtension(path))) throw new InvalidDataException("Preset identity does not match its stable filename.");
            return document;
        }
        /// <summary>Writes a preset through scoped optimistic concurrency and validates preserved previous bytes.</summary>
        /// <param name="document">The preset document to persist.</param>
        /// <param name="hash">The expected previous fingerprint.</param>
        private void WritePreset(SettingsDocument document, string hash) => _store.Write(PresetPath(document.Id), _codec.Encode(document), hash, bytes => _codec.Decode(bytes, _options.GameId, true));
        /// <summary>Requires a configured preset store whose owner holds the writer lease.</summary>
        private void RequireWritable() { if (_store == null) throw new InvalidOperationException("Configure storage first."); if (_store.ReadOnly) throw new IOException("Settings are read-only; another process or access policy owns the writer lease."); }
        /// <summary>Rejects reserved, malformed or duplicate custom preset names.</summary>
        /// <param name="name">The proposed player-visible name.</param>
        /// <param name="ignore">The selected preset excluded during its own rename.</param>
        private void ValidatePresetName(string name, Guid? ignore = null)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 256 || name != name.Trim() || name.Equals("Default", StringComparison.OrdinalIgnoreCase)) throw new ArgumentException("Choose a non-reserved, nonblank preset name of at most 256 characters.");
            if (EnumeratePresets().Any(preset => preset.Id != ignore && preset.Name.Equals(name, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("A preset already uses this name; choose another name.");
        }
        /// <summary>Extracts library metadata from a validated custom preset.</summary>
        /// <param name="document">The decoded preset document.</param>
        /// <param name="fingerprint">The associated file version, when available.</param>
        /// <returns>The row shown in the preset library.</returns>
        private static ForgeSettingsPreset Metadata(SettingsDocument document, string fingerprint = null) => new ForgeSettingsPreset(document.Id, document.Name, document.Description, fingerprint: fingerprint);
        /// <summary>Returns only valid same-game backups matching this selected custom identity.</summary>
        /// <param name="preset">Whether this document is a named partial preset.</param>
        /// <returns>The preset backups result described above.</returns>
        public IReadOnlyList<string> PresetBackups(Guid preset)
        {
            CheckThread(); RequireCustom(preset); var result = new List<string>();
            if (_store is ISettingsPresetHistory history)
                foreach (string path in history.PresetBackups(preset))
                    try { var document = _codec.Decode(_store.Read(path), _options.GameId, true); ValidateStored(document); if (document.Id == preset) result.Add(path); } catch { }
            return result.AsReadOnly();
        }
        /// <summary>Restores a reviewed preset backup only; current settings and all other presets remain unchanged.</summary>
        /// <param name="preset">Whether this document is a named partial preset.</param>
        /// <param name="backup">Previously validated backup path.</param>
        /// <param name="expectedFingerprint">Fingerprint of the selected document version.</param>
        public void RestorePreset(Guid preset, string backup, string expectedFingerprint)
        {
            CheckMutable(); RequireWritable(); RequireCustom(preset);
            if (!PresetBackups(preset).Contains(backup)) throw new InvalidOperationException("Select a currently validated backup of this preset.");
            byte[] bytes = _store.Read(backup); var document = _codec.Decode(bytes, _options.GameId, true); ValidateStored(document);
            ValidatePresetName(document.Name, preset);
            string path = PresetPath(preset); byte[] original = _store.Read(path);
            if (SettingsFileStore.Hash(original) != expectedFingerprint) throw new InvalidOperationException("The selected preset changed; refresh its recovery review.");
            _store.Recover(path, bytes, expectedFingerprint, candidate => _codec.Decode(candidate, _options.GameId, true)); Notify();
        }
        /// <summary>Rejects mutation of the protected developer Default preset.</summary>
        /// <param name="id">The candidate custom preset identity.</param>
        private static void RequireCustom(Guid id) { if (id == Guid.Empty) throw new InvalidOperationException("The developer Default preset is protected."); }
        /// <summary>Builds the store-relative path for a validated custom preset identity.</summary>
        /// <param name="id">The nondefault preset identifier.</param>
        /// <returns>The scoped XML path for that preset.</returns>
        private static string PresetPath(Guid id) { RequireCustom(id); return "Presets/" + id.ToString("D") + ".xml"; }
    }
}
