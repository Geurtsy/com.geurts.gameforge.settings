// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    public sealed partial class SettingsService : IForgeSettingsActivation
    {
        /// <summary>Exposes the coordinator's activation boundary through the neutral God capability.</summary>
        /// <param name="timing">The selected activation phase.</param>
        /// <param name="cancellation">The caller's cancellation token.</param>
        /// <returns>The task for activation of the selected settings.</returns>
        Task IForgeSettingsActivation.ActivateAsync(FORGE_SETTING_TIMING timing, CancellationToken cancellation)
        {
            if (timing != FORGE_SETTING_TIMING.NEXT_SCENE && timing != FORGE_SETTING_TIMING.NEXT_RUN) throw new ArgumentException("Game lifecycle hooks accept only next-scene or next-run success.");
            return ActivateAsync(timing, cancellation);
        }
        /// <summary>Initializes actual state and activates current defaults or accepted saved values at startup. Registration itself stays inert.</summary>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task InitializeAsync(CancellationToken cancellation = default)
        {
            CheckMutable();
            await LoadAsync(cancellation);
            var initialConflicts = ValidateProjected(_entries.ToDictionary(pair => pair.Key, pair => pair.Value.Committed, StringComparer.Ordinal), false);
            if (initialConflicts.Count > 0) throw new InvalidOperationException("Invalid initial configuration: " + string.Join("; ", initialConflicts.Select(conflict => conflict.Reason)));
            await ActivateAsync(FORGE_SETTING_TIMING.RESTART, cancellation, true);
        }

        /// <summary>Consumes an explicit successful owner boundary. Next-run values are never inferred from scene events.</summary>
        /// <param name="timing">Explicit activation boundary.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <param name="startup">Whether this call represents service initialization and may activate accepted startup values.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task ActivateAsync(FORGE_SETTING_TIMING timing, CancellationToken cancellation = default, bool startup = false)
        {
            CheckMutable(); IsBusy = true; Notify();
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token, cancellation))
            {
                _operation = linked;
                try
                {
                    foreach (var unit in Units())
                    {
                        foreach (var entry in unit) if (entry.Adapter != null && Availability(entry) == null) entry.Effective = SafeRead(entry);
                        if (!unit.Any(entry => entry.Deferred || startup)) continue;
                        if (!unit.All(entry => entry.Definition.Timing == timing || (startup && entry.Definition.Timing == FORGE_SETTING_TIMING.AFTER_APPLY))) continue;
                        if (unit.Any(entry => Availability(entry) != null)) continue;
                        // A fresh startup can activate previously confirmed display settings. Recovery/safe-start never does.
                        if (TemporaryDefaults && unit.Any(entry => entry.Definition.DisplayRisky)) continue;
                        var changes = unit.ToDictionary(entry => entry, entry => TemporaryDefaults && entry.Definition.Default.Codec == "InputBinding" ? entry.Definition.Default : entry.Committed);
                        var projected = _entries.ToDictionary(pair => pair.Key, pair => pair.Value.Committed, StringComparer.Ordinal);
                        foreach (var change in changes) projected[change.Key.Definition.Id] = change.Value;
                        string preflight = unit.Select(entry => entry.Adapter.Supports(entry.Definition.Timing) ? entry.Adapter.Preflight(entry.Definition, changes[entry], projected) : "Unsupported activation timing.").FirstOrDefault(reason => reason != null);
                        if (preflight != null) { foreach (var entry in unit) entry.Message = preflight; continue; }
                        string failure = await ExecuteUnit(unit, changes, linked.Token);
                        foreach (var entry in unit) { entry.Deferred = failure != null || !entry.Committed.Equals(entry.Effective); entry.Message = failure ?? (entry.Deferred ? "Safe start uses the authored recovery binding. Saved desired controls remain preserved until explicit Apply or Reset." : "Active"); }
                    }
                }
                finally { _operation = null; IsBusy = false; if (!_disposed) Notify(); }
            }
        }

        /// <summary>Prevalidates the whole proposal, applies ordered units, retains failures and saves accepted values only.</summary>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task<ForgeSettingsResult> ApplyAsync(CancellationToken cancellation = default)
        {
            CheckMutable();
            _requests.RemoveAll(request => request.Kind == FORGE_SETTINGS_REQUEST.CONFLICT || request.Kind == FORGE_SETTINGS_REQUEST.ERROR);
            var operationId = Guid.NewGuid();
            var outcomes = new Dictionary<string, string>(StringComparer.Ordinal);
            var conflicts = ValidateProjected(Projected(), true);
            if (conflicts.Count > 0)
            {
                Request(FORGE_SETTINGS_REQUEST.CONFLICT, string.Join("\n", conflicts.Select(c => c.Reason)), conflicts.SelectMany(c => c.Settings).Distinct()); Notify();
                return new ForgeSettingsResult(operationId, outcomes, conflicts, false);
            }
            if (!HasPending) return new ForgeSettingsResult(operationId, outcomes, conflicts, await RetrySaveAsync(cancellation));
            IsBusy = true; Notify();
            var failed = new HashSet<string>(StringComparer.Ordinal);
            bool saved = true;
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(_lifetime.Token, cancellation))
            {
                _operation = linked;
                try
                {
                    foreach (var unit in Units())
                    {
                        if (!unit.Any(entry => entry.Pending != null)) continue;
                        linked.Token.ThrowIfCancellationRequested();
                        var edited = unit.Where(entry => entry.Pending != null).ToArray();
                        var changes = unit.ToDictionary(entry => entry, entry => entry.Pending ?? entry.Committed);
                        string failure = null;
                        if (unit.Any(entry => entry.Definition.Dependencies.Any(failed.Contains))) failure = "Skipped: a prerequisite failed; edits remain pending.";
                        var projected = _entries.ToDictionary(pair => pair.Key, pair => pair.Value.Committed, StringComparer.Ordinal);
                        foreach (var change in changes) projected[change.Key.Definition.Id] = change.Value;
                        var remainingConflicts = ValidateProjected(projected, false);
                        if (remainingConflicts.Count > 0) failure = "Cannot retain this partial configuration: " + string.Join("; ", remainingConflicts.Select(c => c.Reason));
                        if (failure == null)
                        {
                            foreach (var entry in unit)
                            {
                                failure = Availability(entry) ?? (!entry.Adapter.Supports(entry.Definition.Timing) ? "Unsupported activation boundary." : entry.Adapter.Preflight(entry.Definition, changes[entry], projected));
                                if (failure != null) break;
                            }
                        }
                        bool risky = unit.Any(entry => entry.Definition.DisplayRisky);
                        if (failure == null && risky && (_presenter == null || !_presenter.Ready)) failure = "A ready Settings presenter is required before changing the display.";
                        if (failure == null && unit[0].Definition.Timing != FORGE_SETTING_TIMING.AFTER_APPLY)
                        {
                            if (risky) failure = "Risky display settings must activate after Apply with confirmation.";
                            else foreach (var entry in edited) { Commit(entry); entry.Deferred = true; outcomes[entry.Definition.Id] = "Saved desired value; waiting for " + entry.Definition.Timing; }
                        }
                        else if (failure == null)
                        {
                            using (var trial = risky ? BeginTrial(unit) : null)
                            {
                            var captured = unit.ToDictionary(entry => entry, SafeRead);
                            var restorationOwners = unit.ToDictionary(entry => entry, entry => entry.Adapter);
                            failure = await ExecuteUnit(unit, changes, linked.Token);
                            if (failure == null && risky)
                            {
                                // Save earlier independent successes, excluding this still-uncommitted display candidate.
                                saved &= await SaveAcceptedAsync(linked.Token);
                                bool keep = await ConfirmDisplayAsync(unit, linked.Token);
                                if (!keep) failure = "Display change reverted; the proposal remains pending.";
                                else if (unit.Any(entry => Availability(entry) != null || !changes[entry].Equals(SafeRead(entry)))) failure = "Display support or readback changed before confirmation.";
                                if (failure != null)
                                {
                                    string restoration = await RestoreUnit(unit, captured, restorationOwners);
                                    if (restoration != null) failure += " Recovery incomplete: " + restoration;
                                }
                            }
                            if (failure == null) foreach (var entry in edited) { Commit(entry); entry.Deferred = false; outcomes[entry.Definition.Id] = "Applied"; }
                            }
                        }
                        if (failure != null)
                        {
                            foreach (var entry in edited) { entry.Message = failure; outcomes[entry.Definition.Id] = failure; failed.Add(entry.Definition.Id); }
                        }
                    }
                    saved &= await SaveAcceptedAsync(linked.Token);
                    if (failed.Count > 0) Request(FORGE_SETTINGS_REQUEST.ERROR, "Some changes failed. Successful independent changes remain accepted. " + (saved ? "Accepted changes are saved." : "Some accepted changes are not saved; restarting may lose them.") + "\n" + string.Join("\n", outcomes.Select(pair => pair.Key + ": " + pair.Value)), failed);
                    return new ForgeSettingsResult(operationId, outcomes, conflicts, saved, failed.Count == 0 ? "" : "Failed edits remain pending.");
                }
                catch (OperationCanceledException)
                {
                    if (!_disposed) Request(FORGE_SETTINGS_REQUEST.ERROR, "Operation cancelled. Inspect active and saved states before restarting; unapplied edits remain pending.");
                    return new ForgeSettingsResult(operationId, outcomes, conflicts, false, "Operation cancelled.");
                }
                catch (Exception error)
                {
                    bool acceptedSaved = !_disposed && await SaveAcceptedAsync(CancellationToken.None);
                    if (!_disposed) Request(FORGE_SETTINGS_REQUEST.ERROR, "An owner operation failed: " + error.Message + (acceptedSaved ? " Earlier accepted changes are saved." : " Accepted changes may not be saved."));
                    return new ForgeSettingsResult(operationId, outcomes, conflicts, acceptedSaved, error.Message);
                }
                finally { _operation = null; IsBusy = false; if (!_disposed) Notify(); }
            }
        }
        /// <summary>Promotes one accepted proposal and its default provenance to committed state.</summary>
        /// <param name="entry">The setting whose staged value was accepted.</param>
        private static void Commit(Entry entry)
        { entry.Committed = entry.Pending; entry.FollowsDefault = entry.PendingDefault; entry.Pending = null; entry.Message = ""; }
        /// <summary>Reads the owner's effective value when the adapter is available and reading succeeds.</summary>
        /// <param name="entry">The registered setting to observe.</param>
        /// <returns>The observed value or null when unavailable.</returns>
        private static ForgeSettingValue SafeRead(Entry entry)
        { try { return entry.Adapter?.Read(); } catch { return null; } }
        /// <summary>Acquires trial leases from distinct adapters and releases any partial acquisition on failure.</summary>
        /// <param name="unit">The entries affected by the trial.</param>
        /// <returns>A token that releases the acquired leases in reverse order.</returns>
        private static IDisposable BeginTrial(Entry[] unit)
        {
            var leases = new List<IDisposable>();
            try { foreach (var adapter in unit.Select(entry => entry.Adapter).OfType<IForgeSettingTrial>().Distinct()) leases.Add(adapter.BeginTrial()); }
            catch { foreach (var lease in leases.AsEnumerable().Reverse()) lease?.Dispose(); throw; }
            return new Release(() => { foreach (var lease in leases.AsEnumerable().Reverse()) lease?.Dispose(); });
        }

        /// <summary>Applies one transaction unit and verifies readback, restoring previous effective values after a failure.</summary>
        /// <param name="unit">The ordered set of settings in the transaction.</param>
        /// <param name="changes">The requested values keyed by transaction entry.</param>
        /// <param name="cancellation">The owning operation's cancellation token.</param>
        /// <returns>A failure and recovery result, or null after successful application.</returns>
        private async Task<string> ExecuteUnit(Entry[] unit, Dictionary<Entry, ForgeSettingValue> changes, CancellationToken cancellation)
        {
            if (unit.Any(entry => entry.Adapter is IForgeSettingGroupMember)) return await ExecuteCoherentGroup(unit, changes, cancellation);
            var captured = unit.ToDictionary(entry => entry, SafeRead);
            var restorationOwners = unit.ToDictionary(entry => entry, entry => entry.Adapter);
            var touched = new List<Entry>();
            try
            {
                foreach (var entry in unit)
                {
                    cancellation.ThrowIfCancellationRequested();
                    if (entry.Adapter == null) throw new InvalidOperationException("Provider disappeared.");
                    if ((unit.Length > 1 || entry.Definition.DisplayRisky) && (captured[entry] == null || !entry.Adapter.CanRestore)) throw new InvalidOperationException("Actual restoration state is unavailable.");
                    if (!changes[entry].Equals(captured[entry]))
                    {
                        touched.Add(entry);
                        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
                        {
                            var adapter = entry.Adapter; Task effect = adapter.ApplyAsync(changes[entry], timeout.Token);
                            Task deadline = Task.Delay(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds), cancellation);
                            if (await Task.WhenAny(effect, deadline) != effect)
                            {
                                timeout.Cancel(); entry.OperationUncertain = true; entry.Effective = null;
                                ObserveLateEffect(entry, adapter, effect, captured[entry]);
                                throw new TimeoutException("The owner did not complete within the operation deadline. Its setting is blocked until the late operation stops and restoration succeeds.");
                            }
                            await effect; cancellation.ThrowIfCancellationRequested();
                        }
                    }
                    entry.Effective = SafeRead(entry);
                    if (!changes[entry].Equals(entry.Effective)) throw new InvalidOperationException("Requested and observed values differ for " + entry.Definition.Label + ".");
                }
                return null;
            }
            catch (Exception error)
            {
                string restore = await RestoreUnit(touched.ToArray(), captured, restorationOwners);
                return error.Message + (restore == null ? " Previous effective values restored." : " Recovery incomplete: " + restore + ". Restart or safe start may be required; unsaved changes can be lost.");
            }
        }
        /// <summary>Restores touched entries in reverse order and verifies the recovered owner values.</summary>
        /// <param name="unit">The settings to restore.</param>
        /// <param name="captured">The previously observed values.</param>
        /// <param name="restorationOwners">The original adapters, when already captured.</param>
        /// <returns>The restoration errors, or null when restoration was verified.</returns>
        private async Task<string> RestoreUnit(Entry[] unit, Dictionary<Entry, ForgeSettingValue> captured, Dictionary<Entry, IForgeSettingAdapter> restorationOwners = null)
        {
            if (unit.Length > 0 && unit.Any(entry => (restorationOwners != null ? restorationOwners[entry] : entry.Adapter) is IForgeSettingGroupMember))
                return await RestoreCoherentGroup(unit, captured, restorationOwners);
            var errors = new List<string>();
            foreach (var entry in unit.Reverse())
            {
                var owner = restorationOwners != null ? restorationOwners[entry] : entry.Adapter;
                try
                {
                    if (entry.OperationUncertain) throw new InvalidOperationException("An unfinished owner operation prevents safe restoration.");
                    if (owner == null || !owner.CanRestore || captured[entry] == null) throw new InvalidOperationException("Restoration is unavailable.");
                    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds)))
                    {
                        Task restore = owner.RestoreAsync(captured[entry], timeout.Token);
                        if (await Task.WhenAny(restore, Task.Delay(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds))) != restore)
                        { timeout.Cancel(); entry.OperationUncertain = true; ObserveLateRestore(entry, restore, captured[entry]); throw new TimeoutException("Restoration has not completed; this setting remains blocked."); }
                        await restore;
                    }
                    entry.Effective = owner.Read();
                    if (!captured[entry].Equals(entry.Effective)) throw new InvalidOperationException("Restoration readback differs.");
                }
                catch (Exception error) { entry.Effective = SafeRead(entry); errors.Add(entry.Definition.Id + ": " + error.Message); }
            }
            return errors.Count == 0 ? null : string.Join("; ", errors);
        }
        /// <summary>Observes a timed-out effect and attempts restoration after its owner finishes mutating.</summary>
        /// <param name="entry">The setting blocked by the unresolved effect.</param>
        /// <param name="adapter">The exact owner that started the effect.</param>
        /// <param name="effect">The task still executing on the owner.</param>
        /// <param name="captured">The previous effective value.</param>
        private async void ObserveLateEffect(Entry entry, IForgeSettingAdapter adapter, Task effect, ForgeSettingValue captured)
        {
            try
            {
                try { await effect; } catch (Exception) { /* Completion, including cancellation, ends the owner's mutation window. */ }
                if (_disposed || entry.Adapter != adapter || captured == null || !adapter.CanRestore) return;
                using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds)))
                {
                    Task restore = adapter.RestoreAsync(captured, timeout.Token);
                    if (await Task.WhenAny(restore, Task.Delay(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds))) != restore) { ObserveLateRestore(entry, restore, captured); return; }
                    await restore;
                }
                if (_disposed || entry.Adapter != adapter) return;
                entry.Effective = SafeRead(entry); entry.OperationUncertain = !captured.Equals(entry.Effective);
                entry.Message = entry.OperationUncertain ? "Late operation ended, but restoration could not be verified. Restart may be required." : "Late operation ended and the previous value was restored. The proposal remains pending."; Notify();
            }
            catch (Exception error) { if (!_disposed) { entry.Message = "Late recovery failed: " + error.Message; Notify(); } }
        }
        /// <summary>Observes a timed-out restoration and checks its readback before unblocking the setting.</summary>
        /// <param name="entry">The setting blocked by the unresolved restoration.</param>
        /// <param name="restore">The task still restoring the previous state.</param>
        /// <param name="captured">The expected restored value.</param>
        private async void ObserveLateRestore(Entry entry, Task restore, ForgeSettingValue captured)
        {
            try
            {
                await restore; if (_disposed) return; entry.Effective = SafeRead(entry);
                entry.OperationUncertain = !captured.Equals(entry.Effective);
                entry.Message = entry.OperationUncertain ? "Late restoration readback differs; restart may be required." : "Late restoration completed. The proposal remains pending."; Notify();
            }
            catch (Exception error) { if (!_disposed) { entry.Message = "Late restoration failed: " + error.Message; Notify(); } }
        }
        /// <summary>Requests display confirmation and defaults to reversion when approval is absent or expired.</summary>
        /// <param name="unit">The display settings affected by the trial.</param>
        /// <param name="cancellation">The owning operation's cancellation token.</param>
        /// <returns>Whether the presenter explicitly kept the trial within its deadline.</returns>
        private async Task<bool> ConfirmDisplayAsync(Entry[] unit, CancellationToken cancellation)
        {
            var presenter = _presenter;
            if (presenter == null || !presenter.Ready) return false;
            double deadline = Now + _options.DisplayConfirmationSeconds;
            var request = new ForgeSettingsRequest(FORGE_SETTINGS_REQUEST.DISPLAY_CONFIRMATION, Revision, "Keep these display changes? Revert restores the previous working display.", unit.Select(e => e.Definition.Id), deadline);
            _requests.Insert(0, request);
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _presentation.Token))
            {
                try
                {
                    Task<FORGE_SETTINGS_CHOICE> answer = presenter.PresentAsync(request, linked.Token);
                    while (!answer.IsCompleted && Now < deadline && presenter.Ready && !linked.IsCancellationRequested)
                        await Task.WhenAny(answer, Task.Delay(40));
                    if (Now >= deadline || !presenter.Ready || linked.IsCancellationRequested) return false;
                    return await answer == FORGE_SETTINGS_CHOICE.KEEP;
                }
                catch (Exception error) { ForgeLog.Warning("Display confirmation cancelled: " + error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Settings"); return false; }
                finally { linked.Cancel(); _requests.Remove(request); }
            }
        }

        // Stable topological ordering applies dependencies before consumers; groups are disjoint and share one timing.
        /// <summary>Builds deterministic dependency order for independent settings and coherent groups.</summary>
        /// <returns>The dependency-ordered units with compatible activation timings.</returns>
        private List<Entry[]> Units()
        {
            var grouped = _entries.Values.GroupBy(entry => entry.Definition.Group.Length == 0 ? "setting:" + entry.Definition.Id : "group:" + entry.Definition.Group)
                .ToDictionary(group => group.Key, group => group.OrderBy(entry => entry.Definition.Id, StringComparer.Ordinal).ToArray(), StringComparer.Ordinal);
            var membership = grouped.SelectMany(pair => pair.Value.Select(entry => (entry.Definition.Id, pair.Key))).ToDictionary(pair => pair.Id, pair => pair.Key);
            var result = new List<Entry[]>(); var visiting = new HashSet<string>(); var done = new HashSet<string>();
            Action<string> visit = null;
            visit = key =>
            {
                if (done.Contains(key)) return;
                if (!visiting.Add(key)) throw new InvalidOperationException("Setting dependencies contain a cycle; use an explicit coherent linked group.");
                var unit = grouped[key];
                if (unit.Select(entry => entry.Definition.Timing).Distinct().Count() != 1) throw new InvalidOperationException("Linked groups cannot mix activation timings.");
                var coordinators = unit.Select(entry => entry.Adapter).OfType<IForgeSettingGroupMember>().Select(member => member.Coordinator).Distinct().ToArray();
                if (coordinators.Length > 0 && (coordinators.Length != 1 || unit.Any(entry => !(entry.Adapter is IForgeSettingGroupMember)))) throw new InvalidOperationException("A coordinated group requires all members from the same coordinator.");
                foreach (var entry in unit)
                    foreach (string dependency in entry.Definition.Dependencies)
                    { if (!membership.TryGetValue(dependency, out string dependencyGroup)) throw new InvalidOperationException("Missing dependency: " + dependency); if (dependencyGroup != key) visit(dependencyGroup); }
                visiting.Remove(key); done.Add(key); result.Add(unit);
            };
            foreach (string key in grouped.Keys.OrderBy(key => grouped[key].Any(entry => entry.Definition.DisplayRisky)).ThenBy(key => key, StringComparer.Ordinal)) visit(key);
            return result;
        }
    }
}
