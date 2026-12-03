// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>One setting's explicit, serialized field connection.</summary>
    [Serializable]
    public sealed class SettingsFieldBinding
    {
        [SerializeField, Tooltip("The authored setting definition whose type, owner and default must match this target field.")] private SettingDefinition _definition;
        [SerializeField, Tooltip("The exact serialized field path relative to the selected object; use a supported field, not a property or method.")] private string _path;
        public SettingDefinition Definition => _definition;
        public string Path => _path;
        /// <summary>Retains the explicit definition and exact target field path for later configuration validation.</summary>
        /// <param name="definition">The authored setting definition for the connected field.</param>
        /// <param name="path">The exact serialized field path relative to the selected target or consumer.</param>
        public SettingsFieldBinding(SettingDefinition definition, string path) { _definition = definition; _path = path; }
    }
    /// <summary>A consumer that reads its serialized configuration reference live, without caching values or loading another copy.</summary>
    [Serializable]
    public sealed class SettingsConsumerBinding
    {
        [SerializeField, Tooltip("The scene or prefab-scope component that reads the selected ScriptableObject reference live.")] private Component _consumer;
        [SerializeField, Tooltip("The exact serialized field path relative to the selected object; use a supported field, not a property or method.")] private string _path;
        public Component Consumer => _consumer;
        public string Path => _path;
        /// <summary>Retains the same-scope consumer and its serialized reference path for runtime-copy redirection.</summary>
        /// <param name="consumer">The same-scope component that reads the selected configuration reference live.</param>
        /// <param name="path">The exact serialized field path relative to the selected target or consumer.</param>
        public SettingsConsumerBinding(Component consumer, string path) { _consumer = consumer; _path = path; }
    }

    /// <summary>Owns runtime target isolation under an explicitly selected scene/prefab scope. Never modifies the source asset.</summary>
    [DefaultExecutionOrder(-32000), DisallowMultipleComponent]
    public sealed class SettingsTargetConnection : SettingsProviderSource
    {
        public const string AdapterKey = "game.serialized_field";
        [SerializeField, Tooltip("The component or ScriptableObject to configure. ScriptableObjects receive an isolated runtime copy; the source asset stays unchanged."), ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false)] private UnityEngine.Object _target;
        [SerializeField, Tooltip("The explicit setting definitions and serialized target fields. Each field and setting ID must have one writer."), ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false)] private SettingsFieldBinding[] _bindings = Array.Empty<SettingsFieldBinding>();
        [SerializeField, Tooltip("For a ScriptableObject, select each same-scope consumer reference that must be redirected to its runtime copy."), ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false)] private SettingsConsumerBinding[] _consumers = Array.Empty<SettingsConsumerBinding>();
        [SerializeField, Tooltip("Confirm these consumers read the selected reference live. Cached values and independently loaded copies require an owner adapter."), ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false)] private bool _consumersReadLive;
        private UnityEngine.Object _runtimeTarget;
        private BrickRegistry _registry;
        private readonly List<Action> _restoreReferences = new List<Action>();
        private readonly List<OwnedProvider> _providers = new List<OwnedProvider>();
        private readonly List<Action> _releaseLeases = new List<Action>();
        private readonly Dictionary<SettingsConsumerBinding, SettingsFieldPath> _consumerPaths = new Dictionary<SettingsConsumerBinding, SettingsFieldPath>();
        private static readonly Dictionary<(UnityEngine.Object, string), SettingsTargetConnection> _writers = new Dictionary<(UnityEngine.Object, string), SettingsTargetConnection>();
        private static readonly Dictionary<(UnityEngine.Object, Transform), SettingsTargetConnection> _copies = new Dictionary<(UnityEngine.Object, Transform), SettingsTargetConnection>();
        public UnityEngine.Object Source => _target;
        public UnityEngine.Object RuntimeTarget => _runtimeTarget;
        public IReadOnlyList<SettingsFieldBinding> Bindings => Array.AsReadOnly(_bindings);
        public IReadOnlyList<SettingsConsumerBinding> Consumers => Array.AsReadOnly(_consumers);
        public bool ConsumersReadLive => _consumersReadLive;
        public string Status { get; private set; } = "Runtime target is not active.";

        /// <summary>Configures authored references only. Call before entering Play or before enabling a spawned owner.</summary>
        /// <param name="target">The scene-scope component or ScriptableObject authoring source; the source asset is never changed at runtime.</param>
        /// <param name="bindings">The explicit setting definitions and target field paths to retain for validation.</param>
        /// <param name="consumers">The same-scope consumers to redirect to an isolated ScriptableObject copy, when applicable.</param>
        /// <param name="consumersReadLive">Whether those consumers have been reviewed to read the selected reference live.</param>
        public void Configure(UnityEngine.Object target, SettingsFieldBinding[] bindings, SettingsConsumerBinding[] consumers = null, bool consumersReadLive = false)
        {
            if (_runtimeTarget != null) throw new InvalidOperationException("Stop this runtime connection before editing it.");
            _target = target; _bindings = (SettingsFieldBinding[])bindings.Clone(); _consumers = consumers == null ? Array.Empty<SettingsConsumerBinding>() : (SettingsConsumerBinding[])consumers.Clone(); _consumersReadLive = consumersReadLive;
        }
        /// <summary>Validates explicit identities and metadata without reading target fields or creating runtime objects.</summary>
        public void ValidateConfiguration()
        {
            if (!(_target is ScriptableObject) && !(_target is Component)) throw new InvalidOperationException("Choose a ScriptableObject or component.");
            if (_bindings.Length == 0) throw new InvalidOperationException("Choose at least one setting field.");
            var paths = new HashSet<string>(); var ids = new HashSet<string>(); string owner = null;
            foreach (var binding in _bindings)
            {
                if (binding?.Definition == null) throw new InvalidOperationException("A setting definition is missing.");
                var descriptor = binding.Definition.Describe(); var path = SettingsFieldPath.Resolve(_target.GetType(), binding.Path);
                if (binding.Definition.Adapter != AdapterKey || descriptor.Default.Type != path.SettingType || descriptor.DisplayRisky || descriptor.Group.Length > 0)
                    throw new InvalidOperationException(descriptor.Label + ": use a matching field type without linked/display-risky promises.");
                path.ConvertValue(descriptor.Default);
                if (path.ValueType.IsEnum && !descriptor.Choices.SequenceEqual(path.Choices)) throw new InvalidOperationException("Enum identities changed. Review the definition and saved-value compatibility.");
                if (!paths.Add(binding.Path) || !ids.Add(descriptor.Id)) throw new InvalidOperationException("This target has a duplicate field writer or definition.");
                if (owner != null && owner != descriptor.Owner) throw new InvalidOperationException("A target connection must use one settings owner.");
                owner = descriptor.Owner;
            }
            if (_target is ScriptableObject)
            {
                if (!_consumersReadLive || _consumers.Length == 0) throw new InvalidOperationException("Select consumers and confirm they read the selected reference live. Cached values and independently loaded assets require an owner adapter.");
                var selected = new HashSet<(Component, string)>();
                foreach (var consumer in _consumers)
                {
                    if (consumer?.Consumer == null) throw new InvalidOperationException("Select a consumer in this scene or provider prefab scope.");
                    if (!selected.Add((consumer.Consumer, consumer.Path))) throw new InvalidOperationException("A consumer reference is selected twice.");
                    var path = SettingsFieldPath.Resolve(consumer.Consumer.GetType(), consumer.Path, true);
                    if (!path.ValueType.IsInstanceOfType(_target)) throw new InvalidOperationException("The consumer reference has an incompatible type.");
                }
            }
        }
        /// <summary>Observes registry replacement and checks runtime ownership when this target becomes enabled.</summary>
        private void OnEnable()
        {
            BrickHost.CurrentChanged += ReconnectRuntime;
            if (!Application.isPlaying) return;
            ReconnectRuntime();
            if (_runtimeTarget == null) NotifyConnectionChanged();
        }

        /// <summary>Attempts early connection for the explicitly wired scene target during Play Mode startup.</summary>
        private void Awake() => ReconnectRuntime();
        /// <summary>Prepares the target when a Settings provider registry becomes available and reports readiness.</summary>
        private void ReconnectRuntime()
        {
            if (!Application.isPlaying || !isActiveAndEnabled) return;
            if (!ReferenceEquals(_registry, BrickHost.Current))
            { if (_registry != null) _registry.Changed -= ReconnectRuntime; _registry = BrickHost.Current; if (_registry != null) _registry.Changed += ReconnectRuntime; }
            if (_registry == null || !_registry.TryGet<IForgeSettingsProviderRegistry>(out _)) { ReleaseRuntime(); return; }
            if (_runtimeTarget != null) return;
            // Publish readiness only after the runtime copy, consumers and writer leases exist.
            // The host may have registered while this connection was still waiting for God;
            // re-registering its inert provider schedules accepted-value activation through Settings.
            try { PrepareRuntime(); NotifyConnectionChanged(); }
            catch (Exception error) { ReleaseRuntime(); Status = error.Message; ForgeLog.Warning("Settings connection: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); }
        }
        /// <summary>Claims exclusive writer ownership for one target member and records its exact release action.</summary>
        /// <param name="target">The runtime object containing the member.</param>
        /// <param name="path">The validated member path.</param>
        private void Lease(UnityEngine.Object target, string path)
        {
            var key = (target, path);
            if (_writers.TryGetValue(key, out var existing) && existing != null) throw new InvalidOperationException("Another Settings connection already owns " + target.name + " → " + path + ".");
            _writers[key] = this; _releaseLeases.Add(() => { if (_writers.TryGetValue(key, out var current) && current == this) _writers.Remove(key); });
        }
        /// <summary>Validates the chosen target, sets up any private runtime copy and claims all required writer leases.</summary>
        private void PrepareRuntime()
        {
            ValidateConfiguration();
            if (_target is Component component)
            {
                // Unity has not marked a scene loaded during its objects' Awake callbacks. Its valid explicit scope is sufficient here.
                if (!component.gameObject.scene.IsValid() || component.gameObject.scene != gameObject.scene) throw new InvalidOperationException("The selected component is an asset or belongs to another scope. Wire the actual scene/spawned instance.");
                _runtimeTarget = component;
            }
            else
            {
                var key = (_target, transform.parent != null ? transform.parent : transform);
                if (_copies.TryGetValue(key, out var existing) && existing != null) throw new InvalidOperationException("This source already has a runtime copy in the selected scope. Combine its fields and consumers in one connection.");
                _copies[key] = this; _releaseLeases.Add(() => { if (_copies.TryGetValue(key, out var current) && current == this) _copies.Remove(key); });
                foreach (var consumer in _consumers)
                {
                    if (!consumer.Consumer.gameObject.scene.IsValid() || consumer.Consumer.gameObject.scene != gameObject.scene) throw new InvalidOperationException("The selected consumer belongs to another runtime scope.");
                    var path = SettingsFieldPath.Resolve(consumer.Consumer.GetType(), consumer.Path, true);
                    if (!ReferenceEquals(path.ReadObject(consumer.Consumer), _target)) throw new InvalidOperationException("The consumer no longer reads the selected source. Review this connection.");
                    _consumerPaths.Add(consumer, path);
                    Lease(consumer.Consumer, consumer.Path);
                }
                _runtimeTarget = Instantiate(_target); _runtimeTarget.name = _target.name; _runtimeTarget.hideFlags = HideFlags.DontSave;
                foreach (var consumer in _consumers)
                {
                    var path = _consumerPaths[consumer]; var clone = _runtimeTarget; var source = _target;
                    path.WriteObject(consumer.Consumer, clone);
                    _restoreReferences.Add(() => { if (consumer.Consumer != null && ReferenceEquals(path.ReadObject(consumer.Consumer), clone)) path.WriteObject(consumer.Consumer, source); });
                }
            }
            foreach (var binding in _bindings) Lease(_runtimeTarget, binding.Path);
            Status = "Connected to " + _runtimeTarget.name + ". Values activate through Settings.";
        }
        /// <summary>Creates inert adapters; registration neither redirects consumers nor applies values.</summary>
        /// <returns>An inert provider whose values activate only after the runtime connection is ready.</returns>
        public override IForgeSettingsProvider CreateProvider()
        {
            ValidateConfiguration(); var provider = new OwnedProvider(this); _providers.Add(provider); return provider;
        }
        /// <summary>Checks the target and every consumer reference before applying or reading a connected setting.</summary>
        /// <returns>A live readiness issue, when present.</returns>
        private string Unavailable()
        {
            if (!isActiveAndEnabled) return "This target connection is disabled.";
            if (_runtimeTarget == null) return "The selected runtime target is missing or unloaded. Reconnect its owner.";
            foreach (var consumer in _consumers)
            {
                if (consumer.Consumer == null) return "A selected consumer is missing or unloaded.";
                try { if (!_consumerPaths.TryGetValue(consumer, out var path) || !ReferenceEquals(path.ReadObject(consumer.Consumer), _runtimeTarget)) return "A consumer replaced this runtime reference. Review and reconnect its owner before applying."; }
                catch (Exception error) { return error.Message; }
            }
            return null;
        }
        /// <summary>Provides inert adapters for a validated target connection and owns restoration of its written values.</summary>
        private sealed class OwnedProvider : IForgeSettingsProvider, IDisposable
        {
            private readonly SettingsTargetConnection _connection;
            private readonly List<Action> _restore = new List<Action>();
            private bool _disposed;
            public string Owner { get; }
            public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
            /// <summary>Creates inert adapters for the validated connection without redirecting consumers or applying values.</summary>
            /// <param name="connection">The validated connection that owns these inert adapters.</param>
            public OwnedProvider(SettingsTargetConnection connection)
            {
                _connection = connection; Owner = connection._bindings[0].Definition.Describe().Owner;
                var registrations = new List<ForgeSettingRegistration>();
                foreach (var binding in connection._bindings)
                {
                    var path = SettingsFieldPath.Resolve(connection._target.GetType(), binding.Path); object original = null; ForgeSettingValue last = null; UnityEngine.Object ownedTarget = null;
                    Func<string> available = () =>
                    {
                        if (_disposed) return "This provider was released.";
                        string issue = connection.Unavailable(); if (issue != null) return issue;
                        try { path.Read(connection._runtimeTarget); return null; } catch (Exception error) { return error.Message; }
                    };
                    var adapter = new SettingsValueAdapter(() => path.Read(connection._runtimeTarget), value =>
                    {
                        if (available() != null) throw new InvalidOperationException(available());
                        if (ownedTarget == null) { ownedTarget = connection._runtimeTarget; original = path.ReadObject(ownedTarget); }
                        path.Write(ownedTarget, value); last = path.Read(ownedTarget);
                    }, availability: available, validate: (definition, value, projected) =>
                    {
                        try { path.ConvertValue(value); path.Read(connection._runtimeTarget); return null; } catch (Exception error) { return error.Message; }
                    }, timings: new[] { FORGE_SETTING_TIMING.AFTER_APPLY, FORGE_SETTING_TIMING.NEXT_SCENE, FORGE_SETTING_TIMING.NEXT_RUN, FORGE_SETTING_TIMING.RESTART });
                    _restore.Add(() => { if (ownedTarget != null && last != null && last.Equals(path.Read(ownedTarget))) path.WriteObject(ownedTarget, original); });
                    registrations.Add(new ForgeSettingRegistration(binding.Definition.Describe(), adapter));
                }
                Settings = registrations.AsReadOnly();
            }
            /// <summary>Restores owned values where still applicable and releases this connection’s provider registrations.</summary>
            public void Dispose()
            {
                if (_disposed) return;
                foreach (var restore in _restore) try { restore(); } catch (Exception error) { ForgeLog.Warning("Settings value cleanup: " + error.Message, FORGE_AUDIENCE.DEVELOPER, _connection, "Settings"); }
                _restore.Clear(); _disposed = true; _connection._providers.Remove(this);
            }
        }
        /// <summary>Disposes providers, restores owned references and releases the runtime copy and writer leases.</summary>
        private void ReleaseRuntime()
        {
            foreach (var provider in _providers.ToArray()) provider.Dispose();
            for (int i = _restoreReferences.Count - 1; i >= 0; i--) try { _restoreReferences[i](); } catch (Exception error) { ForgeLog.Warning("Settings reference cleanup: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); }
            _restoreReferences.Clear();
            _consumerPaths.Clear();
            if (_runtimeTarget is ScriptableObject && !ReferenceEquals(_runtimeTarget, _target)) Destroy(_runtimeTarget);
            _runtimeTarget = null;
            foreach (var release in _releaseLeases) release(); _releaseLeases.Clear(); Status = "Runtime target is not active.";
        }
        /// <summary>Disconnects registry observation, releases the runtime target and reports the connection change.</summary>
        private void OnDisable()
        {
            BrickHost.CurrentChanged -= ReconnectRuntime;
            if (_registry != null) _registry.Changed -= ReconnectRuntime;
            _registry = null;
            ReleaseRuntime();
            NotifyConnectionChanged();
        }
        /// <summary>Clears retained target-writer and private-copy ownership when Unity starts a new Play subsystem.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLeases() { _writers.Clear(); _copies.Clear(); }
    }
}
