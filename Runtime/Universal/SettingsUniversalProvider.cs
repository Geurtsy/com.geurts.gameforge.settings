// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Geurts.GameForge.Settings.Universal
{
    /// <summary>Explicit URP integration. Accepted changes target one private pipeline clone, never authored renderer assets.</summary>
    public sealed class SettingsUniversalProvider : IForgeSettingsProvider, IDisposable
    {
        private readonly UniversalRenderPipelineAsset _source;
        private readonly bool _qualityOverride;
        private readonly int _quality;
        private UniversalRenderPipelineAsset _clone;
        private bool _disposed;
        private readonly List<ForgeSettingRegistration> _settings = new List<ForgeSettingRegistration>();
        public string Owner { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings => _settings.AsReadOnly();
        private UniversalRenderPipelineAsset Current => _clone != null ? _clone : _source;
        /// <summary>Connects authored definitions to the current URP configuration. Construction does not activate a pipeline or capture defaults.</summary>
        /// <param name="owner">Provider identity responsible for this value.</param>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        public SettingsUniversalProvider(string owner, IEnumerable<SettingDefinition> definitions)
        {
            if (!ForgeSettingDescriptor.ValidId(owner)) throw new ArgumentException("A stable rendering owner is required.");
            Owner = owner; _quality = QualitySettings.GetQualityLevel(); _qualityOverride = QualitySettings.renderPipeline != null;
            _source = (_qualityOverride ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset;
            foreach (var definition in definitions)
            {
                var descriptor = definition.Describe(); if (descriptor.Owner != owner) throw new ArgumentException("All selected definitions must belong to this rendering owner.");
                var adapter = Create(definition.Adapter) ?? throw new ArgumentException("Unsupported URP adapter key: " + definition.Adapter);
                _settings.Add(new ForgeSettingRegistration(descriptor, adapter));
            }
        }
        /// <summary>Checks active quality and render pipeline ownership and optional 3D renderer requirements.</summary>
        /// <param name="threeDimensional">Whether the property requires a 3D Universal Renderer.</param>
        /// <returns>The current availability reason, when present.</returns>
        private string Availability(bool threeDimensional = false)
        {
            if (_disposed) return "Rendering owner stopped.";
            if (_source == null) return "The active configuration does not use Universal Render Pipeline.";
            var active = QualitySettings.renderPipeline != null ? QualitySettings.renderPipeline : GraphicsSettings.defaultRenderPipeline;
            if (QualitySettings.GetQualityLevel() != _quality || (active != _source && active != _clone)) return "The active quality or render pipeline changed. Reconnect the rendering owner.";
            if (threeDimensional && !(Current.scriptableRenderer is UniversalRenderer)) return "This lighting or shadow option requires the 3D Universal Renderer; the active renderer does not provide it.";
            return null;
        }
        /// <summary>Creates a private runtime URP asset when needed and assigns it at the existing override scope.</summary>
        private void EnsureClone()
        {
            string reason = Availability(); if (reason != null) throw new InvalidOperationException(reason);
            if (_clone == null) { _clone = UnityEngine.Object.Instantiate(_source); _clone.name = _source.name; _clone.hideFlags = HideFlags.DontSave; }
            if (_qualityOverride) QualitySettings.renderPipeline = _clone; else GraphicsSettings.defaultRenderPipeline = _clone;
        }
        /// <summary>Selects the supported adapter for a URP pipeline property.</summary>
        /// <param name="key">The code-registered pipeline adapter key.</param>
        /// <returns>The property adapter or null for an unsupported key.</returns>
        private IForgeSettingAdapter Create(string key)
        {
            switch (key)
            {
                case "universal.renderScale": return Number(() => Current.renderScale, value => Current.renderScale = value, 0.1, 2);
                case "universal.upscaler": return new SettingsValueAdapter(() => ForgeSettingValue.String(Current.upscalingFilter.ToString(), true), value => { EnsureClone(); Current.upscalingFilter = (UpscalingFilterSelection)Enum.Parse(typeof(UpscalingFilterSelection), value.Text); }, availability: () => Availability(), validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.CHOICE || !Enum.IsDefined(typeof(UpscalingFilterSelection), value.Text) ? "Choose an installed URP upscaling filter." : null);
                case "universal.upscalerSharpness": return Number(() => Current.fsrSharpness, value => Current.fsrSharpness = value, 0, 1, extra: () => Current.upscalingFilter != UpscalingFilterSelection.FSR || !Current.fsrOverrideSharpness ? "Enable an authored FSR upscaler with sharpness override before exposing this control." : null);
                case "universal.multisampleCount": return Integer(() => Current.msaaSampleCount, value => Current.msaaSampleCount = value, new[] { 1, 2, 4, 8 });
                case "universal.shadowDistance": return Number(() => Current.shadowDistance, value => Current.shadowDistance = value, 0, 100000, true);
                case "universal.shadowResolution": return Integer(() => Current.mainLightShadowmapResolution, value => Current.mainLightShadowmapResolution = value, new[] { 256, 512, 1024, 2048, 4096 }, true, () => Current.supportsMainLightShadows ? null : "Main-light shadows are absent from the authored pipeline.");
                case "universal.additionalShadowResolution": return Integer(() => Current.additionalLightsShadowmapResolution, value => Current.additionalLightsShadowmapResolution = value, new[] { 256, 512, 1024, 2048, 4096 }, true, () => Current.supportsAdditionalLightShadows ? null : "Additional-light shadows are absent from the authored pipeline.");
                case "universal.shadowCascadeCount": return Integer(() => Current.shadowCascadeCount, value => Current.shadowCascadeCount = value, new[] { 1, 2, 3, 4 }, true);
                case "universal.shadowDepthBias": return Number(() => Current.shadowDepthBias, value => Current.shadowDepthBias = value, 0, 10, true);
                case "universal.shadowNormalBias": return Number(() => Current.shadowNormalBias, value => Current.shadowNormalBias = value, 0, 10, true);
                default: return null;
            }
        }
        /// <summary>Creates a bounded float adapter that applies writes through the owned runtime pipeline clone.</summary>
        /// <param name="read">The current property readback.</param>
        /// <param name="write">The selected property setter.</param>
        /// <param name="minimum">The inclusive lower bound.</param>
        /// <param name="maximum">The inclusive upper bound.</param>
        /// <param name="threeDimensional">Whether the property requires a 3D renderer.</param>
        /// <param name="extra">Additional current availability checks.</param>
        /// <returns>The owned pipeline number adapter.</returns>
        private IForgeSettingAdapter Number(Func<float> read, Action<float> write, double minimum, double maximum, bool threeDimensional = false, Func<string> extra = null)
            => new SettingsValueAdapter(() => ForgeSettingValue.Float(read()), value => { EnsureClone(); write((float)value.AsNumber()); }, availability: () => Availability(threeDimensional) ?? extra?.Invoke(), validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.FLOAT || value.AsNumber() < minimum || value.AsNumber() > maximum ? "Use a float within the supported URP range " + minimum + " to " + maximum + "." : null);
        /// <summary>Creates a discrete integer adapter that applies writes through the owned runtime pipeline clone.</summary>
        /// <param name="read">The current property readback.</param>
        /// <param name="write">The selected property setter.</param>
        /// <param name="supported">The explicitly supported integer values.</param>
        /// <param name="threeDimensional">Whether the property requires a 3D renderer.</param>
        /// <param name="extra">Additional current availability checks.</param>
        /// <returns>The owned pipeline integer adapter.</returns>
        private IForgeSettingAdapter Integer(Func<int> read, Action<int> write, int[] supported, bool threeDimensional = false, Func<string> extra = null)
            => new SettingsValueAdapter(() => ForgeSettingValue.Integer(read()), value => { EnsureClone(); write(value.AsInteger()); }, availability: () => Availability(threeDimensional) ?? extra?.Invoke(), validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.INTEGER || !supported.Contains(value.AsInteger()) ? "Choose a supported URP value: " + string.Join(", ", supported) : null);
        /// <summary>Restores only this owner's pipeline assignment and destroys only its clone; external switches remain untouched.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true;
            if (_clone == null) return;
            if (_qualityOverride && QualitySettings.GetQualityLevel() == _quality && QualitySettings.renderPipeline == _clone) QualitySettings.renderPipeline = _source;
            else if (!_qualityOverride && GraphicsSettings.defaultRenderPipeline == _clone) GraphicsSettings.defaultRenderPipeline = _source;
            if (Application.isPlaying) UnityEngine.Object.Destroy(_clone); else UnityEngine.Object.DestroyImmediate(_clone); _clone = null;
        }
    }
}
