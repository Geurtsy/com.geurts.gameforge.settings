// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Reusable synchronous owner adapter with actual readback and optional restoration.</summary>
    public sealed class SettingsValueAdapter : IForgeSettingAdapter
    {
        private readonly Func<ForgeSettingValue> _read;
        private readonly Action<ForgeSettingValue> _apply;
        private readonly Func<string> _availability;
        private readonly Func<ForgeSettingDescriptor, ForgeSettingValue, IReadOnlyDictionary<string, ForgeSettingValue>, string> _validate;
        private readonly HashSet<FORGE_SETTING_TIMING> _timings;
        public bool CanRestore { get; }
        /// <summary>Connects real owner methods; no delegate executes during construction.</summary>
        /// <param name="read">Callback that reads actual owner state.</param>
        /// <param name="apply">Callback that changes actual owner state.</param>
        /// <param name="canRestore">Whether captured owner state can be restored.</param>
        /// <param name="availability">Callback returning a concrete unavailable reason or null.</param>
        /// <param name="validate">Document validator invoked before promotion.</param>
        /// <param name="timings">Activation boundaries the owner can fulfill.</param>
        public SettingsValueAdapter(Func<ForgeSettingValue> read, Action<ForgeSettingValue> apply, bool canRestore = true, Func<string> availability = null,
            Func<ForgeSettingDescriptor, ForgeSettingValue, IReadOnlyDictionary<string, ForgeSettingValue>, string> validate = null, params FORGE_SETTING_TIMING[] timings)
        { _read = read ?? throw new ArgumentNullException(nameof(read)); _apply = apply ?? throw new ArgumentNullException(nameof(apply)); CanRestore = canRestore; _availability = availability; _validate = validate; _timings = new HashSet<FORGE_SETTING_TIMING>(timings.Length == 0 ? new[] { FORGE_SETTING_TIMING.AFTER_APPLY, FORGE_SETTING_TIMING.RESTART } : timings); }
        /// <summary>Reports the owner's current concrete capability.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public string UnavailableReason(ForgeSettingDescriptor definition) => _availability?.Invoke();
        /// <summary>Validates without changing game state.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="projected">Complete projected configuration used for validation.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => definition.Validate(value) ?? _validate?.Invoke(definition, value, projected);
        /// <summary>Reports explicitly supported boundaries.</summary>
        /// <param name="timing">Explicit activation boundary.</param>
        /// <returns>The supports result described above.</returns>
        public bool Supports(FORGE_SETTING_TIMING timing) => _timings.Contains(timing);
        /// <summary>Reads actual owner state.</summary>
        /// <returns>The observed effective owner value.</returns>
        public ForgeSettingValue Read() => _read();
        /// <summary>Applies through the owner after cancellation is checked.</summary>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation) { cancellation.ThrowIfCancellationRequested(); _apply(value); return Task.CompletedTask; }
        /// <summary>Restores a captured owner value when supported.</summary>
        /// <param name="captured">Previously observed effective value to restore.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public Task RestoreAsync(ForgeSettingValue captured, CancellationToken cancellation) { if (!CanRestore) throw new InvalidOperationException("This owner cannot verify restoration."); return ApplyAsync(captured, cancellation); }
    }
    /// <summary>Explicit provider snapshot for built-in or game-owned adapters.</summary>
    public sealed class SettingsProvider : IForgeSettingsProvider
    {
        public string Owner { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
        /// <summary>Creates an inert defensive registration snapshot.</summary>
        /// <param name="owner">Provider identity responsible for this value.</param>
        /// <param name="settings">Explicit setting registrations owned by the provider.</param>
        public SettingsProvider(string owner, IEnumerable<ForgeSettingRegistration> settings) { Owner = owner; Settings = Array.AsReadOnly(settings.ToArray()); }
    }
    /// <summary>Verified engine property mappings. Authored defaults are supplied by definitions, never captured implicitly.</summary>
    public static class SettingsAdapters
    {
        /// <summary>Returns immutable built-in codec requirements without reading or changing engine state.</summary>
        /// <param name="key">Stable code-registered adapter key.</param>
        /// <returns>The expected codec result described above.</returns>
        public static string ExpectedCodec(string key)
        {
            switch (key)
            {
                case "performance.foregroundFrameRateLimit": case "performance.verticalSync": case "performance.textureStreamingConcurrency":
                case "performance.asynchronousUploadBudget": case "performance.asynchronousUploadBuffer": case "graphics.maximumLevelOfDetail":
                case "performance.renderQueueDepth":
                case "graphics.textureQuality": case "graphics.anisotropicFiltering": return "Integer";
                case "performance.textureMemoryBudget": case "graphics.levelOfDetailBias": return "Float";
                case "performance.runInBackground": case "performance.textureStreaming": return "Boolean";
                case "display.configuration": return "DisplayConfiguration";
                case "display.highDynamicRange": return "Boolean";
                case "display.mode": case "display.monitor": return "Choice";
                case "display.resolution": case "display.windowSize": return "DisplaySize";
                case "display.refreshRate": return "RefreshRate";
                default: return null;
            }
        }
        /// <summary>Creates an adapter for an explicit registered engine key, or null for an owner-specific extension.</summary>
        /// <param name="key">Stable code-registered adapter key.</param>
        /// <returns>The create result described above.</returns>
        public static IForgeSettingAdapter Create(string key)
        {
            switch (key)
            {
                case "performance.foregroundFrameRateLimit": return new SettingsValueAdapter(() => ForgeSettingValue.Integer(Application.targetFrameRate), value => Application.targetFrameRate = value.AsInteger(),
                    validate: (definition, value, projected) =>
                    {
                        int sync = projected.TryGetValue("geurts.performance.verticalSync", out var proposed) ? proposed.AsInteger() : QualitySettings.vSyncCount;
                        if (value.AsInteger() != -1 && value.AsInteger() < 1) return "Use -1 for unlimited or a positive frame rate.";
                        return sync > 0 && value.AsInteger() != -1 ? "Vertical sync overrides the frame-rate cap. Edit either setting before Apply." : null;
                    });
                case "performance.verticalSync": return Integer(() => QualitySettings.vSyncCount, value => QualitySettings.vSyncCount = value, 0, 4);
                case "performance.runInBackground": return Boolean(() => Application.runInBackground, value => Application.runInBackground = value);
                case "performance.renderQueueDepth": return new SettingsValueAdapter(() => ForgeSettingValue.Integer(QualitySettings.maxQueuedFrames), value => QualitySettings.maxQueuedFrames = value.AsInteger(),
                    availability: () => SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Direct3D11 ? null : "Queued-frame control requires the Direct3D 11 rendering backend.",
                    validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.INTEGER || value.AsInteger() < -1 || value.AsInteger() > 4 ? "Use -1 for the driver default or a queued-frame limit from 0 through 4." : null);
                case "performance.textureStreaming": return Boolean(() => QualitySettings.streamingMipmapsActive, value => QualitySettings.streamingMipmapsActive = value);
                case "performance.textureMemoryBudget": return Float(() => QualitySettings.streamingMipmapsMemoryBudget, value => QualitySettings.streamingMipmapsMemoryBudget = value, 1, float.MaxValue);
                case "performance.textureStreamingConcurrency": return Integer(() => QualitySettings.streamingMipmapsMaxFileIORequests, value => QualitySettings.streamingMipmapsMaxFileIORequests = value, 1, 1024);
                case "performance.asynchronousUploadBudget": return Integer(() => QualitySettings.asyncUploadTimeSlice, value => QualitySettings.asyncUploadTimeSlice = value, 1, 33);
                case "performance.asynchronousUploadBuffer": return Integer(() => QualitySettings.asyncUploadBufferSize, value => QualitySettings.asyncUploadBufferSize = value, 2, 2047);
                case "graphics.levelOfDetailBias": return Float(() => QualitySettings.lodBias, value => QualitySettings.lodBias = value, 0.01, 100);
                case "graphics.maximumLevelOfDetail": return Integer(() => QualitySettings.maximumLODLevel, value => QualitySettings.maximumLODLevel = value, 0, 7);
                case "graphics.textureQuality": return Integer(() => QualitySettings.globalTextureMipmapLimit, value => QualitySettings.globalTextureMipmapLimit = value, 0, 14);
                case "graphics.anisotropicFiltering": return Integer(() => (int)QualitySettings.anisotropicFiltering, value => QualitySettings.anisotropicFiltering = (AnisotropicFiltering)value, 0, 2);
                case "display.configuration": return new SettingsDisplayAdapter();
                case "display.highDynamicRange": return new SettingsHdrAdapter();
                default: return null;
            }
        }
        /// <summary>Creates an owner adapter for a bounded integer property.</summary>
        /// <param name="read">The owner readback callback.</param>
        /// <param name="apply">The owner setter.</param>
        /// <param name="minimum">The inclusive lower bound.</param>
        /// <param name="maximum">The inclusive upper bound.</param>
        /// <returns>An adapter for the selected integer property.</returns>
        private static IForgeSettingAdapter Integer(Func<int> read, Action<int> apply, int minimum, int maximum) => new SettingsValueAdapter(() => ForgeSettingValue.Integer(read()), value => apply(value.AsInteger()), validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.INTEGER || value.AsInteger() < minimum || value.AsInteger() > maximum ? "Choose an integer from " + minimum + " through " + maximum + "." : null);
        /// <summary>Creates an owner adapter for a bounded finite float property.</summary>
        /// <param name="read">The owner readback callback.</param>
        /// <param name="apply">The owner setter.</param>
        /// <param name="minimum">The inclusive lower bound.</param>
        /// <param name="maximum">The inclusive upper bound.</param>
        /// <returns>An adapter for the selected float property.</returns>
        private static IForgeSettingAdapter Float(Func<float> read, Action<float> apply, double minimum, double maximum) => new SettingsValueAdapter(() => ForgeSettingValue.Float(read()), value => apply((float)value.AsNumber()), validate: (definition, value, projected) => value.Type != FORGE_SETTING_TYPE.FLOAT || value.AsNumber() < minimum || value.AsNumber() > maximum ? "Choose a float from " + minimum + " through " + maximum + "." : null);
        /// <summary>Creates an owner adapter for a Boolean property.</summary>
        /// <param name="read">The owner readback callback.</param>
        /// <param name="apply">The owner setter.</param>
        /// <returns>An adapter for the selected Boolean property.</returns>
        private static IForgeSettingAdapter Boolean(Func<bool> read, Action<bool> apply) => new SettingsValueAdapter(() => ForgeSettingValue.Boolean(read()), value => apply(value.AsBoolean()));
    }
}
