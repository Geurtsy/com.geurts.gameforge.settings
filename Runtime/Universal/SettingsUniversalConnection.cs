// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Geurts.GameForge.Settings.Universal
{
    /// <summary>Optional URP Inspector wiring. Pipeline and Volume sources may share an owner through SettingsProviderHost.</summary>
    public sealed class SettingsUniversalConnection : SettingsProviderSource
    {
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Enable for Volume settings; otherwise binds active URP asset configuration.")]
        private bool _volumeSettings = default;
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Explicit definitions with supported URP or Volume adapter keys and one shared owner.")]
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Explicit runtime Volume owner, required for Volume settings.")]
        private Volume _volume = default;
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Explicit URP camera, required for Volume settings.")]
        private UniversalAdditionalCameraData _camera = default;
        /// <summary>Builds inert adapters; runtime clones are created only when an accepted value actually changes.</summary>
        /// <returns>An inert provider whose registration does not apply effects.</returns>
        public override IForgeSettingsProvider CreateProvider()
        {
            if (_definitions.Length == 0 || !_definitions[0]) throw new InvalidOperationException("Assign at least one rendering definition.");
            string owner = _definitions[0].Describe().Owner;
            return _volumeSettings ? (IForgeSettingsProvider)new SettingsVolumeProvider(owner, _volume, _camera, _definitions) : new SettingsUniversalProvider(owner, _definitions);
        }
    }
}
