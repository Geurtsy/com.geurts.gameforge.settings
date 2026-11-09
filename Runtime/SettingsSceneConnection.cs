// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Inspector wiring for existing camera and terrain adapters; the host owns connection and restoration.</summary>
    public sealed class SettingsSceneConnection : SettingsProviderSource
    {
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Required, Tooltip("Definitions sharing one owner and supported camera or terrain adapter keys.")]
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Explicit scene camera. No camera is searched for or created.")]
        private Camera _camera = default;
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Explicit scene terrain. Its authored TerrainData is never modified.")]
        private Terrain _terrain = default;
        /// <summary>Creates inert adapters for the selected scene targets.</summary>
        /// <returns>An inert provider whose registration does not apply effects.</returns>
        public override IForgeSettingsProvider CreateProvider()
        {
            if (_definitions.Length == 0 || !_definitions[0]) throw new InvalidOperationException("Assign at least one scene setting definition.");
            return new SettingsSceneProvider(_definitions[0].Describe().Owner, _definitions, _camera, _terrain);
        }
    }
}
