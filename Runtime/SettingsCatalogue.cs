// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicit project selection of definitions exported by normal Unity asset references.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Catalogue", fileName = "DATA_Settings_Catalogue")]
    public sealed class SettingsCatalogue : ScriptableObject, IForgeSettingsCatalogue
    {
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Tooltip("Definitions included in this game's settings. No player value is written here."), Required, ListDrawerSettings(DefaultExpandedState = true)]
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Tooltip("Pure rules checked by menus, presets, loaded files and Apply.")]
        private SettingsRuleDefinition[] _rules = Array.Empty<SettingsRuleDefinition>();
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Tooltip("Optional dedicated runtime provider prefab. Created once by Settings; reference explicit scene owners through a scene host instead when required.")]
        private GameObject _providerPrefab;
        public GameObject ProviderPrefab => _providerPrefab;
        public IReadOnlyList<SettingDefinition> Definitions => Array.AsReadOnly(_definitions);
        public IReadOnlyList<SettingsRuleDefinition> Rules => Array.AsReadOnly(_rules);
        public IReadOnlyList<ForgeSettingDescriptor> DescribeSettings() => _definitions.Select(definition => definition != null ? definition.Describe() : throw new InvalidOperationException("Remove the missing catalogue definition.")).ToArray();
        /// <summary>Configures an authoring draft; callers own Unity Undo and targeted asset saving.</summary>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        public void Configure(params SettingDefinition[] definitions) { _definitions = (SettingDefinition[])definitions.Clone(); }
        /// <summary>Chooses the dedicated provider prefab instantiated by Settings. Scene owners do not use this reference.</summary>
        public void ConfigureProvider(GameObject prefab) { _providerPrefab = prefab; }
    }
}
