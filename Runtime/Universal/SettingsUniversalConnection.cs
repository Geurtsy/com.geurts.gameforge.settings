// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Geurts.GameForge.Settings.Universal
{
    /// <summary>Optional URP Inspector wiring. Pipeline and Volume sources may share an owner through SettingsProviderHost.</summary>
    public sealed class SettingsUniversalConnection : SettingsProviderSource
    {
        [SerializeField, Tooltip("Enable for Volume settings; otherwise binds active URP asset configuration.")]
        private bool _volumeSettings;
        [SerializeField, Tooltip("Explicit definitions with supported URP or Volume adapter keys and one shared owner.")]
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        [SerializeField, Tooltip("Explicit runtime Volume owner, required for Volume settings.")]
        private Volume _volume;
        [SerializeField, Tooltip("Explicit URP camera, required for Volume settings.")]
        private UniversalAdditionalCameraData _camera;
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
