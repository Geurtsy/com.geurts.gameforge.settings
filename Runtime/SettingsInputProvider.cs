// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
    public sealed class SettingsInputProvider : IForgeSettingsProvider, ISettingsRule, IDisposable
    {
        private readonly List<ForgeSettingRegistration> _settings = new List<ForgeSettingRegistration>();
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        private bool _disposed;
        private readonly double _captureSeconds;
        public string Owner { get; }
        public InputActionAsset RuntimeActions { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings => _settings.AsReadOnly();
        IReadOnlyList<string> ISettingsRule.Settings => Array.AsReadOnly(_settings.Select(item => item.Definition.Id).ToArray());
        /// <summary>Clones the selected source; the game explicitly adopts RuntimeActions and owns registry/rule tokens before this owner.</summary>
        public SettingsInputProvider(string owner, InputActionAsset source, IEnumerable<string> gameplayMaps, double captureSeconds = 10)
        {
            if (!ForgeSettingDescriptor.ValidId(owner)) throw new ArgumentException("A stable input owner identity is required.");
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (captureSeconds <= 0 || captureSeconds > 300 || double.IsNaN(captureSeconds) || double.IsInfinity(captureSeconds)) throw new ArgumentOutOfRangeException(nameof(captureSeconds));
            _captureSeconds = captureSeconds;
            Owner = owner; RuntimeActions = UnityEngine.Object.Instantiate(source); RuntimeActions.name = source.name + " (Settings runtime)"; RuntimeActions.Disable();
            try
            {
                var maps = gameplayMaps.Select(name => RuntimeActions.FindActionMap(name, true)).Distinct().ToArray();
                foreach (var map in maps)
                    foreach (var action in map.actions)
                        foreach (var binding in action.bindings.Where(item => !item.isComposite))
                        {
                            string id = owner + ".binding." + action.id.ToString("N") + "." + binding.id.ToString("N");
                            var adapter = new BindingAdapter(this, action.id, binding.id, maps);
                            var definition = new ForgeSettingDescriptor(id, owner, action.name + (string.IsNullOrEmpty(binding.name) ? "" : " / " + binding.name), "Choose the control used for " + action.name + ". Capture stages an edit; Apply changes the runtime action.", adapter.Read(), "Controls / " + map.name);
                            _settings.Add(new ForgeSettingRegistration(definition, adapter));
                        }
            }
            catch { Dispose(); throw; }
        }
        /// <summary>Rejects duplicate effective control paths in overlapping binding groups within the same gameplay map.</summary>
        public ForgeSettingsConflict Validate(IReadOnlyDictionary<string, ForgeSettingValue> projected)
        {
            for (int first = 0; first < _settings.Count; first++)
            {
                var left = (BindingAdapter)_settings[first].Adapter;
                if (!projected.TryGetValue(_settings[first].Definition.Id, out var leftValue)) continue;
                var a = Decode(leftValue); if (string.IsNullOrEmpty(a.path)) continue;
                for (int second = first + 1; second < _settings.Count; second++)
                {
                    var right = (BindingAdapter)_settings[second].Adapter;
                    if (left.Action.actionMap != right.Action.actionMap || !projected.TryGetValue(_settings[second].Definition.Id, out var rightValue)) continue;
                    var b = Decode(rightValue); string leftGroups = left.Binding.groups, rightGroups = right.Binding.groups;
                    bool overlap = string.IsNullOrEmpty(leftGroups) || string.IsNullOrEmpty(rightGroups) || leftGroups.Split(';').Intersect(rightGroups.Split(';'), StringComparer.OrdinalIgnoreCase).Any();
                    if (overlap && string.Equals(a.path, b.path, StringComparison.OrdinalIgnoreCase))
                        return new ForgeSettingsConflict(new[] { _settings[first].Definition.Id, _settings[second].Definition.Id }, "These controls overlap in " + left.Action.actionMap.name + ". Choose different bindings before Apply.");
                }
            }
            return null;
        }
        /// <summary>Encodes stable action/binding identities and supported overrides; indices never enter persistence.</summary>
        public static ForgeSettingValue Encode(Guid action, Guid binding, string path, string processors, string interactions)
        { string Text(string value) => Convert.ToBase64String(Encoding.UTF8.GetBytes(value ?? "")); return ForgeSettingValue.Structured("InputBinding", action.ToString("D") + "|" + binding.ToString("D") + "|" + Text(path) + "|" + Text(processors) + "|" + Text(interactions)); }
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

        private sealed class BindingAdapter : IForgeSettingAdapter, IForgeSettingCapture
        {
            private readonly SettingsInputProvider _owner;
            private readonly Guid _action, _binding;
            private readonly InputActionMap[] _maps;
            internal BindingAdapter(SettingsInputProvider owner, Guid action, Guid binding, InputActionMap[] maps) { _owner = owner; _action = action; _binding = binding; _maps = maps; }
            internal InputAction Action => _owner.RuntimeActions.FindAction(_action.ToString("D"), true);
            private int Index => Enumerable.Range(0, Action.bindings.Count).Single(index => Action.bindings[index].id == _binding);
            internal InputBinding Binding => Action.bindings[Index];
            public bool CanRestore => !_owner._disposed;
            /// <summary>Reports the exact owner lifecycle state.</summary>
            public string UnavailableReason(ForgeSettingDescriptor definition) => _owner._disposed ? "Input owner has stopped." : null;
            /// <summary>Checks stable target identities and forbids data from registering executable processor or interaction names.</summary>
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
            public bool Supports(FORGE_SETTING_TIMING timing) => timing == FORGE_SETTING_TIMING.AFTER_APPLY;
            /// <summary>Reads real effective paths from the adopted runtime clone.</summary>
            public ForgeSettingValue Read() { var binding = Binding; return Encode(_action, _binding, binding.effectivePath, binding.effectiveProcessors, binding.effectiveInteractions); }
            /// <summary>Applies to the runtime clone while retaining other owners' gameplay suspension leases.</summary>
            public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation)
            {
                cancellation.ThrowIfCancellationRequested(); if (_owner._disposed) throw new ObjectDisposedException(nameof(SettingsInputProvider)); var data = Decode(value);
                if (data.action != _action || data.binding != _binding) throw new ArgumentException("Binding identity changed.");
                using (ForgeInputSuspension.Acquire(_maps)) Action.ApplyBindingOverride(Index, new InputBinding { overridePath = data.path, overrideProcessors = data.processors, overrideInteractions = data.interactions });
                return Task.CompletedTask;
            }
            /// <summary>Restores captured effective paths using the same stable target lookup.</summary>
            public Task RestoreAsync(ForgeSettingValue captured, CancellationToken cancellation) => ApplyAsync(captured, cancellation);
            /// <summary>Captures on a second working clone, bounded by unscaled time, Escape, cancellation and owner teardown.</summary>
            public async Task<ForgeSettingValue> CaptureAsync(CancellationToken cancellation)
            {
                if (_owner._disposed) throw new ObjectDisposedException(nameof(SettingsInputProvider));
                var working = UnityEngine.Object.Instantiate(_owner.RuntimeActions); working.Disable();
                var action = working.FindAction(_action.ToString("D"), true); int index = Enumerable.Range(0, action.bindings.Count).Single(item => action.bindings[item].id == _binding);
                InputActionRebindingExtensions.RebindingOperation operation = null;
                using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _owner._lifetime.Token))
                using (ForgeInputSuspension.Acquire(_maps))
                {
                    try
                    {
                        bool completed = false, cancelled = false;
                        operation = action.PerformInteractiveRebinding(index).WithCancelingThrough("<Keyboard>/escape").WithTimeout((float)_owner._captureSeconds).OnComplete(_ => completed = true).OnCancel(_ => cancelled = true);
                        var clock = System.Diagnostics.Stopwatch.StartNew(); operation.Start();
                        while (!completed && !cancelled && clock.Elapsed.TotalSeconds < _owner._captureSeconds) { linked.Token.ThrowIfCancellationRequested(); await Awaitable.NextFrameAsync(linked.Token); }
                        if (!completed) return null;
                        var binding = action.bindings[index]; return Encode(_action, _binding, binding.effectivePath, binding.effectiveProcessors, binding.effectiveInteractions);
                    }
                    finally
                    {
                        operation?.Dispose();
                        if (Application.isPlaying) UnityEngine.Object.Destroy(working); else UnityEngine.Object.DestroyImmediate(working);
                    }
                }
            }
        }
    }
}
