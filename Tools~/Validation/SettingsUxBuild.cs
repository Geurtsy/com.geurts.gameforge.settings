// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class SettingsUxBuild
{
    public static void Medium() => Build(ScriptingImplementation.IL2CPP, ManagedStrippingLevel.Medium);
    public static void High() => Build(ScriptingImplementation.IL2CPP, ManagedStrippingLevel.High);
    public static void Mono() => Build(ScriptingImplementation.Mono2x, ManagedStrippingLevel.Disabled);
    private static void Build(ScriptingImplementation backend, ManagedStrippingLevel stripping)
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        if (!File.Exists(Path.Combine(root, ".geurts-settings-validation-fixture"))) throw new InvalidOperationException("This builder is restricted to the isolated Settings validation fixture.");
        string output = Path.GetFullPath(Path.Combine(root, "../Evidence/Prototype-" + backend + "-" + stripping)); Directory.CreateDirectory(output);
        try
        {
            Ensure("Assets/_Project/Scenes/Boot"); Ensure("Assets/_Project/Scenes/Test"); Ensure("Assets/_Project/Settings/SettingsUX/Resources");
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("Forge Bootstrap").AddComponent<ForgeBootstrap>();
            using (var serialized = new SerializedObject(bootstrap)) { serialized.FindProperty("_loadOnStart").boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            var config = Asset<SettingsUxConfiguration>("Assets/_Project/Settings/SettingsUX/Configuration.asset");
            var speed = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Speed.asset"); speed.Configure("game.asset.speed", "game.asset", "Speed", "Live configuration speed", ForgeSettingValue.Float(7), SettingsTargetConnection.AdapterKey, 0, 30);
            var count = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Count.asset"); count.Configure("game.component.count", "game.component", "Count", "Nested component value", ForgeSettingValue.Integer(9), SettingsTargetConnection.AdapterKey, 0, 30);
            var mode = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Mode.asset"); mode.Configure("game.asset.mode", "game.asset", "Mode", "Declared enum identities", ForgeSettingValue.String("Normal", true), SettingsTargetConnection.AdapterKey, choices: SettingsFieldPath.Resolve(typeof(SettingsUxConfiguration), "_mode").Choices);
            var enabled = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Enabled.asset"); enabled.Configure("game.asset.enabled", "game.asset", "Enabled", "Boolean field", ForgeSettingValue.Boolean(true), SettingsTargetConnection.AdapterKey);
            var text = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Text.asset"); text.Configure("game.asset.text", "game.asset", "Text", "String field", ForgeSettingValue.String("default"), SettingsTargetConnection.AdapterKey);
            var catalogue = Asset<SettingsCatalogue>("Assets/_Project/Settings/SettingsUX/Resources/Catalogue.asset"); catalogue.Configure(speed, count, mode, enabled, text);
            var consumer = new GameObject("Gameplay consumer").AddComponent<SettingsUxConsumer>(); consumer.Configure(config);
            var assetConnection = new GameObject("Configuration settings").AddComponent<SettingsTargetConnection>();
            assetConnection.Configure(config, new[] { new SettingsFieldBinding(speed, "_movement._speed"), new SettingsFieldBinding(mode, "_mode"), new SettingsFieldBinding(enabled, "_enabled"), new SettingsFieldBinding(text, "_text") }, new[] { new SettingsConsumerBinding(consumer, "_configuration") }, true);
            var componentConnection = new GameObject("Component settings").AddComponent<SettingsTargetConnection>(); componentConnection.Configure(consumer, new[] { new SettingsFieldBinding(count, "_tuning._count") });
            var host = new GameObject("Settings provider scope").AddComponent<SettingsProviderHost>(); host.Configure(assetConnection, componentConnection);
            var probe = new GameObject("Acceptance probe").AddComponent<SettingsUxProbe>(); probe.Consumer = consumer; probe.AssetConnection = assetConnection; probe.ComponentConnection = componentConnection;
            EditorSceneManager.SaveScene(boot, "Assets/_Project/Scenes/Boot/SCN_BigBang.unity");
            var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); EditorSceneManager.SaveScene(test, "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(boot.path, true), new EditorBuildSettingsScene(test.path, true) };
            foreach (var asset in new UnityEngine.Object[] { config, speed, count, mode, enabled, text, catalogue }) { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
            PlayerSettings.companyName = "GeurtsValidation"; PlayerSettings.productName = "SettingsUXPrototype";
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, backend); PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, stripping);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { boot.path, test.path }, target = BuildTarget.StandaloneWindows64, locationPathName = Path.Combine(output, "Player/SettingsUX.exe"), options = BuildOptions.None });
            File.WriteAllText(Path.Combine(output, "build.txt"), report.summary.result + "\nErrors=" + report.summary.totalErrors + "\nWarnings=" + report.summary.totalWarnings + "\nUnity=" + Application.unityVersion + "\nBackend=" + backend + "\nStripping=" + stripping);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(output, "failure.txt"), error.ToString()); ForgeLog.Exception(error, null, "Settings"); EditorApplication.Exit(1); }
    }
    private static T Asset<T>(string path) where T : ScriptableObject
    { var asset = AssetDatabase.LoadAssetAtPath<T>(path); if (asset != null) return asset; asset = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(asset, path); return asset; }
    private static void Ensure(string path) { if (AssetDatabase.IsValidFolder(path)) return; Ensure(Path.GetDirectoryName(path).Replace('\\', '/')); AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path)); }
}
