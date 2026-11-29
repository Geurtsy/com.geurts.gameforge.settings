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
    /// <summary>Independent display definitions applied as one coherent Windows transition with shared confirmation and restoration.</summary>
    public sealed class SettingsDisplayGroup : IForgeSettingsProvider, IForgeSettingsGroup
    {
        private readonly SettingsDisplayAdapter _driver;
        private readonly Dictionary<string, SettingDefinition> _definitions;
        private readonly double _seconds;
        private Vector2Int _previousPosition;
        public string Owner { get; }
        public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
        /// <summary>Creates inert field adapters. Use one group, risky After Apply timing, and unique mode, size, refresh and optional monitor keys.</summary>
        /// <param name="definitions">Explicitly selected authored definitions.</param>
        /// <param name="transitionSeconds">Real-time transition deadline in seconds.</param>
        public SettingsDisplayGroup(IEnumerable<SettingDefinition> definitions, double transitionSeconds = 5)
        {
            _seconds = transitionSeconds; _driver = new SettingsDisplayAdapter(transitionSeconds);
            _definitions = definitions.ToDictionary(definition => definition.Id, StringComparer.Ordinal);
            var metadata = _definitions.Values.Select(definition => definition.Describe()).ToArray();
            if (metadata.Length < 3 || metadata.Select(item => item.Owner).Distinct().Count() != 1 || metadata.Select(item => item.Group).Distinct().Count() != 1 || metadata.Any(item => string.IsNullOrEmpty(item.Group) || !item.DisplayRisky || item.Timing != FORGE_SETTING_TIMING.AFTER_APPLY))
                throw new ArgumentException("Display fields require one owner, one linked group, and risky After Apply timing.");
            var keys = _definitions.Values.Select(definition => definition.Adapter).ToArray();
            if (keys.Distinct().Count() != keys.Length || !keys.Contains("display.mode") || !keys.Contains("display.refreshRate") || keys.Count(key => key == "display.resolution" || key == "display.windowSize") != 1 || keys.Any(key => key != "display.mode" && key != "display.refreshRate" && key != "display.resolution" && key != "display.windowSize" && key != "display.monitor"))
                throw new ArgumentException("Assign mode, one output/window size, refresh rate and optionally monitor exactly once.");
            Owner = metadata[0].Owner;
            Settings = Array.AsReadOnly(_definitions.Values.Select(definition => new ForgeSettingRegistration(definition.Describe(), new Member(this, definition.Adapter))).ToArray());
        }
        /// <summary>Reads one display field from the current coordinated owner state.</summary>
        /// <param name="key">The supported display adapter key.</param>
        /// <returns>The observed value for the selected display field.</returns>
        private ForgeSettingValue Field(string key)
        {
            var state = SettingsDisplayAdapter.Decode(_driver.Read());
            switch (key)
            {
                case "display.mode": return ForgeSettingValue.String(state.mode.ToString(), true);
                case "display.monitor": return ForgeSettingValue.String(Screen.mainWindowDisplayInfo.name, true);
                case "display.refreshRate": return ForgeSettingValue.Structured("RefreshRate", state.numerator + ";" + state.denominator);
                default: return ForgeSettingValue.Structured("DisplaySize", state.width + ";" + state.height);
            }
        }
        /// <summary>Maps a complete proposal from setting identities to display adapter keys.</summary>
        /// <param name="proposal">The current proposed values, keyed by setting identity.</param>
        /// <returns>The display fields keyed by their adapter names.</returns>
        private Dictionary<string, ForgeSettingValue> Keys(IReadOnlyDictionary<string, ForgeSettingValue> proposal)
        { return _definitions.ToDictionary(pair => pair.Value.Adapter, pair => proposal.TryGetValue(pair.Key, out var value) ? value : throw new ArgumentException("The complete display group is required: " + pair.Key), StringComparer.Ordinal); }
        /// <summary>Combines the linked display fields into a validated display configuration.</summary>
        /// <param name="values">The display values keyed by adapter name.</param>
        /// <returns>The encoded configuration passed to the display driver.</returns>
        private static ForgeSettingValue Configuration(Dictionary<string, ForgeSettingValue> values)
        {
            string[] size = (values.TryGetValue("display.resolution", out var resolution) ? resolution : values["display.windowSize"]).Text.Split(';');
            string[] refresh = values["display.refreshRate"].Text.Split(';');
            if (size.Length != 2 || refresh.Length != 2) throw new ArgumentException("Size and refresh require two numeric components.");
            if (!Enum.TryParse(values["display.mode"].Text, out FullScreenMode mode)) throw new ArgumentException("Choose a supported Windows display mode.");
            uint numerator = uint.Parse(refresh[0], CultureInfo.InvariantCulture), denominator = uint.Parse(refresh[1], CultureInfo.InvariantCulture);
            if (mode != FullScreenMode.ExclusiveFullScreen && (numerator != 0 || denominator != 1)) throw new ArgumentException("Windowed and borderless modes use the desktop refresh rate. Stage refresh 0/1 with that mode.");
            var result = SettingsDisplayAdapter.Encode(int.Parse(size[0], CultureInfo.InvariantCulture), int.Parse(size[1], CultureInfo.InvariantCulture), mode, numerator, denominator);
            SettingsDisplayAdapter.Decode(result); return result;
        }
        /// <summary>Validates the complete display proposal and checks that a requested monitor can be identified.</summary>
        /// <param name="definition">The definition requesting group preflight.</param>
        /// <param name="proposal">The complete proposed values.</param>
        /// <returns>A validation reason or null when the transition can proceed.</returns>
        private string Validate(ForgeSettingDescriptor definition, IReadOnlyDictionary<string, ForgeSettingValue> proposal)
        {
            try
            {
                var values = Keys(proposal); var configuration = Configuration(values);
                if (values.TryGetValue("display.monitor", out var monitor))
                {
                    var displays = new List<DisplayInfo>(); Screen.GetDisplayLayout(displays);
                    if (displays.Count(display => display.name == monitor.Text) != 1) return "The selected monitor is absent or its name is ambiguous. Choose a currently identifiable monitor.";
                    if (monitor.Text != Screen.mainWindowDisplayInfo.name) return null;
                }
                // Exclusive modes on another monitor are rechecked after moving, before requesting resolution.
                return _driver.Preflight(definition, configuration, proposal);
            }
            catch (Exception error) { return error.Message; }
        }
        /// <summary>Applies all display fields in one transition; monitor changes are awaited before resolution changes.</summary>
        /// <param name="values">Complete typed candidate values keyed by stable setting identity.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task ApplyAsync(IReadOnlyDictionary<string, ForgeSettingValue> values, CancellationToken cancellation)
        { _previousPosition = Screen.mainWindowPosition; await Transition(values, cancellation, false); }
        /// <summary>Restores the complete observed display group, including the previous window position.</summary>
        /// <param name="values">Complete typed candidate values keyed by stable setting identity.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task RestoreAsync(IReadOnlyDictionary<string, ForgeSettingValue> values, CancellationToken cancellation)
        {
            try { await Transition(values, cancellation, true); }
            catch (Exception error) when (!(error is OperationCanceledException) && !cancellation.IsCancellationRequested)
            {
                var current = Screen.mainWindowDisplayInfo;
                if (current.width < 320 || current.height < 200) throw new InvalidOperationException("Previous display is unreachable and no supported current monitor is reported.", error);
                var fallback = SettingsDisplayAdapter.Encode(Math.Min(1280, current.width), Math.Min(720, current.height), FullScreenMode.Windowed);
                string invalid = _driver.Preflight(Settings[0].Definition, fallback, values);
                if (invalid != null) throw new InvalidOperationException("No validated conservative display fallback: " + invalid, error);
                await _driver.ApplyAsync(fallback, cancellation);
                throw new InvalidOperationException("The previous display could not be restored. A verified conservative window is active on the current monitor; saved desired values are unchanged. " + error.Message, error);
            }
        }
        /// <summary>Moves to the requested monitor before applying its validated display configuration.</summary>
        /// <param name="proposal">The complete target display values.</param>
        /// <param name="cancellation">The caller's cancellation token.</param>
        /// <param name="restoring">Whether to restore the previous window position.</param>
        private async Task Transition(IReadOnlyDictionary<string, ForgeSettingValue> proposal, CancellationToken cancellation, bool restoring)
        {
            using (var lease = _driver.BeginTrial())
            {
            var values = Keys(proposal); var configuration = Configuration(values); cancellation.ThrowIfCancellationRequested();
            if (values.TryGetValue("display.monitor", out var monitor) && Screen.mainWindowDisplayInfo.name != monitor.Text)
            {
                var displays = new List<DisplayInfo>(); Screen.GetDisplayLayout(displays);
                var matches = displays.Where(display => display.name == monitor.Text).ToArray();
                if (matches.Length != 1) throw new InvalidOperationException("The target monitor is absent or ambiguous.");
                var target = matches[0]; var operation = Screen.MoveMainWindowTo(target, restoring ? _previousPosition : Vector2Int.zero);
                double deadline = Time.realtimeSinceStartupAsDouble + _seconds;
                while (!operation.isDone && Time.realtimeSinceStartupAsDouble < deadline) await Awaitable.NextFrameAsync();
                if (!operation.isDone) { while (!operation.isDone) await Awaitable.NextFrameAsync(); throw new TimeoutException("Monitor transition completed after its deadline; restoration is required."); }
                cancellation.ThrowIfCancellationRequested();
            }
            string error = _driver.Preflight(Settings[0].Definition, configuration, proposal); if (error != null) throw new InvalidOperationException(error);
            await _driver.ApplyAsync(configuration, cancellation);
            }
        }
        /// <summary>Exposes one display field through the common adapter while the group owns transitions.</summary>
        private sealed class Member : IForgeSettingAdapter, IForgeSettingGroupMember, IForgeSettingTrial
        {
            private readonly SettingsDisplayGroup _owner;
            private readonly string _key;
            /// <summary>Associates the field adapter with its display group and key.</summary>
            /// <param name="owner">The group coordinating the complete display state.</param>
            /// <param name="key">The display field's adapter key.</param>
            internal Member(SettingsDisplayGroup owner, string key) { _owner = owner; _key = key; }
            public IForgeSettingsGroup Coordinator => _owner;
            public bool CanRestore => true;
            /// <summary>Checks current availability through the display driver.</summary>
            /// <param name="definition">The field whose availability is requested.</param>
            /// <returns>The current unavailability reason, when present.</returns>
            public string UnavailableReason(ForgeSettingDescriptor definition) => _owner._driver.UnavailableReason(definition);
            /// <summary>Validates the proposed display configuration through the group coordinator.</summary>
            /// <param name="definition">The field requesting validation.</param>
            /// <param name="value">The proposed field value.</param>
            /// <param name="projected">All current proposed values.</param>
            /// <returns>A rejection reason or null for an accepted proposal.</returns>
            public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => _owner.Validate(definition, projected);
            /// <summary>Reports whether the display group can use the requested activation phase.</summary>
            /// <param name="timing">The phase being checked.</param>
            /// <returns>Whether the group supports that phase.</returns>
            public bool Supports(FORGE_SETTING_TIMING timing) => timing == FORGE_SETTING_TIMING.AFTER_APPLY;
            /// <summary>Reads the current value of this display field.</summary>
            /// <returns>The value observed through the coordinator.</returns>
            public ForgeSettingValue Read() => _owner.Field(_key);
            /// <summary>Keeps the application active during its coordinated display trial.</summary>
            /// <returns>The owned trial lease.</returns>
            public IDisposable BeginTrial() => _owner._driver.BeginTrial();
            /// <summary>Rejects an independent display write so the coordinator can apply the complete group.</summary>
            /// <param name="value">The requested field value.</param>
            /// <param name="cancellation">The caller's cancellation token.</param>
            public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation) => throw new InvalidOperationException("Display fields require their group coordinator.");
            /// <summary>Rejects an independent display restore so the coordinator can restore the complete group.</summary>
            /// <param name="value">The previous field value.</param>
            /// <param name="cancellation">The caller's cancellation token.</param>
            public Task RestoreAsync(ForgeSettingValue value, CancellationToken cancellation) => throw new InvalidOperationException("Display fields require their group coordinator.");
        }
    }
}
