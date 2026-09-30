// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.Settings.Editor;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Checks the real beginner authoring path without desktop input or a live scene.</summary>
    public sealed class SettingsBeginnerWindowTests
    {
        /// <summary>Saving and including a draft updates only observed setup steps and never claims a gameplay test passed.</summary>
        [Test]
        public void ExplicitSaveAndIncludeUpdateStepsWithoutApplyingEffects()
        {
            bool projectExisted = AssetDatabase.IsValidFolder("Assets/_Project");
            bool settingsExisted = AssetDatabase.IsValidFolder("Assets/_Project/Settings");
            bool resourcesExisted = AssetDatabase.IsValidFolder("Assets/_Project/Settings/Resources");
            string[] before = AssetDatabase.GetAllAssetPaths();
            int frameRate = Application.targetFrameRate;
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            SettingDefinition definition = null; string cataloguePath = null;
            try
            {
                window.Show(); window.CreateGUI();
                Assert.That(window.rootVisualElement.Q<Foldout>("advanced_tools").value, Is.False);
                Assert.That(StepButton(window, "include_step").enabledSelf, Is.False);
                Assert.That(StepButton(window, "test_step").enabledSelf, Is.False);
                Invoke(window, "PrepareDraft");
                definition = Field<SettingDefinition>(window, "_draft");
                Assert.That(AssetDatabase.Contains(definition), Is.False);
                Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EquivalentTo(before));
                Assert.That(definition.Id, Is.EqualTo(SettingsBrick.PackageId + ".frame_rate_limit"));
                Assert.That(window.rootVisualElement.Q<Foldout>("advanced_definition").value, Is.False);
                // A unique key avoids interfering with pre-existing validation assets.
                using (var serialized = new SerializedObject(definition))
                { serialized.FindProperty("_id").stringValue = "game.beginner_test_" + Guid.NewGuid().ToString("N"); serialized.ApplyModifiedPropertiesWithoutUndo(); }
                Invoke(window, "CreateDraft");
                Assert.That(window.rootVisualElement.Q<Label>("authoring-status").text, Does.StartWith("Saved"));
                Assert.That(AssetDatabase.GetAssetPath(definition), Does.StartWith("Assets/_Project/Settings/"));
                Assert.That(StepText(window, "create_step"), Does.Contain("✓ Saved"));
                Assert.That(StepButton(window, "include_step").enabledSelf, Is.True);
                Invoke(window, "CreateCatalogue");
                cataloguePath = AssetDatabase.FindAssets("t:SettingsCatalogue", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
                    .Single(path => path.Contains("/Resources/") && AssetDatabase.LoadAssetAtPath<SettingsCatalogue>(path).Definitions.Contains(definition));
                Assert.That(StepText(window, "include_step"), Does.Contain("✓ Included"));
                Assert.That(StepButton(window, "test_step").enabledSelf, Is.True);
                Assert.That(StepText(window, "test_step"), Does.Contain("Not checked"));
                Assert.That(Application.targetFrameRate, Is.EqualTo(frameRate));
                var includedPaths = AssetDatabase.GetAllAssetPaths(); Invoke(window, "CreateCatalogue");
                Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EquivalentTo(includedPaths), "A stale click must not create a second adoption list.");
                AssetDatabase.DeleteAsset(cataloguePath); cataloguePath = null;
                Invoke(window, "RefreshDefinitions");
                Assert.That(StepText(window, "include_step"), Does.Contain("Not included"));
                Assert.That(StepButton(window, "test_step").enabledSelf, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(window);
                if (cataloguePath != null) AssetDatabase.DeleteAsset(cataloguePath);
                if (definition != null && AssetDatabase.Contains(definition)) AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(definition));
                if (!resourcesExisted) AssetDatabase.DeleteAsset("Assets/_Project/Settings/Resources");
                if (!settingsExisted) AssetDatabase.DeleteAsset("Assets/_Project/Settings");
                if (!projectExisted) AssetDatabase.DeleteAsset("Assets/_Project");
            }
        }
        /// <summary>The second starter remains an inert unsaved draft and does not alter application background policy.</summary>
        [Test]
        public void StarterSelectionDoesNotApplyOrCreateFiles()
        {
            bool background = Application.runInBackground; string[] before = AssetDatabase.GetAllAssetPaths();
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI(); Invoke(window, "PrepareDraft");
                window.rootVisualElement.Q<DropdownField>("starter_choice").value = "Run while unfocused";
                var draft = Field<SettingDefinition>(window, "_draft");
                Assert.That(draft.Id, Is.EqualTo(SettingsBrick.PackageId + ".run_while_unfocused"));
                Assert.That(draft.Adapter, Is.EqualTo("performance.runInBackground"));
                Assert.That(AssetDatabase.Contains(draft), Is.False);
                Assert.That(Application.runInBackground, Is.EqualTo(background));
                Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EquivalentTo(before));
            }
            finally { Object.DestroyImmediate(window); }
        }
        /// <summary>A project preflight exception is visible and retryable instead of escaping the beginner action.</summary>
        [Test]
        public void MissingBuildSceneReportsFailureAndNextActionClearsSeverity()
        {
            var scenes = EditorBuildSettings.scenes;
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI();
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/beginner_missing_" + Guid.NewGuid().ToString("N") + ".unity", true) };
                Invoke(window, "CheckSetup");
                var status = window.rootVisualElement.Q<Label>("authoring-status");
                Assert.That(status.text, Does.StartWith("Check failed:"));
                Assert.That(status.text, Does.Contain("Check setup again"));
                Assert.That(status.style.color.value, Is.EqualTo(ForgeEditorTheme.Error));
                Invoke(window, "PrepareDraft");
                Assert.That(status.style.color.value, Is.EqualTo(ForgeEditorTheme.Text));
            }
            finally { EditorBuildSettings.scenes = scenes; Object.DestroyImmediate(window); }
        }
        private static Button StepButton(SettingsWindow window, string name) => window.rootVisualElement.Q(name).Q<Button>();
        private static string StepText(SettingsWindow window, string name) => string.Join(" ", window.rootVisualElement.Q(name).Query<Label>().ToList().Select(label => label.text));
        private static T Field<T>(SettingsWindow window, string name) => (T)typeof(SettingsWindow).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(window);
        private static void Invoke(SettingsWindow window, string method) => typeof(SettingsWindow).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(window, null);
    }
}
