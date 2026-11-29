// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicit scene-target settings. No object search, component creation or authored TerrainData edits occur.</summary>
    public sealed class SettingsSceneProvider : IForgeSettingsProvider, IDisposable
    {
        private readonly Camera _camera;
        private readonly Terrain _terrain;
        private bool _disposed;
        private readonly List<ForgeSettingRegistration> _settings = new List<ForgeSettingRegistration>();
        private readonly List<Action> _restore = new List<Action>();
        public string Owner { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings => _settings.AsReadOnly();
        /// <summary>Connects caller-selected scene targets and authored definitions; registration remains inert.</summary>
        /// <param name="owner">Provider identity responsible for this value.</param>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        /// <param name="camera">Explicit scene camera owner.</param>
        /// <param name="terrain">Explicit scene terrain owner.</param>
        public SettingsSceneProvider(string owner, IEnumerable<SettingDefinition> definitions, Camera camera = null, Terrain terrain = null)
        {
            if (!ForgeSettingDescriptor.ValidId(owner)) throw new ArgumentException("A stable scene owner is required.");
            Owner = owner; _camera = camera; _terrain = terrain;
            foreach (var definition in definitions)
            { var descriptor = definition.Describe(); if (descriptor.Owner != owner) throw new ArgumentException("Selected definitions must belong to this scene owner."); _settings.Add(new ForgeSettingRegistration(descriptor, Create(definition.Adapter))); }
        }
        /// <summary>Reports whether the explicitly selected camera remains available.</summary>
        /// <returns>A current ownership concern, when present.</returns>
        private string CameraAvailability() => _disposed || _camera == null ? "The explicitly selected camera owner is absent." : null;
        /// <summary>Checks terrain ownership and whether per-terrain changes remain effective under the active quality overrides.</summary>
        /// <returns>The current unavailability reason, when present.</returns>
        private string TerrainAvailability() => _disposed || _terrain == null || _terrain.terrainData == null ? "The explicitly selected terrain owner is absent." : (int)QualitySettings.terrainQualityOverrides != 0 ? "Global terrain quality overrides supersede per-terrain settings. Resolve the author's override policy first." : null;
        /// <summary>Creates a scene-owned adapter that validates writes and restores only values still held by this owner.</summary>
        /// <param name="read">The owner readback callback.</param>
        /// <param name="write">The owner write callback.</param>
        /// <param name="availability">The callback that checks live ownership.</param>
        /// <param name="type">The required value type.</param>
        /// <param name="minimum">The inclusive lower bound for numeric values.</param>
        /// <param name="maximum">The inclusive upper bound for numeric values.</param>
        /// <param name="validate">An optional additional owner validation callback.</param>
        /// <returns>An adapter for the selected scene property.</returns>
        private IForgeSettingAdapter Owned(Func<ForgeSettingValue> read, Action<ForgeSettingValue> write, Func<string> availability, FORGE_SETTING_TYPE type, double minimum = 0, double maximum = 100000, Func<ForgeSettingValue, string> validate = null)
        {
            ForgeSettingValue original = null, last = null;
            var adapter = new SettingsValueAdapter(read, value => { if (original == null) original = read(); write(value); last = read(); }, availability: availability,
                validate: (definition, value, projected) => value.Type != type || (type == FORGE_SETTING_TYPE.FLOAT && (value.AsNumber() < minimum || value.AsNumber() > maximum)) || (type == FORGE_SETTING_TYPE.INTEGER && (value.AsInteger() < minimum || value.AsInteger() > maximum)) ? "The value is outside this scene owner's supported type or range." : validate?.Invoke(value));
            _restore.Add(() => { if (original != null && availability() == null && last.Equals(read())) write(original); });
            return adapter;
        }
        /// <summary>Creates a bounded float adapter for the selected camera property.</summary>
        /// <param name="read">The camera property readback.</param>
        /// <param name="write">The camera property setter.</param>
        /// <param name="minimum">The inclusive lower bound.</param>
        /// <param name="maximum">The inclusive upper bound.</param>
        /// <param name="extra">Additional live availability validation, when needed.</param>
        /// <returns>The owned camera property adapter.</returns>
        private IForgeSettingAdapter CameraNumber(Func<float> read, Action<float> write, double minimum, double maximum, Func<string> extra = null)
            => Owned(() => ForgeSettingValue.Float(read()), value => write((float)value.AsNumber()), () => CameraAvailability() ?? extra?.Invoke(), FORGE_SETTING_TYPE.FLOAT, minimum, maximum);
        /// <summary>Creates a bounded float adapter for the selected terrain property.</summary>
        /// <param name="read">The terrain property readback.</param>
        /// <param name="write">The terrain property setter.</param>
        /// <param name="minimum">The inclusive lower bound.</param>
        /// <param name="maximum">The inclusive upper bound.</param>
        /// <returns>The owned terrain property adapter.</returns>
        private IForgeSettingAdapter TerrainNumber(Func<float> read, Action<float> write, double minimum, double maximum)
            => Owned(() => ForgeSettingValue.Float(read()), value => write((float)value.AsNumber()), TerrainAvailability, FORGE_SETTING_TYPE.FLOAT, minimum, maximum);
        /// <summary>Selects a supported adapter for the explicit camera or terrain target.</summary>
        /// <param name="key">The code-registered scene adapter key.</param>
        /// <returns>The adapter for that target property.</returns>
        private IForgeSettingAdapter Create(string key)
        {
            switch (key)
            {
                case "camera.viewDistance": return Owned(() => ForgeSettingValue.Float(_camera.farClipPlane), value => _camera.farClipPlane = (float)value.AsNumber(), CameraAvailability, FORGE_SETTING_TYPE.FLOAT, 0.1, 100000, value => value.AsNumber() <= _camera.nearClipPlane ? "View distance must exceed the camera's near clip." : null);
                case "camera.fieldOfView": return CameraNumber(() => _camera.fieldOfView, value => _camera.fieldOfView = value, 1, 179, () => _camera.orthographic ? "This camera is orthographic and does not use a perspective field of view." : null);
                case "camera.occlusionCulling": return Owned(() => ForgeSettingValue.Boolean(_camera.useOcclusionCulling), value => _camera.useOcclusionCulling = value.AsBoolean(), CameraAvailability, FORGE_SETTING_TYPE.BOOLEAN);
                case "terrain.detail": return TerrainNumber(() => _terrain.heightmapPixelError, value => _terrain.heightmapPixelError = value, 1, 200);
                case "terrain.basemapDistance": return TerrainNumber(() => _terrain.basemapDistance, value => _terrain.basemapDistance = value, 0, 20000);
                case "terrain.detailDistance": return TerrainNumber(() => _terrain.detailObjectDistance, value => _terrain.detailObjectDistance = value, 0, 1000);
                case "terrain.detailDensity": return TerrainNumber(() => _terrain.detailObjectDensity, value => _terrain.detailObjectDensity = value, 0, 1);
                case "terrain.treeDistance": return TerrainNumber(() => _terrain.treeDistance, value => _terrain.treeDistance = value, 0, 10000);
                case "terrain.treeBillboardDistance": return TerrainNumber(() => _terrain.treeBillboardDistance, value => _terrain.treeBillboardDistance = value, 5, 2000);
                case "terrain.treeMeshBudget": return Owned(() => ForgeSettingValue.Integer(_terrain.treeMaximumFullLODCount), value => _terrain.treeMaximumFullLODCount = value.AsInteger(), TerrainAvailability, FORGE_SETTING_TYPE.INTEGER, 0, 10000);
                default: throw new ArgumentException("Unsupported explicit scene adapter: " + key);
            }
        }
        /// <summary>Restores unchanged owned assignments only; a later external owner is never overwritten.</summary>
        public void Dispose()
        { if (_disposed) return; foreach (var restore in _restore) try { restore(); } catch (Exception error) { ForgeLog.Warning("Scene setting restoration failed: " + error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Settings"); } _disposed = true; _restore.Clear(); }
    }
}
