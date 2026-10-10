// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.UserInterface;
using Geurts.GameForge.UserInterface.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>Supplies the isolated settings ux build validation workflow; it is not imported as ordinary package functionality.</summary>
public static class SettingsUxBuild
{
    /// <summary>Builds the owned Windows IL2CPP validation player with the declared medium stripping configuration.</summary>
    public static void Medium() => Build(ScriptingImplementation.IL2CPP, ManagedStrippingLevel.Medium);
    /// <summary>Builds the owned Windows IL2CPP validation player with the declared high stripping configuration.</summary>
    public static void High() => Build(ScriptingImplementation.IL2CPP, ManagedStrippingLevel.High);
    /// <summary>Builds the owned Windows Mono validation player with the declared fixture configuration.</summary>
    public static void Mono() => Build(ScriptingImplementation.Mono2x, ManagedStrippingLevel.Disabled);
    private static void Build(ScriptingImplementation backend, ManagedStrippingLevel stripping)
    {
        string root = Path.GetDirectoryName(Application.dataPath);
        if (!File.Exists(Path.Combine(root, ".geurts-settings-validation-fixture"))) throw new InvalidOperationException("This builder is restricted to the isolated Settings validation fixture.");
        string output = Path.GetFullPath(Path.Combine(root, "../Evidence/Acceptance-" + backend + "-" + stripping)); Directory.CreateDirectory(output);
        try
        {
            Ensure("Assets/_Project/Scenes/Boot"); Ensure("Assets/_Project/Scenes/Test"); Ensure("Assets/_Project/Settings/SettingsUX/Resources");
            var boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var bootstrap = new GameObject("Forge Bootstrap").AddComponent<ForgeBootstrap>();
            using (var serialized = new SerializedObject(bootstrap)) { serialized.FindProperty("_loadOnStart").boolValue = false; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            var config = Asset<SettingsUxConfiguration>("Assets/_Project/Settings/SettingsUX/Configuration.asset");
            var speed = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Speed.asset"); speed.Configure("game.asset.speed", "game.asset", "Speed", "Live configuration speed", ForgeSettingValue.Float(7), SettingsTargetConnection.AdapterKey, 0, 30);
            var count = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Count.asset"); count.Configure("game.component.count", "game.component", "Count", "Nested component value", ForgeSettingValue.Integer(9), SettingsTargetConnection.AdapterKey, 0, 30);
            using (var serialized = new SerializedObject(speed)) { var dependencies = serialized.FindProperty("_dependencies"); dependencies.arraySize = 1; dependencies.GetArrayElementAtIndex(0).stringValue = count.Id; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            var mode = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Mode.asset"); mode.Configure("game.asset.mode", "game.asset", "Mode", "Declared enum identities", ForgeSettingValue.String("Normal", true), SettingsTargetConnection.AdapterKey, choices: SettingsFieldPath.Resolve(typeof(SettingsUxConfiguration), "_mode").Choices);
            var enabled = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Enabled.asset"); enabled.Configure("game.asset.enabled", "game.asset", "Enabled", "Boolean field", ForgeSettingValue.Boolean(true), SettingsTargetConnection.AdapterKey);
            var text = Asset<SettingDefinition>("Assets/_Project/Settings/SettingsUX/Text.asset"); text.Configure("game.asset.text", "game.asset", "Text", "String field", ForgeSettingValue.String("default"), SettingsTargetConnection.AdapterKey);
            var catalogue = Asset<SettingsCatalogue>("Assets/_Project/Settings/SettingsUX/Resources/Catalogue.asset"); catalogue.Configure(speed, count, mode, enabled, text);
            var selected = Asset<SettingsCatalogue>("Assets/_Project/Settings/SettingsUX/Resources/MenuCatalogue.asset"); selected.Configure(speed, enabled);
            var rule = Asset<SettingsRuleDefinition>("Assets/_Project/Settings/SettingsUX/SpeedLimit.asset");
            using (var serialized = new SerializedObject(rule)) { serialized.FindProperty("_kind").enumValueIndex = (int)SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL; serialized.FindProperty("_left").objectReferenceValue = speed; serialized.FindProperty("_right").objectReferenceValue = count; serialized.FindProperty("_reason").stringValue = "Speed must not exceed Count, including when Count is outside this catalogue."; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            using (var serialized = new SerializedObject(catalogue)) { var rules = serialized.FindProperty("_rules"); rules.arraySize = 1; rules.GetArrayElementAtIndex(0).objectReferenceValue = rule; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            var scope = new GameObject("settings_gameplay_scope");
            var consumer = new GameObject("Gameplay consumer").AddComponent<SettingsUxConsumer>(); consumer.Configure(config);
            consumer.transform.SetParent(scope.transform);
            var assetConnection = new GameObject("Configuration settings").AddComponent<SettingsTargetConnection>();
            assetConnection.transform.SetParent(scope.transform);
            assetConnection.Configure(config, new[] { new SettingsFieldBinding(speed, "_movement._speed"), new SettingsFieldBinding(mode, "_mode"), new SettingsFieldBinding(enabled, "_enabled"), new SettingsFieldBinding(text, "_text") }, new[] { new SettingsConsumerBinding(consumer, "_configuration") }, true);
            var componentConnection = new GameObject("Component settings").AddComponent<SettingsTargetConnection>(); componentConnection.Configure(consumer, new[] { new SettingsFieldBinding(count, "_tuning._count") });
            componentConnection.transform.SetParent(scope.transform);
            var host = scope.AddComponent<SettingsProviderHost>(); host.Configure(assetConnection, componentConnection);
            var probe = new GameObject("Acceptance probe").AddComponent<SettingsUxProbe>(); probe.Consumer = consumer; probe.AssetConnection = assetConnection; probe.ComponentConnection = componentConnection;
            probe.GameplayPrefab = PrefabUtility.SaveAsPrefabAsset(scope, "Assets/_Project/Settings/SettingsUX/gameplay_provider.prefab");
            probe.PanelHost = MenuHost("panel", selected, probe, false); probe.DocumentHost = MenuHost("document", selected, probe, true); probe.DocumentHost.gameObject.SetActive(false);
            EditorSceneManager.SaveScene(boot, "Assets/_Project/Scenes/Boot/SCN_BigBang.unity");
            var test = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive); EditorSceneManager.SaveScene(test, "Assets/_Project/Scenes/Test/SCN_DevPlayground.unity");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(boot.path, true), new EditorBuildSettingsScene(test.path, true) };
            foreach (var asset in new UnityEngine.Object[] { config, speed, count, mode, enabled, text, catalogue, selected, rule }) { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
            PlayerSettings.companyName = "GeurtsValidation"; PlayerSettings.productName = "SettingsUXAcceptance_" + backend + "_" + Guid.NewGuid().ToString("N");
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
    private static UserInterfaceHost MenuHost(string name, SettingsCatalogue catalogue, SettingsUxProbe probe, bool document)
    {
        string directory = "Assets/_Project/Settings/SettingsUX/";
        var panel = Asset<PanelSettings>(directory + name + "_panel.asset");
        var theme = Asset<UiTheme>(directory + name + "_theme.asset");
        var action = Asset<UiAction>(directory + name + "_action.asset");
        var main = Asset<ScreenAsset>(directory + name + "_main.asset");
        main.Configure("main", null, null, "settings", false, new[] { new UiButtonBinding { ElementName = "settings", Caption = "Settings", Action = UI_BUTTON_ACTION.OPEN_SETTINGS, GameAction = action } });
        var demo = Asset<ScreenAsset>(directory + name + "_demo.asset"); demo.Configure("settings", null, null, "back", false, new[] { new UiButtonBinding { ElementName = "back", Caption = "Back", Action = UI_BUTTON_ACTION.BACK } });
        var menu = Asset<MenuAsset>(directory + name + "_menu.asset"); menu.Configure(theme, new[] { main, demo }, "main");
        var owner = new GameObject(name + "_ui_host");
        if (document) owner.AddComponent<UIDocument>().panelSettings = panel; else owner.AddComponent<PanelRenderer>().panelSettings = panel;
        var host = owner.AddComponent<UserInterfaceHost>(); host.Configure(menu);
        var listener = owner.AddComponent<UiActionListener>(); listener.Configure(action); UnityEditor.Events.UnityEventTools.AddPersistentListener(listener.OnInvoke, probe.RecordMenuCallback);
        var request = new ForgeSettingsMenuRequest { Host = host, Menu = menu, Screen = main, ControlName = "settings", Catalogue = catalogue, ReplaceSelectedRoute = true };
        var api = new UiSettingsMenuAuthoring(); var result = api.Commit(request, api.Inspect(request));
        if (!result.Succeeded) throw new InvalidOperationException(string.Join("\n", result.Issues));
        var repeated = api.Commit(request, api.Inspect(request)); if (!repeated.Succeeded || repeated.Created.Count != 0 || repeated.Changed.Count != 0) throw new InvalidOperationException("Menu setup did not repeat as a no-op.");
        foreach (var asset in new UnityEngine.Object[] { panel, theme, action, main, demo, menu }) { EditorUtility.SetDirty(asset); AssetDatabase.SaveAssetIfDirty(asset); }
        return host;
    }
}
