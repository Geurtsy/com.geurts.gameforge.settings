// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicit runtime action adoption for a game-owned PlayerInput. UI and emergency navigation maps stay outside this provider.</summary>
    public sealed class SettingsInputConnection : SettingsProviderSource
    {
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Required, Tooltip("Stable owner identity for action and binding GUIDs.")]
        private string _owner = "game.controls";
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Required, Tooltip("The explicit gameplay PlayerInput owner that adopts the private runtime clone.")]
        private PlayerInput _player = default;
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Required, Tooltip("Authored action source. Never modified by player rebinding.")]
        private InputActionAsset _source = default;
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Gameplay maps eligible for rebinding. Do not include the separate UI/emergency navigation maps.")]
        private string[] _gameplayMaps = Array.Empty<string>();
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), Tooltip("Maps that the game may enable simultaneously. Cross-map duplicate detection uses these plus currently enabled maps.")]
        private string[] _simultaneousMaps = Array.Empty<string>();
        [SerializeField, ForgeSection("Authoring source"), BoxGroup("Authoring source/Values", false), MinValue(1), Tooltip("Real-time capture deadline; Escape always cancels capture.")]
        private double _captureSeconds = 10;
        /// <summary>Creates an inert provider. The selected PlayerInput adopts its private clone only during accepted application.</summary>
        /// <returns>An inert provider whose registration does not apply effects.</returns>
        public override IForgeSettingsProvider CreateProvider()
        {
            if (!_player || !_source || _gameplayMaps.Length == 0) throw new InvalidOperationException("Assign PlayerInput, an action source and explicit gameplay maps.");
            return new Adoption(_owner, _player, _source, _gameplayMaps, _captureSeconds, _simultaneousMaps);
        }
        /// <summary>Owns an adopted PlayerInput runtime clone and its original action and map restoration.</summary>
        private sealed class Adoption : IForgeSettingsProvider, ISettingsConflictCollection, IDisposable
        {
            private readonly PlayerInput _player;
            private readonly InputActionAsset _previous;
            private readonly string _previousMap;
            private readonly SettingsInputProvider _provider;
            private bool _disposed;
            public string Owner => _provider.Owner;
            public IReadOnlyList<ForgeSettingRegistration> Settings { get; }
            System.Collections.Generic.IReadOnlyList<string> ISettingsRule.Settings => ((ISettingsRule)_provider).Settings;
            /// <summary>Builds an inert input provider and wraps its registrations before adoption.</summary>
            /// <param name="owner">The stable settings provider identity.</param>
            /// <param name="player">The explicitly selected PlayerInput.</param>
            /// <param name="source">The authored action asset to clone.</param>
            /// <param name="maps">The gameplay maps participating in capture suspension.</param>
            /// <param name="seconds">The maximum capture duration.</param>
            /// <param name="simultaneousMaps">The maps allowed to be active together.</param>
            internal Adoption(string owner, PlayerInput player, InputActionAsset source, string[] maps, double seconds, string[] simultaneousMaps)
            {
                _player = player; _previous = player.actions; _previousMap = player.currentActionMap?.name;
                _provider = new SettingsInputProvider(owner, source, maps, seconds, simultaneousMaps);
                Settings = Array.AsReadOnly(_provider.Settings.Select(setting => new ForgeSettingRegistration(setting.Definition, new Adapter(this, setting.Adapter))).ToArray());
            }
            /// <summary>Assigns the private action clone at the explicit apply boundary and restores the active map.</summary>
            private void Adopt()
            {
                if (_player.actions == _provider.RuntimeActions) return;
                if (_player.actions != _previous) throw new InvalidOperationException("Another owner changed PlayerInput actions.");
                _player.actions = _provider.RuntimeActions;
                if (_player.actions != _provider.RuntimeActions) throw new InvalidOperationException("PlayerInput substituted another action instance; explicit owner integration is required.");
                if (_previousMap != null && _player.actions.FindActionMap(_previousMap) != null) _player.SwitchCurrentActionMap(_previousMap);
            }
            /// <summary>Routes a setting adapter through this connection's adoption and ownership checks.</summary>
            private sealed class Adapter : IForgeSettingAdapter, IForgeSettingCapture, ISettingsDraftCapture
            {
                private readonly Adoption _owner;
                private readonly IForgeSettingAdapter _adapter;
                /// <summary>Binds one wrapped adapter to its explicit PlayerInput owner.</summary>
                /// <param name="owner">The connection owning the player and action sets.</param>
                /// <param name="adapter">The setting adapter operating on the private clone.</param>
                internal Adapter(Adoption owner, IForgeSettingAdapter adapter) { _owner = owner; _adapter = adapter; }
                public bool CanRestore => _adapter.CanRestore;
                /// <summary>Checks that ownership of the selected player's action source is still valid.</summary>
                /// <param name="definition">The setting whose owner is being checked.</param>
                /// <returns>The current unavailability reason, when present.</returns>
                public string UnavailableReason(ForgeSettingDescriptor definition) => !_owner._player || (_owner._player.actions != _owner._previous && _owner._player.actions != _owner._provider.RuntimeActions) ? "The explicit PlayerInput owner changed or stopped." : _adapter.UnavailableReason(definition);
                /// <summary>Delegates proposal validation to the owned cloned-action adapter.</summary>
                /// <param name="definition">The registered setting metadata.</param>
                /// <param name="value">The proposed candidate value.</param>
                /// <param name="projected">The complete pending configuration.</param>
                /// <returns>A rejection reason or null when the proposal is supported.</returns>
                public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => _adapter.Preflight(definition, value, projected);
                /// <summary>Reports the activation timings supported by the wrapped adapter.</summary>
                /// <param name="timing">The activation boundary to check.</param>
                /// <returns>Whether the adapter supports the boundary.</returns>
                public bool Supports(FORGE_SETTING_TIMING timing) => _adapter.Supports(timing);
                /// <summary>Reads the selected action's effective binding from the current owner before or after adoption.</summary>
                /// <returns>The observed binding value, or null if its target is unavailable.</returns>
                public ForgeSettingValue Read()
                {
                    var baseline = _adapter.Read();
                    if (_owner._player.actions == _owner._provider.RuntimeActions) return baseline;
                    if (baseline.Codec == "InputBindingList") return baseline;
                    var parts = baseline.Text.Split('|'); var action = _owner._player.actions?.FindAction(parts[0]);
                    if (action == null) return null; var binding = action.bindings.FirstOrDefault(item => item.id == Guid.Parse(parts[1]));
                    return binding.id == Guid.Empty ? null : SettingsInputProvider.Encode(action.id, binding.id, binding.effectivePath, binding.effectiveProcessors, binding.effectiveInteractions);
                }
                /// <summary>Adopts the exact action clone before applying the requested binding value.</summary>
                /// <param name="value">The requested binding value.</param>
                /// <param name="cancellation">The caller's cancellation token.</param>
                /// <returns>The adapter task for applying the value.</returns>
                public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation) { cancellation.ThrowIfCancellationRequested(); _owner.Adopt(); return _adapter.ApplyAsync(value, cancellation); }
                /// <summary>Restores a previously captured binding through the same adoption path.</summary>
                /// <param name="value">The captured value to restore.</param>
                /// <param name="cancellation">The caller's cancellation token.</param>
                /// <returns>The adapter task for restoring the value.</returns>
                public Task RestoreAsync(ForgeSettingValue value, CancellationToken cancellation) => ApplyAsync(value, cancellation);
                /// <summary>Captures an input binding through the wrapped input owner.</summary>
                /// <param name="cancellation">The caller's cancellation token.</param>
                /// <returns>The task yielding the captured setting value.</returns>
                public Task<ForgeSettingValue> CaptureAsync(CancellationToken cancellation) => ((IForgeSettingCapture)_adapter).CaptureAsync(cancellation);
                /// <summary>Preserves earlier pending additions while capturing another alternate control.</summary>
                public Task<ForgeSettingValue> CaptureAsync(ForgeSettingValue current, CancellationToken cancellation) => _adapter is ISettingsDraftCapture draft ? draft.CaptureAsync(current, cancellation) : CaptureAsync(cancellation);
            }
            /// <summary>Reports the first binding conflict for the selected input provider.</summary>
            /// <param name="values">The complete proposed input configuration.</param>
            /// <returns>The first conflict or null when the proposal has none.</returns>
            public ForgeSettingsConflict Validate(System.Collections.Generic.IReadOnlyDictionary<string, ForgeSettingValue> values) => _provider.Validate(values);
            /// <summary>Reports all binding collisions from the explicit input owner.</summary>
            public IReadOnlyList<ForgeSettingsConflict> ValidateAll(IReadOnlyDictionary<string, ForgeSettingValue> values) => _provider.ValidateAll(values);
            /// <summary>Restores the original PlayerInput actions when this clone still owns the player and releases the clone.</summary>
            public void Dispose()
            {
                if (_disposed) return; _disposed = true;
                if (_player && _player.actions == _provider.RuntimeActions)
                { _player.actions = _previous; if (_previousMap != null && _previous != null && _previous.FindActionMap(_previousMap) != null) _player.SwitchCurrentActionMap(_previousMap); }
                _provider.Dispose();
            }
        }
    }
}
