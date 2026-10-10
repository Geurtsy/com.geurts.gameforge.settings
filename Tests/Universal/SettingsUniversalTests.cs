// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings.Universal;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Tests real active URP asset isolation and capability checks without changing authored pipeline data.</summary>
    public sealed class SettingsUniversalTests
    {
        /// <summary>Volume edits change a deep component clone and restore the exact original profile assignment on withdrawal.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task BloomUsesDeepProfileCloneWithoutChangingAuthoredComponent()
        {
            var target = new GameObject("Settings volume test"); var cameraObject = new GameObject("Settings camera test");
            var profile = ScriptableObject.CreateInstance<VolumeProfile>(); var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                var bloom = profile.Add<Bloom>(true); bloom.intensity.value = 1;
                var volume = target.AddComponent<Volume>(); volume.sharedProfile = profile; volume.isGlobal = true;
                cameraObject.AddComponent<Camera>(); var camera = cameraObject.AddComponent<UniversalAdditionalCameraData>(); camera.renderPostProcessing = true;
                definition.Configure("game.rendering.bloom", "game.rendering", "Bloom intensity", "Explicit selected volume", ForgeSettingValue.Float(1), "volume.bloom", 0, 100);
                using (var provider = new SettingsVolumeProvider("game.rendering", volume, camera, new[] { definition }))
                using (var service = new SettingsService())
                {
                    service.Register(provider); Assert.That(volume.sharedProfile, Is.SameAs(profile)); Assert.That(service.Snapshot().Single().Available, Is.True);
                    service.Stage(definition.Id, ForgeSettingValue.Float(2)); await service.ApplyAsync();
                    Assert.That(service.HasPending, Is.False); Assert.That(volume.sharedProfile, Is.Not.SameAs(profile));
                    Assert.That(volume.sharedProfile, Is.Not.Null, "The provider must keep an assigned private profile after applying the setting.");
                    Assert.That(volume.sharedProfile.name, Is.EqualTo(profile.name));
                    Assert.That(volume.sharedProfile.TryGet<Bloom>(out var clone), Is.True,
                        "Private profile components: " + string.Join(", ", volume.sharedProfile.components.Select(component => component == null ? "null" : component.GetType().FullName)));
                    Assert.That(clone, Is.Not.SameAs(bloom)); Assert.That(clone.intensity.value, Is.EqualTo(2));
                    Assert.That(bloom.intensity.value, Is.EqualTo(1)); Assert.That(service.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(2));
                }
                Assert.That(volume.sharedProfile, Is.SameAs(profile));
            }
            finally { foreach (var component in profile.components) Object.DestroyImmediate(component); profile.components.Clear(); Object.DestroyImmediate(profile); Object.DestroyImmediate(definition); Object.DestroyImmediate(target); Object.DestroyImmediate(cameraObject); }
        }
        /// <summary>Apply changes a private pipeline instance, while disposal and source serialization remain exact.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task RenderScaleUsesRuntimeCloneAndRestoresAssignment()
        {
            var source = (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (source == null) Assert.Ignore("This fixture has no active URP asset.");
            string authored = JsonUtility.ToJson(source); var originalQuality = QualitySettings.renderPipeline; var originalGlobal = GraphicsSettings.defaultRenderPipeline;
            var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                definition.Configure("game.rendering.scale", "game.rendering", "Render scale", "Isolated pipeline scale test", ForgeSettingValue.Float(source.renderScale), "universal.renderScale", 0.1, 2);
                using (var provider = new SettingsUniversalProvider("game.rendering", new[] { definition }))
                using (var service = new SettingsService())
                {
                    service.Register(provider); Assert.That(QualitySettings.renderPipeline, Is.SameAs(originalQuality));
                    float proposed = source.renderScale == 1 ? 0.8f : 1; service.Stage(definition.Id, ForgeSettingValue.Float(proposed));
                    await service.ApplyAsync(); var active = (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
                    Assert.That(active, Is.Not.SameAs(source)); Assert.That(active.name, Is.EqualTo(source.name)); Assert.That(active.renderScale, Is.EqualTo(proposed));
                    Assert.That(service.Snapshot().Single().Effective, Is.EqualTo(ForgeSettingValue.Float(proposed))); Assert.That(JsonUtility.ToJson(source), Is.EqualTo(authored));
                }
                Assert.That(QualitySettings.renderPipeline, Is.SameAs(originalQuality)); Assert.That(GraphicsSettings.defaultRenderPipeline, Is.SameAs(originalGlobal));
            }
            finally { Object.DestroyImmediate(definition); }
        }
        /// <summary>The active 2D renderer cannot claim a working 3D shadow setting.</summary>
        [Test] public void TwoDimensionalRendererReportsShadowUnavailable()
        {
            var source = (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (source == null || source.scriptableRenderer is UniversalRenderer) Assert.Ignore("This assertion requires the inspected 2D fixture.");
            var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                definition.Configure("game.rendering.shadowDistance", "game.rendering", "Shadow distance", "3D capability test", ForgeSettingValue.Float(50), "universal.shadowDistance", 0, 1000);
                using (var provider = new SettingsUniversalProvider("game.rendering", new[] { definition }))
                using (var service = new SettingsService()) { service.Register(provider); Assert.That(service.Snapshot().Single().Available, Is.False); Assert.That(service.Snapshot().Single().Message, Does.Contain("3D Universal Renderer")); }
            }
            finally { Object.DestroyImmediate(definition); }
        }
    }
}
