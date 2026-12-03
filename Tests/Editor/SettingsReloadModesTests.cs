// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Linq;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises Settings Reload Modes behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsReloadModesTests
    {
        /// <summary>Asserts normal Reload using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator NormalReload() => Run(EnterPlayModeOptions.None);
        /// <summary>Asserts domain Reload Disabled using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator DomainReloadDisabled() => Run(EnterPlayModeOptions.DisableDomainReload);
        /// <summary>Asserts scene Reload Disabled using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator SceneReloadDisabled() => Run(EnterPlayModeOptions.DisableSceneReload);
        /// <summary>Asserts both Reloads Disabled using isolated fixture state.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator BothReloadsDisabled() => Run(EnterPlayModeOptions.DisableDomainReload | EnterPlayModeOptions.DisableSceneReload);
        /// <summary>Exercises setting activation and cleanup across the selected Unity reload configuration.</summary>
        private IEnumerator Run(EnterPlayModeOptions options)
        {
            bool priorEnabled = EditorSettings.enterPlayModeOptionsEnabled; var priorOptions = EditorSettings.enterPlayModeOptions;
            var previousScenes = EditorSceneManager.GetSceneManagerSetup();
            SessionState.SetBool("settings_reload.prior_enabled", priorEnabled); SessionState.SetInt("settings_reload.prior_options", (int)priorOptions);
            SessionState.SetString("settings_reload.prior_scenes", JsonUtility.ToJson(new SceneState { Scenes = previousScenes }));
            SessionState.SetInt("settings_reload.pass", 0);
            string root = "Assets/_Project/Testing/Fixtures/settings_reload_" + (int)options;
            Folder(root + "/Resources");
            try
            {
                EditorSettings.enterPlayModeOptionsEnabled = true; EditorSettings.enterPlayModeOptions = options;
                var source = Asset<SettingsSetupTestConfiguration>(root, "source.asset");
                var definition = Asset<SettingDefinition>(root, "value.asset"); string id = "game.reload" + (int)options + ".speed";
                definition.Configure(id, "game.reload" + (int)options, "Reload value", "A live reference across Play sessions", ForgeSettingValue.Float(5), SettingsTargetConnection.AdapterKey, 0, 30);
                var catalogue = Asset<SettingsCatalogue>(root, "Resources/catalogue.asset"); catalogue.Configure(definition);
                foreach (var asset in new UnityEngine.Object[] { source, definition, catalogue }) { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                source = AssetDatabase.LoadAssetAtPath<SettingsSetupTestConfiguration>(root + "/source.asset"); definition = AssetDatabase.LoadAssetAtPath<SettingDefinition>(root + "/value.asset");
                var bootstrap = new GameObject("reload_bootstrap").AddComponent<ForgeBootstrap>();
                using (var serialized = new SerializedObject(bootstrap)) { serialized.FindProperty("_loadOnStart").boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
                var scope = new GameObject("reload_scope"); var consumer = scope.AddComponent<SettingsSetupTestConsumer>(); consumer.Configuration = source;
                var connection = scope.AddComponent<SettingsTargetConnection>(); connection.Configure(source, new[] { new SettingsFieldBinding(definition, "Speed") }, new[] { new SettingsConsumerBinding(consumer, "Configuration") }, true);
                var host = scope.AddComponent<SettingsProviderHost>();
                host.Configure(connection);
                foreach (var owner in new Component[] { consumer, connection, host }) EditorUtility.SetDirty(owner);
                EditorSceneManager.MarkSceneDirty(scene);
                string scenePath = root + "/reload_scene.unity";
                Assert.That(EditorSceneManager.SaveScene(scene, scenePath), Is.True);
                var restoredScene = EditorSceneManager.OpenScene(scenePath);
                var restoredConnection = restoredScene.GetRootGameObjects().Single(owner => owner.name == "reload_scope").GetComponent<SettingsTargetConnection>();
                Assert.That(restoredConnection, Is.Not.Null, "The saved scene must retain the target component.");
                Assert.That(restoredConnection.Bindings.Single().Definition, Is.SameAs(definition), "The saved scene must retain the definition reference.");
                while (SessionState.GetInt("settings_reload.pass", 0) < 2)
                {
                    yield return new EnterPlayMode((options & EnterPlayModeOptions.DisableDomainReload) == 0);
                    yield return null;
                    yield return VerifyPlaySession();
                    yield return new ExitPlayMode(); yield return null;
                    root = System.IO.Path.GetDirectoryName(SceneManager.GetActiveScene().path).Replace('\\', '/');
                    var restoredScope = SceneManager.GetActiveScene().GetRootGameObjects().Single(owner => owner.name == "reload_scope");
                    Assert.That(restoredScope.GetComponent<SettingsSetupTestConsumer>().Configuration, Is.SameAs(AssetDatabase.LoadAssetAtPath<SettingsSetupTestConfiguration>(root + "/source.asset")));
                    Assert.That(restoredScope.GetComponent<SettingsTargetConnection>().RuntimeTarget, Is.Null);
                    SessionState.SetInt("settings_reload.pass", SessionState.GetInt("settings_reload.pass", 0) + 1);
                }
            }
            finally
            {
                EditorSettings.enterPlayModeOptions = (EnterPlayModeOptions)SessionState.GetInt("settings_reload.prior_options", 0); EditorSettings.enterPlayModeOptionsEnabled = SessionState.GetBool("settings_reload.prior_enabled", false);
                previousScenes = JsonUtility.FromJson<SceneState>(SessionState.GetString("settings_reload.prior_scenes", "{}"))?.Scenes;
                if (!EditorApplication.isPlaying)
                {
                    if (previousScenes != null && previousScenes.Any(item => item.isActive && item.isLoaded && !string.IsNullOrEmpty(item.path))) EditorSceneManager.RestoreSceneManagerSetup(previousScenes);
                    else EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    if (!string.IsNullOrEmpty(root) && AssetDatabase.IsValidFolder(root)) AssetDatabase.DeleteAsset(root);
                }
            }
        }
        /// <summary>Verifies ownership and release in the current Play Mode, using references acquired after any domain reload.</summary>
        /// <returns>The checks and waits confined to a single Play Mode session.</returns>
        private IEnumerator VerifyPlaySession()
        {
            string root = System.IO.Path.GetDirectoryName(SceneManager.GetActiveScene().path).Replace('\\', '/');
            var currentScope = SceneManager.GetActiveScene().GetRootGameObjects().Single(owner => owner.name == "reload_scope");
            var currentConsumer = currentScope.GetComponent<SettingsSetupTestConsumer>(); var currentConnection = currentScope.GetComponent<SettingsTargetConnection>();
            Assert.That(currentConnection, Is.Not.Null, "The Play scene must restore the target component.");
            Assert.That(currentConsumer, Is.Not.Null, "The Play scene must restore the target consumer.");
            var activeDefinition = currentConnection.Bindings.Single().Definition;
            Assert.That(activeDefinition, Is.Not.Null, "The Play scene must restore the saved definition reference.");
            string id = activeDefinition.Id;
            double deadline = Time.realtimeSinceStartupAsDouble + 12; IForgeSettingsService service = null;
            while (Time.realtimeSinceStartupAsDouble < deadline)
            { BrickHost.Current?.TryGet(out service); if (Activated(service, id)) break; yield return null; }
            Assert.That(Activated(service, id), Is.True, "id=" + id + "; " + currentConnection.Status + "; " + currentScope.GetComponent<SettingsProviderHost>().Status + "; " + (service == null ? "No service" : string.Join(" | ", service.Snapshot().Select(state => state.Definition.Id + ": available=" + state.Available + "; effective=" + state.Effective?.Text + "; " + state.Message))));
            var authored = AssetDatabase.LoadAssetAtPath<SettingsSetupTestConfiguration>(root + "/source.asset");
            Assert.That(currentConsumer.Configuration, Is.SameAs(currentConnection.RuntimeTarget)); Assert.That(currentConsumer.Configuration, Is.Not.SameAs(authored)); Assert.That(authored.Speed, Is.EqualTo(4));
            var currentHost = currentScope.GetComponent<SettingsProviderHost>();
            var oldRegistry = BrickHost.Current;
            var oldTarget = currentConnection.RuntimeTarget;
            BrickHost.Shutdown();
            Assert.That(currentConnection.RuntimeTarget, Is.Null);
            Assert.That(currentConsumer.Configuration, Is.SameAs(authored));
            Assert.That(currentHost.Status, Is.EqualTo("Settings provider is unavailable."));

            BrickHost.Initialize();
            Assert.That(BrickHost.Current, Is.Not.SameAs(oldRegistry));
            Assert.That(currentConnection.RuntimeTarget, Is.Not.Null.And.Not.SameAs(oldTarget));
            Assert.That(currentConsumer.Configuration, Is.SameAs(currentConnection.RuntimeTarget));
            Assert.That(currentHost.Status, Does.StartWith("Connected."));
            Assert.That(BrickHost.Current.TryGet<IForgeSettingsService>(out var replacementService), Is.True);
            Assert.That(replacementService.Snapshot().Count(state => state.Definition.Id == id), Is.EqualTo(1));

            var clone = currentConnection.RuntimeTarget; Assert.That(clone.name, Is.EqualTo(authored.name)); currentConnection.enabled = false; yield return null;
            Assert.That(currentConsumer.Configuration, Is.SameAs(authored)); Assert.That(clone == null, Is.True);
            currentConnection.enabled = true; yield return null;
            currentHost.enabled = false;
            BrickHost.Initialize();
            Assert.That(currentHost.Status, Is.EqualTo("Provider stopped."));
            Assert.That(BrickHost.Current.TryGet<IForgeSettingsService>(out replacementService), Is.True);
            Assert.That(replacementService.Snapshot().Any(state => state.Definition.Id == id && state.Available), Is.False);
            currentHost.enabled = true;
            Assert.That(replacementService.Snapshot().Count(state => state.Definition.Id == id && state.Available), Is.EqualTo(1));
        }

        /// <summary>Retains the Editor scene setup so the fixture can restore it after the reload test.</summary>
        [Serializable] private sealed class SceneState { public SceneSetup[] Scenes; }
        /// <summary>Checks whether the requested setting is observable in the active service.</summary>
        private static bool Activated(IForgeSettingsService service, string id)
        { if (service == null) return false; foreach (var state in service.Snapshot()) if (state.Definition.Id == id) return state.Available && state.Effective != null; return false; }
        /// <summary>Creates the requested fixture asset folder and any missing parents.</summary>
        private static void Folder(string path) { if (AssetDatabase.IsValidFolder(path)) return; string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/'); Folder(parent); AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path)); }
        /// <summary>Creates an owned asset at the requested location beneath the fixture root.</summary>
        private static T Asset<T>(string root, string path) where T : ScriptableObject
        { var asset = AssetDatabase.LoadAssetAtPath<T>(root + "/" + path); if (asset == null) { asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, root + "/" + path); } return asset; }
        /// <summary>Restores this test's retained state and removes its owned resources after a failed workflow.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTearDown] public IEnumerator CleanupAfterFailure()
        {
            if (EditorApplication.isPlaying) yield return new ExitPlayMode();
            for (int mode = 0; mode < 4; mode++)
            {
                string root = "Assets/_Project/Testing/Fixtures/settings_reload_" + mode;
                if (AssetDatabase.IsValidFolder(root))
                {
                    if (SceneManager.GetActiveScene().path.StartsWith(root, StringComparison.Ordinal)) EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    AssetDatabase.DeleteAsset(root);
                }
            }
        }
    }
}
