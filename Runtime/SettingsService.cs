// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    /// <summary>Main-thread settings coordinator. Registration and staging have no game or filesystem effects.</summary>
    public sealed partial class SettingsService : IForgeSettingsService, IForgeSettingsProviderRegistry, IDisposable
    {
        private readonly Dictionary<string, Entry> _entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        private Entry[] _snapshotOrder;
        private readonly HashSet<string> _owners = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<ForgeSettingsRequest> _requests = new List<ForgeSettingsRequest>();
        private readonly List<ISettingsRule> _rules = new List<ISettingsRule>();
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private readonly Func<double> _clock;
        private readonly int _thread = Thread.CurrentThread.ManagedThreadId;
        private IForgeSettingsPresenter _presenter;
        private CancellationTokenSource _presentation;
        private CancellationTokenSource _operation;
        private bool _disposed;
        private readonly SettingsOptions _options;
        internal bool HasNewProviders { get; private set; }
        public bool IsBusy { get; private set; }
        public bool HasPending => _entries.Values.Any(entry => entry.Pending != null);
        public long Revision { get; private set; }
        public double Now => _clock();
        public event Action Changed;
        public IReadOnlyList<ForgeSettingsRequest> Requests => _requests.AsReadOnly();

        /// <summary>Creates an inert coordinator. Explicit initialization performs reads and startup activation later.</summary>
        /// <param name="options">Validated coordinator policies, copied on construction.</param>
        /// <param name="clock">Optional unscaled monotonic clock for deterministic tests.</param>
        public SettingsService(SettingsOptions options = null, Func<double> clock = null)
        {
            _options = (options ?? new SettingsOptions()).Copy(); _options.Validate();
            var watch = Stopwatch.StartNew(); _clock = clock ?? (() => watch.Elapsed.TotalSeconds);
            ForgeLog.RegisterTopics("Settings");
        }

        /// <summary>Atomically registers unique owner-qualified definitions without reading or applying adapters.</summary>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        public void Declare(IEnumerable<ForgeSettingDescriptor> definitions)
        {
            CheckMutable(); var pending = definitions.ToArray();
            if (pending.Any(definition => definition == null) || pending.Select(definition => definition.Id).Distinct(StringComparer.Ordinal).Count() != pending.Length)
                throw new ArgumentException("Catalogue definitions must have distinct identities.");
            foreach (var definition in pending)
                if (_entries.ContainsKey(definition.Id)) throw new ArgumentException("Definition already declared: " + definition.Id);
            _snapshotOrder = null;
            foreach (var definition in pending)
            {
                var entry = new Entry(new ForgeSettingRegistration(definition, new SettingsValueAdapter(() => null, _ => { })));
                entry.Adapter = null; entry.Message = "The configured owner provider is not connected."; _entries.Add(definition.Id, entry);
            }
            Notify();
        }

        /// <summary>Atomically registers unique owner-qualified definitions without reading or applying adapters.</summary>
        /// <param name="provider">Provider to connect without requiring the optional service.</param>
        /// <returns>An owned token that removes only this registration when disposed.</returns>
        public IDisposable Register(IForgeSettingsProvider provider)
        {
            CheckThread();
            if (provider == null || !ForgeSettingDescriptor.ValidId(provider.Owner)) throw new ArgumentException("A stable provider owner is required.");
            if (_owners.Contains(provider.Owner)) throw new ArgumentException("Provider already registered: " + provider.Owner);
            var registrations = provider.Settings?.ToArray() ?? throw new ArgumentException("Provider registrations are required.");
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in registrations)
            {
                if (item == null || item.Definition.Owner != provider.Owner || !ids.Add(item.Definition.Id)) throw new ArgumentException("Ambiguous provider setting identity.");
                if (_entries.TryGetValue(item.Definition.Id, out var existing) && (existing.Adapter != null || existing.Definition.Owner != provider.Owner))
                    throw new ArgumentException("Setting identity already owned: " + item.Definition.Id);
                if (existing != null && (existing.Definition.Default.Type != item.Definition.Default.Type || existing.Definition.Default.Codec != item.Definition.Default.Codec))
                    throw new ArgumentException("A definition migration is required for " + item.Definition.Id);
                if (_document != null && _document.Values.TryGetValue(item.Definition.Id, out var stored)
                    && (stored.Owner != item.Definition.Owner || stored.DefinitionVersion != item.Definition.Version || item.Definition.Validate(stored.Value) != null))
                    throw new ArgumentException("A saved-value migration is required before connecting " + item.Definition.Id);
            }
            _snapshotOrder = null;
            _owners.Add(provider.Owner);
            foreach (var item in registrations)
            {
                if (!_entries.TryGetValue(item.Definition.Id, out var entry))
                {
                    entry = new Entry(item); _entries.Add(item.Definition.Id, entry);
                    if (_document != null)
                    {
                        bool overridden = _document.Values.TryGetValue(item.Definition.Id, out var stored) && !stored.FollowsDefault;
                        entry.Committed = overridden ? stored.Value : item.Definition.Default; entry.FollowsDefault = !overridden;
                        entry.Persisted = entry.Committed; entry.PersistedDefault = entry.FollowsDefault; entry.Deferred = true;
                    }
                }
                else
                {
                    entry.Definition = item.Definition; entry.Adapter = item.Adapter;
                    if (entry.FollowsDefault) entry.Committed = item.Definition.Default;
                    entry.Deferred = true;
                    entry.Message = "Provider reconnected; initialize or Apply to activate accepted values.";
                }
            }
            if (_document != null) HasNewProviders = true;
            Notify();
            return new Release(() =>
            {
                if (_disposed) return;
                CheckThread();
                _owners.Remove(provider.Owner);
                foreach (var item in registrations)
                {
                    var entry = _entries[item.Definition.Id]; entry.Adapter = null; entry.Effective = null;
                    entry.Message = "Provider stopped: " + provider.Owner + ". Stored values are retained.";
                }
                _operation?.Cancel(); Notify();
            });
        }

        /// <summary>Refreshes same-contract authored metadata without applying effects or discarding player overrides and drafts.</summary>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        public void RefreshDefinitions(IEnumerable<ForgeSettingDescriptor> definitions)
        {
            CheckMutable(); var updates = definitions.ToArray();
            foreach (var definition in updates)
            {
                if (!_entries.TryGetValue(definition.Id, out var entry)) throw new ArgumentException("Unknown definition: " + definition.Id);
                if (entry.Definition.Owner != definition.Owner || entry.Definition.Default.Codec != definition.Default.Codec || entry.Definition.Version != definition.Version || entry.Definition.Timing != definition.Timing || entry.Definition.Group != definition.Group)
                    throw new InvalidOperationException("Owner, type, version, timing or group changes require an explicit provider restart/migration: " + definition.Id);
            }
            _snapshotOrder = null;
            foreach (var definition in updates)
            {
                var entry = _entries[definition.Id]; entry.Definition = definition;
                if (entry.FollowsDefault && !entry.Committed.Equals(definition.Default) && entry.Pending == null) { entry.Pending = definition.Default; entry.PendingDefault = true; }
                if (entry.PendingDefault && entry.Pending != null) entry.Pending = definition.Default;
                entry.Message = definition.Validate(entry.Pending ?? entry.Committed) ?? "Authoring metadata refreshed. Changed defaults are staged for explicit Apply; overrides remain unchanged.";
            }
            Notify();
        }

        /// <summary>Registers a shared validation rule; disposal removes only this rule.</summary>
        /// <param name="rule">Pure validation rule to register.</param>
        /// <returns>An owned token that removes only this registration when disposed.</returns>
        public IDisposable RegisterRule(ISettingsRule rule)
        { CheckMutable(); if (rule == null) throw new ArgumentNullException(nameof(rule)); _rules.Add(rule); Notify(); return new Release(() => { _rules.Remove(rule); if (!_disposed) Notify(); }); }

        /// <summary>Reports the coordinator state without consulting individual adapters.</summary>
        /// <returns>The registered definition count, pending status and current operation state.</returns>
        internal string ReadInspectionSummary()
        {
            CheckThread();
            return "Definitions: " + _entries.Count + "; Pending: " + HasPending + "; Busy: " + IsBusy;
        }

        /// <summary>Returns an ordered read-only snapshot using one current availability check per setting.</summary>
        /// <returns>Captured draft, accepted, effective and persisted facets, including unavailable settings.</returns>
        public IReadOnlyList<ForgeSettingState> Snapshot()
        {
            CheckThread();
            // Only definition and membership changes affect row order. Sample values and availability on every read.
            var entries = _snapshotOrder ??= _entries.Values.OrderBy(entry => entry.Definition.Category, StringComparer.Ordinal)
                .ThenBy(entry => entry.Definition.Order).ThenBy(entry => entry.Definition.Id, StringComparer.Ordinal).ToArray();
            var snapshot = new ForgeSettingState[entries.Length];
            for (int index = 0; index < entries.Length; index++)
            {
                var entry = entries[index];
                // The availability flag and message describe the same observation.
                string unavailable = Availability(entry);
                snapshot[index] = new ForgeSettingState(entry.Definition, entry.Committed, entry.Effective, entry.Pending, entry.Persisted,
                    entry.FollowsDefault, entry.PendingDefault, entry.PersistedDefault, unavailable == null, entry.Deferred,
                    unavailable ?? entry.Message, Revision);
            }
            return Array.AsReadOnly(snapshot);
        }

        /// <summary>Stages a locally valid edit. Cross-setting conflicts remain editable until Apply.</summary>
        /// <param name="id">Stable owner-qualified identity.</param>
        /// <param name="value">Typed candidate value.</param>
        /// <returns>The stage result described above.</returns>
        public string Stage(string id, ForgeSettingValue value) => StageCore(id, value, false);
        /// <summary>Stages a default-following marker even when the current number equals Default.</summary>
        /// <param name="id">Stable owner-qualified identity.</param>
        /// <returns>The reset result described above.</returns>
        public string Reset(string id)
        { CheckMutable(); return _entries.TryGetValue(id, out var entry) ? StageCore(id, entry.Definition.Default, true) : "Unknown setting: " + id; }
        /// <summary>Validates and stages one proposal while tracking default provenance separately from its value.</summary>
        /// <param name="id">The stable setting identity.</param>
        /// <param name="value">The proposed typed value.</param>
        /// <param name="followsDefault">Whether the proposal follows the authored default.</param>
        /// <returns>The rejection reason, or null after staging.</returns>
        private string StageCore(string id, ForgeSettingValue value, bool followsDefault)
        {
            CheckMutable();
            if (!_entries.TryGetValue(id, out var entry)) return "Unknown setting: " + id;
            string error = entry.Definition.Validate(value); if (error != null) return error;
            if (value.Equals(entry.Committed) && followsDefault == entry.FollowsDefault) entry.Pending = null;
            else { entry.Pending = value; entry.PendingDefault = followsDefault; }
            entry.Message = ""; Notify(); return null;
        }
        /// <summary>Clears unapplied edits without changing effects, files or accepted deferred choices.</summary>
        public void Cancel()
        { CheckMutable(); foreach (var entry in _entries.Values) { entry.Pending = null; entry.Message = ""; } _recoveryPrepared = false; Notify(); }
        /// <summary>Validates the entire projected state with the same rule engine used for Apply.</summary>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public IReadOnlyList<ForgeSettingsConflict> Validate()
        { CheckThread(); return ValidateProjected(Projected(), true).AsReadOnly(); }

        /// <summary>Builds complete projected values from committed settings and current draft proposals.</summary>
        /// <returns>The projected value for each registered identity.</returns>
        private Dictionary<string, ForgeSettingValue> Projected() => _entries.ToDictionary(pair => pair.Key, pair => pair.Value.Pending ?? pair.Value.Committed, StringComparer.Ordinal);
        /// <summary>Validates the projected configuration and optionally checks owner readiness for staged changes.</summary>
        /// <param name="projected">The complete proposed settings.</param>
        /// <param name="preflight">Whether to check active adapter requirements and candidate application support.</param>
        /// <returns>The actionable conflicts across definitions, owners and rules.</returns>
        private List<ForgeSettingsConflict> ValidateProjected(IReadOnlyDictionary<string, ForgeSettingValue> projected, bool preflight)
        {
            var conflicts = new List<ForgeSettingsConflict>();
            foreach (var entry in _entries.Values)
            {
                var definition = entry.Definition;
                string error = definition.Validate(projected[definition.Id]);
                if (error != null) conflicts.Add(new ForgeSettingsConflict(new[] { definition.Id }, error));
                foreach (string dependency in definition.Dependencies)
                    if (!_entries.ContainsKey(dependency)) conflicts.Add(new ForgeSettingsConflict(new[] { definition.Id, dependency }, "Missing dependency: " + dependency));
                if (preflight && entry.Pending != null)
                {
                    error = Availability(entry);
                    if (error == null && !entry.Adapter.Supports(definition.Timing)) error = "Adapter does not support " + definition.Timing;
                    if (error == null && (definition.Group.Length > 0 || definition.DisplayRisky) && !entry.Adapter.CanRestore) error = "Linked or risky settings require verified restoration.";
                    if (error == null) try { error = entry.Adapter.Preflight(definition, projected[definition.Id], projected); } catch (Exception exception) { error = exception.Message; }
                    if (error != null) conflicts.Add(new ForgeSettingsConflict(new[] { definition.Id }, error));
                }
            }
            foreach (var rule in _rules)
            {
                try
                {
                    if (rule is ISettingsConflictCollection collection) conflicts.AddRange(collection.ValidateAll(projected));
                    else { var conflict = rule.Validate(projected); if (conflict != null) conflicts.Add(conflict); }
                }
                catch (Exception error) { conflicts.Add(new ForgeSettingsConflict(rule.Settings, "Validator failed: " + error.Message)); }
            }
            try { Units(); } catch (Exception error) { conflicts.Add(new ForgeSettingsConflict(_entries.Keys, error.Message)); }
            return conflicts;
        }
        /// <summary>Observes current owner capability and converts unresolved operations or callback failures to availability reasons.</summary>
        /// <param name="entry">The registered setting whose readiness is being checked.</param>
        /// <returns>A concrete reason when unavailable, otherwise null.</returns>
        private static string Availability(Entry entry)
        {
            if (entry.OperationUncertain) return "The previous owner operation has not stopped. Further changes are blocked until recovery or restart.";
            if (entry.Adapter == null) return "Provider stopped: " + entry.Definition.Owner;
            try { return entry.Adapter.UnavailableReason(entry.Definition); } catch (Exception error) { return "Capability check failed: " + error.Message; }
        }
        /// <summary>Rejects access from outside the owning Unity thread or after disposal.</summary>
        private void CheckThread()
        {
            if (Thread.CurrentThread.ManagedThreadId != _thread) throw new InvalidOperationException("Use the owning Unity main thread.");
            if (_disposed) throw new ObjectDisposedException(nameof(SettingsService));
        }
        /// <summary>Requires a live coordinator without a conflicting busy operation before mutation.</summary>
        private void CheckMutable() { CheckThread(); if (IsBusy) throw new InvalidOperationException("Settings operation is in progress."); }
        /// <summary>Activates accepted values for newly registered providers through the ordinary application boundary.</summary>
        /// <param name="cancellation">The host's lifetime cancellation token.</param>
        /// <returns>The activation task for newly connected providers.</returns>
        internal Task ActivateNewProvidersAsync(CancellationToken cancellation)
        { HasNewProviders = false; return ActivateAsync(FORGE_SETTING_TIMING.AFTER_APPLY, cancellation); }
        /// <summary>Advances the revision and notifies each current observer independently.</summary>
        private void Notify()
        {
            Revision++;
            if (Changed == null) return;
            foreach (Action callback in Changed.GetInvocationList())
                try { callback(); } catch (Exception error) { ForgeLog.Warning("Settings observer failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Settings"); }
        }
        /// <summary>Owns a single compatible presenter; release cancels display confirmation conservatively.</summary>
        /// <param name="presenter">Optional caller-owned presentation capability.</param>
        /// <returns>An owned token that removes only this registration when disposed.</returns>
        public IDisposable AttachPresenter(IForgeSettingsPresenter presenter)
        {
            CheckThread(); if (presenter == null) throw new ArgumentNullException(nameof(presenter));
            if (_presenter != null) throw new InvalidOperationException("A settings presenter is already attached.");
            _presenter = presenter; _presentation = new CancellationTokenSource();
            return new Release(() => { if (_presenter != presenter) return; _presentation.Cancel(); _presenter = null; });
        }
        /// <summary>Publishes the latest request of its kind against the current Settings revision.</summary>
        /// <param name="kind">The owner request category.</param>
        /// <param name="message">The action or outcome reported to the player.</param>
        /// <param name="ids">The optional affected setting identities.</param>
        private void Request(FORGE_SETTINGS_REQUEST kind, string message, IEnumerable<string> ids = null)
        {
            _requests.RemoveAll(request => request.Kind == kind);
            _requests.Add(new ForgeSettingsRequest(kind, Revision, message, ids));
        }
        /// <summary>Acknowledges only the named request. This grants no file replacement or Apply permission.</summary>
        /// <param name="id">Stable owner-qualified identity.</param>
        public void DismissRequest(Guid id) { CheckThread(); _requests.RemoveAll(request => request.Id == id); Notify(); }
        /// <summary>Cancels owned operations and subscriptions; accepted ordinary effects remain in place.</summary>
        public void Dispose()
        {
            if (_disposed) return;
            CheckThread(); _disposed = true; _lifetime.Cancel(); _presentation?.Cancel();
            _presenter = null; Changed = null; _owners.Clear(); _snapshotOrder = null;
            DisposeStorage();
        }
        /// <summary>Retains a registered setting's authored definition, current owner and transactional facets.</summary>
        private sealed class Entry
        {
            internal ForgeSettingDescriptor Definition;
            internal IForgeSettingAdapter Adapter;
            internal ForgeSettingValue Committed, Effective, Pending, Persisted;
            internal bool FollowsDefault = true, PendingDefault, PersistedDefault = true, Deferred;
            internal bool OperationUncertain;
            internal string Message = "Not initialized; effects have not been read or applied.";
            /// <summary>Initializes committed and persisted state from the definition's authored default.</summary>
            /// <param name="registration">The immutable definition and its adapter.</param>
            internal Entry(ForgeSettingRegistration registration)
            { Definition = registration.Definition; Adapter = registration.Adapter; Committed = Definition.Default; Persisted = Definition.Default; }
        }
        /// <summary>Owns a single once-only detachment or cleanup action.</summary>
        private sealed class Release : IDisposable
        {
            private Action _release;
            /// <summary>Stores the release action for an owned registration.</summary>
            /// <param name="release">The action to invoke when this token is disposed.</param>
            internal Release(Action release) { _release = release; }
            /// <summary>Releases an owned registration at most once.</summary>
            public void Dispose() { var release = _release; _release = null; release?.Invoke(); }
        }
    }
}
