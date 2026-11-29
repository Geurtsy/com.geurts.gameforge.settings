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
using UnityEngine.UIElements;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises Settings Setup Test Target behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsSetupTestTarget : MonoBehaviour { public float Speed = 3; }
    /// <summary>Exercises Settings Setup behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsSetupTests
    {
        private string _folder;
        private Scene _scene, _prior;
        private GameObject _scope;
        private SettingsSetupTestTarget _target;
        private SettingsSetupDraft _draft;
        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp] public void Setup()
        {
            _folder = "Assets/_Project/Testing/Fixtures/settings_setup_" + Guid.NewGuid().ToString("N");
            _prior = SceneManager.GetActiveScene(); _scene = EditorSceneManager.NewPreviewScene();
            _scope = new GameObject("test_scope"); SceneManager.MoveGameObjectToScene(_scope, _scene); _target = _scope.AddComponent<SettingsSetupTestTarget>();
            _draft = new SettingsSetupDraft { DefinitionPath = _folder + "/speed.asset", CataloguePath = _folder + "/Resources/catalogue.asset", Scope = _scope, Target = _target, MemberPath = "Speed" };
            _draft.Definition.Configure("game.tests.speed", "game.tests", "Speed", "Test speed", ForgeSettingValue.Float(5), SettingsTargetConnection.AdapterKey, 0, 30);
        }
        /// <summary>Restores the fixture's prior state and disposes only resources created by this test.</summary>
        [TearDown] public void Teardown()
        {
            typeof(SettingsAuthoring).GetField("CommitCheckpoint", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, null);
            _draft?.Dispose(); if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene); if (_prior.IsValid()) SceneManager.SetActiveScene(_prior);
            if (AssetDatabase.IsValidFolder(_folder)) AssetDatabase.DeleteAsset(_folder); Undo.ClearAll();
        }
        /// <summary>Produces a fresh setup review from the owned test draft.</summary>
        private SettingsSetupReview Review()
        { var review = SettingsAuthoring.Review(_draft); Assert.That(review.CanCommit, Is.True, string.Join("\n", review.Issues)); return review; }
        /// <summary>Creates and saves the source configuration owned by this case.</summary>
        private SettingsSetupTestConfiguration SavedSource()
        {
            void Folder(string path) { if (AssetDatabase.IsValidFolder(path)) return; string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path)); }
            Folder(_folder); var source = ScriptableObject.CreateInstance<SettingsSetupTestConfiguration>(); AssetDatabase.CreateAsset(source, _folder + "/source_" + Guid.NewGuid().ToString("N") + ".asset"); return source;
        }
        /// <summary>Asserts draft Discovery Review And Cancellation Are Inert using isolated fixture state.</summary>
        [Test] public void DraftDiscoveryReviewAndCancellationAreInert()
        {
            var members = SettingsMemberDiscovery.Discover(typeof(SettingsSetupTestTarget)); Assert.That(members.Any(member => member.Path == "Speed" && member.Supported), Is.True);
            Review(); Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.Zero); Assert.That(_target.Speed, Is.EqualTo(3));
        }
        /// <summary>Asserts stale Review Is Rejected Before Any Mutation using isolated fixture state.</summary>
        [Test] public void StaleReviewIsRejectedBeforeAnyMutation()
        {
            var review = Review(); _draft.MemberPath = "removed";
            var result = SettingsAuthoring.Commit(_draft, review); Assert.That(result.Succeeded, Is.False); Assert.That(result.Created, Is.Empty); Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False);
            _draft.MemberPath = "Speed"; review = Review(); _target.Speed = 4;
            result = SettingsAuthoring.Commit(_draft, review); Assert.That(result.Issues.Any(issue => issue.Code == "review_stale"), Is.True);
        }
        /// <summary>Asserts commit Repeats Without Duplicate And One Undo Removes Setup using isolated fixture state.</summary>
        [Test] public void CommitRepeatsWithoutDuplicateAndOneUndoRemovesSetup()
        {
            var result = SettingsAuthoring.Commit(_draft, Review()); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
            var host = _scope.GetComponent<SettingsProviderHost>(); Assert.That(host.Sources.Count, Is.EqualTo(1)); Assert.That(_draft.Catalogue.Definitions.Count, Is.EqualTo(1)); Assert.That(_target.Speed, Is.EqualTo(3));
            var repeat = SettingsAuthoring.Commit(_draft, Review()); Assert.That(repeat.Succeeded, Is.True, string.Join("\n", repeat.Issues)); Assert.That(repeat.Created, Is.Empty); Assert.That(repeat.Changed, Is.Empty);
            Undo.PerformUndo(); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.Zero); Assert.That(_scope.GetComponent<SettingsProviderHost>(), Is.Null); Assert.That(_target.Speed, Is.EqualTo(3));
        }
        /// <summary>Asserts mid Commit Failure Cleans Only Its New Assets And Components using isolated fixture state.</summary>
        [Test] public void MidCommitFailureCleansOnlyItsNewAssetsAndComponents()
        {
            typeof(SettingsAuthoring).GetField("CommitCheckpoint", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, (Action<string>)(stage => { if (stage == "connection") throw new InvalidOperationException("Injected authoring failure"); }));
            var result = SettingsAuthoring.Commit(_draft, Review()); Assert.That(result.Succeeded, Is.False);
            Assert.That(AssetDatabase.LoadAssetAtPath<SettingDefinition>(_draft.DefinitionPath), Is.Null); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.Zero); Assert.That(_target.Speed, Is.EqualTo(3)); Assert.That(_scope, Is.Not.Null);
        }
        /// <summary>Asserts preview Shares Real Transactions Without File Or Capture Capabilities using isolated fixture state.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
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
        /// <summary>Asserts scriptable Object Setup Wires Real Consumer And Undo Restores Its Null Reference using isolated fixture state.</summary>
        [Test] public void ScriptableObjectSetupWiresRealConsumerAndUndoRestoresItsNullReference()
        {
            var source = SavedSource();
            try
            {
                var consumer = _scope.AddComponent<SettingsSetupTestConsumer>();
                _draft.Target = source; _draft.Consumers = new[] { new SettingsConsumerBinding(consumer, "Configuration") }; _draft.ConsumersReadLive = true;
                var review = Review(); Assert.That(consumer.Configuration, Is.Null);
                var result = SettingsAuthoring.Commit(_draft, review); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
                Assert.That(consumer.Configuration, Is.SameAs(source)); Assert.That(source.Speed, Is.EqualTo(4));
                var repeat = SettingsAuthoring.Commit(_draft, Review()); Assert.That(repeat.Created, Is.Empty); Assert.That(repeat.Changed, Is.Empty);
                Undo.PerformUndo(); Assert.That(consumer.Configuration, Is.Null); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>(), Is.Empty);
            }
            finally { AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(source)); }
        }
        /// <summary>Asserts shared Source Rejects Different Consumer List And Review Can Replace It Explicitly using isolated fixture state.</summary>
        [Test] public void SharedSourceRejectsDifferentConsumerListAndReviewCanReplaceItExplicitly()
        {
            var source = SavedSource();
            try
            {
                var first = _scope.AddComponent<SettingsSetupTestConsumer>(); var second = new GameObject("second").AddComponent<SettingsSetupTestConsumer>(); second.transform.SetParent(_scope.transform);
                _draft.Target = source; _draft.Consumers = new[] { new SettingsConsumerBinding(first, "Configuration") }; _draft.ConsumersReadLive = true;
                Assert.That(SettingsAuthoring.Commit(_draft, Review()).Succeeded, Is.True);
                _draft.Consumers = new[] { new SettingsConsumerBinding(first, "Configuration"), new SettingsConsumerBinding(second, "Configuration") };
                Assert.That(SettingsAuthoring.Review(_draft).Issues.Any(issue => issue.Code == "consumer_scope_conflict"), Is.True);
                _draft.ReplaceBinding = true; Assert.That(SettingsAuthoring.Commit(_draft, Review()).Succeeded, Is.True);
                Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.EqualTo(1)); Assert.That(second.Configuration, Is.SameAs(source));
            }
            finally { AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(source)); }
        }
        /// <summary>Asserts changed Consumer Reference Invalidates Review And Failure Restores Prior Reference using isolated fixture state.</summary>
        [Test] public void ChangedConsumerReferenceInvalidatesReviewAndFailureRestoresPriorReference()
        {
            var source = SavedSource(); var prior = SavedSource();
            try
            {
                var consumer = _scope.AddComponent<SettingsSetupTestConsumer>(); _draft.Target = source; _draft.Consumers = new[] { new SettingsConsumerBinding(consumer, "Configuration") }; _draft.ConsumersReadLive = true; _draft.ReplaceConsumerReferences = true;
                var review = Review(); consumer.Configuration = prior;
                Assert.That(SettingsAuthoring.Commit(_draft, review).Issues.Any(issue => issue.Code == "review_stale"), Is.True);
                typeof(SettingsAuthoring).GetField("CommitCheckpoint", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, (Action<string>)(stage => { if (stage == "connection") throw new InvalidOperationException("Injected after consumer wiring"); }));
                Assert.That(SettingsAuthoring.Commit(_draft, Review()).Succeeded, Is.False);
                Assert.That(consumer.Configuration, Is.SameAs(prior)); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>(), Is.Empty);
                Assert.That(AssetDatabase.LoadAssetAtPath<SettingDefinition>(_draft.DefinitionPath), Is.Null);
            }
            finally { AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(source)); AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(prior)); }
        }
        /// <summary>Asserts connection Report Never Claims Edit Mode Runtime Activation using isolated fixture state.</summary>
        [Test] public void ConnectionReportNeverClaimsEditModeRuntimeActivation()
        {
            Assert.That(SettingsConnectionStatus.Inspect(_draft).Single(item => item.Area == "Runtime target").State, Is.EqualTo("Not checked"));
            Assert.That(SettingsConnectionStatus.Inspect(_draft).Single(item => item.Area == "Provider registration").State, Is.EqualTo("Needs attention"));
            Assert.That(SettingsAuthoring.Commit(_draft, Review()).Succeeded, Is.True);
            Assert.That(SettingsConnectionStatus.Inspect(_draft).Single(item => item.Area == "Provider registration").State, Is.EqualTo("Verified"));
        }
        /// <summary>Asserts failure After Saving Existing Definition Restores Its Exact Authored Bytes using isolated fixture state.</summary>
        [Test] public void FailureAfterSavingExistingDefinitionRestoresItsExactAuthoredBytes()
        {
            Assert.That(SettingsAuthoring.Commit(_draft, Review()).Succeeded, Is.True);
            string path = AssetDatabase.GetAssetPath(_draft.ExistingDefinition); var before = System.IO.File.ReadAllBytes(path);
            _draft.Definition.AdoptDefault(ForgeSettingValue.Float(8));
            typeof(SettingsAuthoring).GetField("CommitCheckpoint", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, (Action<string>)(stage => { if (stage == "saved_asset") throw new InvalidOperationException("Injected after an existing asset was saved"); }));
            var result = SettingsAuthoring.Commit(_draft, Review()); Assert.That(result.Succeeded, Is.False);
            Assert.That(System.IO.File.ReadAllBytes(path), Is.EqualTo(before)); Assert.That(_draft.Catalogue.Definitions.Count, Is.EqualTo(1)); Assert.That(_scope.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.EqualTo(1));
        }
        /// <summary>Asserts scene Prefab Overrides Retain One Provider And Consumer After Reload using isolated fixture state.</summary>
        [Test] public void ScenePrefabOverridesRetainOneProviderAndConsumerAfterReload()
        {
            var source = SavedSource(); var original = new GameObject("authored_provider"); SceneManager.MoveGameObjectToScene(original, _scene); original.AddComponent<SettingsSetupTestConsumer>();
            string path = _folder + "/provider.prefab"; var prefab = PrefabUtility.SaveAsPrefabAsset(original, path); UnityEngine.Object.DestroyImmediate(original);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, _scene); var consumer = instance.GetComponent<SettingsSetupTestConsumer>();
            _draft.Scope = instance; _draft.Target = source; _draft.Consumers = new[] { new SettingsConsumerBinding(consumer, "Configuration") }; _draft.ConsumersReadLive = true;
            Assert.That(SettingsAuthoring.Commit(_draft, Review()).Succeeded, Is.True);
            Assert.That(PrefabUtility.GetPropertyModifications(consumer).Any(modification => modification.propertyPath == "Configuration" && modification.objectReference == source), Is.True);
            Assert.That(instance.GetComponentsInChildren<SettingsTargetConnection>().Length, Is.EqualTo(1));
            string savedPath = _folder + "/connected_provider.prefab"; PrefabUtility.SaveAsPrefabAsset(instance, savedPath); AssetDatabase.ImportAsset(savedPath, ImportAssetOptions.ForceUpdate);
            var saved = AssetDatabase.LoadAssetAtPath<GameObject>(savedPath); var savedConsumer = saved.GetComponent<SettingsSetupTestConsumer>();
            Assert.That(savedConsumer.Configuration, Is.SameAs(source)); Assert.That(saved.GetComponent<SettingsProviderHost>().Sources.Count, Is.EqualTo(1));
            var binding = saved.GetComponentInChildren<SettingsTargetConnection>(); Assert.That(binding.Consumers.Single().Consumer, Is.SameAs(savedConsumer)); Assert.That(binding.Bindings.Single().Definition, Is.SameAs(_draft.ExistingDefinition));
        }
        /// <summary>Asserts open Provider Prefab Stage Is Included In Catalogue And Saves Actual Instance References using isolated fixture state.</summary>
        [Test] public void OpenProviderPrefabStageIsIncludedInCatalogueAndSavesActualInstanceReferences()
        {
            var source = SavedSource(); var original = new GameObject("prefab_stage_provider"); SceneManager.MoveGameObjectToScene(original, _scene); original.AddComponent<SettingsSetupTestConsumer>();
            string path = _folder + "/stage_provider.prefab"; PrefabUtility.SaveAsPrefabAsset(original, path); UnityEngine.Object.DestroyImmediate(original);
            string sourcePath = AssetDatabase.GetAssetPath(source); var stage = PrefabStageUtility.OpenPrefab(path); source = AssetDatabase.LoadAssetAtPath<SettingsSetupTestConfiguration>(sourcePath);
            try
            {
                _draft.Scope = stage.prefabContentsRoot; _draft.Target = source; _draft.Consumers = new[] { new SettingsConsumerBinding(stage.prefabContentsRoot.GetComponent<SettingsSetupTestConsumer>(), "Configuration") }; _draft.ConsumersReadLive = true;
                var result = SettingsAuthoring.Commit(_draft, Review()); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
                Assert.That(_draft.Catalogue.ProviderPrefab, Is.SameAs(AssetDatabase.LoadAssetAtPath<GameObject>(path)));
                PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, path); stage.ClearDirtiness();
                var repeat = SettingsAuthoring.Commit(_draft, Review()); Assert.That(repeat.Created, Is.Empty); Assert.That(repeat.Changed, Is.Empty);
            }
            finally { stage.ClearDirtiness(); StageUtility.GoToMainStage(); }
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path); Assert.That(prefab.GetComponent<SettingsProviderHost>().Sources.Count, Is.EqualTo(1)); Assert.That(prefab.GetComponentInChildren<SettingsTargetConnection>().Consumers.Single().Consumer, Is.SameAs(prefab.GetComponent<SettingsSetupTestConsumer>()));
        }
        /// <summary>Asserts optional Ui Views Share One Preview Without Asset Or Runtime Effects using isolated fixture state.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task OptionalUiViewsShareOnePreviewWithoutAssetOrRuntimeEffects()
        {
            var issue = Geurts.GameForge.God.Editor.ForgeSettingsAuthoring.MenuEligibility(out var bridge);
            if (issue != null) Assert.Ignore("Optional UI fixture is not present: " + issue);
            var metadata = _draft.Definition.Describe();
            using (var preview = await SettingsPreviewSession.CreateAsync(new[] { metadata }))
            using (var inline = bridge.CreatePreview(preview, new[] { metadata.Id }, null))
            using (var popout = bridge.CreatePreview(preview, new[] { metadata.Id }, null))
            {
                Assert.That(inline.Root, Is.Not.SameAs(popout.Root));
                preview.Stage(metadata.Id, ForgeSettingValue.Float(14));
                var left = inline.Root.Q<UnityEngine.UIElements.ListView>().itemsSource.Cast<ForgeSettingState>().Single();
                var right = popout.Root.Q<UnityEngine.UIElements.ListView>().itemsSource.Cast<ForgeSettingState>().Single();
                Assert.That(left.Definition.Id, Is.EqualTo(right.Definition.Id));
                await preview.ApplyAsync(); Assert.That(preview.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(14));
                popout.Dispose(); Assert.That(preview.Stage(metadata.Id, ForgeSettingValue.Float(19)), Is.Null); preview.Cancel();
                Assert.That(_target.Speed, Is.EqualTo(3)); Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False);
            }
        }
    }
}
