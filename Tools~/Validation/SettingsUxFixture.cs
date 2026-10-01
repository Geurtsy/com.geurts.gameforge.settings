// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Supplies missing copied render references only inside the disposable test fixture.</summary>
internal static class SettingsUxFixture
{
    [InitializeOnLoadMethod] private static void Schedule() => EditorApplication.delayCall += Setup;
    private static void Setup()
    {
        if (!File.Exists(Path.Combine(Path.GetDirectoryName(Application.dataPath), ".geurts-settings-validation-fixture"))) return;
        EditorBuildSettings.scenes = EditorBuildSettings.scenes.Where(scene => File.Exists(scene.path)).ToArray();
        const string folder = "Assets/_Project/Settings/Rendering";
        Directory.CreateDirectory("Assets/_Project/UI");
        Directory.CreateDirectory(folder); AssetDatabase.Refresh();
        var renderer = AssetDatabase.LoadAssetAtPath<Renderer2DData>(folder + "/SettingsUxRenderer.asset");
        if (renderer == null) { renderer = ScriptableObject.CreateInstance<Renderer2DData>(); AssetDatabase.CreateAsset(renderer, folder + "/SettingsUxRenderer.asset"); }
        var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(folder + "/SettingsUxPipeline.asset");
        if (pipeline == null) { pipeline = UniversalRenderPipelineAsset.Create(renderer); AssetDatabase.CreateAsset(pipeline, folder + "/SettingsUxPipeline.asset"); }
        GraphicsSettings.defaultRenderPipeline = pipeline; QualitySettings.renderPipeline = pipeline;
        AssetDatabase.SaveAssetIfDirty(renderer); AssetDatabase.SaveAssetIfDirty(pipeline);
    }
}
