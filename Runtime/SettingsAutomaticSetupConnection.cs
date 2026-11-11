// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Sirenix.OdinInspector;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Retains the explicit catalogue and host identity of one automatic setup for safe subsequent reviews.</summary>
    [DisallowMultipleComponent]
    public sealed class SettingsAutomaticSetupConnection : MonoBehaviour
    {
        [SerializeField, Required, ForgeSection("Setup"), BoxGroup("Setup/Values", false), Tooltip("Runtime catalogue created or selected by automatic setup.")]
        private SettingsCatalogue _catalogue = default;
        [SerializeField, Required, ForgeSection("Setup"), BoxGroup("Setup/Values", false), Tooltip("Host registering this setup's explicit scene providers.")]
        private SettingsProviderHost _host = default;
        public SettingsCatalogue Catalogue => _catalogue;
        public SettingsProviderHost Host => _host;
        [ShowInInspector, FoldoutGroup("Help"), MultiLineProperty]
        private string Help => "Automatic setup creates definitions and connects engine, camera, input and supported rendering providers. Connect the catalogue to your settings UI and save this scene. Rerun Review Automatic Setup to add missing definitions; existing defaults and connections are preserved. Keep this object in its owning loaded scene.";

        /// <summary>Records setup ownership without registering providers or applying settings.</summary>
        public void Configure(SettingsCatalogue catalogue, SettingsProviderHost host)
        { _catalogue = catalogue; _host = host; }
    }
}
