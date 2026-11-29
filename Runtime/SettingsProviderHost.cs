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
        /// <summary>Notifies the host that this source's provider connection needs to be reviewed.</summary>
        protected void NotifyConnectionChanged() => ConnectionChanged?.Invoke();
        /// <summary>Builds a provider from explicitly assigned scene owners and definitions.</summary>
        /// <returns>An inert provider whose registration does not apply effects.</returns>
        public abstract IForgeSettingsProvider CreateProvider();
    }

    /// <summary>Aggregates explicitly selected scene sources per owner and reconnects without mutating authored assets.</summary>
    [DisallowMultipleComponent]
    public sealed class SettingsProviderHost : MonoBehaviour
    {
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Required, Tooltip("Explicit adapter sources. Same-owner sources are registered together; no scene search occurs.")]
        private SettingsProviderSource[] _sources = Array.Empty<SettingsProviderSource>();
        private readonly List<IDisposable> _registrations = new List<IDisposable>();
        private readonly List<IDisposable> _owned = new List<IDisposable>();
        private readonly Dictionary<SettingsProviderSource, IForgeSettingsProvider> _providers = new Dictionary<SettingsProviderSource, IForgeSettingsProvider>();
        private BrickRegistry _registry;
        private IForgeSettingsProviderRegistry _service;
        private bool _connecting;
        private bool _sourcesChanged;
        private double _nextCheck;
        public IReadOnlyList<SettingsProviderSource> Sources => Array.AsReadOnly(_sources);
        [ShowInInspector, ReadOnly] public string Status { get; private set; } = "Waiting for Play Mode.";

        /// <summary>Assigns sources before enabling. The caller owns persistence of this scene configuration.</summary>
        /// <param name="sources">Explicit scene provider sources.</param>
        public void Configure(params SettingsProviderSource[] sources)
        { if (_service != null) throw new InvalidOperationException("Disable the provider host before reconfiguring."); _sources = (SettingsProviderSource[])sources.Clone(); }
        /// <summary>Observes each configured source and connects to the running owner during play.</summary>
        private void OnEnable()
        { foreach (var source in _sources.Where(source => source != null).Distinct()) source.ConnectionChanged += SourcesChanged; if (Application.isPlaying) Reconnect(); }
        /// <summary>Marks provider sources changed and reconnects them during play.</summary>
        private void SourcesChanged() { _sourcesChanged = true; if (Application.isPlaying) Reconnect(); }
        /// <summary>Retries provider connection after independent scene startup callbacks.</summary>
        private void Start() { if (Application.isPlaying) Reconnect(); }
        /// <summary>Checks periodically for replacement of the registry when its previous callbacks are unavailable.</summary>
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
            bool sameService = ReferenceEquals(service, _service);
            if (sameService && !_sourcesChanged) return;
            _connecting = true;
            try
            {
                if (sameService) ReleaseRegistrations(); else Release();
                _sourcesChanged = false;
                if (service == null) { Status = "Settings provider is unavailable."; return; }
                foreach (var source in _providers.Keys.Where(source => source == null || !source.isActiveAndEnabled || !_sources.Contains(source)).ToArray())
                { if (_providers[source] is IDisposable owned) { ReleaseOne(owned); _owned.Remove(owned); } _providers.Remove(source); }
                var providers = new List<IForgeSettingsProvider>();
                foreach (var source in _sources.Distinct())
                {
                    if (source == null) throw new InvalidOperationException("A required adapter source is missing. Repair the provider host's selected sources.");
                    if (!source.isActiveAndEnabled) continue;
                    if (!_providers.TryGetValue(source, out var provider))
                    { provider = source.CreateProvider(); _providers.Add(source, provider); if (provider is IDisposable owned) _owned.Add(owned); }
                    providers.Add(provider);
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
        /// <summary>Releases registrations before disposing owned providers in reverse order.</summary>
        private void Release()
        {
            ReleaseRegistrations();
            for (int index = _owned.Count - 1; index >= 0; index--) ReleaseOne(_owned[index]);
            _owned.Clear(); _providers.Clear();
        }
        /// <summary>Detaches registration and rule tokens while retaining provider objects for a same-owner refresh.</summary>
        private void ReleaseRegistrations()
        { _service = null; for (int index = _registrations.Count - 1; index >= 0; index--) ReleaseOne(_registrations[index]); _registrations.Clear(); }
        /// <summary>Disposes one owned resource and reports teardown failures without abandoning remaining cleanup.</summary>
        /// <param name="resource">The owned registration or provider being released.</param>
        private void ReleaseOne(IDisposable resource)
        { try { resource.Dispose(); } catch (Exception error) { ForgeLog.Warning("Settings owner teardown failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); } }
        /// <summary>Unsubscribes from provider sources and the registry and releases this host's resources.</summary>
        private void OnDisable()
        { foreach (var source in _sources.Where(source => source != null).Distinct()) source.ConnectionChanged -= SourcesChanged; if (_registry != null) _registry.Changed -= Reconnect; _registry = null; Release(); Status = "Provider stopped."; }
    }
}
