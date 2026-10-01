// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicit scene adapter source. Creating its provider must not apply values.</summary>
    public abstract class SettingsProviderSource : MonoBehaviour
    {
        public event Action ConnectionChanged;
        protected void NotifyConnectionChanged() => ConnectionChanged?.Invoke();
        /// <summary>Builds a provider from explicitly assigned scene owners and definitions.</summary>
        /// <returns>An inert provider whose registration does not apply effects.</returns>
        public abstract IForgeSettingsProvider CreateProvider();
    }

    /// <summary>Aggregates explicitly selected scene sources per owner and reconnects without mutating authored assets.</summary>
    [DisallowMultipleComponent]
    public sealed class SettingsProviderHost : MonoBehaviour
    {
        [SerializeField, Required, Tooltip("Explicit adapter sources. Same-owner sources are registered together; no scene search occurs.")]
        private SettingsProviderSource[] _sources = Array.Empty<SettingsProviderSource>();
        private readonly List<IDisposable> _registrations = new List<IDisposable>();
        private readonly List<IDisposable> _owned = new List<IDisposable>();
        private BrickRegistry _registry;
        private IForgeSettingsProviderRegistry _service;
        private bool _connecting;
        private double _nextCheck;
        public IReadOnlyList<SettingsProviderSource> Sources => Array.AsReadOnly(_sources);
        [ShowInInspector, ReadOnly] public string Status { get; private set; } = "Waiting for Play Mode.";

        /// <summary>Assigns sources before enabling. The caller owns persistence of this scene configuration.</summary>
        /// <param name="sources">Explicit scene provider sources.</param>
        public void Configure(params SettingsProviderSource[] sources)
        { if (_service != null) throw new InvalidOperationException("Disable the provider host before reconfiguring."); _sources = (SettingsProviderSource[])sources.Clone(); }
        private void OnEnable()
        { foreach (var source in _sources.Where(source => source != null).Distinct()) source.ConnectionChanged += SourcesChanged; if (Application.isPlaying) Reconnect(); }
        private void SourcesChanged() { Release(); if (Application.isPlaying) Reconnect(); }
        private void Start() { if (Application.isPlaying) Reconnect(); }
        private void Update()
        {
            if (Time.realtimeSinceStartupAsDouble < _nextCheck) return;
            _nextCheck = Time.realtimeSinceStartupAsDouble + 0.5;
            if (!ReferenceEquals(_registry, BrickHost.Current)) Reconnect();
        }
        /// <summary>Connects to the running optional Settings service; never starts a brick or captures defaults.</summary>
        [Button("Reconnect provider")]
        public void Reconnect()
        {
            if (!Application.isPlaying || !isActiveAndEnabled || _connecting) return;
            if (!ReferenceEquals(_registry, BrickHost.Current))
            {
                if (_registry != null) _registry.Changed -= Reconnect;
                Release(); _registry = BrickHost.Current;
                if (_registry != null) _registry.Changed += Reconnect;
            }
            IForgeSettingsProviderRegistry service = null; _registry?.TryGet(out service);
            if (ReferenceEquals(service, _service)) return;
            _connecting = true;
            try
            {
                Release();
                if (service == null) { Status = "Settings provider is unavailable."; return; }
                var providers = new List<IForgeSettingsProvider>();
                foreach (var source in _sources)
                {
                    if (source == null || !source.isActiveAndEnabled) throw new InvalidOperationException("Assign enabled adapter sources before connecting.");
                    var provider = source.CreateProvider(); providers.Add(provider);
                    if (provider is IDisposable owned) _owned.Add(owned);
                }
                foreach (var group in providers.GroupBy(provider => provider.Owner))
                    _registrations.Add(service.Register(new SettingsProvider(group.Key, group.SelectMany(provider => provider.Settings))));
                if (service is SettingsService coordinator)
                    foreach (var rule in providers.OfType<ISettingsRule>()) _registrations.Add(coordinator.RegisterRule(rule));
                _service = service; Status = "Connected. Values activate through Settings boundaries.";
            }
            catch (Exception error) { Release(); Status = error.Message; ForgeLog.Warning("Settings provider: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); }
            finally { _connecting = false; }
        }
        private void Release()
        {
            _service = null;
            for (int index = _registrations.Count - 1; index >= 0; index--) ReleaseOne(_registrations[index]);
            _registrations.Clear();
            for (int index = _owned.Count - 1; index >= 0; index--) ReleaseOne(_owned[index]);
            _owned.Clear();
        }
        private void ReleaseOne(IDisposable resource)
        { try { resource.Dispose(); } catch (Exception error) { ForgeLog.Warning("Settings owner teardown failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); } }
        private void OnDisable()
        { foreach (var source in _sources.Where(source => source != null).Distinct()) source.ConnectionChanged -= SourcesChanged; if (_registry != null) _registry.Changed -= Reconnect; _registry = null; Release(); Status = "Provider stopped."; }
    }
}
