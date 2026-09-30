// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Optional real Windows HDR output transition. Availability is determined from the running player and display.</summary>
    public sealed class SettingsHdrAdapter : IForgeSettingAdapter, IForgeSettingTrial
    {
        private readonly double _seconds;
        /// <summary>Creates an inert adapter with an unscaled output transition deadline.</summary>
        /// <param name="seconds">Real-time duration in seconds.</param>
        public SettingsHdrAdapter(double seconds = 5) { _seconds = seconds; }
        public bool CanRestore => true;
        /// <summary>Uses the same temporary background policy as ordinary display trials.</summary>
        /// <returns>The begin trial result described above.</returns>
        public IDisposable BeginTrial() => new SettingsDisplayAdapter(_seconds).BeginTrial();
        /// <summary>Requires real player HDR capability; the Editor cannot certify output.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public string UnavailableReason(ForgeSettingDescriptor definition) => Application.platform != RuntimePlatform.WindowsPlayer ? "HDR output requires a Windows player." : HDROutputSettings.main == null || !HDROutputSettings.main.available ? "This build, operating system or active display does not report HDR output support." : null;
        /// <summary>Checks typed risky metadata before requesting an output transition.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="projected">Complete projected configuration used for validation.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => value.Type != FORGE_SETTING_TYPE.BOOLEAN || !definition.DisplayRisky ? "HDR output requires a Boolean display-risky definition." : null;
        /// <summary>HDR trials activate only after Apply, including accepted startup activation.</summary>
        /// <param name="timing">Explicit activation boundary.</param>
        /// <returns>The supports result described above.</returns>
        public bool Supports(FORGE_SETTING_TIMING timing) => timing == FORGE_SETTING_TIMING.AFTER_APPLY;
        /// <summary>Reads the actual output state, never the requested value.</summary>
        /// <returns>The observed effective owner value.</returns>
        public ForgeSettingValue Read() => HDROutputSettings.main == null ? null : ForgeSettingValue.Boolean(HDROutputSettings.main.active);
        /// <summary>Waits for the asynchronous HDR request to finish before allowing restoration.</summary>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested();
            using (BeginTrial())
            {
                HDROutputSettings.main.RequestHDRModeChange(value.AsBoolean()); double deadline = Time.realtimeSinceStartupAsDouble + _seconds;
                do { await Awaitable.NextFrameAsync(); } while (HDROutputSettings.main.HDRModeChangeRequested);
                cancellation.ThrowIfCancellationRequested();
                if (Time.realtimeSinceStartupAsDouble > deadline || !value.Equals(Read())) throw new InvalidOperationException("HDR output did not reach the requested state within its transition deadline.");
            }
        }
        /// <summary>Restores captured HDR output through the same verified path.</summary>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public Task RestoreAsync(ForgeSettingValue value, CancellationToken cancellation) => ApplyAsync(value, cancellation);
    }
}
