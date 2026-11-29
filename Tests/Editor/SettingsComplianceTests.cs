// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.Settings.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises Settings Compliance behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsComplianceTests
    {
        /// <summary>Submits a named native button using its in-process click handler.</summary>
        private static void Submit(VisualElement root, string name)
        {
            var button = root.Q<Button>(name); Assert.That(button, Is.Not.Null, name); Assert.That(button.enabledInHierarchy, Is.True, name);
            using (var evt = NavigationSubmitEvent.GetPooled()) typeof(Clickable).GetMethod("Invoke", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(button.clickable, new object[] { evt });
        }
        /// <summary>Checks the control's parent chain for a container of the specified type.</summary>
        private static bool HasAncestor<T>(VisualElement value) where T : VisualElement
        { for (var parent = value.parent; parent != null; parent = parent.parent) if (parent is T) return true; return false; }

        /// <summary>Asserts policy Feedback Uses Runtime Admission And Never Normalizes using isolated fixture state.</summary>
        [Test] public void PolicyFeedbackUsesRuntimeAdmissionAndNeverNormalizes()
        {
            var policies = new SettingsOptions { DisplayConfirmationSeconds = double.NaN, AdapterTimeoutSeconds = 0, FileReadAttempts = 101, GameId = "" };
            string before = JsonUtility.ToJson(policies); var result = SettingsAuthoringRules.Options(policies);
            Assert.That(result.Findings.Count, Is.EqualTo(4)); Assert.Throws<ArgumentException>(policies.Validate);
            Assert.That(JsonUtility.ToJson(policies), Is.EqualTo(before)); Assert.That(double.IsNaN(policies.DisplayConfirmationSeconds), Is.True);
            policies.DisplayConfirmationSeconds = 15; policies.AdapterTimeoutSeconds = 10; policies.FileReadAttempts = 3; policies.GameId = "test.game";
            Assert.That(SettingsAuthoringRules.Options(policies).Findings, Is.Empty); Assert.DoesNotThrow(policies.Validate);
            Assert.That(ForgeSettingsValidationRegistry.Evaluate(policies, "Settings").State, Is.EqualTo(FORGE_AUTHORING_STATE.CHECKED));
        }
        /// <summary>Asserts metadata Review Cannot Authorize A Commit Or Invoke Provider Factories using isolated fixture state.</summary>
        [Test] public void MetadataReviewCannotAuthorizeACommitOrInvokeProviderFactories()
        {
            var scope = new GameObject("Settings metadata probe");
            using (var draft = new SettingsSetupDraft())
            {
                try
                {
                    var provider = scope.AddComponent<SettingsMetadataProbe>(); provider.Definition = draft.Definition; draft.ExistingProvider = provider; draft.Scope = scope;
                    var metadata = SettingsAuthoring.ReviewMetadata(draft);
                    Assert.That(metadata.Fingerprint, Is.Null); Assert.That(metadata.CanCommit, Is.False); Assert.That(provider.Created, Is.Zero); Assert.That(provider.Read, Is.Zero); Assert.That(provider.Applied, Is.Zero);
                    var reviewed = SettingsAuthoring.Review(draft); Assert.That(reviewed.Fingerprint, Is.Not.Null); Assert.That(provider.Created, Is.EqualTo(1)); Assert.That(provider.Released, Is.EqualTo(1));
                    Assert.That(provider.Read, Is.Zero); Assert.That(provider.Applied, Is.Zero);
                }
                finally { Object.DestroyImmediate(scope); }
            }
        }
        /// <summary>Asserts tab Switches And Create Gui Retain Actual Controls And Pinned Review Ownership using isolated fixture state.</summary>
        [Test] public void TabSwitchesAndCreateGuiRetainActualControlsAndPinnedReviewOwnership()
        {
            var first = ScriptableObject.CreateInstance<SettingsWindow>(); var second = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                first.Show(); first.CreateGUI(); second.Show(); second.CreateGUI(); first.Panel.BeginDraft();
                var draft = first.Panel.Draft; var name = first.rootVisualElement.Q<TextField>("setting_name"); name.value = "Movement Speed";
                first.Panel.ShowArea(1); var kind = first.rootVisualElement.Q<DropdownField>("target_kind");
                first.Panel.ShowArea(2); var width = first.rootVisualElement.Query<DropdownField>().ToList().Single(field => field.label == "Preview width"); width.value = "Narrow · 360";
                first.Panel.ShowArea(0); first.Panel.ShowArea(1); first.Panel.ShowArea(2); first.CreateGUI();
                Assert.That(first.Panel.Draft, Is.SameAs(draft)); Assert.That(first.rootVisualElement.Q<TextField>("setting_name"), Is.SameAs(name));
                Assert.That(first.rootVisualElement.Q<DropdownField>("target_kind"), Is.SameAs(kind)); Assert.That(width.value, Is.EqualTo("Narrow · 360"));
                foreach (string action in new[] { "review_setup", "cancel_setup" }) { var button = first.rootVisualElement.Q<Button>(action); Assert.That(HasAncestor<ScrollView>(button), Is.False); Assert.That(HasAncestor<Foldout>(button), Is.False); }
                first.Panel.ShowArea(1); first.Panel.ReviewSetup(); var commit = first.rootVisualElement.Q<Button>("create_and_connect"); Assert.That(HasAncestor<ScrollView>(commit), Is.False); Assert.That(HasAncestor<Foldout>(commit), Is.False);
                Object.DestroyImmediate(second); Assert.That(first.Panel.Draft.Definition, Is.Not.Null); Submit(first.rootVisualElement, "cancel_setup"); Assert.That(first.Panel.Draft, Is.Null);
            }
            finally { if (first) Object.DestroyImmediate(first); if (second) Object.DestroyImmediate(second); }
        }
        /// <summary>Asserts closed Section And Inactive Tab Refresh Through Native Serialized Object Events using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ClosedSectionAndInactiveTabRefreshThroughNativeSerializedObjectEvents()
        {
            string[] before = AssetDatabase.GetAllAssetPaths(); var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI(); window.Panel.BeginDraft(); var root = window.rootVisualElement;
                var advanced = root.Query<Foldout>().ToList().Single(foldout => foldout.name == "Your Settings/Advanced"); Assert.That(advanced.value, Is.False);
                window.Panel.ShowArea(2);
                using (var data = new SerializedObject(window.Panel.Draft.Definition)) { data.FindProperty("_id").stringValue = "invalid"; data.ApplyModifiedProperties(); }
                double deadline = EditorApplication.timeSinceStartup + 5;
                while (!root.Q<Button>("settings_area_0").Query<Label>().ToList().Any(label => label.text.Contains("Error")) && EditorApplication.timeSinceStartup < deadline) yield return null;
                Assert.That(root.Q<Button>("settings_area_0").Query<Label>().ToList().Any(label => label.text.Contains("Error")), Is.True);
                Assert.That(root.Q<Button>("settings_area_0").Q<Image>().image, Is.Not.Null);
                Assert.That(advanced.value, Is.False); Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EquivalentTo(before));
                LogAssert.NoUnexpectedReceived();
            }
            finally { Object.DestroyImmediate(window); Undo.ClearAll(); }
        }
        /// <summary>Asserts provider Browser Requires Explicit Inspection And Releases Only Its Lease using isolated fixture state.</summary>
        [Test] public void ProviderBrowserRequiresExplicitInspectionAndReleasesOnlyItsLease()
        {
            var scope = new GameObject("Settings explicit provider probe"); var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI(); window.Panel.BeginDraft(); window.Panel.ShowArea(1);
                var root = window.rootVisualElement; root.Q<DropdownField>("target_kind").value = "Existing Provider";
                var provider = scope.AddComponent<SettingsMetadataProbe>(); provider.Definition = window.Panel.Draft.Definition;
                root.Q<ObjectField>("provider_scope").value = scope; root.Q<ObjectField>("existing_provider").value = provider;
                window.Panel.ShowArea(0); window.Panel.ShowArea(2); window.Panel.ShowArea(1); window.CreateGUI();
                Assert.That(provider.Created, Is.Zero); Submit(root, "review_provider_settings"); Assert.That(provider.Created, Is.EqualTo(1)); Assert.That(provider.Released, Is.EqualTo(1));
                Assert.That(provider.Read, Is.Zero); Assert.That(provider.Applied, Is.Zero);
            }
            finally { Object.DestroyImmediate(window); Object.DestroyImmediate(scope); }
        }
        /// <summary>Asserts new Default Names Are Bounded And Explicit Destinations Are Preserved using isolated fixture state.</summary>
        [Test] public void NewDefaultNamesAreBoundedAndExplicitDestinationsArePreserved()
        {
            Assert.That(SettingsAssetNaming.DefinitionPath("movement_speed"), Is.EqualTo("Assets/_Project/Settings/Settings/DATA_Settings_MovementSpeed.asset"));
            string longName = SettingsAssetNaming.DefinitionPath(new string('a', 500)); Assert.That(longName.Length, Is.LessThan(140)); Assert.That(longName, Is.EqualTo(SettingsAssetNaming.DefinitionPath(new string('a', 500))));
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI(); window.Panel.BeginDraft(); Assert.That(window.Panel.Draft.DefinitionPath, Does.EndWith("DATA_Settings_CustomSetting.asset"));
                window.Panel.Draft.DefinitionPath = "Assets/_Project/Settings/Custom/keep_me.asset"; window.rootVisualElement.Q<TextField>("setting_name").value = "Another setting";
                Assert.That(window.Panel.Draft.DefinitionPath, Is.EqualTo("Assets/_Project/Settings/Custom/keep_me.asset")); Assert.That(window.Panel.Draft.Definition.Id, Is.EqualTo("game.settings.another_setting"));
            }
            finally { Object.DestroyImmediate(window); }
        }
        /// <summary>Asserts multi Object Source Rules Keep Independent Owner Evidence And Never Create Runtime Objects using isolated fixture state.</summary>
        [Test] public void MultiObjectSourceRulesKeepIndependentOwnerEvidenceAndNeverCreateRuntimeObjects()
        {
            var first = ScriptableObject.CreateInstance<SettingDefinition>(); var second = ScriptableObject.CreateInstance<SettingDefinition>(); first.name = "First"; second.name = "Second";
            try
            {
                second.Configure("invalid", "invalid", "Missing", "Context", ForgeSettingValue.Float(1), SettingsTargetConnection.AdapterKey);
                using (var cache = new ForgeAuthoringValidation(() => new[] { SettingsAuthoringRules.Source(first), SettingsAuthoringRules.Source(second) }))
                {
                    Assert.That(cache.Results[0].Findings, Is.Empty); Assert.That(cache.Results[1].Findings.Count, Is.EqualTo(1)); Assert.That(cache.Results[1].Owner, Does.StartWith("Second"));
                    var inspector = UnityEditor.Editor.CreateEditor(new Object[] { first, second }); Assert.That(inspector, Is.InstanceOf<SettingDefinitionInspector>()); Object.DestroyImmediate(inspector);
                    Assert.That(second.Id, Is.EqualTo("invalid")); LogAssert.NoUnexpectedReceived();
                }
            }
            finally { Object.DestroyImmediate(first); Object.DestroyImmediate(second); }
        }
    }
}
