// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Actual Windows primary-display transition. The coordinator owns consent and persistence.</summary>
    public sealed class SettingsDisplayAdapter : IForgeSettingAdapter, IForgeSettingTrial
    {
        private readonly double _transitionSeconds;
        /// <summary>Uses an explicit real-time transition budget, independently of the confirmation countdown.</summary>
        /// <param name="transitionSeconds">Real-time transition deadline in seconds.</param>
        public SettingsDisplayAdapter(double transitionSeconds = 5)
        { if (transitionSeconds <= 0 || double.IsNaN(transitionSeconds) || double.IsInfinity(transitionSeconds)) throw new ArgumentOutOfRangeException(nameof(transitionSeconds)); _transitionSeconds = transitionSeconds; }
        public bool CanRestore => true;
        /// <summary>Temporarily keeps frame processing alive during focus loss so the real-time safety deadline can restore the display.</summary>
        /// <returns>The begin trial result described above.</returns>
        public IDisposable BeginTrial() => new BackgroundLease();
        /// <summary>Keeps the application running during active display trials and restores the previous setting on release.</summary>
        private sealed class BackgroundLease : IDisposable
        {
            private static int _leases;
            private static bool _previous;
            private bool _disposed;
            /// <summary>Acquires a reference-counted background execution lease and records the previous value for the first lease.</summary>
            internal BackgroundLease() { if (_leases++ == 0) _previous = Application.runInBackground; Application.runInBackground = true; }
            /// <summary>Restores the caller's prior unfocused execution policy once.</summary>
            public void Dispose() { if (_disposed) return; _disposed = true; if (--_leases == 0 && Application.runInBackground) Application.runInBackground = _previous; }
        }
        /// <summary>Reports the actual platform boundary; the Editor Game view cannot verify output transitions.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public string UnavailableReason(ForgeSettingDescriptor definition) => Application.platform == RuntimePlatform.WindowsPlayer ? null : "Display changes require a Windows player; the Editor Game view is not monitor-output evidence.";
        /// <summary>Checks dimensions, mode and supported exclusive refresh before effects.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="projected">Complete projected configuration used for validation.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected)
        {
            try
            {
                var state = Decode(value);
                if (state.mode == FullScreenMode.ExclusiveFullScreen && !Screen.resolutions.Any(resolution => resolution.width == state.width && resolution.height == state.height && resolution.refreshRateRatio.numerator == state.numerator && resolution.refreshRateRatio.denominator == state.denominator))
                    return "This exclusive display mode or refresh rate is not reported by the current monitor.";
                if (!definition.DisplayRisky) return "Display configuration must be marked display-risky.";
                return null;
            }
            catch (Exception error) { return error.Message; }
        }
        /// <summary>Display trials activate only at Apply or a previously accepted startup.</summary>
        /// <param name="timing">Explicit activation boundary.</param>
        /// <returns>The supports result described above.</returns>
        public bool Supports(FORGE_SETTING_TIMING timing) => timing == FORGE_SETTING_TIMING.AFTER_APPLY || timing == FORGE_SETTING_TIMING.RESTART;
        /// <summary>Captures actual mode, client dimensions and exclusive refresh.</summary>
        /// <returns>The observed effective owner value.</returns>
        public ForgeSettingValue Read()
        {
            var refresh = Screen.currentResolution.refreshRateRatio;
            return Encode(Screen.width, Screen.height, Screen.fullScreenMode, Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? refresh.numerator : 0, Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen ? refresh.denominator : 1);
        }
        /// <summary>Requests an end-of-frame transition and waits up to five real-time seconds for exact readback.</summary>
        /// <param name="value">Typed candidate value.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation)
        {
            cancellation.ThrowIfCancellationRequested(); var state = Decode(value);
            Screen.SetResolution(state.width, state.height, state.mode, new RefreshRate { numerator = state.numerator, denominator = state.denominator });
            double deadline = Time.realtimeSinceStartupAsDouble + _transitionSeconds;
            do
            {
                await Awaitable.NextFrameAsync(cancellation);
                cancellation.ThrowIfCancellationRequested();
                if (value.Equals(Read())) return;
            } while (Time.realtimeSinceStartupAsDouble < deadline);
            throw new InvalidOperationException("Display transition timed out or the platform substituted another mode. Inspect actual display state.");
        }
        /// <summary>Restores an observed prior state through the same transition/readback path.</summary>
        /// <param name="captured">Previously observed effective value to restore.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public Task RestoreAsync(ForgeSettingValue captured, CancellationToken cancellation) => ApplyAsync(captured, cancellation);
        /// <summary>Encodes primary-display state; refresh zero means unchanged for nonexclusive modes.</summary>
        /// <param name="width">Client width in pixels.</param>
        /// <param name="height">Client height in pixels.</param>
        /// <param name="mode">Supported Windows fullscreen mode.</param>
        /// <param name="numerator">Refresh-rate numerator; zero uses desktop timing for nonexclusive modes.</param>
        /// <param name="denominator">Nonzero refresh-rate denominator.</param>
        /// <returns>The encode result described above.</returns>
        public static ForgeSettingValue Encode(int width, int height, FullScreenMode mode, uint numerator = 0, uint denominator = 1) => ForgeSettingValue.Structured("DisplayConfiguration", string.Join(";", width.ToString(CultureInfo.InvariantCulture), height.ToString(CultureInfo.InvariantCulture), ((int)mode).ToString(CultureInfo.InvariantCulture), numerator.ToString(CultureInfo.InvariantCulture), denominator.ToString(CultureInfo.InvariantCulture)));
        /// <summary>Decodes and validates the structured display dimensions, mode and refresh rate.</summary>
        /// <param name="value">The typed display configuration payload.</param>
        /// <returns>The validated dimensions, mode and refresh-rate fields.</returns>
        internal static (int width, int height, FullScreenMode mode, uint numerator, uint denominator) Decode(ForgeSettingValue value)
        {
            if (value.Codec != "DisplayConfiguration") throw new ArgumentException("Expected DisplayConfiguration codec.");
            string[] fields = value.Text.Split(';'); if (fields.Length != 5) throw new FormatException("Display requires width, height, mode and rational refresh.");
            int width = int.Parse(fields[0], CultureInfo.InvariantCulture), height = int.Parse(fields[1], CultureInfo.InvariantCulture), mode = int.Parse(fields[2], CultureInfo.InvariantCulture);
            uint numerator = uint.Parse(fields[3], CultureInfo.InvariantCulture), denominator = uint.Parse(fields[4], CultureInfo.InvariantCulture);
            if (width < 320 || width > 32768 || height < 200 || height > 32768 || denominator == 0 || (mode != (int)FullScreenMode.Windowed && mode != (int)FullScreenMode.FullScreenWindow && mode != (int)FullScreenMode.ExclusiveFullScreen)) throw new ArgumentException("Invalid supported Windows display configuration.");
            return (width, height, (FullScreenMode)mode, numerator, denominator);
        }
    }
}
