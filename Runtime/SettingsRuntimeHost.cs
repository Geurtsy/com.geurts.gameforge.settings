// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Owned runtime initialization and low-frequency file checks; no authored asset writes.</summary>
    public sealed class SettingsRuntimeHost : MonoBehaviour
    {
        private SettingsService _service;
        private SettingsOptions _options;
        private readonly List<IDisposable> _providers = new List<IDisposable>();
        private readonly List<GameObject> _providerObjects = new List<GameObject>();
        private bool _initialized;
        private SettingsFileChanges _fileChanges;
        private bool _watcherWarning;
        private const float ObservationIntervalSeconds = 0.25f;
        private Coroutine _observation;
        private Task _observationWork;
        private readonly CancellationTokenSource _lifetime = new CancellationTokenSource();
        /// <summary>Supplies an existing coordinator and explicitly authored catalogues; executes no effect here.</summary>
        /// <param name="service">Optional shared Settings service.</param>
        /// <param name="options">Validated lifecycle and storage policy.</param>
        /// <param name="catalogues">Explicit runtime catalogues selected by the caller.</param>
        public void Initialize(SettingsService service, SettingsOptions options, SettingsCatalogue[] catalogues)
        {
            _service = service; _options = options;
            var known = new HashSet<string>(service.Snapshot().Select(state => state.Definition.Id));
            service.Declare(catalogues.SelectMany(catalogue => catalogue.Definitions).Distinct().Select(definition => definition.Describe()).Where(definition => !known.Contains(definition.Id)));
            foreach (var rule in catalogues.SelectMany(catalogue => catalogue.Rules).Distinct()) _providers.Add(service.RegisterRule(rule.Compile()));
            foreach (var owner in catalogues.SelectMany(catalogue => catalogue.Definitions).Distinct().Select(definition => (definition, descriptor: definition.Describe())).GroupBy(item => item.descriptor.Owner))
            {
                var registrations = new List<ForgeSettingRegistration>();
                var displayFields = owner.Where(item => item.definition.Adapter == "display.mode" || item.definition.Adapter == "display.resolution" || item.definition.Adapter == "display.windowSize" || item.definition.Adapter == "display.refreshRate" || item.definition.Adapter == "display.monitor").ToArray();
                foreach (var group in displayFields.GroupBy(item => item.descriptor.Group)) registrations.AddRange(new SettingsDisplayGroup(group.Select(item => item.definition), _options.DisplayTransitionSeconds).Settings);
                foreach (var item in owner.Except(displayFields))
                {
                    var adapter = item.definition.Adapter == "display.configuration" ? new SettingsDisplayAdapter(_options.DisplayTransitionSeconds) : SettingsAdapters.Create(item.definition.Adapter);
                    if (adapter == null) { ForgeLog.Warning("Settings adapter requires its owner provider: " + item.definition.Adapter, FORGE_AUDIENCE.DEVELOPER, item.definition, "Settings"); continue; }
                    registrations.Add(new ForgeSettingRegistration(item.descriptor, adapter));
                }
                if (registrations.Count > 0) _providers.Add(service.Register(new SettingsProvider(owner.Key, registrations)));
            }
            foreach (var prefab in catalogues.Select(catalogue => catalogue.ProviderPrefab).Where(prefab => prefab != null).Distinct())
            { var instance = Instantiate(prefab, transform); instance.name = prefab.name; _providerObjects.Add(instance); }
        }
        /// <summary>Initializes scoped storage and setting effects, then starts external-file observation.</summary>
        private async void Start()
        {
            if (_service == null) return;
            try
            {
                string root = Path.Combine(Application.persistentDataPath, "GeurtsGameForge", "GameSettings");
#if UNITY_EDITOR
                if (_options.IsolateEditorData) root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Library", "GeurtsGameForge", "SettingsPlayData");
#endif
                bool storageReady = false;
                try { _service.ConfigureStorage(new SettingsFileStore(root, _options.MaximumFileBytes, _options.BackupCount)); storageReady = true; }
                catch (Exception error) { _service.ReportStorageUnavailable(error.Message); }
                bool safe = Environment.GetCommandLineArgs().Contains("--geurts-settings-safe-start");
                if (safe)
                {
                    _service.UseTemporaryDefaults();
                    if (Application.platform == RuntimePlatform.WindowsPlayer)
                        await new SettingsDisplayAdapter(_options.DisplayTransitionSeconds).ApplyAsync(SettingsDisplayAdapter.Encode(Math.Min(1280, Display.main.systemWidth), Math.Min(720, Display.main.systemHeight), FullScreenMode.Windowed), _lifetime.Token);
                }
                await _service.InitializeAsync(_lifetime.Token); _lifetime.Token.ThrowIfCancellationRequested();
                if (storageReady) _fileChanges = new SettingsFileChanges(root, _options.FileQuietSeconds, _options.FilePollSeconds);
                _initialized = true;
                StartObservation(0.5f);
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
            catch (Exception error) { if (!_lifetime.IsCancellationRequested) ForgeLog.Error("Settings initialization failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); }
        }
        /// <summary>Checks for relevant external changes after the watcher or its fallback requests a read.</summary>
        private void CheckExternal()
        {
            if (!_initialized || _service.IsBusy || _fileChanges == null) return;
            if (_fileChanges.Degraded && !_watcherWarning) { _watcherWarning = true; ForgeLog.Warning("Settings file watcher is unavailable; using configured polling. Manual reload remains available.", FORGE_AUDIENCE.DEVELOPER, null, "Settings"); }
            if (_fileChanges.ShouldCheck() || _service.HasPendingExternalCheck) _service.CheckExternalChanges();
        }
        /// <summary>Resumes observation once an initialized runtime host is enabled.</summary>
        private void OnEnable() => StartObservation(ObservationIntervalSeconds);

        /// <summary>Stops scheduling checks while this host is disabled.</summary>
        private void OnDisable() => StopObservation();

        /// <summary>Starts the only observation schedule for an active, initialized host.</summary>
        /// <param name="initialDelay">Unscaled delay before its first observation.</param>
        private void StartObservation(float initialDelay)
        {
            if (_initialized && isActiveAndEnabled && _observation == null)
                _observation = StartCoroutine(ObserveRuntime(initialDelay));
        }

        /// <summary>Reuses one unscaled wait for the runtime observation cadence.</summary>
        /// <param name="initialDelay">Unscaled delay before the first observation.</param>
        /// <returns>The owned Unity timer pending between observation passes.</returns>
        private IEnumerator ObserveRuntime(float initialDelay)
        {
            var wait = new WaitForSecondsRealtime(initialDelay);
            while (true)
            {
                yield return wait;
                wait.waitTime = ObservationIntervalSeconds;
                if (_observationWork == null || _observationWork.IsCompleted)
                    _observationWork = ObserveOnceAsync();
            }
        }

        /// <summary>Cancels the timer so no new activation or file review can be admitted.</summary>
        private void StopObservation()
        {
            if (_observation == null) return;
            StopCoroutine(_observation);
            _observation = null;
        }

        /// <summary>Activates late providers and checks external changes, with one pass in flight across enable cycles.</summary>
        /// <returns>The observation task, retained until owned provider work settles.</returns>
        private async Task ObserveOnceAsync()
        {
            try
            {
                if (!_service.IsBusy && _service.HasNewProviders) await _service.ActivateNewProvidersAsync(_lifetime.Token);
                if (!_lifetime.IsCancellationRequested && isActiveAndEnabled) CheckExternal();
            }
            catch (OperationCanceledException) when (_lifetime.IsCancellationRequested) { }
            catch (Exception error) { if (!_lifetime.IsCancellationRequested) ForgeLog.Warning("Settings provider activation failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); }
        }
        /// <summary>Cancels runtime work and withdraws owned providers immediately, before the coordinator is disposed.</summary>
        public void Shutdown()
        {
            _initialized = false;
            StopObservation();
            _lifetime.Cancel();
            _fileChanges?.Dispose(); _fileChanges = null;
            foreach (var provider in _providers) try { provider.Dispose(); } catch (Exception error) { ForgeLog.Warning(error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Settings"); }
            _providers.Clear();
            foreach (var instance in _providerObjects)
                if (instance != null) { instance.SetActive(false); Destroy(instance); }
            _providerObjects.Clear();
            _service = null;
        }
        /// <summary>Shuts down provider work and file observation when Unity destroys the host.</summary>
        private void OnDestroy() { Shutdown(); }
    }
}
