// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System;
using System.IO;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises the actual panel's draft controls and window lifetime without desktop interaction.</summary>
    public sealed class SettingsBeginnerWindowTests
    {
        /// <summary>Submits the named control through the native click handler.</summary>
        private static void Submit(VisualElement root, string name) => Submit(root.Q<Button>(name));

        /// <summary>Exercises the actual button callback without desktop input.</summary>
        private static void Submit(Button button)
        {
            Assert.That(button, Is.Not.Null); Assert.That(button.enabledInHierarchy, Is.True, button.name);
            // Invoke Unity's actual Clickable callback in process; no OS input or foreground-window control.
            using (var submit = NavigationSubmitEvent.GetPooled()) typeof(Clickable).GetMethod("Invoke", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(button.clickable, new object[] { submit });
        }
        /// <summary>Creates only the missing parent folders of the owned test fixture.</summary>
        private static void Folder(string path)
        { if (AssetDatabase.IsValidFolder(path)) return; Folder(Path.GetDirectoryName(path).Replace('\\', '/')); AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path)); }

        /// <summary>Checks that a multi-setting provider review preserves first-match selection and explicitly reports missing assets.</summary>
        [Test]
        public void ProviderReviewUsesFirstByIdentityAndReportsMissingDefinition()
        {
            string token = Guid.NewGuid().ToString("N");
            string folder = "Assets/_Project/Testing/Fixtures/provider_" + token;
            Folder(folder);
            var scope = new GameObject("provider_review_scope");
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            var missing = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                string owner = "game.review_" + token;
                var first = ScriptableObject.CreateInstance<SettingDefinition>();
                first.Configure(owner + ".shared", owner, "Shared", "Provider review", ForgeSettingValue.Float(1), SettingsTargetConnection.AdapterKey);
                AssetDatabase.CreateAsset(first, folder + "/first.asset");
                var duplicate = Object.Instantiate(first);
                AssetDatabase.CreateAsset(duplicate, folder + "/duplicate.asset");
                var second = ScriptableObject.CreateInstance<SettingDefinition>();
                second.Configure(owner + ".second", owner, "Second", "Provider review", ForgeSettingValue.Float(1), SettingsTargetConnection.AdapterKey);
                AssetDatabase.CreateAsset(second, folder + "/second.asset");
                missing.Configure(owner + ".missing", owner, "Missing", "Provider review", ForgeSettingValue.Float(1), SettingsTargetConnection.AdapterKey);
                var expected = AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
                    .Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>).First(item => item != null && item.Id == first.Id);
                var provider = scope.AddComponent<SettingsMetadataProbe>();
                provider.Definition = second;
                provider.AdditionalDefinitions = new[] { first, missing };
                window.Show(); window.CreateGUI(); window.Panel.BeginDraft(); window.Panel.ShowArea(1);
                var root = window.rootVisualElement;
                root.Q<DropdownField>("target_kind").value = "Existing Provider";
                root.Q<ObjectField>("provider_scope").value = scope;
                root.Q<ObjectField>("existing_provider").value = provider;
                Submit(root, "review_provider_settings");
                var buttons = root.Query<Button>().ToList();
                Assert.That(buttons.Any(button => button.text == "Use Second"), Is.True);
                Assert.That(buttons.Any(button => button.text == "Use Missing"), Is.False);
                Assert.That(root.Query<Label>().ToList().Any(label => label.text.Contains("no selectable saved definition")), Is.True);
                Submit(buttons.Single(button => button.text == "Use Shared"));
                Assert.That(window.Panel.Draft.ExistingDefinition, Is.SameAs(expected));
                Assert.That(provider.Created, Is.EqualTo(1)); Assert.That(provider.Released, Is.EqualTo(1));
                Assert.That(provider.Read, Is.Zero); Assert.That(provider.Applied, Is.Zero);
            }
            finally
            {
                Object.DestroyImmediate(window);
                Object.DestroyImmediate(scope);
                Object.DestroyImmediate(missing);
                AssetDatabase.DeleteAsset(folder);
            }
        }
        /// <summary>Asserts panel Controls Create Numeric Setting And Wire Scriptable Object Without Code using isolated fixture state.</summary>
        [Test] public void PanelControlsCreateNumericSettingAndWireScriptableObjectWithoutCode()
        {
            string folder = "Assets/_Project/Testing/Fixtures/panel_" + Guid.NewGuid().ToString("N"); Folder(folder);
            var scene = EditorSceneManager.NewPreviewScene(); var scope = new GameObject("panel_scope"); SceneManager.MoveGameObjectToScene(scope, scene);
            var consumer = scope.AddComponent<SettingsSetupTestConsumer>(); var source = ScriptableObject.CreateInstance<SettingsSetupTestConfiguration>(); AssetDatabase.CreateAsset(source, folder + "/source.asset");
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI(); var root = window.rootVisualElement; Submit(root, "create_setting");
                root.Q<TextField>("setting_name").value = "Ball Speed"; root.Q<FloatField>("authored_default").value = 12;
                root.Query<TextField>().ToList().Single(field => field.label == "Definition asset path").value = folder + "/ball_speed.asset";
                Submit(root, "connect_target");
                root.Q<ObjectField>("provider_scope").value = scope; root.Q<ObjectField>("binding_target").value = source;
                var member = root.Q<DropdownField>("binding_field"); member.value = member.choices.Single(value => value.StartsWith("Speed ·", StringComparison.Ordinal));
                Submit(root, "add_consumer"); root.Q<ObjectField>("consumer_0").value = consumer;
                root.Query<DropdownField>().ToList().Single(field => field.label == "Configuration reference").value = "Configuration";
                root.Q<Toggle>("live_consumers").value = true;
                // The test owns only these destinations; values are entered through the normal panel fields.
                foreach (var field in root.Query<ObjectField>("setup_catalogue").ToList()) field.value = null;
                foreach (var field in root.Query<TextField>("catalogue_path").ToList()) field.value = folder + "/Resources/catalogue.asset";
                Submit(root, "review_setup"); Submit(root, "create_and_connect");
                var definition = AssetDatabase.LoadAssetAtPath<SettingDefinition>(folder + "/ball_speed.asset");
                Assert.That(definition, Is.Not.Null, root.Q<Label>("authoring-status").text); Assert.That(definition.Describe().Default.AsNumber(), Is.EqualTo(12));
                Assert.That(consumer.Configuration, Is.SameAs(source)); Assert.That(source.Speed, Is.EqualTo(4));
                Assert.That(scope.GetComponent<SettingsProviderHost>().Sources.Count, Is.EqualTo(1));
                Assert.That(window.Panel.Draft.Catalogue.Definitions.Single(), Is.SameAs(definition));
                Submit(root, "review_setup"); Submit(root, "create_and_connect");
                Assert.That(scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.EqualTo(1)); Assert.That(window.Panel.Draft.Catalogue.Definitions.Count, Is.EqualTo(1));
            }
            finally { Object.DestroyImmediate(window); EditorSceneManager.ClosePreviewScene(scene); AssetDatabase.DeleteAsset(folder); Undo.ClearAll(); }
        }
        /// <summary>Asserts actual Preview Window Shares Session Reopens And Closes Only With Its Owner using isolated fixture state.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task ActualPreviewWindowSharesSessionReopensAndClosesOnlyWithItsOwner()
        {
            var issue = Geurts.GameForge.God.Editor.ForgeSettingsAuthoring.MenuEligibility(out _); if (issue != null) Assert.Ignore(issue.ToString());
            string folder = "Assets/_Project/Testing/Fixtures/preview_" + Guid.NewGuid().ToString("N"); Folder(folder);
            var definition = ScriptableObject.CreateInstance<SettingDefinition>(); definition.Configure("game.preview.speed", "game.preview", "Speed", "Preview speed", ForgeSettingValue.Float(4), SettingsTargetConnection.AdapterKey, 0, 30);
            string path = folder + "/speed.asset"; AssetDatabase.CreateAsset(definition, path); byte[] before = File.ReadAllBytes(path);
            var ownerWindow = ScriptableObject.CreateInstance<SettingsWindow>(); ownerWindow.Show(); ownerWindow.CreateGUI();
            var inline = new VisualElement(); ownerWindow.rootVisualElement.Add(inline);
            var otherInline = new VisualElement(); var first = new SettingsPreviewController(inline, _ => { }); var second = new SettingsPreviewController(otherInline, _ => { });
            var existing = Resources.FindObjectsOfTypeAll<SettingsPreviewWindow>();
            try
            {
                first.Refresh(new[] { definition.Describe() }, Array.Empty<ISettingsRule>(), new[] { definition.Id }, null);
                second.Refresh(new[] { definition.Describe() }, Array.Empty<ISettingsRule>(), new[] { definition.Id }, null);
                for (int i = 0; i < 100 && (first.Session == null || second.Session == null); i++) await Task.Yield();
                Assert.That(first.Session, Is.Not.Null); Assert.That(second.Session, Is.Not.SameAs(first.Session));
                first.PopOut(); var window = Resources.FindObjectsOfTypeAll<SettingsPreviewWindow>().Except(existing).Single(); window.CreateGUI();
                second.PopOut(); var other = Resources.FindObjectsOfTypeAll<SettingsPreviewWindow>().Except(existing).Single(item => item != window); other.CreateGUI();
                // Realize one row through each production ListView binding delegate. Its itemsSource holds
                // structural snapshots; the actual controls independently observe the shared service.
                var inlineList = inline.Q<ListView>(); var inlineRow = inlineList.makeItem(); inlineList.bindItem(inlineRow, 0); inline.Add(inlineRow);
                var windowList = window.rootVisualElement.Q<ListView>(); var windowRow = windowList.makeItem(); windowList.bindItem(windowRow, 0); window.rootVisualElement.Add(windowRow);
                var session = first.Session; inlineRow.Q<DoubleField>("value").value = 15;
                Assert.That(session.HasPending, Is.True); Assert.That(windowRow.Q<DoubleField>("value").value, Is.EqualTo(15)); await session.ApplyAsync();
                Assert.That(session.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(15));
                Assert.That(inlineRow.Q<DoubleField>("value").value, Is.EqualTo(15)); Assert.That(windowRow.Q<DoubleField>("value").value, Is.EqualTo(15));
                inlineList.unbindItem(inlineRow, 0); windowList.unbindItem(windowRow, 0); inlineRow.RemoveFromHierarchy(); windowRow.RemoveFromHierarchy();
                window.rootVisualElement.Q<DropdownField>().value = "Narrow · 360"; Assert.That(first.Session, Is.SameAs(session));
                window.Close(); Assert.That(first.Session, Is.SameAs(session)); first.PopOut();
                var reopened = Resources.FindObjectsOfTypeAll<SettingsPreviewWindow>().Except(existing).Single(item => item != other); reopened.CreateGUI();
                Assert.That(first.Session.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(15));
                first.Dispose(); Assert.That(reopened == null, Is.True); Assert.That(other != null, Is.True); Assert.That(second.Session, Is.Not.Null);
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(before)); Assert.That(definition.Describe().Default.AsNumber(), Is.EqualTo(4));
            }
            finally { first.Dispose(); second.Dispose(); Object.DestroyImmediate(ownerWindow); AssetDatabase.DeleteAsset(folder); }
        }
        /// <summary>Asserts three Areas Preserve Draft And Independent Window Ownership using isolated fixture state.</summary>
        [Test] public void ThreeAreasPreserveDraftAndIndependentWindowOwnership()
        {
            var first = ScriptableObject.CreateInstance<SettingsWindow>(); var second = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                first.Show(); first.CreateGUI(); second.Show(); second.CreateGUI();
                first.Panel.BeginDraft(); var draft = first.Panel.Draft;
                Assert.That(first.rootVisualElement.Query<Button>().ToList().Select(button => button.text), Does.Contain("Your Settings"));
                Assert.That(first.rootVisualElement.Query<Button>().ToList().Select(button => button.text), Does.Contain("Connections"));
                Assert.That(first.rootVisualElement.Query<Button>().ToList().Select(button => button.text), Does.Contain("Auto Settings Menu"));
                first.Panel.ShowArea(1); first.Panel.ShowArea(2); first.Panel.ShowArea(0); first.CreateGUI();
                Assert.That(first.Panel.Draft, Is.SameAs(draft)); Assert.That(second.Panel.Draft, Is.Null);
                Object.DestroyImmediate(second); Assert.That(first.Panel.Draft.Definition, Is.Not.Null);
            }
            finally { if (first != null) Object.DestroyImmediate(first); if (second != null) Object.DestroyImmediate(second); }
        }
        /// <summary>Asserts starter Selection And Typed Default Remain Inert Until Commit using isolated fixture state.</summary>
        [Test] public void StarterSelectionAndTypedDefaultRemainInertUntilCommit()
        {
            bool background = Application.runInBackground; string[] before = AssetDatabase.GetAllAssetPaths();
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI(); window.Panel.BeginDraft();
                window.rootVisualElement.Q<DropdownField>("starter_choice").value = "Run while unfocused";
                var draft = window.Panel.Draft.Definition;
                Assert.That(draft.Adapter, Is.EqualTo("performance.runInBackground"));
                window.rootVisualElement.Q<Toggle>("authored_default").value = false;
                Assert.That(draft.Describe().Default.AsBoolean(), Is.False);
                Assert.That(AssetDatabase.Contains(draft), Is.False); Assert.That(Application.runInBackground, Is.EqualTo(background));
                Assert.That(AssetDatabase.GetAllAssetPaths(), Is.EquivalentTo(before));
            }
            finally { Object.DestroyImmediate(window); }
        }
        /// <summary>Asserts existing Definition Edits Stay In Clone And Missing Target Is Actionable using isolated fixture state.</summary>
        [Test] public void ExistingDefinitionEditsStayInCloneAndMissingTargetIsActionable()
        {
            var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            definition.Configure("game.panel.speed", "game.panel", "Speed", "Test value", ForgeSettingValue.Float(5), SettingsTargetConnection.AdapterKey, 0, 30);
            var window = ScriptableObject.CreateInstance<SettingsWindow>();
            try
            {
                window.Show(); window.CreateGUI(); window.Panel.BeginDraft(definition);
                window.rootVisualElement.Q<FloatField>("authored_default").value = 12;
                Assert.That(definition.Describe().Default.AsNumber(), Is.EqualTo(5));
                Assert.That(window.Panel.Draft.Definition.Describe().Default.AsNumber(), Is.EqualTo(12));
                window.Panel.ShowArea(1); window.Panel.ReviewSetup();
                Assert.That(window.rootVisualElement.Q<Button>("create_and_connect").enabledSelf, Is.False);
                Assert.That(SettingsAuthoring.Review(window.Panel.Draft).Issues.Any(issue => issue.Code == "target_missing"), Is.True);
            }
            finally { Object.DestroyImmediate(window); Object.DestroyImmediate(definition); }
        }
    }
}
