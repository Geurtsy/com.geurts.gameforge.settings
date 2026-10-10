// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.Settings.Editor;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>Supplies the isolated settings validation build validation workflow; it is not imported as ordinary package functionality.</summary>
public static class SettingsValidationBuild
{
    /// <summary>Builds the isolated IL2CPP probe with High stripping, including optional UI bindings.</summary>
    public static void BuildIl2Cpp() { ValidateFixture(); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP); PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.High); Build(); }
    /// <summary>Builds the isolated Mono probe.</summary>
    public static void BuildMono() { ValidateFixture(); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); Build(); }
    /// <summary>Builds only the explicitly marked disposable fixture and records its result.</summary>
    public static void Build()
    {
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), ".geurts-settings-validation-fixture"))) throw new InvalidOperationException("Use an explicitly marked disposable validation fixture.");
        string evidence = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Evidence/Windows-" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone))); Directory.CreateDirectory(evidence);
        try
        {
            string profile = UnityEditor.Build.Profile.BuildProfile.GetActiveBuildProfile()?.name ?? "Shared platform settings";
            File.WriteAllText(Path.Combine(evidence, "configuration.txt"), "Unity=" + Application.unityVersion + "\nBuild profile=" + profile + "\nActive target=" + EditorUserBuildSettings.activeBuildTarget + "\nBackend=" + PlayerSettings.GetScriptingBackend(NamedBuildTarget.Standalone) + "\nPipeline=" + QualitySettings.renderPipeline?.name);
            EnsureFolder("Assets/SettingsValidation"); EnsureFolder("Assets/_Project/Settings");
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var panel = ScriptableObject.CreateInstance<PanelSettings>(); panel.scaleMode = PanelScaleMode.ScaleWithScreenSize; panel.referenceResolution = new Vector2Int(1280, 900);
            panel.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>("Packages/com.geurts.gameforge.userinterface/Runtime/Templates/RuntimeTheme.tss");
            string panelPath = "Assets/SettingsValidation/ValidationPanel.asset";
            if (AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath) == null) AssetDatabase.CreateAsset(panel, panelPath); else { UnityEngine.Object.DestroyImmediate(panel); panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(panelPath); }
            var probe = new GameObject("Settings validation", typeof(SettingsPlayerProbe)).GetComponent<SettingsPlayerProbe>(); probe.Panel = panel;
            var definition = AssetDatabase.LoadAssetAtPath<Geurts.GameForge.Settings.SettingDefinition>("Assets/_Project/Settings/ValidationAggression.asset");
            if (definition == null) { definition = ScriptableObject.CreateInstance<Geurts.GameForge.Settings.SettingDefinition>(); definition.Configure("game.demo.aggression", "game.demo", "Demo enemy aggression", "Controls only the imported demonstration object.", Geurts.GameForge.God.ForgeSettingValue.Float(1), "game.appliedValue", 0, 3); AssetDatabase.CreateAsset(definition, "Assets/_Project/Settings/ValidationAggression.asset"); }
            probe.Receiver = probe.gameObject.AddComponent<Geurts.GameForge.Settings.SettingsAppliedValue>(); probe.Receiver.Configure(definition);
            var demo = new GameObject("Imported enemy demonstration").AddComponent<Geurts.GameForge.Settings.Samples.EnemyAggressionDemo>(); probe.Demo = demo.transform;
            var target = new GameObject("Demonstration target"); target.transform.position = new Vector3(9, 0, 0);
            using (var serialized = new SerializedObject(demo)) { serialized.FindProperty("_target").objectReferenceValue = target.transform; serialized.FindProperty("_aggression").objectReferenceValue = probe.Receiver; serialized.ApplyModifiedPropertiesWithoutUndo(); }
            new GameObject("Camera", typeof(Camera));
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/SettingsValidation/Validation.unity"); AssetDatabase.SaveAssetIfDirty(panel);
            PlayerSettings.companyName = "GeurtsValidation"; PlayerSettings.productName = "Geurts Settings Validation";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 960; PlayerSettings.defaultScreenHeight = 720; PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/SettingsValidation/Validation.unity" }, target = BuildTarget.StandaloneWindows64, locationPathName = Path.Combine(evidence, "Player/SettingsValidation.exe"), options = BuildOptions.Development });
            File.WriteAllText(Path.Combine(evidence, "build.txt"), report.summary.result + "\nErrors=" + report.summary.totalErrors + "\nWarnings=" + report.summary.totalWarnings + "\n" + string.Join("\n", report.steps.SelectMany(step => step.messages).Where(message => message.type == LogType.Error || message.type == LogType.Warning).Select(message => message.content)));
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(evidence, "build-failure.txt"), error.ToString()); Debug.LogException(error); EditorApplication.Exit(1); }
    }
    private static void ValidateFixture() { if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), ".geurts-settings-validation-fixture"))) throw new InvalidOperationException("Use an explicitly marked disposable validation fixture."); }
    private static void EnsureFolder(string path) { if (AssetDatabase.IsValidFolder(path)) return; string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path)); }
}
