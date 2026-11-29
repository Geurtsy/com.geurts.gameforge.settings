// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    public sealed partial class SettingsService
    {
        private ISettingsFileStore _store;
        private SettingsXmlCodec _codec;
        private SettingsDocument _document;
        private string _acknowledgedHash;
        private string _reviewHash;
        private readonly Guid _writer = Guid.NewGuid();
        private bool _recoveryRequired;
        private string _candidateHash;
        private double _nextExternalRead;
        private int _externalReadFailures;
        internal bool HasPendingExternalCheck { get; private set; }
        /// <summary>Reports unavailable persistence while preserving this session's ability to apply settings.</summary>
        /// <param name="reason">The concrete storage condition reported to the player.</param>
        internal void ReportStorageUnavailable(string reason)
        { Request(FORGE_SETTINGS_REQUEST.ERROR, "Player settings storage is unavailable. Changes can run for this session but cannot be saved. " + reason); Notify(); }
        public bool TemporaryDefaults { get; private set; }
        public string StoragePath => _store?.Root ?? "Storage not configured";
        public bool ReadOnly => _store?.ReadOnly ?? false;

        /// <summary>Attaches an explicitly selected options store. The service owns and disposes it.</summary>
        /// <param name="store">Scoped file store owned by this service.</param>
        public void ConfigureStorage(ISettingsFileStore store)
        {
            CheckMutable(); if (_store != null) throw new InvalidOperationException("Storage is already configured.");
            _store = store ?? throw new ArgumentNullException(nameof(store)); _codec = new SettingsXmlCodec(_options.MaximumFileBytes);
        }
        /// <summary>Enables temporary recovery policy without deleting or rewriting saved choices.</summary>
        public void UseTemporaryDefaults() { CheckMutable(); TemporaryDefaults = true; Request(FORGE_SETTINGS_REQUEST.ERROR, "Safe start is active. Risky saved display values will not activate automatically. Saved options and presets remain intact until you review and Apply."); }
        /// <summary>Loads and validates persisted settings before activation, retaining damaged storage for explicit recovery.</summary>
        /// <param name="cancellation">The initialization operation's cancellation token.</param>
        /// <returns>The completed task for the synchronous load and adoption.</returns>
        private Task LoadAsync(CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            _document = new SettingsDocument { GameId = _options.GameId, WriterSession = _writer };
            if (_store == null) return Task.CompletedTask;
            try
            {
                byte[] bytes = _store.Read("CurrentSettings.xml"); _acknowledgedHash = SettingsFileStore.Hash(bytes);
                if (bytes == null) return Task.CompletedTask;
                var loaded = Migrate(_codec.Decode(bytes, _options.GameId), bytes); ValidateStored(loaded);
                _document = loaded;
                AdoptLoaded(loaded);
                if (_store.ReadOnly) Request(FORGE_SETTINGS_REQUEST.ERROR, "Settings are read-only: another game process or access policy owns this directory. Changes cannot be saved here.");
            }
            catch (Exception error)
            {
                _recoveryRequired = true; TemporaryDefaults = true;
                Request(FORGE_SETTINGS_REQUEST.RECOVERY, "Using temporary defaults. The original file is preserved. Restore a validated backup, reset, or repair the file and retry. " + error.Message);
            }
            return Task.CompletedTask;
        }
        /// <summary>Checks stored contracts and values against registered definitions and applicable whole-document rules.</summary>
        /// <param name="document">The decoded same-game settings document.</param>
        private void ValidateStored(SettingsDocument document)
        {
            var projected = _entries.ToDictionary(pair => pair.Key, pair => pair.Value.Definition.Default, StringComparer.Ordinal);
            foreach (var pair in document.Values)
            {
                if (!_entries.TryGetValue(pair.Key, out var entry)) continue;
                if (pair.Value.Owner != entry.Definition.Owner || pair.Value.Value.Codec != entry.Definition.Default.Codec || pair.Value.DefinitionVersion != entry.Definition.Version)
                    throw new InvalidDataException("Owner, type or definition version mismatch for " + pair.Key + "; an explicit migration is required.");
                var value = pair.Value.FollowsDefault ? entry.Definition.Default : pair.Value.Value;
                string error = entry.Definition.Validate(value); if (error != null) throw new InvalidDataException(error);
                projected[pair.Key] = value;
            }
            if (!document.IsPreset)
            {
                var failures = ValidateProjected(projected, false);
                if (failures.Count > 0) throw new InvalidDataException(string.Join("; ", failures.Select(conflict => conflict.Reason)));
            }
        }
        /// <summary>Updates committed and persisted facets from the validated file and defers actual effects.</summary>
        /// <param name="loaded">The accepted decoded document.</param>
        private void AdoptLoaded(SettingsDocument loaded)
        {
            foreach (var entry in _entries.Values)
            {
                bool overridden = loaded.Values.TryGetValue(entry.Definition.Id, out var stored) && !stored.FollowsDefault;
                entry.Committed = overridden ? stored.Value : entry.Definition.Default; entry.FollowsDefault = !overridden;
                entry.Persisted = entry.Committed; entry.PersistedDefault = entry.FollowsDefault; entry.Deferred = true;
            }
        }
        /// <summary>Saves only accepted values and preserves entries for absent providers.</summary>
        /// <param name="cancellation">The save operation's cancellation token.</param>
        /// <returns>Whether accepted values are durably saved or were already current.</returns>
        private Task<bool> SaveAcceptedAsync(CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            if (_store == null) { ReportStorageUnavailable("No options store is connected."); return Task.FromResult(false); }
            if (_recoveryRequired && (!_recoveryPrepared || HasPending)) { Request(FORGE_SETTINGS_REQUEST.RECOVERY, "Saving is blocked until the selected recovery has applied successfully. The original remains unchanged. Accepted runtime changes are not saved."); return Task.FromResult(false); }
            if (!_entries.Values.Any(entry => entry.Persisted == null || !entry.Persisted.Equals(entry.Committed) || entry.PersistedDefault != entry.FollowsDefault)) return Task.FromResult(true);
            try
            {
                var candidate = (_document ?? new SettingsDocument { GameId = _options.GameId }).Copy(); candidate.Revision = checked(candidate.Revision + 1); candidate.WriterSession = _writer;
                foreach (var entry in _entries.Values)
                {
                    // An absent provider's opaque stored entry must survive unrelated saves unchanged.
                    if (entry.Adapter == null) continue;
                    if (entry.FollowsDefault) candidate.Values.Remove(entry.Definition.Id);
                    else candidate.Values[entry.Definition.Id] = new SettingsStoredValue(entry.Definition.Owner, entry.Definition.Version, entry.Committed);
                }
                byte[] bytes = _codec.Encode(candidate);
                if (_recoveryPrepared) _store.Recover("CurrentSettings.xml", bytes, _acknowledgedHash, previous => _codec.Decode(previous, _options.GameId));
                else _store.Write("CurrentSettings.xml", bytes, _acknowledgedHash, previous => _codec.Decode(previous, _options.GameId));
                _document = candidate; _acknowledgedHash = SettingsFileStore.Hash(bytes);
                _recoveryPrepared = false; _recoveryRequired = false;
                _requests.RemoveAll(request => request.Kind == FORGE_SETTINGS_REQUEST.RECOVERY);
                foreach (var entry in _entries.Values.Where(entry => entry.Adapter != null)) { entry.Persisted = entry.Committed; entry.PersistedDefault = entry.FollowsDefault; }
                return Task.FromResult(true);
            }
            catch (Exception error)
            {
                Request(FORGE_SETTINGS_REQUEST.ERROR, DescribeSaveError(error));
                return Task.FromResult(false);
            }
        }
        /// <summary>Retries storage without replaying game effects; known disk drift still blocks replacement.</summary>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task<bool> RetrySaveAsync(CancellationToken cancellation = default)
        { CheckMutable(); IsBusy = true; Notify(); try { return await SaveAcceptedAsync(cancellation); } finally { IsBusy = false; if (!_disposed) Notify(); } }
        /// <summary>Explains why accepted runtime changes remain unsaved and adds available disk information when possible.</summary>
        /// <param name="error">The failed storage operation's error.</param>
        /// <returns>An actionable status for the player.</returns>
        private string DescribeSaveError(Exception error)
        {
            string space;
            try
            {
                var drive = new DriveInfo(Path.GetPathRoot(_store.Root));
                bool diskFull = (error.HResult & 0xffff) == 112 || (error.HResult & 0xffff) == 39;
                space = diskFull ? "Insufficient disk space was reported on " + drive.Name + ". Free space and retry." : "Available space: " + drive.AvailableFreeSpace + " bytes; this does not prove the cause of the failure.";
            }
            catch { space = "Available disk space could not be verified."; }
            return "Changes may be active but are not saved. " + error.Message + " " + space + " Retry after fixing the cause. If you restart, unsaved changes may be lost.";
        }
        /// <summary>Reads an external candidate for review; does not apply or acknowledge it for overwriting.</summary>
        /// <returns>The review external result described above.</returns>
        public SettingsMerge ReviewExternal()
        {
            CheckMutable(); if (_store == null) throw new InvalidOperationException("Storage is not configured.");
            byte[] bytes = _store.Read("CurrentSettings.xml"); _reviewHash = SettingsFileStore.Hash(bytes);
            var external = bytes == null ? new SettingsDocument { GameId = _options.GameId } : _codec.Decode(bytes, _options.GameId);
            ValidateStored(external);
            var local = (_document ?? new SettingsDocument { GameId = _options.GameId }).Copy();
            foreach (var entry in _entries.Values)
            {
                bool follows = entry.Pending == null ? entry.FollowsDefault : entry.PendingDefault;
                if (follows) local.Values.Remove(entry.Definition.Id);
                else local.Values[entry.Definition.Id] = new SettingsStoredValue(entry.Definition.Owner, entry.Definition.Version, entry.Pending ?? entry.Committed);
            }
            return new SettingsMerge(_document ?? new SettingsDocument { GameId = _options.GameId }, local, external, _reviewHash, Revision);
        }
        /// <summary>Accepts a reviewed three-way merge as pending only. Every differing overlap needs an explicit value or default marker.</summary>
        /// <param name="review">Previously captured revision-bound external review.</param>
        /// <param name="resolutions">Explicit choices for every overlapping external edit.</param>
        public void StageExternalMerge(SettingsMerge review, IReadOnlyDictionary<string, SettingsStoredValue> resolutions)
        {
            CheckMutable();
            if (review == null || review.Revision != Revision || review.Fingerprint != SettingsFileStore.Hash(_store.Read("CurrentSettings.xml"))) throw new InvalidOperationException("The review is stale. Review the latest local and external values.");
            var merged = review.Resolve(resolutions); ValidateStored(merged);
            // Acknowledgement permits a later explicit Apply to write this exact reviewed disk revision.
            _document = review.External.Copy(); _acknowledgedHash = review.Fingerprint;
            foreach (var pair in merged.Values.Where(pair => !_entries.ContainsKey(pair.Key))) _document.Values[pair.Key] = pair.Value;
            foreach (var entry in _entries.Values)
            {
                bool has = merged.Values.TryGetValue(entry.Definition.Id, out var stored) && !stored.FollowsDefault;
                var value = has ? stored.Value : entry.Definition.Default;
                entry.Pending = value.Equals(entry.Committed) && !has == entry.FollowsDefault ? null : value; entry.PendingDefault = !has;
                bool diskHas = review.External.Values.TryGetValue(entry.Definition.Id, out var disk) && !disk.FollowsDefault;
                entry.Persisted = diskHas ? disk.Value : entry.Definition.Default; entry.PersistedDefault = !diskHas;
            }
            Notify();
        }
        /// <summary>Detects byte drift for a Review/Later request, without silently importing external preferences.</summary>
        public void CheckExternalChanges()
        {
            CheckThread(); if (IsBusy || _store == null || _recoveryRequired) return;
            if (HasPendingExternalCheck && Now < _nextExternalRead) return;
            try
            {
                byte[] bytes = _store.Read("CurrentSettings.xml"); string hash = SettingsFileStore.Hash(bytes);
                if (hash == _acknowledgedHash || hash == _reviewHash) { HasPendingExternalCheck = false; _externalReadFailures = 0; return; }
                if (!HasPendingExternalCheck || hash != _candidateHash)
                { _candidateHash = hash; _externalReadFailures = 0; HasPendingExternalCheck = true; _nextExternalRead = Now + _options.FileQuietSeconds; return; }
                // Two equal fingerprints separated by a quiet interval avoid offering a partially written document.
                if (bytes != null) ValidateStored(_codec.Decode(bytes, _options.GameId));
                _reviewHash = hash; HasPendingExternalCheck = false; _externalReadFailures = 0;
                Request(FORGE_SETTINGS_REQUEST.EXTERNAL_CHANGE, "Settings changed outside the game. Review and merge them, or choose Later. They will not be overwritten before review."); Notify();
            }
            catch (Exception error)
            {
                HasPendingExternalCheck = ++_externalReadFailures < _options.FileReadAttempts; _nextExternalRead = Now + _options.FileQuietSeconds;
                if (!HasPendingExternalCheck) { Request(FORGE_SETTINGS_REQUEST.RECOVERY, "External settings remain unreadable after bounded retries. The original is unchanged and cannot be overwritten without review. Repair the file and retry. " + error.Message); Notify(); }
            }
        }
        /// <summary>Releases the options storage owned by the service.</summary>
        private void DisposeStorage() { _store?.Dispose(); _store = null; }
    }

    /// <summary>Pure three-way merge. A missing entry is an explicit return to Default, not no opinion.</summary>
    public sealed class SettingsMerge
    {
        private readonly SettingsDocument _merged;
        private readonly Dictionary<string, (SettingsStoredValue local, SettingsStoredValue external)> _conflicts = new Dictionary<string, (SettingsStoredValue, SettingsStoredValue)>();
        public SettingsDocument External { get; }
        public string Fingerprint { get; }
        public long Revision { get; }
        public IReadOnlyDictionary<string, (SettingsStoredValue local, SettingsStoredValue external)> Conflicts => _conflicts;
        /// <summary>Combines independent edits and records different overlapping edits without choosing a winner.</summary>
        /// <param name="ancestor">The acknowledged common document used as the three-way merge base.</param>
        /// <param name="local">Current local desired state including pending edits.</param>
        /// <param name="external">Detached document read from the external editor.</param>
        /// <param name="fingerprint">Fingerprint of the selected document version.</param>
        /// <param name="revision">Service revision associated with this operation.</param>
        public SettingsMerge(SettingsDocument ancestor, SettingsDocument local, SettingsDocument external, string fingerprint, long revision)
        {
            External = external.Copy(); _merged = external.Copy(); Fingerprint = fingerprint; Revision = revision;
            foreach (string id in ancestor.Values.Keys.Union(local.Values.Keys).Union(external.Values.Keys))
            {
                ancestor.Values.TryGetValue(id, out var baseline); local.Values.TryGetValue(id, out var ours); external.Values.TryGetValue(id, out var theirs);
                bool localChanged = !Equal(baseline, ours), externalChanged = !Equal(baseline, theirs);
                if (localChanged && externalChanged && !Equal(ours, theirs)) _conflicts.Add(id, (ours, theirs));
                else if (localChanged) Assign(_merged, id, ours);
            }
        }
        /// <summary>Creates a resolved candidate; null resolution means follow Default. Unresolved overlaps are rejected.</summary>
        /// <param name="resolutions">Explicit choices for every overlapping external edit.</param>
        /// <returns>The resolve result described above.</returns>
        public SettingsDocument Resolve(IReadOnlyDictionary<string, SettingsStoredValue> resolutions)
        {
            var result = _merged.Copy();
            foreach (string id in _conflicts.Keys)
            { if (resolutions == null || !resolutions.TryGetValue(id, out var value)) throw new InvalidOperationException("Resolve both values for " + id); Assign(result, id, value); }
            return result;
        }
        /// <summary>Compares two optional persisted values with their complete stored metadata.</summary>
        /// <param name="left">The first optional stored value.</param>
        /// <param name="right">The second optional stored value.</param>
        /// <returns>Whether both are absent or equal.</returns>
        private static bool Equal(SettingsStoredValue left, SettingsStoredValue right) => left == null ? right == null : left.Equals(right);
        /// <summary>Assigns a stored entry or removes it when selecting an absent value.</summary>
        /// <param name="document">The working document to update.</param>
        /// <param name="id">The setting identity being changed.</param>
        /// <param name="value">The selected stored value, when present.</param>
        private static void Assign(SettingsDocument document, string id, SettingsStoredValue value) { if (value == null) document.Values.Remove(id); else document.Values[id] = value; }
    }
}
