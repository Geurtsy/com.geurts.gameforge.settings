// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicit pure definition migration. File data cannot register or execute a migration.</summary>
    public interface ISettingsMigration
    {
        /// <summary>Reports whether this code-owned conversion applies to the detached schema-1 document.</summary>
        /// <param name="document">Detached validated document; callers retain their original instance.</param>
        /// <returns>The applies result described above.</returns>
        bool Applies(SettingsDocument document);
        /// <summary>Returns a converted detached document, preserving unconvertible values by throwing into recovery.</summary>
        /// <param name="document">Detached validated document; callers retain their original instance.</param>
        /// <returns>The convert result described above.</returns>
        SettingsDocument Convert(SettingsDocument document);
    }
    public sealed partial class SettingsService : IForgeSettingsFiles
    {
        private readonly List<ISettingsMigration> _migrations = new List<ISettingsMigration>();
        private bool _recoveryPrepared;
        private SettingsMerge _externalReview;
        /// <summary>Registers an explicitly trusted pure migration before initialization; source files cannot select CLR code.</summary>
        /// <param name="migration">Trusted code-owned conversion registered before initialization.</param>
        public void RegisterMigration(ISettingsMigration migration) { CheckMutable(); if (_document != null) throw new InvalidOperationException("Register migrations before initialization."); _migrations.Add(migration ?? throw new ArgumentNullException(nameof(migration))); }
        /// <summary>Lists only readable, same-game, validated history; invalid backups remain untouched.</summary>
        /// <returns>The available backups result described above.</returns>
        public IReadOnlyList<string> AvailableBackups()
        {
            CheckThread(); var result = new List<string>(); if (_store == null) return result.AsReadOnly();
            foreach (string path in _store.BackupFiles())
                try { var document = _codec.Decode(_store.Read(path), _options.GameId); ValidateStored(document); result.Add(path); } catch (Exception) { /* Invalid backups remain preserved but cannot authorize recovery. */ }
            return result.AsReadOnly();
        }
        /// <summary>Stages a player-selected recovery. Original bytes are preserved only when a later successful Apply replaces them.</summary>
        /// <param name="choice">Explicit player recovery or confirmation choice.</param>
        /// <param name="backup">Previously validated backup path.</param>
        public void PrepareRecovery(FORGE_SETTINGS_RECOVERY choice, string backup = null)
        {
            CheckMutable(); RequireWritable();
            byte[] original = _store.Read("CurrentSettings.xml");
            SettingsDocument candidate;
            if (choice == FORGE_SETTINGS_RECOVERY.RESET) candidate = new SettingsDocument { GameId = _options.GameId, WriterSession = _writer };
            else if (choice == FORGE_SETTINGS_RECOVERY.RETRY_AFTER_REPAIR) candidate = original == null ? new SettingsDocument { GameId = _options.GameId } : _codec.Decode(original, _options.GameId);
            else { if (!AvailableBackups().Contains(backup)) throw new InvalidOperationException("Select a currently validated backup."); candidate = _codec.Decode(_store.Read(backup), _options.GameId); }
            ValidateStored(candidate);
            _document = candidate.Copy(); _acknowledgedHash = SettingsFileStore.Hash(original);
            foreach (var entry in _entries.Values)
            {
                bool has = candidate.Values.TryGetValue(entry.Definition.Id, out var stored) && !stored.FollowsDefault;
                entry.Pending = has ? stored.Value : entry.Definition.Default; entry.PendingDefault = !has;
                // The damaged source cannot establish a known persisted facet.
                entry.Persisted = null;
            }
            _recoveryPrepared = true; _recoveryRequired = true;
            _requests.RemoveAll(request => request.Kind == FORGE_SETTINGS_REQUEST.RECOVERY);
            Request(FORGE_SETTINGS_REQUEST.RECOVERY, "Recovery is staged. Review the values and Apply to preserve the original and save accepted recovery. Cancel leaves the original unchanged."); Notify();
        }
        /// <summary>Begins one revision-bound external review without changing pending state.</summary>
        /// <returns>The begin external review result described above.</returns>
        public IReadOnlyList<ForgeSettingsMergeConflict> BeginExternalReview()
        {
            _externalReview = ReviewExternal();
            return Array.AsReadOnly(_externalReview.Conflicts.Select(pair => new ForgeSettingsMergeConflict(pair.Key, pair.Value.local?.Value, pair.Value.external?.Value)).ToArray());
        }
        /// <summary>Completes every overlap explicitly and stages the merged result without effects.</summary>
        /// <param name="resolutions">Explicit choices for every overlapping external edit.</param>
        public void CompleteExternalReview(IReadOnlyDictionary<string, ForgeSettingValue> resolutions)
        {
            CheckMutable(); if (_externalReview == null) throw new InvalidOperationException("Begin a review first.");
            var choices = new Dictionary<string, SettingsStoredValue>();
            foreach (var conflict in _externalReview.Conflicts)
            {
                if (resolutions == null || !resolutions.TryGetValue(conflict.Key, out var value)) throw new InvalidOperationException("Resolve " + conflict.Key);
                var template = conflict.Value.local ?? conflict.Value.external;
                choices[conflict.Key] = value == null ? null : new SettingsStoredValue(template.Owner, template.DefinitionVersion, value);
            }
            StageExternalMerge(_externalReview, choices); _externalReview = null;
            _requests.RemoveAll(request => request.Kind == FORGE_SETTINGS_REQUEST.EXTERNAL_CHANGE);
        }
        /// <summary>Applies registered migrations to a defensively copied document before preserving and replacing its stored bytes.</summary>
        /// <param name="loaded">The original decoded settings.</param>
        /// <param name="original">The exact previously read bytes for the recovery boundary.</param>
        /// <returns>The unchanged document or a validated migrated revision.</returns>
        private SettingsDocument Migrate(SettingsDocument loaded, byte[] original)
        {
            var candidate = loaded.Copy(); bool changed = false;
            foreach (var migration in _migrations)
                if (migration.Applies(candidate.Copy())) { candidate = migration.Convert(candidate.Copy()) ?? throw new InvalidDataException("Migration returned no document."); changed = true; }
            if (!changed) return loaded;
            if (candidate.GameId != loaded.GameId || candidate.Id != loaded.Id || candidate.IsPreset) throw new InvalidDataException("Migration cannot change game, document identity or kind.");
            ValidateStored(candidate); candidate.Revision = checked(loaded.Revision + 1); candidate.WriterSession = _writer;
            byte[] bytes = _codec.Encode(candidate);
            _store.Recover("CurrentSettings.xml", bytes, SettingsFileStore.Hash(original), content => _codec.Decode(content, _options.GameId));
            _acknowledgedHash = SettingsFileStore.Hash(bytes); return candidate;
        }
    }
}
