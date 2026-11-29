// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Validates project definition identities and defaults before a player build.</summary>
    public sealed class SettingsBuildValidation : IPreprocessBuildWithReport
    {
        public int callbackOrder => 0;
        /// <summary>Fails a build with actionable asset paths for invalid metadata.</summary>
        /// <param name="report">Unity build report for the candidate player.</param>
        public void OnPreprocessBuild(BuildReport report)
        { var errors = ValidateDefinitions(); if (errors.Length > 0) throw new BuildFailedException(string.Join("\n", errors)); }
        /// <summary>Read-only validation, also used by the central editor.</summary>
        /// <returns>The validate definitions result described above.</returns>
        public static string[] ValidateDefinitions()
        {
            var errors = new List<string>(); var ids = new Dictionary<string, string>(StringComparer.Ordinal);
            var catalogues = AssetDatabase.FindAssets("t:SettingsCatalogue", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<SettingsCatalogue>).Where(catalogue => catalogue != null).ToArray();
            var connectedScenes = new HashSet<SettingDefinition>();
            foreach (var scene in EditorBuildSettings.scenes.Where(scene => scene.enabled))
            {
                var preview = EditorSceneManager.OpenPreviewScene(scene.path);
                try { foreach (var root in preview.GetRootGameObjects()) CollectConnectedDefinitions(root, connectedScenes); }
                finally { EditorSceneManager.ClosePreviewScene(preview); }
            }
            foreach (string guid in AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                try { var definition = AssetDatabase.LoadAssetAtPath<SettingDefinition>(path).Describe(); if (ids.TryGetValue(definition.Id, out string prior)) errors.Add(path + ": duplicate ID also in " + prior); else ids.Add(definition.Id, path); }
                catch (Exception error) { errors.Add(path + ": " + error.Message); }
            }
            try
            {
                using (var service = new SettingsService())
                {
                    foreach (var owner in catalogues.SelectMany(catalogue => catalogue.Definitions).Distinct().Select(definition => definition != null ? definition.Describe() : throw new InvalidOperationException("Remove null definition references.")).GroupBy(definition => definition.Owner))
                        service.Register(new SettingsProvider(owner.Key, owner.Select(definition => new ForgeSettingRegistration(definition, new SettingsValueAdapter(() => definition.Default, _ => { })))));
                    foreach (var rule in catalogues.SelectMany(catalogue => catalogue.Rules).Distinct()) { if (rule == null) throw new InvalidOperationException("Remove null rule references."); service.RegisterRule(rule.Compile()); }
                    foreach (var conflict in service.Validate()) errors.Add("Runtime catalogues: " + conflict.Reason);
                }
            }
            catch (Exception error) { errors.Add("Runtime catalogues: " + error.Message); }
            foreach (var catalogue in catalogues)
            {
                string path = AssetDatabase.GetAssetPath(catalogue);
                try
                {
                    foreach (var group in catalogue.Definitions.Where(definition => definition != null && (definition.Adapter == "display.mode" || definition.Adapter == "display.resolution" || definition.Adapter == "display.windowSize" || definition.Adapter == "display.refreshRate" || definition.Adapter == "display.monitor")).GroupBy(definition => definition.Describe().Group))
                        _ = new SettingsDisplayGroup(group);
                    if (!path.Contains("/Resources/")) errors.Add(path + ": runtime catalogues must be included in a Resources directory.");
                    var connected = new HashSet<SettingDefinition>(connectedScenes);
                    if (catalogue.ProviderPrefab != null) CollectConnectedDefinitions(catalogue.ProviderPrefab, connected);
                    {
                        foreach (var definition in catalogue.Definitions)
                        {
                            var descriptor = definition.Describe(); string codec = SettingsAdapters.ExpectedCodec(definition.Adapter);
                            if (codec != null && descriptor.Default.Codec != codec) errors.Add(path + ": " + descriptor.Id + " needs " + codec + " for adapter " + definition.Adapter);
                            var builtIn = SettingsAdapters.Create(definition.Adapter);
                            if (builtIn != null && !builtIn.Supports(descriptor.Timing)) errors.Add(path + ": " + descriptor.Id + " uses an activation timing its adapter cannot fulfill.");
                            if (definition.Adapter == "game.appliedValue" && (descriptor.DisplayRisky || descriptor.Group.Length > 0)) errors.Add(path + ": generic applied-value receivers cannot promise linked or display-risky domain transactions.");
                            if (definition.Adapter.StartsWith("display.", StringComparison.Ordinal) && (!descriptor.DisplayRisky || descriptor.Timing != FORGE_SETTING_TIMING.AFTER_APPLY)) errors.Add(path + ": display configuration requires risky After Apply confirmation.");
                            if (string.IsNullOrWhiteSpace(definition.Adapter)) errors.Add(path + ": " + descriptor.Id + " has no behavior adapter.");
                            if (codec == null && !definition.OptionalProvider && !connected.Contains(definition))
                                errors.Add(path + ": required external adapter for " + descriptor.Id + " has no definition reference in an included scene or the catalogue's provider prefab. Connect a SettingsProviderHost or explicitly mark the provider optional.");
                            if (descriptor.UiHint != "" && descriptor.UiHint != "slider") errors.Add(path + ": " + descriptor.Id + " uses an unknown built-in UI hint.");
                            if (descriptor.UiHint == "slider" && ((descriptor.Default.Type != FORGE_SETTING_TYPE.INTEGER && descriptor.Default.Type != FORGE_SETTING_TYPE.FLOAT) || double.IsInfinity(descriptor.Minimum) || double.IsInfinity(descriptor.Maximum) || descriptor.Minimum >= descriptor.Maximum || Math.Abs(descriptor.Minimum) > float.MaxValue || Math.Abs(descriptor.Maximum) > float.MaxValue))
                                errors.Add(path + ": " + descriptor.Id + " needs finite representable numeric slider bounds.");
                            if (descriptor.UiHint == "slider" && descriptor.Default.Type == FORGE_SETTING_TYPE.INTEGER && (descriptor.Minimum < int.MinValue || descriptor.Maximum > int.MaxValue)) errors.Add(path + ": integer slider bounds exceed Int32.");
                        }
                    }
                }
                catch (Exception error) { errors.Add(path + ": " + error.Message); }
            }
            return errors.ToArray();
        }
        /// <summary>Collects authored setting definitions referenced by active connections in one hierarchy.</summary>
        private static void CollectConnectedDefinitions(GameObject root, HashSet<SettingDefinition> connected)
        {
            foreach (var host in root.GetComponentsInChildren<SettingsProviderHost>(true))
            {
                if (!host.enabled || !AuthoredActive(host.transform)) continue;
                using (var serializedHost = new SerializedObject(host))
                {
                    var sources = serializedHost.FindProperty("_sources");
                    for (int index = 0; index < sources.arraySize; index++)
                    {
                        var source = sources.GetArrayElementAtIndex(index).objectReferenceValue as SettingsProviderSource;
                        if (source == null || !source.enabled || !AuthoredActive(source.transform)) continue;
                        using (var serializedSource = new SerializedObject(source))
                        {
                            var property = serializedSource.GetIterator();
                            while (property.Next(true))
                                if (property.propertyType == SerializedPropertyType.ObjectReference && property.objectReferenceValue is SettingDefinition definition) connected.Add(definition);
                        }
                    }
                }
            }
        }
        /// <summary>Checks the authored activation state of the target and its parent hierarchy.</summary>
        private static bool AuthoredActive(Transform target)
        { for (var current = target; current != null; current = current.parent) if (!current.gameObject.activeSelf) return false; return true; }
    }
    /// <summary>Preserves Odin's serialized/Undo workflow while evaluating every selected source through actual metadata rules.</summary>
    public abstract class SettingsAuthoringEditor : ForgeThemedEditor
    {
        /// <summary>Runs source validation for the selected assets and components without starting settings providers.</summary>
        protected override IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        { foreach (var item in targets) yield return SettingsAuthoringRules.Source(item); }
    }
    /// <summary>Uses the canonical themed Odin inspector without duplicating its property/Undo workflow.</summary>
    [CustomEditor(typeof(SettingDefinition)), CanEditMultipleObjects]
    public sealed class SettingDefinitionInspector : SettingsAuthoringEditor { }
    /// <summary>Uses the same canonical themed Odin inspector for catalogue references.</summary>
    [CustomEditor(typeof(SettingsCatalogue)), CanEditMultipleObjects]
    public sealed class SettingsCatalogueInspector : SettingsAuthoringEditor { }
    /// <summary>Uses the canonical themed Odin inspector for shared validation rules.</summary>
    [CustomEditor(typeof(SettingsRuleDefinition)), CanEditMultipleObjects]
    public sealed class SettingsRuleDefinitionInspector : SettingsAuthoringEditor { }
    /// <summary>Provides the shared Forge theme for reusable categories.</summary>
    [CustomEditor(typeof(SettingsCategory)), CanEditMultipleObjects] public sealed class SettingsCategoryInspector : SettingsAuthoringEditor { }
    /// <summary>Provides the shared Forge theme for reusable linked groups.</summary>
    [CustomEditor(typeof(SettingsLinkedGroup)), CanEditMultipleObjects] public sealed class SettingsLinkedGroupInspector : SettingsAuthoringEditor { }
    /// <summary>Provides the shared Forge theme for explicit scene adapter sources.</summary>
    [CustomEditor(typeof(SettingsProviderSource), true), CanEditMultipleObjects] public sealed class SettingsProviderSourceInspector : SettingsAuthoringEditor { }
    /// <summary>Provides the shared Forge theme for the provider host.</summary>
    [CustomEditor(typeof(SettingsProviderHost)), CanEditMultipleObjects] public sealed class SettingsProviderHostInspector : SettingsAuthoringEditor { }
    /// <summary>Uses the canonical Odin theme for automatic setup references and local Help.</summary>
    [CustomEditor(typeof(SettingsAutomaticSetupConnection)), CanEditMultipleObjects] public sealed class SettingsAutomaticSetupConnectionInspector : SettingsAuthoringEditor { }
}
