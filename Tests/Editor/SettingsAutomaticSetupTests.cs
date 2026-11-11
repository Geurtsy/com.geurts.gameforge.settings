// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.UIElements;
using UnityEngine.UIElements;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises bulk setup's material asset/scene preservation and runtime-wiring risks in a disposable scene.</summary>
    public sealed class SettingsAutomaticSetupTests
    {
        private Scene _scene;
        private Scene _previous;
        private GameObject _scope;
        private Camera _camera;
        private string _folder;
        private SettingsAutomaticSetupRequest _request;

        /// <summary>Creates a separate additive scene and unique first-party destinations.</summary>
        [SetUp]
        public void SetUp()
        {
            BrickHost.Initialize();
            _previous = SceneManager.GetActiveScene(); _scene = EditorSceneManager.NewPreviewScene();
            _scope = new GameObject("CTRL_Settings_IntegrationFixture"); SceneManager.MoveGameObjectToScene(_scope, _scene);
            _camera = _scope.AddComponent<Camera>(); _camera.fieldOfView = 67;
            _folder = "Assets/_Project/Testing/Fixtures/Automatic" + Guid.NewGuid().ToString("N");
            _request = new SettingsAutomaticSetupRequest { Scope = _scope, Camera = _camera, AssetFolder = _folder, IncludeDisplay = false, IncludeInput = false, IncludeRendering = false };
        }

        /// <summary>Removes only the test scene and its exact generated assets.</summary>
        [TearDown]
        public void TearDown()
        {
            if (_scene.IsValid()) EditorSceneManager.ClosePreviewScene(_scene);
            if (_previous.IsValid()) SceneManager.SetActiveScene(_previous);
            if (AssetDatabase.IsValidFolder(_folder)) AssetDatabase.DeleteAsset(_folder); Undo.ClearAll();
        }

        /// <summary>Checks read-only review and rejection of changed target values before asset or scene mutation.</summary>
        [Test]
        public void ReviewAndStaleCommitPreserveTheProject()
        {
            using (var plan = SettingsAutomaticSetup.Review(_request))
            {
                Assert.That(plan.CanCommit, Is.True, string.Join("\n", plan.Errors));
                Assert.That(plan.Definitions.Count, Is.EqualTo(16));
                Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False);
                Assert.That(_scope.GetComponentsInChildren<SettingsProviderHost>(), Is.Empty);
                _camera.fieldOfView = 72;
                var result = SettingsAutomaticSetup.Commit(plan);
                Assert.That(result.Succeeded, Is.False); Assert.That(result.Created, Is.Empty);
                Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False);
            }
        }

        /// <summary>Exercises actual generated camera adapters, persistence of definitions, repeat safety and retained authored defaults.</summary>
        [Test]
        public async Task CreatedProvidersApplyAndRepeatWithoutOverwritingDefaults()
        {
            using (var plan = SettingsAutomaticSetup.Review(_request))
            {
                Assert.That(plan.CanCommit, Is.True, string.Join("\n", plan.Errors));
                var result = SettingsAutomaticSetup.Commit(plan); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
            }
            var connection = _scope.GetComponentInChildren<SettingsAutomaticSetupConnection>();
            Assert.That(connection.Catalogue, Is.SameAs(_request.Catalogue));
            Assert.That(connection.Host.Sources.Count, Is.EqualTo(1));
            Assert.That(_camera.fieldOfView, Is.EqualTo(67));
            var definition = _request.Catalogue.Definitions.Single(item => item.Adapter == "camera.fieldOfView");
            definition.AdoptDefault(ForgeSettingValue.Float(81)); EditorUtility.SetDirty(definition); AssetDatabase.SaveAssetIfDirty(definition);
            using (var repeat = SettingsAutomaticSetup.Review(_request))
            {
                Assert.That(repeat.CanCommit, Is.True, string.Join("\n", repeat.Errors));
                var result = SettingsAutomaticSetup.Commit(repeat); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
                Assert.That(result.Created, Is.Empty); Assert.That(connection.Host.Sources.Count, Is.EqualTo(1));
                Assert.That(definition.Describe().Default.AsNumber(), Is.EqualTo(81));
            }
            var provider = connection.Host.Sources.Single().CreateProvider();
            using (provider as IDisposable)
            using (var service = new SettingsService())
            using (service.Register(provider))
            {
                service.ConfigureStorage(new SettingsMemoryStore());
                await service.InitializeAsync(); Assert.That(_camera.fieldOfView, Is.EqualTo(81));
                Assert.That(service.Stage(definition.Id, ForgeSettingValue.Float(93)), Is.Null);
                Assert.That(_camera.fieldOfView, Is.EqualTo(81)); service.Cancel();
                Assert.That(service.Stage(definition.Id, ForgeSettingValue.Float(93)), Is.Null);
                await service.ApplyAsync(); Assert.That(_camera.fieldOfView, Is.EqualTo(93));
            }
            Assert.That(_camera.fieldOfView, Is.EqualTo(67), "Provider cleanup restores the owned original value.");
        }

        /// <summary>Checks actionable missing-input admission and preservation of an existing incompatible identity.</summary>
        [Test]
        public void MissingInputAndIdentityConflictsBlockSetup()
        {
            _request.IncludeInput = true;
            using (var plan = SettingsAutomaticSetup.Review(_request))
            { Assert.That(plan.CanCommit, Is.False); Assert.That(plan.Errors.Any(error => error.Contains("PlayerInput")), Is.True); }
            Assert.That(AssetDatabase.IsValidFolder(_folder), Is.False);
            _request.IncludeInput = false;
            using (var plan = SettingsAutomaticSetup.Review(_request)) Assert.That(SettingsAutomaticSetup.Commit(plan).Succeeded, Is.True);
            var definition = _request.Catalogue.Definitions.First();
            definition.Configure(definition.Id, "another.owner", "External", "External owner", ForgeSettingValue.Integer(0), "performance.verticalSync", 0, 4);
            using (var plan = SettingsAutomaticSetup.Review(_request))
            { Assert.That(plan.CanCommit, Is.False); Assert.That(plan.Errors.Any(error => error.Contains("incompatible owner")), Is.True); }
            Assert.That(definition.Describe().Owner, Is.EqualTo("another.owner"));
        }

        /// <summary>Exercises the actual panel review/create buttons for explicit targets without desktop input or opening a native window.</summary>
        [Test]
        public void PanelCreatesConnectedSettingsThroughItsReviewControls()
        {
            using (var panel = new SettingsPanelView())
            {
                panel.PrepareAutomaticSetup(_request);
                var root = panel.Root;
                Submit(root, "automatic_review"); Submit(root, "automatic_commit");
                var connection = _scope.GetComponentInChildren<SettingsAutomaticSetupConnection>();
                Assert.That(connection, Is.Not.Null, root.Q<Label>("authoring-status").text);
                Assert.That(connection.Catalogue.Definitions.Count, Is.EqualTo(16));
                Assert.That(connection.Host.Sources.Single(), Is.TypeOf<SettingsSceneConnection>());
                Assert.That(_camera.fieldOfView, Is.EqualTo(67));
            }
        }

        /// <summary>Invokes the actual UI Toolkit button callback in process, without operating the user's desktop.</summary>
        private static void Submit(VisualElement root, string name)
        {
            var button = root.Q<Button>(name); Assert.That(button, Is.Not.Null, name); Assert.That(button.enabledInHierarchy, Is.True, name + ": " + string.Join("\n", root.Query<HelpBox>().ToList().Select(box => box.text)));
            using (var submit = NavigationSubmitEvent.GetPooled()) typeof(Clickable).GetMethod("Invoke", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(button.clickable, new object[] { submit });
        }

        /// <summary>Normal setup controls retain typed action references and expose dynamic control rows in the selected menu catalogue.</summary>
        [Test] public void PanelIncludesPlayerBindingsInItsSavedCatalogue()
        {
            string sourcePath = "Assets/INPUT_Settings_MappingControls" + Guid.NewGuid().ToString("N") + ".asset";
            var source = ScriptableObject.CreateInstance<InputActionAsset>();
            source.AddActionMap("Gameplay").AddAction("Inventory", InputActionType.Button, "<Keyboard>/i");
            AssetDatabase.CreateAsset(source, sourcePath); string original = source.ToJson();
            try
            {
                _request.Player = _scope.AddComponent<PlayerInput>(); _request.Player.actions = source;
                _request.GameplayMaps = new[] { "Gameplay" }; _request.IncludeInput = true;
                using (var panel = new SettingsPanelView())
                {
                    panel.PrepareAutomaticSetup(_request); Submit(panel.Root, "automatic_review"); Submit(panel.Root, "automatic_commit");
                }
                var catalogue = _request.Catalogue; Assert.That(catalogue, Is.Not.Null);
                var controls = catalogue.DescribeSettings().Where(setting => setting.Category == "Controls / Gameplay").ToArray();
                Assert.That(controls.Length, Is.EqualTo(2)); Assert.That(controls.Any(setting => setting.Default.Codec == "InputBindingList"), Is.True);
                var restored = ScriptableObject.CreateInstance<SettingsCatalogue>();
                try
                {
                    EditorJsonUtility.FromJsonOverwrite(EditorJsonUtility.ToJson(catalogue), restored);
                    Assert.That(restored.DescribeSettings().Select(setting => setting.Id), Is.EqualTo(catalogue.DescribeSettings().Select(setting => setting.Id)));
                }
                finally { UnityEngine.Object.DestroyImmediate(restored); }
                using (var repeat = SettingsAutomaticSetup.Review(_request)) Assert.That(SettingsAutomaticSetup.Commit(repeat).Succeeded, Is.True);
                Assert.That(catalogue.DescribeSettings().Count(setting => setting.Default.Codec == "InputBindingList"), Is.EqualTo(1));
                Assert.That(source.ToJson(), Is.EqualTo(original));
            }
            finally { AssetDatabase.DeleteAsset(sourcePath); }
        }
    }
}
