// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Supplies the isolated settings core build validation workflow; it is not imported as ordinary package functionality.</summary>
public static class SettingsCoreBuild
{
    /// <summary>Builds only the explicitly marked disposable fixture and records its result.</summary>
    public static void Build()
    {
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), ".geurts-settings-validation-fixture"))) throw new InvalidOperationException("Use an explicitly marked disposable validation fixture.");
        string evidence = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Evidence/BoundaryPlayer")); Directory.CreateDirectory(evidence);
        try
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Core-only validation", typeof(SettingsCoreProbe));
            EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/SettingsCore.unity");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Standalone, ManagedStrippingLevel.Medium);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/SettingsCore.unity" }, target = BuildTarget.StandaloneWindows64, locationPathName = Path.Combine(evidence, "Player/SettingsCore.exe"), options = BuildOptions.None });
            File.WriteAllText(Path.Combine(evidence, "build.txt"), report.summary.result + "\nErrors=" + report.summary.totalErrors + "\nWarnings=" + report.summary.totalWarnings);
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(evidence, "failure.txt"), error.ToString()); EditorApplication.Exit(1); }
    }
}
