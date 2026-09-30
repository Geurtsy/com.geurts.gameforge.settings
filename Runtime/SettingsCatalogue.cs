// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicit project selection of definitions exported by normal Unity asset references.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Catalogue", fileName = "GeurtsSettingsCatalogue")]
    public sealed class SettingsCatalogue : ScriptableObject
    {
        [SerializeField, Tooltip("Definitions included in this game's settings. No player value is written here."), Required, ListDrawerSettings(DefaultExpandedState = true)]
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        [SerializeField, Tooltip("Pure rules checked by menus, presets, loaded files and Apply.")]
        private SettingsRuleDefinition[] _rules = Array.Empty<SettingsRuleDefinition>();
        [SerializeField, Tooltip("Optional dedicated runtime provider prefab. Created once by Settings; reference explicit scene owners through a scene host instead when required.")]
        private GameObject _providerPrefab;
        public GameObject ProviderPrefab => _providerPrefab;
        public IReadOnlyList<SettingDefinition> Definitions => Array.AsReadOnly(_definitions);
        public IReadOnlyList<SettingsRuleDefinition> Rules => Array.AsReadOnly(_rules);
        /// <summary>Configures an authoring draft; callers own Unity Undo and targeted asset saving.</summary>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        public void Configure(params SettingDefinition[] definitions) { _definitions = (SettingDefinition[])definitions.Clone(); }
    }
}
