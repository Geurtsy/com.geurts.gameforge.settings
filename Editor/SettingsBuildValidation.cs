// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Validates project definition identities and defaults before a player build.</summary>
    public sealed class SettingsBuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        /// <summary>Fails a build with actionable asset paths for invalid metadata.</summary>
        public void OnPreprocessBuild(BuildReport report)
        { var errors = ValidateDefinitions(); if (errors.Length > 0) throw new BuildFailedException(string.Join("\n", errors)); }
        /// <summary>Read-only validation, also used by the central editor.</summary>
        public static string[] ValidateDefinitions()
        {
            var errors = new List<string>(); var ids = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (string guid in AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                try { var definition = AssetDatabase.LoadAssetAtPath<SettingDefinition>(path).Describe(); if (ids.TryGetValue(definition.Id, out string prior)) errors.Add(path + ": duplicate ID also in " + prior); else ids.Add(definition.Id, path); }
                catch (Exception error) { errors.Add(path + ": " + error.Message); }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:SettingsCatalogue", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                try
                {
                    var catalogue = AssetDatabase.LoadAssetAtPath<SettingsCatalogue>(path);
                    if (!path.Contains("/Resources/")) errors.Add(path + ": runtime catalogues must be included in a Resources directory.");
                    var providerReferences = catalogue.ProviderPrefab != null ? AssetDatabase.GetDependencies(AssetDatabase.GetAssetPath(catalogue.ProviderPrefab), true) : Array.Empty<string>();
                    var sceneReferences = EditorBuildSettings.scenes.Where(scene => scene.enabled).SelectMany(scene => AssetDatabase.GetDependencies(scene.path, true)).ToArray();
                    using (var service = new SettingsService())
                    {
                        foreach (var owner in catalogue.Definitions.Select(definition => definition != null ? definition.Describe() : throw new InvalidOperationException("Remove null definition references.")).GroupBy(definition => definition.Owner))
                            service.Register(new SettingsProvider(owner.Key, owner.Select(definition => new ForgeSettingRegistration(definition, new SettingsValueAdapter(() => definition.Default, _ => { })))));
                        foreach (var rule in catalogue.Rules) { if (rule == null) throw new InvalidOperationException("Remove null rule references."); service.RegisterRule(rule.Compile()); }
                        foreach (var conflict in service.Validate()) errors.Add(path + ": " + conflict.Reason);
                        foreach (var definition in catalogue.Definitions)
                        {
                            var descriptor = definition.Describe(); string codec = SettingsAdapters.ExpectedCodec(definition.Adapter);
                            if (codec != null && descriptor.Default.Codec != codec) errors.Add(path + ": " + descriptor.Id + " needs " + codec + " for adapter " + definition.Adapter);
                            if (definition.Adapter.StartsWith("display.", StringComparison.Ordinal) && (!descriptor.DisplayRisky || descriptor.Timing != FORGE_SETTING_TIMING.AFTER_APPLY)) errors.Add(path + ": display configuration requires risky After Apply confirmation.");
                            if (string.IsNullOrWhiteSpace(definition.Adapter)) errors.Add(path + ": " + descriptor.Id + " has no behavior adapter.");
                            if (codec == null && !definition.OptionalProvider && !providerReferences.Contains(AssetDatabase.GetAssetPath(definition)) && !sceneReferences.Contains(AssetDatabase.GetAssetPath(definition)))
                                errors.Add(path + ": required external adapter for " + descriptor.Id + " has no definition reference in an included scene or the catalogue's provider prefab. Connect a SettingsProviderHost or explicitly mark the provider optional.");
                            if (descriptor.UiHint != "" && descriptor.UiHint != "slider") errors.Add(path + ": " + descriptor.Id + " uses an unknown built-in UI hint.");
                            if (descriptor.UiHint == "slider" && ((descriptor.Default.Type != FORGE_SETTING_TYPE.INTEGER && descriptor.Default.Type != FORGE_SETTING_TYPE.FLOAT) || double.IsInfinity(descriptor.Minimum) || double.IsInfinity(descriptor.Maximum) || descriptor.Minimum >= descriptor.Maximum || Math.Abs(descriptor.Minimum) > float.MaxValue || Math.Abs(descriptor.Maximum) > float.MaxValue))
                                errors.Add(path + ": " + descriptor.Id + " needs finite representable numeric slider bounds.");
                        }
                    }
                }
                catch (Exception error) { errors.Add(path + ": " + error.Message); }
            }
            return errors.ToArray();
        }
    }
    /// <summary>Uses the canonical themed Odin inspector without duplicating its property/Undo workflow.</summary>
    [CustomEditor(typeof(SettingDefinition)), CanEditMultipleObjects]
    public sealed class SettingDefinitionInspector : ForgeThemedEditor { }
    /// <summary>Uses the same canonical themed Odin inspector for catalogue references.</summary>
    [CustomEditor(typeof(SettingsCatalogue)), CanEditMultipleObjects]
    public sealed class SettingsCatalogueInspector : ForgeThemedEditor { }
    /// <summary>Uses the canonical themed Odin inspector for shared validation rules.</summary>
    [CustomEditor(typeof(SettingsRuleDefinition)), CanEditMultipleObjects]
    public sealed class SettingsRuleDefinitionInspector : ForgeThemedEditor { }
    /// <summary>Provides the shared Forge theme for reusable categories.</summary>
    [CustomEditor(typeof(SettingsCategory))] public sealed class SettingsCategoryInspector : ForgeThemedEditor { }
    /// <summary>Provides the shared Forge theme for reusable linked groups.</summary>
    [CustomEditor(typeof(SettingsLinkedGroup))] public sealed class SettingsLinkedGroupInspector : ForgeThemedEditor { }
    /// <summary>Provides the shared Forge theme for explicit scene adapter sources.</summary>
    [CustomEditor(typeof(SettingsProviderSource), true)] public sealed class SettingsProviderSourceInspector : ForgeThemedEditor { }
    /// <summary>Provides the shared Forge theme for the provider host.</summary>
    [CustomEditor(typeof(SettingsProviderHost))] public sealed class SettingsProviderHostInspector : ForgeThemedEditor { }
}
