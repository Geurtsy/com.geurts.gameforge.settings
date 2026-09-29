// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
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
        public SettingsValueAdapter(Func<ForgeSettingValue> read, Action<ForgeSettingValue> apply, bool canRestore = true, Func<string> availability = null,
            Func<ForgeSettingDescriptor, ForgeSettingValue, IReadOnlyDictionary<string, ForgeSettingValue>, string> validate = null, params FORGE_SETTING_TIMING[] timings)
        { _read = read ?? throw new ArgumentNullException(nameof(read)); _apply = apply ?? throw new ArgumentNullException(nameof(apply)); CanRestore = canRestore; _availability = availability; _validate = validate; _timings = new HashSet<FORGE_SETTING_TIMING>(timings.Length == 0 ? new[] { FORGE_SETTING_TIMING.AFTER_APPLY, FORGE_SETTING_TIMING.RESTART } : timings); }
        /// <summary>Reports the owner's current concrete capability.</summary>
        public string UnavailableReason(ForgeSettingDescriptor definition) => _availability?.Invoke();
        /// <summary>Validates without changing game state.</summary>
        public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => definition.Validate(value) ?? _validate?.Invoke(definition, value, projected);
        /// <summary>Reports explicitly supported boundaries.</summary>
        public bool Supports(FORGE_SETTING_TIMING timing) => _timings.Contains(timing);
        /// <summary>Reads actual owner state.</summary>
        public ForgeSettingValue Read() => _read();
        /// <summary>Applies through the owner after cancellation is checked.</summary>
        public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation) { cancellation.ThrowIfCancellationRequested(); _apply(value); return Task.CompletedTask; }
        /// <summary>Restores a captured owner value when supported.</summary>
        public Task RestoreAsync(ForgeSettingValue captured, CancellationToken cancellation) { if (!CanRestore) throw new InvalidOperationException("This owner cannot verify restoration."); return ApplyAsync(captured, cancellation); }
    }
    /// <summary>Explicit provider snapshot for built-in or game-owned adapters.</summary>
    public sealed class SettingsProvider : IForgeSettingsProvider
    {
        public string Owner { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
        /// <summary>Creates an inert defensive registration snapshot.</summary>
        public SettingsProvider(string owner, IEnumerable<ForgeSettingRegistration> settings) { Owner = owner; Settings = Array.AsReadOnly(settings.ToArray()); }
    }
    /// <summary>Verified engine property mappings. Authored defaults are supplied by definitions, never captured implicitly.</summary>
    public static class SettingsAdapters
    {
        /// <summary>Returns immutable built-in codec requirements without reading or changing engine state.</summary>
        public static string ExpectedCodec(string key)
        {
            switch (key)
            {
                case "performance.foregroundFrameRateLimit": case "performance.verticalSync": case "performance.textureStreamingConcurrency":
                case "performance.asynchronousUploadBudget": case "performance.asynchronousUploadBuffer": case "graphics.maximumLevelOfDetail":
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
                case "performance.verticalSync": return Integer(() => QualitySettings.vSyncCount, value => QualitySettings.vSyncCount = value);
                case "performance.runInBackground": return Boolean(() => Application.runInBackground, value => Application.runInBackground = value);
                case "performance.textureStreaming": return Boolean(() => QualitySettings.streamingMipmapsActive, value => QualitySettings.streamingMipmapsActive = value);
                case "performance.textureMemoryBudget": return Float(() => QualitySettings.streamingMipmapsMemoryBudget, value => QualitySettings.streamingMipmapsMemoryBudget = value);
                case "performance.textureStreamingConcurrency": return Integer(() => QualitySettings.streamingMipmapsMaxFileIORequests, value => QualitySettings.streamingMipmapsMaxFileIORequests = value);
                case "performance.asynchronousUploadBudget": return Integer(() => QualitySettings.asyncUploadTimeSlice, value => QualitySettings.asyncUploadTimeSlice = value);
                case "performance.asynchronousUploadBuffer": return Integer(() => QualitySettings.asyncUploadBufferSize, value => QualitySettings.asyncUploadBufferSize = value);
                case "graphics.levelOfDetailBias": return Float(() => QualitySettings.lodBias, value => QualitySettings.lodBias = value);
                case "graphics.maximumLevelOfDetail": return Integer(() => QualitySettings.maximumLODLevel, value => QualitySettings.maximumLODLevel = value);
                case "graphics.textureQuality": return Integer(() => QualitySettings.globalTextureMipmapLimit, value => QualitySettings.globalTextureMipmapLimit = value);
                case "graphics.anisotropicFiltering": return Integer(() => (int)QualitySettings.anisotropicFiltering, value => QualitySettings.anisotropicFiltering = (AnisotropicFiltering)value);
                case "display.configuration": return new SettingsDisplayAdapter();
                case "display.highDynamicRange": return new SettingsHdrAdapter();
                default: return null;
            }
        }
        private static IForgeSettingAdapter Integer(Func<int> read, Action<int> apply) => new SettingsValueAdapter(() => ForgeSettingValue.Integer(read()), value => apply(value.AsInteger()));
        private static IForgeSettingAdapter Float(Func<float> read, Action<float> apply) => new SettingsValueAdapter(() => ForgeSettingValue.Float(read()), value => apply((float)value.AsNumber()));
        private static IForgeSettingAdapter Boolean(Func<bool> read, Action<bool> apply) => new SettingsValueAdapter(() => ForgeSettingValue.Boolean(read()), value => apply(value.AsBoolean()));
    }
}
