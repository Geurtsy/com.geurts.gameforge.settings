// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings.Universal;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Geurts.GameForge.Settings.Editor.Universal
{
    /// <summary>Contributes the installed official URP provider's supported controls and explicit Volume ownership.</summary>
    public sealed class SettingsUniversalAutomaticSetup : ISettingsAutomaticSetupExtension
    {
        private const string Owner = "automatic.settings.rendering";

        /// <summary>Reads supported pipeline and Volume baselines without replacing authored rendering assets.</summary>
        public void Contribute(SettingsAutomaticSetupPlan plan)
        {
            var pipeline = (QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            if (pipeline == null) { plan.Findings.Add("URP settings omitted: select an official Universal Render Pipeline configuration before setup. No pipeline conversion was performed."); return; }
            string[] keys = { "renderScale", "upscaler", "upscalerSharpness", "multisampleCount", "shadowDistance", "shadowResolution", "additionalShadowResolution", "shadowCascadeCount", "shadowDepthBias", "shadowNormalBias" };
            string[] labels = { "Render scale", "Upscaling filter", "Upscaler sharpness", "Anti aliasing samples", "Shadow distance", "Main light shadow resolution", "Additional light shadow resolution", "Shadow cascade count", "Shadow depth bias", "Shadow normal bias" };
            double[] minimum = { 0.1, 0, 0, 1, 0, 256, 256, 1, 0, 0 }; double[] maximum = { 2, 100, 1, 8, 100000, 4096, 4096, 4, 10, 10 };
            var definitions = new List<SettingDefinition>();
            for (int index = 0; index < keys.Length; index++)
            {
                string key = "universal." + keys[index];
                var value = index == 1 ? ForgeSettingValue.String(pipeline.upscalingFilter.ToString(), true) : index == 3 || index == 5 || index == 6 || index == 7 ? ForgeSettingValue.Integer((int)minimum[index]) : ForgeSettingValue.Float((float)minimum[index]);
                var draft = plan.Add("automatic.settings." + labels[index].ToLowerInvariant().Replace(' ', '_'), Owner, labels[index], "Graphics", key, value, minimum[index], maximum[index], index == 1 ? Enum.GetNames(typeof(UpscalingFilterSelection)) : null);
                using (var provider = new SettingsUniversalProvider(Owner, new[] { draft }))
                {
                    draft.AdoptDefault(provider.Settings[0].Adapter.Read()); string unavailable = provider.Settings[0].Adapter.UnavailableReason(draft.Describe());
                    if (unavailable != null) plan.Findings.Add(labels[index] + ": created with runtime availability guard. " + unavailable);
                }
                definitions.Add(draft);
            }
            plan.Connect(typeof(SettingsUniversalConnection), definitions, new Dictionary<string, object> { ["_volumeSettings"] = false }, pipeline);
            var volumes = plan.Request.Scope.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Volume>(true)).Where(volume => volume.isGlobal && volume.sharedProfile != null).ToArray();
            if (volumes.Length != 1 || plan.Request.Camera == null || !plan.Request.Camera.TryGetComponent<UniversalAdditionalCameraData>(out var camera))
            { plan.Findings.Add("Post-processing controls omitted: setup requires one global Volume with an authored profile and a camera with URP camera data in the selected scene. Ambiguous or absent rendering owners are preserved."); return; }
            var volumeOwner = volumes[0]; var volumeDefinitions = new List<SettingDefinition>();
            AddVolume<Bloom>("Bloom intensity", "bloom", 0, 100); AddVolume<Bloom>("Bloom threshold", "bloom.threshold", 0, 100); AddVolume<Bloom>("Bloom scatter", "bloom.scatter", 0, 1); AddVolume<Bloom>("Bloom dirt intensity", "bloom.dirtIntensity", 0, 100);
            AddVolume<MotionBlur>("Motion blur", "motionBlur", 0, 1); AddVolume<FilmGrain>("Film grain", "filmGrain", 0, 1); AddVolume<FilmGrain>("Film grain response", "filmGrain.response", 0, 1);
            AddVolume<Vignette>("Vignette intensity", "vignette", 0, 1); AddVolume<Vignette>("Vignette smoothness", "vignette.smoothness", 0.01, 1);
            AddVolume<ChromaticAberration>("Chromatic aberration", "chromaticAberration", 0, 1); AddVolume<LensDistortion>("Lens distortion", "lensDistortion", -1, 1);
            AddVolume<ScreenSpaceLensFlare>("Lens flare intensity", "lensFlare", 0, 100);
            AddVolume<ColorAdjustments>("Exposure", "exposure", -20, 20); AddVolume<ColorAdjustments>("Contrast", "contrast", -100, 100); AddVolume<ColorAdjustments>("Saturation", "saturation", -100, 100); AddVolume<ColorAdjustments>("Hue shift", "hueShift", -180, 180);
            AddVolume<WhiteBalance>("Temperature", "temperature", -100, 100); AddVolume<WhiteBalance>("Tint", "tint", -100, 100);
            AddVolume<DepthOfField>("Depth of field focus distance", "depthOfField.focusDistance", 0.1, 10000); AddVolume<DepthOfField>("Depth of field aperture", "depthOfField.aperture", 1, 32);
            AddVolume<DepthOfField>("Depth of field mode", "depthOfField.mode", 0, 100, Enum.GetNames(typeof(DepthOfFieldMode)));
            AddVolume<Tonemapping>("Tone mapping", "toneMapping", 0, 100, Enum.GetNames(typeof(TonemappingMode)));
            if (volumeDefinitions.Count > 0) plan.Connect(typeof(SettingsUniversalConnection), volumeDefinitions, new Dictionary<string, object> { ["_volumeSettings"] = true, ["_volume"] = volumeOwner, ["_camera"] = camera }, volumeOwner, volumeOwner.sharedProfile, camera, pipeline);

            // Each authored effect is eligible independently. Missing effects are not silently added to a game's look.
            void AddVolume<T>(string label, string key, double lower, double upper, string[] choices = null) where T : VolumeComponent
            {
                if (!volumeOwner.sharedProfile.TryGet<T>(out var component) || !component.active) { plan.Findings.Add(label + " omitted: the authored profile does not enable " + typeof(T).Name + "."); return; }
                var draft = plan.Add("automatic.settings." + label.ToLowerInvariant().Replace(' ', '_'), Owner, label, "Post-processing", "volume." + key, choices == null ? ForgeSettingValue.Float((float)lower) : ForgeSettingValue.String(choices[0], true), lower, upper, choices);
                using (var provider = new SettingsVolumeProvider(Owner, volumeOwner, camera, new[] { draft }))
                {
                    draft.AdoptDefault(provider.Settings[0].Adapter.Read());
                    string unavailable = provider.Settings[0].Adapter.UnavailableReason(draft.Describe()); if (unavailable != null) plan.Findings.Add(label + ": " + unavailable);
                }
                volumeDefinitions.Add(draft);
            }
        }
    }
}
