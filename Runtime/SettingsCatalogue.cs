// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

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
        [SerializeField, ForgeSection("Input controls"), BoxGroup("Input controls/Values", false), Tooltip("Authored input selections included by this menu catalogue. Automatic setup fills these references without creating duplicate binding definition assets.")]
        private InputSelection[] _inputControls = Array.Empty<InputSelection>();
        public GameObject ProviderPrefab => _providerPrefab;
        public IReadOnlyList<SettingDefinition> Definitions => Array.AsReadOnly(_definitions);
        public IReadOnlyList<SettingsRuleDefinition> Rules => Array.AsReadOnly(_rules);
        /// <summary>Returns the provider&apos;s current setting descriptors without applying player values.</summary>
        /// <returns>The IReadOnlyList&lt;ForgeSettingDescriptor&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<ForgeSettingDescriptor> DescribeSettings()
        {
            var definitions = _definitions.Select(definition => definition != null ? definition.Describe() : throw new InvalidOperationException("Remove the missing catalogue definition.")).ToList();
            foreach (var selection in _inputControls)
            {
                if (selection == null || !selection.Source) throw new InvalidOperationException("Assign the input catalogue's authored action asset.");
                using (var provider = new SettingsInputProvider(selection.Owner, selection.Source, selection.GameplayMaps))
                    definitions.AddRange(provider.Settings.Select(setting => setting.Definition));
            }
            return definitions.ToArray();
        }
        /// <summary>Configures an authoring draft; callers own Unity Undo and targeted asset saving.</summary>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        public void Configure(params SettingDefinition[] definitions) { _definitions = (SettingDefinition[])definitions.Clone(); }
        /// <summary>Chooses the dedicated provider prefab instantiated by Settings. Scene owners do not use this reference.</summary>
        /// <param name="prefab">Caller-supplied GameObject input selecting the prefab for this operation.</param>
        public void ConfigureProvider(GameObject prefab) { _providerPrefab = prefab; }

        /// <summary>Includes a selected input owner's dynamic binding rows without storing scene references or changing source actions.</summary>
        public void ConfigureInput(InputActionAsset source, string owner, params string[] gameplayMaps)
        {
            if (!source || !ForgeSettingDescriptor.ValidId(owner) || gameplayMaps == null || gameplayMaps.Length == 0) throw new ArgumentException("Select an action asset, stable owner and gameplay maps.");
            using (var provider = new SettingsInputProvider(owner, source, gameplayMaps)) { _ = provider.Settings.Count; }
            _inputControls = _inputControls.Where(selection => selection.Owner != owner).Concat(new[] { new InputSelection { Source = source, Owner = owner, GameplayMaps = (string[])gameplayMaps.Clone() } }).ToArray();
        }

        /// <summary>Typed authored input source and its persistence/context boundary, independent of any scene instance.</summary>
        [Serializable]
        private sealed class InputSelection
        {
            [Required, Tooltip("Original authored Input Actions asset; player edits never modify it.")]
            public InputActionAsset Source;
            [Required, Tooltip("Stable Settings input owner identity matching the runtime connection.")]
            public string Owner;
            [Tooltip("Only these gameplay maps appear in this catalogue; keep UI navigation separate.")]
            public string[] GameplayMaps = Array.Empty<string>();
        }
    }
}
