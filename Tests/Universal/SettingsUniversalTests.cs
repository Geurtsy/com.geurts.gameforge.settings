// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings.Editor;
using Geurts.GameForge.Settings.Universal;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Tests real active URP asset isolation and capability checks without changing authored pipeline data.</summary>
    public sealed class SettingsUniversalTests
    {
        /// <summary>Exercises automatic URP wiring and real Apply/cleanup while retaining authored pipeline and Volume values.</summary>
        [Test]
        public async Task AutomaticSetupConnectsPipelineAndVolumeWithoutEditingSources()
        {
            BrickHost.Initialize();
            var scene = EditorSceneManager.NewPreviewScene();
            var scope = new GameObject("CTRL_Settings_RenderingFixture"); UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(scope, scene);
            var camera = scope.AddComponent<Camera>(); var cameraData = scope.AddComponent<UniversalAdditionalCameraData>(); cameraData.renderPostProcessing = true;
            var volume = scope.AddComponent<Volume>(); volume.isGlobal = true;
            var profile = ScriptableObject.CreateInstance<VolumeProfile>(); var bloom = profile.Add<Bloom>(true); bloom.intensity.value = 1; volume.sharedProfile = profile;
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            var pipeline = UniversalRenderPipelineAsset.Create(renderer);
            var previousGlobal = GraphicsSettings.defaultRenderPipeline; var previousQuality = QualitySettings.renderPipeline;
            string folder = "Assets/_Project/Testing/Fixtures/Rendering" + Guid.NewGuid().ToString("N");
            var providers = new List<IForgeSettingsProvider>();
            try
            {
                QualitySettings.renderPipeline = null; GraphicsSettings.defaultRenderPipeline = pipeline;
                string originalPipeline = JsonUtility.ToJson(pipeline); string originalProfile = JsonUtility.ToJson(profile);
                var request = new SettingsAutomaticSetupRequest { Scope = scope, Camera = camera, AssetFolder = folder, IncludeDisplay = false, IncludeInput = false, IncludeRendering = true };
                using (var review = SettingsAutomaticSetup.Review(request))
                {
                    Assert.That(review.CanCommit, Is.True, string.Join("\n", review.Errors));
                    Assert.That(review.Definitions.Any(definition => definition.Adapter == "universal.renderScale"), Is.True);
                    Assert.That(review.Definitions.Any(definition => definition.Adapter == "volume.bloom"), Is.True);
                    Assert.That(GraphicsSettings.defaultRenderPipeline, Is.SameAs(pipeline)); Assert.That(bloom.intensity.value, Is.EqualTo(1));
                    var result = SettingsAutomaticSetup.Commit(review); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues));
                }
                var setup = scope.GetComponentInChildren<SettingsAutomaticSetupConnection>();
                Assert.That(setup.Host.Sources.OfType<SettingsUniversalConnection>().Count(), Is.EqualTo(2));
                foreach (var source in setup.Host.Sources) providers.Add(source.CreateProvider());
                var scale = request.Catalogue.Definitions.Single(definition => definition.Adapter == "universal.renderScale");
                var intensity = request.Catalogue.Definitions.Single(definition => definition.Adapter == "volume.bloom");
                string owner = scale.Describe().Owner;
                using (var service = new SettingsService())
                using (service.Register(new SettingsProvider(owner, providers.Where(provider => provider.Owner == owner).SelectMany(provider => provider.Settings))))
                {
                    service.ConfigureStorage(new SettingsMemoryStore());
                    Assert.That(service.Stage(scale.Id, ForgeSettingValue.Float(0.8f)), Is.Null);
                    Assert.That(service.Stage(intensity.Id, ForgeSettingValue.Float(2)), Is.Null);
                    Assert.That(GraphicsSettings.defaultRenderPipeline, Is.SameAs(pipeline)); Assert.That(volume.sharedProfile, Is.SameAs(profile));
                    await service.ApplyAsync(); Assert.That(service.HasPending, Is.False);
                    Assert.That(((UniversalRenderPipelineAsset)GraphicsSettings.defaultRenderPipeline).renderScale, Is.EqualTo(0.8f));
                    Assert.That(volume.sharedProfile.TryGet<Bloom>(out var applied), Is.True); Assert.That(applied.intensity.value, Is.EqualTo(2));
                    Assert.That(JsonUtility.ToJson(pipeline), Is.EqualTo(originalPipeline)); Assert.That(JsonUtility.ToJson(profile), Is.EqualTo(originalProfile)); Assert.That(bloom.intensity.value, Is.EqualTo(1));
                }
                foreach (var provider in providers) (provider as IDisposable)?.Dispose(); providers.Clear();
                Assert.That(GraphicsSettings.defaultRenderPipeline, Is.SameAs(pipeline)); Assert.That(volume.sharedProfile, Is.SameAs(profile));
                using (var repeat = SettingsAutomaticSetup.Review(request))
                { var result = SettingsAutomaticSetup.Commit(repeat); Assert.That(result.Succeeded, Is.True, string.Join("\n", result.Issues)); Assert.That(result.Created, Is.Empty); }
            }
            finally
            {
                foreach (var provider in providers) (provider as IDisposable)?.Dispose();
                GraphicsSettings.defaultRenderPipeline = previousGlobal; QualitySettings.renderPipeline = previousQuality;
                EditorSceneManager.ClosePreviewScene(scene);
                foreach (var component in profile.components) UnityEngine.Object.DestroyImmediate(component);
                UnityEngine.Object.DestroyImmediate(profile); UnityEngine.Object.DestroyImmediate(pipeline); UnityEngine.Object.DestroyImmediate(renderer);
                if (AssetDatabase.IsValidFolder(folder)) AssetDatabase.DeleteAsset(folder); Undo.ClearAll();
            }
        }

        /// <summary>Volume edits change a deep component clone and restore the exact original profile assignment on withdrawal.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task BloomUsesDeepProfileCloneWithoutChangingAuthoredComponent()
        {
            using var fixture = new PipelineFixture(ScriptableObject.CreateInstance<UniversalRendererData>());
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
            using var fixture = new PipelineFixture(ScriptableObject.CreateInstance<UniversalRendererData>());
            var source = fixture.Pipeline;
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
            const string rendererTypeName = "UnityEngine.Rendering.Universal.Renderer2DData";
            Type rendererType = UnityEngine.Assemblies.CurrentAssemblies.GetLoadedAssemblies()
                .Select(assembly => assembly.GetType(rendererTypeName, throwOnError: false)).FirstOrDefault(type => type != null);
            Assert.That(rendererType, Is.Not.Null, "The prepared URP fixture must provide its 2D renderer data.");
            using var fixture = new PipelineFixture((ScriptableRendererData)ScriptableObject.CreateInstance(rendererType));
            Assert.That(fixture.Pipeline.scriptableRenderer, Is.Not.Null.And.Not.InstanceOf<UniversalRenderer>());
            var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                definition.Configure("game.rendering.shadowDistance", "game.rendering", "Shadow distance", "3D capability test", ForgeSettingValue.Float(50), "universal.shadowDistance", 0, 1000);
                using (var provider = new SettingsUniversalProvider("game.rendering", new[] { definition }))
                using (var service = new SettingsService()) { service.Register(provider); Assert.That(service.Snapshot().Single().Available, Is.False); Assert.That(service.Snapshot().Single().Message, Does.Contain("3D Universal Renderer")); }
            }
            finally { Object.DestroyImmediate(definition); }
        }

        /// <summary>Owns a temporary pipeline assignment for an isolated rendering test.</summary>
        private sealed class PipelineFixture : IDisposable
        {
            private readonly RenderPipelineAsset _global = GraphicsSettings.defaultRenderPipeline;
            private readonly RenderPipelineAsset _quality = QualitySettings.renderPipeline;
            private readonly ScriptableRendererData _renderer;

            internal UniversalRenderPipelineAsset Pipeline { get; }

            /// <summary>Creates and activates a pipeline using the selected in-memory renderer.</summary>
            /// <param name="renderer">The fixture-owned renderer data.</param>
            internal PipelineFixture(ScriptableRendererData renderer)
            {
                _renderer = renderer;
                Pipeline = UniversalRenderPipelineAsset.Create(renderer);
                QualitySettings.renderPipeline = null;
                GraphicsSettings.defaultRenderPipeline = Pipeline;
            }

            /// <summary>Restores the previous graphics references and releases both private assets.</summary>
            public void Dispose()
            {
                GraphicsSettings.defaultRenderPipeline = _global;
                QualitySettings.renderPipeline = _quality;
                Object.DestroyImmediate(Pipeline);
                Object.DestroyImmediate(_renderer);
            }
        }
    }
}
