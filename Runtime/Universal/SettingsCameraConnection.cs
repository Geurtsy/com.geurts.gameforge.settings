// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Geurts.GameForge.Settings.Universal
{
    /// <summary>Explicit URP camera anti-aliasing owner. No camera or pipeline asset is searched for or rewritten.</summary>
    public sealed class SettingsCameraConnection : SettingsProviderSource
    {
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Explicit scene camera using URP post-processing.")]
        private UniversalAdditionalCameraData _camera = default;
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Camera definitions sharing one owner, with universal.camera.* adapter keys.")]
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        /// <summary>Builds inert owned adapters that restore only assignments they still own.</summary>
        /// <returns>An inert provider whose registration does not apply effects.</returns>
        public override IForgeSettingsProvider CreateProvider() => new Provider(_camera, _definitions);
        /// <summary>Provides per-camera URP settings and restores mutations it still owns.</summary>
        private sealed class Provider : IForgeSettingsProvider, IDisposable
        {
            private readonly UniversalAdditionalCameraData _camera;
            private readonly List<Action> _restore = new List<Action>();
            private bool _disposed;
            public string Owner { get; }
            public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
            /// <summary>Builds adapters for the supported authored settings on the selected camera.</summary>
            /// <param name="camera">The explicit camera with URP data.</param>
            /// <param name="definitions">The checked per-camera setting definitions.</param>
            internal Provider(UniversalAdditionalCameraData camera, SettingDefinition[] definitions)
            {
                _camera = camera; if (definitions.Length == 0 || !definitions[0]) throw new ArgumentException("Assign camera definitions.");
                Owner = definitions[0].Describe().Owner; var registrations = new List<ForgeSettingRegistration>();
                foreach (var definition in definitions)
                {
                    var metadata = definition.Describe(); if (metadata.Owner != Owner) throw new ArgumentException("Camera definitions must share an owner.");
                    IForgeSettingAdapter adapter;
                    switch (definition.Adapter)
                    {
                        case "universal.camera.antiAliasing": adapter = Choice(() => _camera.antialiasing, value => _camera.antialiasing = value, value => value == AntialiasingMode.TemporalAntiAliasing && !TemporalAvailable() ? "Temporal AA requires a 3D base camera, no stacking, no MSAA and motion vectors." : null); break;
                        case "universal.camera.antiAliasingQuality": adapter = Choice(() => _camera.antialiasingQuality, value => _camera.antialiasingQuality = value); break;
                        case "universal.camera.temporalQuality": adapter = Choice(() => _camera.taaSettings.quality, value => _camera.taaSettings.quality = value, _ => TemporalAvailable() ? null : "Temporal AA is unavailable for this camera."); break;
                        case "universal.camera.temporalSharpness": adapter = Owned(() => ForgeSettingValue.Float(_camera.taaSettings.contrastAdaptiveSharpening), value => _camera.taaSettings.contrastAdaptiveSharpening = (float)value.AsNumber(), value => value.Type != FORGE_SETTING_TYPE.FLOAT || value.AsNumber() < 0 || value.AsNumber() > 1 ? "Sharpness must be between zero and one." : !TemporalAvailable() ? "Temporal AA is unavailable for this camera." : null); break;
                        default: throw new ArgumentException("Unsupported camera adapter: " + definition.Adapter);
                    }
                    registrations.Add(new ForgeSettingRegistration(metadata, adapter));
                }
                Settings = registrations.AsReadOnly();
            }
            /// <summary>Checks whether the selected URP camera supports the authored temporal anti-aliasing constraints.</summary>
            /// <returns>Whether the camera meets the renderer, stacking and MSAA requirements.</returns>
            private bool TemporalAvailable() => _camera.scriptableRenderer is UniversalRenderer && _camera.renderType == CameraRenderType.Base && _camera.cameraStack.Count == 0 && (!_camera.GetComponent<Camera>().allowMSAA || (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline && pipeline.msaaSampleCount == 1));
            /// <summary>Creates a camera choice adapter for a supported enum property.</summary>
            /// <param name="read">The camera property readback.</param>
            /// <param name="write">The camera property setter.</param>
            /// <param name="extra">Additional validation for the requested choice.</param>
            /// <typeparam name="T">The camera option enum.</typeparam>
            /// <returns>The owned camera choice adapter.</returns>
            private IForgeSettingAdapter Choice<T>(Func<T> read, Action<T> write, Func<T, string> extra = null) where T : struct
                => Owned(() => ForgeSettingValue.String(read().ToString(), true), value => write((T)Enum.Parse(typeof(T), value.Text)), value => value.Type != FORGE_SETTING_TYPE.CHOICE || !Enum.IsDefined(typeof(T), value.Text) ? "Choose an available camera mode." : extra?.Invoke((T)Enum.Parse(typeof(T), value.Text)));
            /// <summary>Creates a camera adapter with live ownership checks and guarded restoration.</summary>
            /// <param name="read">The camera readback callback.</param>
            /// <param name="write">The camera setter.</param>
            /// <param name="validate">Validation for the proposed camera value.</param>
            /// <returns>An adapter that tracks this owner's mutations.</returns>
            private IForgeSettingAdapter Owned(Func<ForgeSettingValue> read, Action<ForgeSettingValue> write, Func<ForgeSettingValue, string> validate)
            {
                ForgeSettingValue original = null, last = null;
                _restore.Add(() => { if (_camera && original != null && last.Equals(read())) write(original); });
                return new SettingsValueAdapter(read, value => { if (original == null) original = read(); write(value); last = read(); }, availability: () => _disposed || !_camera ? "The explicit camera owner is unavailable." : !_camera.renderPostProcessing ? "Enable authored camera post-processing first." : null, validate: (definition, value, projected) => validate(value));
            }
            /// <summary>Restores still-owned camera values and releases this provider.</summary>
            public void Dispose() { if (_disposed) return; foreach (var restore in _restore) restore(); _restore.Clear(); _disposed = true; }
        }
    }
}
