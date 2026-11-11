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
            internal Adoption(string owner, PlayerInput player, InputActionAsset source, string[] maps, double seconds, string[] simultaneousMaps)
            {
                _player = player; _previous = player.actions; _previousMap = player.currentActionMap?.name;
                _provider = new SettingsInputProvider(owner, source, maps, seconds, simultaneousMaps);
                Settings = Array.AsReadOnly(_provider.Settings.Select(setting => new ForgeSettingRegistration(setting.Definition, new Adapter(this, setting.Adapter))).ToArray());
            }
            private void Adopt()
            {
                if (_player.actions == _provider.RuntimeActions) return;
                if (_player.actions != _previous) throw new InvalidOperationException("Another owner changed PlayerInput actions.");
                _player.actions = _provider.RuntimeActions;
                if (_player.actions != _provider.RuntimeActions) throw new InvalidOperationException("PlayerInput substituted another action instance; explicit owner integration is required.");
                if (_previousMap != null && _player.actions.FindActionMap(_previousMap) != null) _player.SwitchCurrentActionMap(_previousMap);
            }
            private sealed class Adapter : IForgeSettingAdapter, IForgeSettingCapture, ISettingsDraftCapture
            {
                private readonly Adoption _owner;
                private readonly IForgeSettingAdapter _adapter;
                internal Adapter(Adoption owner, IForgeSettingAdapter adapter) { _owner = owner; _adapter = adapter; }
                public bool CanRestore => _adapter.CanRestore;
                public string UnavailableReason(ForgeSettingDescriptor definition) => !_owner._player || (_owner._player.actions != _owner._previous && _owner._player.actions != _owner._provider.RuntimeActions) ? "The explicit PlayerInput owner changed or stopped." : _adapter.UnavailableReason(definition);
                public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => _adapter.Preflight(definition, value, projected);
                public bool Supports(FORGE_SETTING_TIMING timing) => _adapter.Supports(timing);
                public ForgeSettingValue Read()
                {
                    var baseline = _adapter.Read();
                    if (_owner._player.actions == _owner._provider.RuntimeActions) return baseline;
                    if (baseline.Codec == "InputBindingList") return baseline;
                    var parts = baseline.Text.Split('|'); var action = _owner._player.actions?.FindAction(parts[0]);
                    if (action == null) return null; var binding = action.bindings.FirstOrDefault(item => item.id == Guid.Parse(parts[1]));
                    return binding.id == Guid.Empty ? null : SettingsInputProvider.Encode(action.id, binding.id, binding.effectivePath, binding.effectiveProcessors, binding.effectiveInteractions);
                }
                public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation) { cancellation.ThrowIfCancellationRequested(); _owner.Adopt(); return _adapter.ApplyAsync(value, cancellation); }
                public Task RestoreAsync(ForgeSettingValue value, CancellationToken cancellation) => ApplyAsync(value, cancellation);
                public Task<ForgeSettingValue> CaptureAsync(CancellationToken cancellation) => ((IForgeSettingCapture)_adapter).CaptureAsync(cancellation);
                /// <summary>Preserves earlier pending additions while capturing another alternate control.</summary>
                public Task<ForgeSettingValue> CaptureAsync(ForgeSettingValue current, CancellationToken cancellation) => _adapter is ISettingsDraftCapture draft ? draft.CaptureAsync(current, cancellation) : CaptureAsync(cancellation);
            }
            public ForgeSettingsConflict Validate(System.Collections.Generic.IReadOnlyDictionary<string, ForgeSettingValue> values) => _provider.Validate(values);
            /// <summary>Reports all binding collisions from the explicit input owner.</summary>
            public IReadOnlyList<ForgeSettingsConflict> ValidateAll(IReadOnlyDictionary<string, ForgeSettingValue> values) => _provider.ValidateAll(values);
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
