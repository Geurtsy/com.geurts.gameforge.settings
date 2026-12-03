// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicitly adopted input owner with a private runtime clone. Authored actions are never modified.</summary>
    public sealed class SettingsInputProvider : IForgeSettingsProvider, ISettingsConflictCollection, IDisposable
    {
        private readonly List<ForgeSettingRegistration> _settings = new List<ForgeSettingRegistration>();
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private bool _disposed;
        private readonly double _captureSeconds;
        private readonly HashSet<string> _simultaneousMaps;
        public string Owner { get; }
        public InputActionAsset RuntimeActions { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings => _settings.AsReadOnly();
        IReadOnlyList<string> ISettingsRule.Settings => Array.AsReadOnly(_settings.Select(item => item.Definition.Id).ToArray());
        /// <summary>Clones the selected source; the game explicitly adopts RuntimeActions and owns registry/rule tokens before this owner.</summary>
        /// <param name="owner">Provider identity responsible for this value.</param>
        /// <param name="source">Caller-selected authored source; it is never mutated.</param>
        /// <param name="gameplayMaps">Names of rebindable gameplay maps in the source.</param>
        /// <param name="captureSeconds">Maximum real-time capture duration in seconds.</param>
        /// <param name="simultaneousMaps">Map names that may be active together even while suspended.</param>
        public SettingsInputProvider(string owner, InputActionAsset source, IEnumerable<string> gameplayMaps, double captureSeconds = 10, IEnumerable<string> simultaneousMaps = null)
        {
            if (!ForgeSettingDescriptor.ValidId(owner)) throw new ArgumentException("A stable input owner identity is required.");
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (captureSeconds <= 0 || captureSeconds > 300 || double.IsNaN(captureSeconds) || double.IsInfinity(captureSeconds)) throw new ArgumentOutOfRangeException(nameof(captureSeconds));
            _captureSeconds = captureSeconds;
            _simultaneousMaps = new HashSet<string>(simultaneousMaps ?? Array.Empty<string>(), StringComparer.Ordinal);
            Owner = owner; RuntimeActions = UnityEngine.Object.Instantiate(source); RuntimeActions.name = source.name; RuntimeActions.Disable();
            try
            {
                var maps = gameplayMaps.Select(name => RuntimeActions.FindActionMap(name, true)).Distinct().ToArray();
                foreach (var map in maps)
                    foreach (var action in map.actions)
                        foreach (var binding in action.bindings.Where(item => !item.isComposite))
                        {
                            string id = owner + ".binding." + action.id.ToString("N") + "." + binding.id.ToString("N");
                            var adapter = new BindingAdapter(this, action.id, binding.id, maps);
                            var definition = new ForgeSettingDescriptor(id, owner, action.name + (string.IsNullOrEmpty(binding.name) ? "" : " / " + binding.name), "Choose the control used for " + action.name + ". Capture stages an edit; Apply changes the runtime action.", adapter.Read(), "Controls / " + map.name, group: owner + ".controls");
                            _settings.Add(new ForgeSettingRegistration(definition, adapter));
                        }
                // Keep the published per-binding identities intact; alternates are additive action-owned settings.
                foreach (var map in maps)
                    foreach (var action in map.actions)
                    {
                        var adapter = new AdditionalBindingsAdapter(this, action, maps);
                        string id = owner + ".alternates." + action.id.ToString("N");
                        var definition = new ForgeSettingDescriptor(id, owner, action.name + " / Additional bindings",
                            "Add or remove alternate controls for " + action.name + ". Each control triggers the same action. Apply accepts the complete draft; Cancel discards edits.",
                            EncodeAdditional(action.id, Array.Empty<KeyValuePair<Guid, string>>()), "Controls / " + map.name, group: owner + ".controls");
                        _settings.Add(new ForgeSettingRegistration(definition, adapter));
                    }
            }
            catch { Dispose(); throw; }
        }
        /// <summary>Rejects duplicate effective control paths in overlapping binding groups within the same gameplay map.</summary>
        /// <param name="projected">Complete projected configuration used for validation.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public ForgeSettingsConflict Validate(IReadOnlyDictionary<string, ForgeSettingValue> projected)
            => ValidateAll(projected).FirstOrDefault();

        /// <summary>Reports every colliding pair, including player-added alternate controls, in simultaneous gameplay contexts.</summary>
        public IReadOnlyList<ForgeSettingsConflict> ValidateAll(IReadOnlyDictionary<string, ForgeSettingValue> projected)
        {
            var candidates = new List<CollisionCandidate>();
            foreach (var setting in _settings)
            {
                if (!projected.TryGetValue(setting.Definition.Id, out var value)) continue;
                if (setting.Adapter is BindingAdapter binding)
                {
                    if (string.IsNullOrEmpty(Decode(value).path)) continue;
                    candidates.Add(new CollisionCandidate(setting.Definition.Id, binding.Action, binding.Signature(projected), binding.Binding.groups, binding.ModifierRoot));
                }
                else if (setting.Adapter is AdditionalBindingsAdapter additional)
                    foreach (var alternate in DecodeAdditional(value, additional.Action.id))
                        candidates.Add(new CollisionCandidate(setting.Definition.Id, additional.Action, alternate.Value, "", -1));
            }
            // Link matching controls in candidate order so the first reported collision remains stable.
            var nextMatching = new int[candidates.Count];
            var firstBySignature = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int index = candidates.Count - 1; index >= 0; index--)
            {
                string signature = candidates[index].Signature;
                nextMatching[index] = firstBySignature.TryGetValue(signature, out int next) ? next : -1;
                firstBySignature[signature] = index;
            }

            var conflicts = new List<ForgeSettingsConflict>(); var reported = new HashSet<string>(StringComparer.Ordinal);
            for (int first = 0; first < candidates.Count; first++)
                for (int second = nextMatching[first]; second >= 0; second = nextMatching[second])
                {
                    var left = candidates[first]; var right = candidates[second];
                    bool concurrent = left.Action.actionMap == right.Action.actionMap || (left.Action.actionMap.enabled && right.Action.actionMap.enabled)
                        || (_simultaneousMaps.Contains(left.Action.actionMap.name) && _simultaneousMaps.Contains(right.Action.actionMap.name));
                    if (!concurrent || (left.Action == right.Action && left.ModifierRoot >= 0 && left.ModifierRoot == right.ModifierRoot)) continue;
                    bool overlap = string.IsNullOrEmpty(left.Groups) || string.IsNullOrEmpty(right.Groups)
                        || left.Groups.Split(';').Intersect(right.Groups.Split(';'), StringComparer.OrdinalIgnoreCase).Any();
                    if (!overlap) continue;
                    string pair = left.Setting + "|" + right.Setting;
                    if (reported.Add(pair)) conflicts.Add(new ForgeSettingsConflict(new[] { left.Setting, right.Setting }.Distinct(),
                        left.Action.name + " and " + right.Action.name + " use the same control (" + left.Signature + "). Change or remove a binding before Apply."));
                }
            return conflicts.AsReadOnly();
        }

        /// <summary>One projected control or complete modifier chord used by pure collision validation.</summary>
        private sealed class CollisionCandidate
        {
            internal readonly string Setting, Signature, Groups;
            internal readonly InputAction Action;
            internal readonly int ModifierRoot;
            /// <summary>Retains resolved runtime identities for one validation pass.</summary>
            internal CollisionCandidate(string setting, InputAction action, string signature, string groups, int modifierRoot)
            { Setting = setting; Action = action; Signature = signature; Groups = groups; ModifierRoot = modifierRoot; }
        }

        /// <summary>Encodes an action's player-added alternatives using stable IDs, with no fixed binding-slot count.</summary>
        public static ForgeSettingValue EncodeAdditional(Guid action, IEnumerable<KeyValuePair<Guid, string>> bindings)
            => ForgeSettingValue.Structured("InputBindingList", action.ToString("D") + "|" + string.Join(";", bindings.Select(binding => binding.Key.ToString("D") + "," + Convert.ToBase64String(Encoding.UTF8.GetBytes(binding.Value)))));

        /// <summary>Validates the persistence boundary and decodes only concrete device-control paths.</summary>
        public static IReadOnlyList<KeyValuePair<Guid, string>> DecodeAdditional(ForgeSettingValue value, Guid action)
        {
            if (value == null || value.Codec != "InputBindingList") throw new ArgumentException("An InputBindingList value is required.");
            var fields = value.Text.Split('|');
            if (fields.Length != 2 || Guid.Parse(fields[0]) != action) throw new ArgumentException("The alternate bindings belong to another action.");
            var result = new List<KeyValuePair<Guid, string>>(); var identities = new HashSet<Guid>();
            if (fields[1].Length == 0) return result.AsReadOnly();
            foreach (var item in fields[1].Split(';'))
            {
                var pair = item.Split(',');
                if (pair.Length != 2 || !Guid.TryParse(pair[0], out var identity) || identity == Guid.Empty || !identities.Add(identity)) throw new ArgumentException("Alternate binding identities must be unique.");
                string path = new UTF8Encoding(false, true).GetString(Convert.FromBase64String(pair[1]));
                if (path.Length == 0 || path.Length > 1024 || !path.StartsWith("<", StringComparison.Ordinal)) throw new ArgumentException("Select a valid device control path.");
                result.Add(new KeyValuePair<Guid, string>(identity, path));
            }
            return result.AsReadOnly();
        }

        /// <summary>Stages an action-owned list and creates/removes only its own runtime bindings on accepted application.</summary>
        private sealed class AdditionalBindingsAdapter : IForgeSettingAdapter, IForgeSettingCapture, ISettingsDraftCapture
        {
            private readonly SettingsInputProvider _owner;
            private readonly InputActionMap[] _maps;
            private readonly HashSet<Guid> _authored;
            private readonly HashSet<Guid> _created = new HashSet<Guid>();
            internal InputAction Action { get; }
            public bool CanRestore => !_owner._disposed;
            /// <summary>Records original bindings without changing their action or enabled state.</summary>
            internal AdditionalBindingsAdapter(SettingsInputProvider owner, InputAction action, InputActionMap[] maps)
            { _owner = owner; Action = action; _maps = maps; _authored = new HashSet<Guid>(action.bindings.Select(binding => binding.id)); }
            /// <summary>Reports withdrawn input ownership before an operation is attempted.</summary>
            public string UnavailableReason(ForgeSettingDescriptor definition) => _owner._disposed ? "Input owner has stopped." : null;
            /// <summary>Rejects foreign action identities and collisions with authored binding identities.</summary>
            public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected)
            {
                try { return DecodeAdditional(value, Action.id).Any(binding => _authored.Contains(binding.Key)) ? "An alternate cannot replace an authored binding identity." : null; }
                catch (Exception error) { return error.Message; }
            }
            /// <summary>Alternate controls activate only at the explicit Apply boundary.</summary>
            public bool Supports(FORGE_SETTING_TIMING timing) => timing == FORGE_SETTING_TIMING.AFTER_APPLY;
            /// <summary>Reads only bindings created by this adapter, preserving their stable persistence identities.</summary>
            public ForgeSettingValue Read() => EncodeAdditional(Action.id, Action.bindings.Where(binding => _created.Contains(binding.id)).Select(binding => new KeyValuePair<Guid, string>(binding.id, binding.effectivePath)));
            /// <summary>Replaces the accepted alternate list under shared gameplay suspension without mutating authored controls.</summary>
            public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation)
            {
                cancellation.ThrowIfCancellationRequested();
                if (_owner._disposed) throw new ObjectDisposedException(nameof(SettingsInputProvider));
                var bindings = DecodeAdditional(value, Action.id);
                if (bindings.Any(binding => _authored.Contains(binding.Key))) throw new ArgumentException("An alternate cannot replace an authored binding identity.");
                using (ForgeInputSuspension.Acquire(_maps))
                {
                    for (int index = Action.bindings.Count - 1; index >= 0; index--)
                        if (_created.Contains(Action.bindings[index].id)) Action.ChangeBinding(index).Erase();
                    _created.Clear();
                    foreach (var binding in bindings)
                    { Action.AddBinding(new InputBinding { id = binding.Key, path = binding.Value }); _created.Add(binding.Key); }
                }
                return Task.CompletedTask;
            }
            /// <summary>Restores the previously read alternate list through the same owned runtime boundary.</summary>
            public Task RestoreAsync(ForgeSettingValue value, CancellationToken cancellation) => ApplyAsync(value, cancellation);
            /// <summary>Captures another alternate relative to the accepted runtime list.</summary>
            public Task<ForgeSettingValue> CaptureAsync(CancellationToken cancellation) => CaptureAsync(Read(), cancellation);
            /// <summary>Captures on a disposable action, then appends to the supplied draft without activating it.</summary>
            public async Task<ForgeSettingValue> CaptureAsync(ForgeSettingValue current, CancellationToken cancellation)
            {
                var bindings = DecodeAdditional(current, Action.id).ToList();
                var working = UnityEngine.Object.Instantiate(_owner.RuntimeActions); working.Disable();
                var action = working.FindAction(Action.id.ToString("D"), true); action.AddBinding("<Keyboard>/space");
                int index = action.bindings.Count - 1; string path = null;
                try
                {
                    using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _owner._lifetime.Token))
                    using (ForgeInputSuspension.Acquire(_maps))
                    using (var operation = action.PerformInteractiveRebinding(index).WithCancelingThrough("<Keyboard>/escape").WithTimeout((float)_owner._captureSeconds)
                        .OnComplete(_ => path = action.bindings[index].effectivePath))
                    {
                        bool finished = false; operation.OnCancel(_ => finished = true).OnComplete(_ => { path = action.bindings[index].effectivePath; finished = true; });
                        var clock = System.Diagnostics.Stopwatch.StartNew(); operation.Start();
                        while (!finished && clock.Elapsed.TotalSeconds < _owner._captureSeconds) { linked.Token.ThrowIfCancellationRequested(); await Awaitable.NextFrameAsync(linked.Token); }
                        linked.Token.ThrowIfCancellationRequested();
                    }
                    if (path == null) return null;
                    bindings.Add(new KeyValuePair<Guid, string>(Guid.NewGuid(), path)); return EncodeAdditional(Action.id, bindings);
                }
                finally { if (Application.isPlaying) UnityEngine.Object.Destroy(working); else UnityEngine.Object.DestroyImmediate(working); }
            }
        }
        /// <summary>Encodes stable action/binding identities and supported overrides; indices never enter persistence.</summary>
        /// <param name="action">Stable action GUID.</param>
        /// <param name="binding">Stable binding GUID.</param>
        /// <param name="path">Explicit scoped path or control path, as required by this operation.</param>
        /// <param name="processors">Authored processor override text.</param>
        /// <param name="interactions">Authored interaction override text.</param>
        /// <returns>The encode result described above.</returns>
        public static ForgeSettingValue Encode(Guid action, Guid binding, string path, string processors, string interactions)
        { string Text(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); return ForgeSettingValue.Structured("InputBinding", action.ToString("D") + "|" + binding.ToString("D") + "|" + Text(path) + "|" + Text(processors) + "|" + Text(interactions)); }
        /// <summary>Decodes a typed binding record into its stable identifiers and inert payload fields.</summary>
        /// <param name="value">The encoded input-binding setting value.</param>
        /// <returns>The decoded action, binding, path, processor and interaction fields.</returns>
        private static (Guid action, Guid binding, string path, string processors, string interactions) Decode(ForgeSettingValue value)
        {
            if (value == null || value.Codec != "InputBinding") throw new ArgumentException("A typed InputBinding value is required.");
            var parts = value.Text.Split('|'); if (parts.Length != 5) throw new ArgumentException("Invalid binding payload.");
            string Text(string encoded) => new UTF8Encoding(false, true).GetString(Convert.FromBase64String(encoded));
            return (Guid.Parse(parts[0]), Guid.Parse(parts[1]), Text(parts[2]), Text(parts[3]), Text(parts[4]));
        }
        /// <summary>Cancels capture and destroys only the private runtime clone. Dispose registry and rule tokens first.</summary>
        public void Dispose()
        { if (_disposed) return; _disposed = true; _lifetime.Cancel(); if (RuntimeActions != null) { RuntimeActions.Disable(); if (Application.isPlaying) UnityEngine.Object.Destroy(RuntimeActions); else UnityEngine.Object.DestroyImmediate(RuntimeActions); } }

        /// <summary>Owns readback, validation and capture for one binding on the private action clone.</summary>
        private sealed class BindingAdapter : IForgeSettingAdapter, IForgeSettingCapture
        {
            private readonly SettingsInputProvider _owner;
            private readonly Guid _action, _binding;
            private readonly InputActionMap[] _maps;
            /// <summary>Retains the binding identity and gameplay maps for one input adapter.</summary>
            /// <param name="owner">The provider that owns the runtime action clone.</param>
            /// <param name="action">The stable action identifier.</param>
            /// <param name="binding">The stable binding identifier.</param>
            /// <param name="maps">The gameplay maps suspended during capture or apply.</param>
            internal BindingAdapter(SettingsInputProvider owner, Guid action, Guid binding, InputActionMap[] maps) { _owner = owner; _action = action; _binding = binding; _maps = maps; }
            internal InputAction Action => _owner.RuntimeActions.FindAction(_action.ToString("D"), true);
            private int Index => Enumerable.Range(0, Action.bindings.Count).Single(index => Action.bindings[index].id == _binding);
            internal InputBinding Binding => Action.bindings[Index];
            internal int ModifierRoot
            {
                get
                {
                    if (!Binding.isPartOfComposite) return -1;
                    for (int index = Index - 1; index >= 0; index--)
                        if (Action.bindings[index].isComposite) return Action.bindings[index].path.IndexOf("modifier", StringComparison.OrdinalIgnoreCase) >= 0 ? index : -1;
                    return -1;
                }
            }
            /// <summary>Builds a conflict signature from the projected control path or ordered chord components.</summary>
            /// <param name="projected">The proposed settings keyed by binding identity.</param>
            /// <returns>The path or chord signature used by collision validation.</returns>
            internal string Signature(IReadOnlyDictionary<string, ForgeSettingValue> projected)
            {
                string Path(InputBinding binding)
                {
                    string id = _owner.Owner + ".binding." + _action.ToString("N") + "." + binding.id.ToString("N");
                    return projected.TryGetValue(id, out var value) ? Decode(value).path : binding.effectivePath;
                }
                int root = ModifierRoot; if (root < 0) return Path(Binding);
                var parts = new List<string>();
                for (int index = root + 1; index < Action.bindings.Count && Action.bindings[index].isPartOfComposite; index++)
                {
                    string name = Action.bindings[index].name;
                    if (name.StartsWith("modifier", StringComparison.OrdinalIgnoreCase)) name = "modifier";
                    parts.Add(name + "=" + Path(Action.bindings[index]));
                }
                return "chord:" + string.Join("+", parts.OrderBy(part => part, StringComparer.OrdinalIgnoreCase));
            }
            public bool CanRestore => !_owner._disposed;
            /// <summary>Reports the exact owner lifecycle state.</summary>
            /// <param name="definition">Immutable metadata governing the value.</param>
            /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
            public string UnavailableReason(ForgeSettingDescriptor definition) => _owner._disposed ? "Input owner has stopped." : null;
            /// <summary>Checks stable target identities and forbids data from registering executable processor or interaction names.</summary>
            /// <param name="definition">Immutable metadata governing the value.</param>
            /// <param name="value">Typed candidate value.</param>
            /// <param name="projected">Complete projected configuration used for validation.</param>
            /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
            public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected)
            {
                try
                {
                    var data = Decode(value);
                    if (data.action != _action || data.binding != _binding) return "The saved binding identity does not match this control.";
                    var baseline = Decode(definition.Default);
                    if (data.processors != baseline.processors || data.interactions != baseline.interactions) return "Processor and interaction edits require an explicitly registered owner codec.";
                    if (data.path.Length > 1024 || (data.path.Length > 0 && !data.path.StartsWith("<", StringComparison.Ordinal))) return "Select a valid device control path.";
                    return null;
                }
                catch (Exception error) { return error.Message; }
            }
            /// <summary>Runtime rebinding is supported after Apply only.</summary>
            /// <param name="timing">Explicit activation boundary.</param>
            /// <returns>The supports result described above.</returns>
            public bool Supports(FORGE_SETTING_TIMING timing) => timing == FORGE_SETTING_TIMING.AFTER_APPLY;
            /// <summary>Reads real effective paths from the adopted runtime clone.</summary>
            /// <returns>The observed effective owner value.</returns>
            public ForgeSettingValue Read() { var binding = Binding; return Encode(_action, _binding, binding.effectivePath, binding.effectiveProcessors, binding.effectiveInteractions); }
            /// <summary>Applies to the runtime clone while retaining other owners' gameplay suspension leases.</summary>
            /// <param name="value">Typed candidate value.</param>
            /// <param name="cancellation">Cancellation requested by the operation owner.</param>
            /// <returns>An awaitable result completing after the documented operation.</returns>
            public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation)
            {
                cancellation.ThrowIfCancellationRequested(); if (_owner._disposed) throw new ObjectDisposedException(nameof(SettingsInputProvider)); var data = Decode(value);
                if (data.action != _action || data.binding != _binding) throw new ArgumentException("Binding identity changed.");
                using (ForgeInputSuspension.Acquire(_maps)) Action.ApplyBindingOverride(Index, new InputBinding { overridePath = data.path, overrideProcessors = data.processors, overrideInteractions = data.interactions });
                return Task.CompletedTask;
            }
            /// <summary>Restores captured effective paths using the same stable target lookup.</summary>
            /// <param name="captured">Previously observed effective value to restore.</param>
            /// <param name="cancellation">Cancellation requested by the operation owner.</param>
            /// <returns>An awaitable result completing after the documented operation.</returns>
            public Task RestoreAsync(ForgeSettingValue captured, CancellationToken cancellation) => ApplyAsync(captured, cancellation);
            /// <summary>Captures on a second working clone, bounded by unscaled time, Escape, cancellation and owner teardown.</summary>
            /// <param name="cancellation">Cancellation requested by the operation owner.</param>
            /// <returns>An awaitable result completing after the documented operation.</returns>
            public async Task<ForgeSettingValue> CaptureAsync(CancellationToken cancellation)
            {
                if (_owner._disposed) throw new ObjectDisposedException(nameof(SettingsInputProvider));
                var working = UnityEngine.Object.Instantiate(_owner.RuntimeActions); working.Disable();
                var action = working.FindAction(_action.ToString("D"), true); int index = Enumerable.Range(0, action.bindings.Count).Single(item => action.bindings[item].id == _binding);
                InputActionRebindingExtensions.RebindingOperation operation = null;
                bool disconnected = false;
                void DeviceChanged(InputDevice device, InputDeviceChange change) { if (change == InputDeviceChange.Disconnected || change == InputDeviceChange.Removed) disconnected = true; }
                try
                {
                    using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _owner._lifetime.Token))
                    using (ForgeInputSuspension.Acquire(_maps))
                    {
                        InputSystem.onDeviceChange += DeviceChanged;
                        bool completed = false, cancelled = false;
                        operation = action.PerformInteractiveRebinding(index).WithCancelingThrough("<Keyboard>/escape").WithTimeout((float)_owner._captureSeconds).OnComplete(_ => completed = true).OnCancel(_ => cancelled = true);
                        var clock = System.Diagnostics.Stopwatch.StartNew(); operation.Start();
                        while (!completed && !cancelled && !disconnected && clock.Elapsed.TotalSeconds < _owner._captureSeconds) { linked.Token.ThrowIfCancellationRequested(); await Awaitable.NextFrameAsync(linked.Token); }
                        if (!completed || disconnected) return null;
                        var binding = action.bindings[index]; return Encode(_action, _binding, binding.effectivePath, binding.effectiveProcessors, binding.effectiveInteractions);
                    }
                }
                finally
                {
                    operation?.Dispose();
                    InputSystem.onDeviceChange -= DeviceChanged;
                    if (Application.isPlaying) UnityEngine.Object.Destroy(working); else UnityEngine.Object.DestroyImmediate(working);
                }
            }
        }
    }
}
