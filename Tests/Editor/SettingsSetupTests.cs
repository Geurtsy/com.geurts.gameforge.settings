// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Geurts.GameForge.Settings.Tests
{
    public sealed class SettingsSetupTestTarget : MonoBehaviour { public float Speed = 3; }
    public sealed class SettingsSetupTests
    {
        private string _folder;
        private Scene _scene, _prior;
        private GameObject _scope;
        private SettingsSetupTestTarget _target;
        private SettingsSetupDraft _draft;
        [SetUp] public void Setup()
        {
            _folder = "Assets/_Project/Testing/Fixtures/settings_setup_" + Guid.NewGuid().ToString("N");
            _prior = SceneManager.GetActiveScene(); _scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); SceneManager.SetActiveScene(_scene);
            _scope = new GameObject("test_scope"); _target = _scope.AddComponent<SettingsSetupTestTarget>();
            _draft = new SettingsSetupDraft { DefinitionPath = _folder + "/speed.asset", CataloguePath = _folder + "/Resources/catalogue.asset", Scope = _scope, Target = _target, MemberPath = "Speed" };
            _draft.Definition.Configure("game.tests.speed", "game.tests", "Speed", "Test speed", ForgeSettingValue.Float(5), SettingsTargetConnection.AdapterKey, 0, 30);
        }
        [TearDown] public void Teardown()
        {
            typeof(SettingsAuthoring).GetField("CommitCheckpoint", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);
            _draft.Dispose(); if (_scene.IsValid()) EditorSceneManager.CloseScene(_scene, true); if (_prior.IsValid()) SceneManager.SetActiveScene(_prior);
            if (AssetDatabase.IsValidFolder(_folder)) AssetDatabase.DeleteAsset(_folder); Undo.ClearAll();
        }
        private SettingsSetupReview Review()
        { var review = SettingsAuthoring.Review(_draft); Assert.That(review.CanCommit, Is.True, string.Join("\n", review.Issues)); return review; }
        [Test] public void DraftDiscoveryReviewAndCancellationAreInert()
        {
            var members = SettingsMemberDiscovery.Discover(typeof(SettingsSetupTestTarget)); Assert.That(members.Any(member => member.Path == "Speed" && member.Supported), Is.True);
            Review(); Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.Zero); Assert.That(_target.Speed, Is.EqualTo(3));
        }
        [Test] public void StaleReviewIsRejectedBeforeAnyMutation()
        {
            var review = Review(); _draft.MemberPath = "removed";
            var result = SettingsAuthoring.Commit(_draft, review); Assert.That(result.Succeeded, Is.False); Assert.That(result.Created, Is.Empty); Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False);
            _draft.MemberPath = "Speed"; review = Review(); _target.Speed = 4;
            result = SettingsAuthoring.Commit(_draft, review); Assert.That(result.Issues.Any(issue => issue.Code == "review_stale"), Is.True);
        }
        [Test] public void CommitRepeatsWithoutDuplicateAndOneUndoRemovesSetup()
        {
            var result = SettingsAuthoring.Commit(_draft, Review()); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
            var host = _scope.GetComponent<SettingsProviderHost>(); Assert.That(host.Sources.Count, Is.EqualTo(1)); Assert.That(_draft.Catalogue.Definitions.Count, Is.EqualTo(1)); Assert.That(_target.Speed, Is.EqualTo(3));
            var repeat = SettingsAuthoring.Commit(_draft, Review()); Assert.That(repeat.Succeeded, Is.True, string.Join("\n", repeat.Issues)); Assert.That(repeat.Created, Is.Empty); Assert.That(repeat.Changed, Is.Empty);
            Undo.PerformUndo(); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.Zero); Assert.That(_scope.GetComponent<SettingsProviderHost>(), Is.Null); Assert.That(_target.Speed, Is.EqualTo(3));
        }
        [Test] public void MidCommitFailureCleansOnlyItsNewAssetsAndComponents()
        {
            typeof(SettingsAuthoring).GetField("CommitCheckpoint", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, (Action<string>)(stage => { if (stage == "connection") throw new InvalidOperationException("Injected authoring failure"); }));
            var result = SettingsAuthoring.Commit(_draft, Review()); Assert.That(result.Succeeded, Is.False);
            Assert.That(AssetDatabase.LoadAssetAtPath<SettingDefinition>(_draft.DefinitionPath), Is.Null); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.Zero); Assert.That(_target.Speed, Is.EqualTo(3)); Assert.That(_scope, Is.Not.Null);
        }
        [Test] public async Task PreviewSharesRealTransactionsWithoutFileOrCaptureCapabilities()
        {
            var descriptor = _draft.Definition.Describe();
            using (var preview = await SettingsPreviewSession.CreateAsync(new[] { descriptor }))
            {
                Assert.That(preview, Is.Not.InstanceOf<IForgeSettingsFiles>()); Assert.That(preview, Is.Not.InstanceOf<IForgeSettingsCapture>());
                Assert.That(preview.Stage(descriptor.Id, ForgeSettingValue.Float(12)), Is.Null); Assert.That(preview.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(5));
                await preview.ApplyAsync(); Assert.That(preview.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(12));
                preview.Stage(descriptor.Id, ForgeSettingValue.Float(17)); preview.Cancel(); Assert.That(preview.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(12));
                Assert.That(_target.Speed, Is.EqualTo(3)); Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False);
            }
        }
    }
}
