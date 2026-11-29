// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.Settings.Editor;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Scripting;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Checks starter discovery, lifecycle safety, and read-only menu behavior.</summary>
    public sealed class SettingsStarterTests
    {
        /// <summary>Checks the installed package identity, version, mandatory dependency, and stripping declarations.</summary>
        [Test]
        public void PackageContractMatchesManifestAndPreservation()
        {
            var brick = new SettingsBrick();
            var package = UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(SettingsBrick).Assembly);
            Assert.That(package, Is.Not.Null, "Run from an installed UPM package, not copied source files.");
            Assert.That(package.name, Is.EqualTo(brick.Id));
            Assert.That(package.version, Is.EqualTo(brick.Version));
            Assert.That(brick.Dependencies, Is.EqualTo(new[] { BrickHost.GodId }));
            Assert.That(package.dependencies.Count(dependency => dependency.name.StartsWith("com.geurts.", StringComparison.Ordinal)), Is.EqualTo(1));
            Assert.That(package.dependencies.Single(dependency => dependency.name == BrickHost.GodId).version, Is.EqualTo("0.38.3"));
            Assert.That(typeof(SettingsBrick).GetCustomAttribute<BrickAttribute>(), Is.Not.Null);
            Assert.That(typeof(SettingsBrick).GetCustomAttribute<PreserveAttribute>(), Is.Not.Null);
            Assert.That(File.ReadAllText(Path.Combine(package.resolvedPath, "Runtime", "link.xml")), Does.Contain(typeof(SettingsBrick).FullName));
            MethodInfo opener = typeof(SettingsWindow).GetMethod(nameof(SettingsWindow.Open));
            Assert.That(opener.GetCustomAttribute<BrickEditorMenuAttribute>().PackageId, Is.EqualTo(brick.Id));
            Assert.That(opener.GetCustomAttribute<MenuItem>().menuItem, Is.EqualTo("Tools/Geurts Game Forge/Settings System"));
        }

        /// <summary>Checks dependency waiting, repeated starts and stops without writing settings or creating gameplay objects.</summary>
        [Test]
        public void LifecycleWaitsForGodAndLeavesProjectContentUnchanged()
        {
            string storePath = Path.Combine(Path.GetTempPath(), "GeurtsStarterTests", Guid.NewGuid().ToString("N"));
            string[] beforeScenes = SceneState();
            ulong[] beforeObjects = SceneObjects();
            var brick = new SettingsBrick();
            brick.Stop();
            brick.Stop();
            using (var registry = new BrickRegistry(new BrickSettingsStore(storePath)))
            {
                Assert.That(registry.Register(brick), Is.True);
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.WAITING_FOR_DEPENDENCY));
                registry.Register(new TestGod());
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.RUNNING));
                registry.Unregister(BrickHost.GodId);
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.WAITING_FOR_DEPENDENCY));
                registry.Register(new TestGod());
                Assert.That(registry.Find(brick.Id).Status, Is.EqualTo(BRICK_STATUS.RUNNING));
            }
            Assert.That(Directory.Exists(storePath), Is.False, "Informational registration must not create settings.");
            Assert.That(SceneState(), Is.EqualTo(beforeScenes));
            Assert.That(SceneObjects(), Is.EqualTo(beforeObjects));
        }

        /// <summary>Checks menu reachability, truthful scope, theme reuse, and preservation of existing scene and settings state.</summary>
        [Test]
        public void PrimaryMenuIsTruthfulAndReadOnly()
        {
            SettingsWindow existing = Resources.FindObjectsOfTypeAll<SettingsWindow>().FirstOrDefault();
            string[] beforeScenes = SceneState();
            ulong[] beforeObjects = SceneObjects();
            string settingsPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "ProjectSettings", "GeurtsGameForge", SettingsBrick.PackageId + ".json"));
            byte[] beforeSettings = File.Exists(settingsPath) ? File.ReadAllBytes(settingsPath) : null;
            SettingsWindow window = null;
            try
            {
                SettingsWindow.Open();
                window = Resources.FindObjectsOfTypeAll<SettingsWindow>().Single();
                window.CreateGUI();
                VisualElement root = window.rootVisualElement;
                Assert.That(root.ClassListContains(ForgeEditorTheme.RootClass), Is.True);
                Assert.That(root.styleSheets.count, Is.GreaterThan(0));
                Assert.That(root.Q<ScrollView>("settings-content"), Is.Not.Null);
                Assert.That(root.Q<Label>("authoring-status").text, Does.Contain("read-only"));
                Assert.That(root.Query<Button>().ToList().Any(button => button.text == "Create Setting"), Is.True);
                Assert.That(SceneState(), Is.EqualTo(beforeScenes));
                Assert.That(SceneObjects(), Is.EqualTo(beforeObjects));
                Assert.That(File.Exists(settingsPath) ? File.ReadAllBytes(settingsPath) : null, Is.EqualTo(beforeSettings));
            }
            finally
            {
                if (existing == null && window != null) window.Close();
            }
        }

        /// <summary>Captures scene identity, active state and dirty status for preservation assertions.</summary>
        private static string[] SceneState()
        {
            return Enumerable.Range(0, SceneManager.sceneCount).Select(index =>
            {
                Scene scene = SceneManager.GetSceneAt(index);
                return scene.handle + "|" + scene.path + "|" + scene.isLoaded + "|" + scene.isDirty + "|" + (scene == SceneManager.GetActiveScene());
            }).ToArray();
        }

        /// <summary>Records existing scene-object entity IDs while excluding asset objects.</summary>
        private static ulong[] SceneObjects()
        {
            return Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(item => item.scene.IsValid())
                .Select(item => EntityId.ToULong(item.GetEntityId())).OrderBy(id => id).ToArray();
        }

        // This isolated dependency stub prevents tests from starting God's real project integrations.
        /// <summary>Satisfies the Settings dependency without starting real God integrations.</summary>
        private sealed class TestGod : IBrick
        {
            public string Id => BrickHost.GodId;
            public string DisplayName => "Test God";
            public string Version => "0.14.2";
            public string[] Dependencies => Array.Empty<string>();
            /// <summary>Starts the isolated dependency stub without project integration.</summary>
            public void Start(BrickContext context) { }
            /// <summary>Stops the isolated dependency stub without side effects.</summary>
            public void Stop() { }
        }
    }
}
