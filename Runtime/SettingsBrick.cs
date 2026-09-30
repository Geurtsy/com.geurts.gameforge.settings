// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Settings
{
    /// <summary>Publishes the settings coordinator through God; authoring and registration never apply game effects.</summary>
    [Brick, Preserve]
    public sealed class SettingsBrick : IBrick
    {
        /// <summary>The stable Unity Package Manager identity.</summary>
        public const string PackageId = "com.geurts.gameforge.settings";
        /// <summary>The version shared by the package manifest and God registration.</summary>
        public const string PackageVersion = "0.3.0";
        private SettingsService _service;
        private SettingsRuntimeHost _host;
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
                    var catalogues = UnityEngine.Resources.LoadAll<SettingsCatalogue>("");
                        var gameObject = new UnityEngine.GameObject("Geurts Settings Runtime");
                        UnityEngine.Object.DontDestroyOnLoad(gameObject);
                        _host = gameObject.AddComponent<SettingsRuntimeHost>();
                        _host.Initialize(_service, options, catalogues);

                }
            }
            catch { Stop(); throw; }
        }

        /// <summary>Cancels the coordinator and releases its runtime host safely, including repeated shutdown.</summary>
        public void Stop()
        {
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
