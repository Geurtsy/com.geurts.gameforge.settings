// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises the actual panel's draft controls and window lifetime without desktop interaction.</summary>
    public sealed class SettingsBeginnerWindowTests
    {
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