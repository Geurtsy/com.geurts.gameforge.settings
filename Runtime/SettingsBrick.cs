// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine.Scripting;
using UnityEngine.SceneManagement;
using System.Linq;

namespace Geurts.GameForge.Settings
{
    /// <summary>Publishes the settings coordinator through God; authoring and registration never apply game effects.</summary>
    [Brick, Preserve]
    public sealed class SettingsBrick : IBrick, IBrickSettingsValidation
    {
        /// <summary>Checks supported saved configuration while disabled or running, without starting services or repairing stored values.</summary>
        /// <param name="json">The complete object payload from this owner's settings envelope.</param>
        public void ValidateSettingsJson(string json) => BrickSettingsStore.ValidateJson<SettingsOptions>(json);

        /// <summary>The stable Unity Package Manager identity.</summary>
        public const string PackageId = "com.geurts.gameforge.settings";
        /// <summary>The version shared by the package manifest and God registration.</summary>
        public const string PackageVersion = "0.9.11";
        private SettingsService _service;
        private SettingsRuntimeHost _host;
        private SettingsOptions _runtimeOptions;
        /// <summary>The full name displayed in Game Forge God.</summary>
        public const string PackageName = "Geurts Game Forge Settings System";

        /// <summary>The package identity used by God's lifecycle coordinator.</summary>
        public string Id => PackageId;
        /// <summary>The package's full display name.</summary>
        public string DisplayName => PackageName;
        /// <summary>The installed implementation version.</summary>
        public string Version => PackageVersion;
        /// <summary>God is the sole mandatory Geurts brick; peer integrations remain optional.</summary>
        public string[] Dependencies => new[] { BrickHost.GodId };

        /// <summary>Publishes neutral capabilities and owns Play lifecycle storage for authored catalogues and optional late providers.</summary>
        /// <param name="context">God-owned lifetime, capability and developer-policy context.</param>
        public void Start(BrickContext context)
        {
            Stop();
            try
            {
                var options = context.Settings.Load<SettingsOptions>(PackageId);
                _service = new SettingsService(options);
                context.Provide<IForgeSettingsService>(_service);
                context.Provide<IForgeSettingsProviderRegistry>(_service);
                context.Provide<IForgeSettingsPresets>(_service);
                context.Provide<IForgeSettingsFiles>(_service);
                context.Provide<IForgeSettingsCapture>(_service);
                context.Provide<IForgeSettingsActivation>(_service);
                context.Own(ForgeDiagnostics.Register(new ForgeInspection
                {
                    Owner = PackageId, Id = "Settings.State." + System.Guid.NewGuid().ToString("N"), Label = "Settings state", Audience = FORGE_AUDIENCE.DEVELOPER,
                    Read = () => _service == null ? "Stopped" : "Definitions: " + _service.Snapshot().Count + "; Pending: " + _service.HasPending + "; Busy: " + _service.IsBusy
                }));
                if (UnityEngine.Application.isPlaying)
                {
                    _runtimeOptions = options;
                    SceneManager.sceneLoaded += AttachRuntime;
                    for (int index = 0; index < SceneManager.sceneCount; index++) AttachRuntime(SceneManager.GetSceneAt(index), LoadSceneMode.Additive);
                }
            }
            catch { Stop(); throw; }
        }

        /// <summary>Connects the Settings runtime host when the owning bootstrap scene is available.</summary>
        /// <param name="scene">The Unity scene whose load completed.</param>
        /// <param name="mode">Unity's load mode for the scene notification.</param>
        private void AttachRuntime(Scene scene, LoadSceneMode mode)
        {
            if (_host != null || _service == null || !scene.isLoaded) return;
            var bootstrap = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<ForgeBootstrap>(true)).FirstOrDefault();
            if (bootstrap == null) return;
            var gameObject = new UnityEngine.GameObject("CTRL_Settings_Runtime");
            SceneManager.MoveGameObjectToScene(gameObject, scene);
            gameObject.transform.SetParent(bootstrap.transform, false);
            _host = gameObject.AddComponent<SettingsRuntimeHost>();
            _host.Initialize(_service, _runtimeOptions, UnityEngine.Resources.LoadAll<SettingsCatalogue>(""));
        }

        /// <summary>Cancels the coordinator and releases its runtime host safely, including repeated shutdown.</summary>
        public void Stop()
        {
            SceneManager.sceneLoaded -= AttachRuntime;
            if (_host != null)
            {
                _host.Shutdown();
                UnityEngine.Object.Destroy(_host.gameObject);
            }
            _host = null;
            _service?.Dispose(); _service = null;
        }
    }
}
