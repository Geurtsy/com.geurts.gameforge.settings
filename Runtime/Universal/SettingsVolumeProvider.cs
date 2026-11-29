// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Geurts.GameForge.Settings.Universal
{
    /// <summary>Explicit post-processing owner. Clones every profile component before changing a selected runtime Volume.</summary>
    public sealed class SettingsVolumeProvider : IForgeSettingsProvider, IDisposable
    {
        private readonly Volume _volume;
        private readonly UniversalAdditionalCameraData _camera;
        private readonly VolumeProfile _source;
        private VolumeProfile _clone;
        private bool _disposed;
        private readonly List<ForgeSettingRegistration> _settings = new List<ForgeSettingRegistration>();
        public string Owner { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings => _settings.AsReadOnly();
        private VolumeProfile Current => _clone != null ? _clone : _source;

        /// <summary>Connects explicit authored defaults and scene targets without adding components or changing their settings.</summary>
        /// <param name="owner">Provider identity responsible for this value.</param>
        /// <param name="volume">Explicit scene Volume owner.</param>
        /// <param name="camera">Explicit scene camera owner.</param>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        public SettingsVolumeProvider(string owner, Volume volume, UniversalAdditionalCameraData camera, IEnumerable<SettingDefinition> definitions)
        {
            if (!ForgeSettingDescriptor.ValidId(owner)) throw new ArgumentException("A stable volume owner is required.");
            Owner = owner; _volume = volume; _camera = camera; _source = volume != null ? volume.sharedProfile : null;
            foreach (var definition in definitions)
            {
                var descriptor = definition.Describe(); if (descriptor.Owner != owner) throw new ArgumentException("Selected definitions must belong to this volume owner.");
                _settings.Add(new ForgeSettingRegistration(descriptor, Create(definition.Adapter)));
            }
        }
        /// <summary>Checks whether the selected URP Volume and camera can support the authored effect.</summary>
        /// <typeparam name="T">The specific Volume effect component.</typeparam>
        /// <returns>A readiness reason when the effect is unavailable.</returns>
        private string Availability<T>() where T : VolumeComponent
        {
            if (_disposed || _volume == null || _camera == null) return "The selected Volume or camera owner is absent.";
            if (_source == null || (_volume.sharedProfile != _source && _volume.sharedProfile != _clone) || _volume.HasInstantiatedProfile()) return "The selected Volume profile changed or another owner has a private profile. Reconnect with an explicitly owned Volume.";
            if (!_volume.isActiveAndEnabled || _volume.weight <= 0 || !_camera.renderPostProcessing) return "Enable the authored Volume and camera post-processing before exposing this control.";
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset)) return "The active pipeline is not Universal Render Pipeline.";
            if (typeof(T) == typeof(MotionBlur) && !(_camera.scriptableRenderer is UniversalRenderer)) return "Motion blur requires a supported 3D renderer and motion vectors; this camera does not provide them.";
            if (!_source.TryGet<T>(out var component) || !component.active) return "The selected authored profile does not enable " + typeof(T).Name + "; its build inclusion is not guaranteed.";
            return null;
        }
        /// <summary>Resolves the selected effect from the active profile owned by this connection.</summary>
        /// <typeparam name="T">The specific Volume effect component.</typeparam>
        /// <returns>The effect attached to the current profile.</returns>
        private T Component<T>() where T : VolumeComponent
        { if (Current == null || !Current.TryGet<T>(out var component)) throw new InvalidOperationException("The authored profile lacks " + typeof(T).Name); return component; }
        /// <summary>Creates and assigns a private Volume profile and component copies on the first owned write.</summary>
        private void EnsureClone()
        {
            if (_clone != null) return;
            _clone = ScriptableObject.CreateInstance<VolumeProfile>(); _clone.name = _source.name; _clone.hideFlags = HideFlags.HideAndDontSave;
            foreach (var source in _source.components)
            { var component = UnityEngine.Object.Instantiate(source); component.hideFlags = HideFlags.HideAndDontSave; _clone.components.Add(component); }
            _volume.sharedProfile = _clone;
        }
        /// <summary>Creates a bounded adapter for an explicitly overridden Volume float parameter.</summary>
        /// <param name="parameter">The selector for the effect's float parameter.</param>
        /// <param name="minimum">The inclusive lower bound.</param>
        /// <param name="maximum">The inclusive upper bound.</param>
        /// <typeparam name="T">The Volume effect holding the parameter.</typeparam>
        /// <returns>The adapter for the selected Volume parameter.</returns>
        private IForgeSettingAdapter Number<T>(Func<T, FloatParameter> parameter, double minimum, double maximum) where T : VolumeComponent
            => new SettingsValueAdapter(() => ForgeSettingValue.Float(parameter(Component<T>()).value), value => { EnsureClone(); parameter(Component<T>()).value = (float)value.AsNumber(); },
                availability: () => Availability<T>() ?? (parameter(Component<T>()).overrideState ? null : "Enable this parameter's authored override before exposing it."),
                validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.FLOAT || value.AsNumber() < minimum || value.AsNumber() > maximum ? "Use a float within " + minimum + " to " + maximum + "." : null);
        /// <summary>Creates the tone-mapping mode adapter for the authored Volume override.</summary>
        /// <returns>The owned tone-mapping adapter.</returns>
        private IForgeSettingAdapter ToneMapping()
            => new SettingsValueAdapter(() => ForgeSettingValue.String(Component<Tonemapping>().mode.value.ToString(), true), value => { EnsureClone(); Component<Tonemapping>().mode.value = (TonemappingMode)Enum.Parse(typeof(TonemappingMode), value.Text); },
                availability: () => Availability<Tonemapping>() ?? (Component<Tonemapping>().mode.overrideState ? null : "Enable the authored tone-mapping override."),
                validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.CHOICE || !Enum.IsDefined(typeof(TonemappingMode), value.Text) ? "Choose a supported tone-mapping mode." : null);
        /// <summary>Creates an adapter for the selected Volume effect's active state.</summary>
        /// <typeparam name="T">The Volume effect controlled by this adapter.</typeparam>
        /// <returns>The owned active-state adapter.</returns>
        private IForgeSettingAdapter Enabled<T>() where T : VolumeComponent
            => new SettingsValueAdapter(() => ForgeSettingValue.Boolean(Component<T>().active), value => { EnsureClone(); Component<T>().active = value.AsBoolean(); }, availability: () => Availability<T>());
        /// <summary>Creates the depth-of-field mode adapter subject to the selected renderer and authored override.</summary>
        /// <returns>The owned depth-of-field mode adapter.</returns>
        private IForgeSettingAdapter DepthOfFieldModeAdapter()
            => new SettingsValueAdapter(() => ForgeSettingValue.String(Component<DepthOfField>().mode.value.ToString(), true), value => { EnsureClone(); Component<DepthOfField>().mode.value = (DepthOfFieldMode)Enum.Parse(typeof(DepthOfFieldMode), value.Text); },
                availability: () => Availability<DepthOfField>() ?? (!(_camera.scriptableRenderer is UniversalRenderer) ? "Depth of field requires a supported 3D renderer." : !Component<DepthOfField>().mode.overrideState ? "Enable the authored depth-of-field mode override." : null),
                validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.CHOICE || !Enum.IsDefined(typeof(DepthOfFieldMode), value.Text) ? "Choose a supported depth-of-field mode." : null);
        /// <summary>Selects the supported adapter for a configured Volume effect or parameter.</summary>
        /// <param name="key">The code-registered Volume adapter key.</param>
        /// <returns>The adapter for the configured effect property.</returns>
        private IForgeSettingAdapter Create(string key)
        {
            switch (key)
            {
                case "volume.bloom": return Number<Bloom>(component => component.intensity, 0, 100);
                case "volume.bloom.enabled": return Enabled<Bloom>();
                case "volume.bloom.threshold": return Number<Bloom>(component => component.threshold, 0, 100);
                case "volume.bloom.scatter": return Number<Bloom>(component => component.scatter, 0, 1);
                case "volume.bloom.dirtIntensity": return Number<Bloom>(component => component.dirtIntensity, 0, 100);
                case "volume.motionBlur": return Number<MotionBlur>(component => component.intensity, 0, 1);
                case "volume.motionBlur.enabled": return Enabled<MotionBlur>();
                case "volume.depthOfField.mode": return DepthOfFieldModeAdapter();
                case "volume.depthOfField.focusDistance": return Number<DepthOfField>(component => component.focusDistance, 0.1, 10000);
                case "volume.depthOfField.aperture": return Number<DepthOfField>(component => component.aperture, 1, 32);
                case "volume.filmGrain": return Number<FilmGrain>(component => component.intensity, 0, 1);
                case "volume.filmGrain.enabled": return Enabled<FilmGrain>();
                case "volume.filmGrain.response": return Number<FilmGrain>(component => component.response, 0, 1);
                case "volume.vignette": return Number<Vignette>(component => component.intensity, 0, 1);
                case "volume.vignette.enabled": return Enabled<Vignette>();
                case "volume.vignette.smoothness": return Number<Vignette>(component => component.smoothness, 0.01, 1);
                case "volume.chromaticAberration": return Number<ChromaticAberration>(component => component.intensity, 0, 1);
                case "volume.lensDistortion": return Number<LensDistortion>(component => component.intensity, -1, 1);
                case "volume.lensFlare": return Number<ScreenSpaceLensFlare>(component => component.intensity, 0, 100);
                case "volume.lensFlare.enabled": return Enabled<ScreenSpaceLensFlare>();
                case "volume.exposure": return Number<ColorAdjustments>(component => component.postExposure, -20, 20);
                case "volume.contrast": return Number<ColorAdjustments>(component => component.contrast, -100, 100);
                case "volume.saturation": return Number<ColorAdjustments>(component => component.saturation, -100, 100);
                case "volume.hueShift": return Number<ColorAdjustments>(component => component.hueShift, -180, 180);
                case "volume.temperature": return Number<WhiteBalance>(component => component.temperature, -100, 100);
                case "volume.tint": return Number<WhiteBalance>(component => component.tint, -100, 100);
                case "volume.toneMapping": return ToneMapping();
                default: throw new ArgumentException("Unsupported volume adapter: " + key);
            }
        }
        /// <summary>Restores only the assignment this provider still owns and destroys its cloned profile components.</summary>
        public void Dispose()
        {
            if (_disposed) return; _disposed = true; if (_clone == null) return;
            if (_volume != null && _volume.sharedProfile == _clone) _volume.sharedProfile = _source;
            foreach (var component in _clone.components) Destroy(component);
            _clone.components.Clear(); Destroy(_clone); _clone = null;
        }
        /// <summary>Destroys an owned Volume object at the appropriate Unity lifecycle boundary.</summary>
        /// <param name="instance">The private profile or component being released.</param>
        private static void Destroy(UnityEngine.Object instance)
        { if (Application.isPlaying) UnityEngine.Object.Destroy(instance); else UnityEngine.Object.DestroyImmediate(instance); }
    }
}
