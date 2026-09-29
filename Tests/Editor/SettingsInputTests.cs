// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Input integration tests use private action assets and real Input System binding operations.</summary>
    public sealed class SettingsInputTests
    {
        private InputActionAsset _source;
        private SettingsInputProvider _provider;
        private SettingsService _service;
        /// <summary>Builds an isolated game-owned source without project asset changes.</summary>
        [SetUp] public void SetUp()
        {
            _source = ScriptableObject.CreateInstance<InputActionAsset>(); var map = _source.AddActionMap("Gameplay");
            map.AddAction("Jump", InputActionType.Button, "<Keyboard>/space"); map.AddAction("Use", InputActionType.Button, "<Keyboard>/e");
            _provider = new SettingsInputProvider("game.input", _source, new[] { "Gameplay" });
            _service = new SettingsService(); _service.Register(_provider); _service.RegisterRule(_provider);
        }
        /// <summary>Stops the coordinator before its input owner and destroys only the transient authored fixture.</summary>
        [TearDown] public void TearDown() { _service.Dispose(); _provider.Dispose(); Object.DestroyImmediate(_source); }
        /// <summary>Staging is inert; Apply updates only the adopted runtime clone and preserves authored JSON exactly.</summary>
        [Test] public async Task StageThenApplyChangesRuntimeCloneOnly()
        {
            string authored = _source.ToJson(); var registration = _provider.Settings[0]; var action = _provider.RuntimeActions.FindAction("Jump", true);
            var value = SettingsInputProvider.Encode(action.id, action.bindings[0].id, "<Keyboard>/q", "", "");
            _service.Stage(registration.Definition.Id, value); Assert.That(action.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/space"));
            await _service.ApplyAsync(); Assert.That(action.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/q")); Assert.That(_source.ToJson(), Is.EqualTo(authored));
            Assert.That(_service.Snapshot().Single(state => state.Definition.Id == registration.Definition.Id).Effective, Is.EqualTo(value));
        }
        /// <summary>Another owner's suspension survives Apply, and only its later release restores the map.</summary>
        [Test] public async Task ApplyDoesNotReleaseAnotherInputOwner()
        {
            var map = _provider.RuntimeActions.FindActionMap("Gameplay"); map.Enable();
            using (ForgeInputSuspension.Acquire(new[] { map }))
            {
                var action = map.FindAction("Jump"); _service.Stage(_provider.Settings[0].Definition.Id, SettingsInputProvider.Encode(action.id, action.bindings[0].id, "<Keyboard>/q", "", ""));
                await _service.ApplyAsync(); Assert.That(map.enabled, Is.False);
            }
            Assert.That(map.enabled, Is.True);
        }
        /// <summary>Duplicate controls in the same gameplay context block the complete candidate before effects.</summary>
        [Test] public async Task DuplicateBindingBlocksApply()
        {
            var action = _provider.RuntimeActions.FindAction("Jump");
            _service.Stage(_provider.Settings[0].Definition.Id, SettingsInputProvider.Encode(action.id, action.bindings[0].id, "<Keyboard>/e", "", ""));
            var result = await _service.ApplyAsync(); Assert.That(result.Conflicts.Count, Is.EqualTo(1)); Assert.That(action.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/space"));
        }
        /// <summary>Cancellation releases capture without any staged override or authored mutation.</summary>
        [Test] public async Task CancelCaptureHasNoEffect()
        {
            string authored = _source.ToJson(); using (var cancellation = new CancellationTokenSource())
            { cancellation.Cancel(); await _service.CaptureAsync(_provider.Settings[0].Definition.Id, cancellation.Token); }
            Assert.That(_service.HasPending, Is.False); Assert.That(_service.IsBusy, Is.False); Assert.That(_source.ToJson(), Is.EqualTo(authored));
        }
    }
}
