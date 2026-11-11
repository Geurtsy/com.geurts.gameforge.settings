// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System.Collections.Generic;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Settings.Tests
{
    using Object = UnityEngine.Object;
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
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task StageThenApplyChangesRuntimeCloneOnly()
        {
            string authored = _source.ToJson(); Assert.That(_provider.RuntimeActions.name, Is.EqualTo(_source.name)); var registration = _provider.Settings[0]; var action = _provider.RuntimeActions.FindAction("Jump", true);
            var value = SettingsInputProvider.Encode(action.id, action.bindings[0].id, "<Keyboard>/q", "", "");
            _service.Stage(registration.Definition.Id, value); Assert.That(action.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/space"));
            await _service.ApplyAsync(); Assert.That(action.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/q")); Assert.That(_source.ToJson(), Is.EqualTo(authored));
            Assert.That(_service.Snapshot().Single(state => state.Definition.Id == registration.Definition.Id).Effective, Is.EqualTo(value));
        }
        /// <summary>Another owner's suspension survives Apply, and only its later release restores the map.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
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
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task DuplicateBindingBlocksApply()
        {
            var action = _provider.RuntimeActions.FindAction("Jump");
            _service.Stage(_provider.Settings[0].Definition.Id, SettingsInputProvider.Encode(action.id, action.bindings[0].id, "<Keyboard>/e", "", ""));
            var result = await _service.ApplyAsync(); Assert.That(result.Conflicts.Count, Is.EqualTo(1)); Assert.That(action.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/space"));
        }

        /// <summary>Player-added alternatives persist, reload and cancel independently while authored controls remain byte-identical.</summary>
        [Test] public async Task MultipleAlternatesPersistAndCancelWithoutChangingTheSource()
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsInputAlternates", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root); string authored = _source.ToJson();
            try
            {
                _service.ConfigureStorage(new SettingsFileStore(root)); await _service.InitializeAsync();
                var setting = _provider.Settings.First(item => item.Definition.Label == "Jump / Additional bindings");
                var action = _provider.RuntimeActions.FindAction("Jump");
                var bindings = new[] { "i", "tab", "q", "1" }.Select(key => new KeyValuePair<Guid, string>(Guid.NewGuid(), "<Keyboard>/" + key)).ToArray();
                var proposal = SettingsInputProvider.EncodeAdditional(action.id, bindings);
                _service.Stage(setting.Definition.Id, proposal); Assert.That(action.bindings.Count, Is.EqualTo(1));
                _service.Cancel(); Assert.That(action.bindings.Count, Is.EqualTo(1));
                _service.Stage(setting.Definition.Id, proposal); var result = await _service.ApplyAsync();
                Assert.That(result.Saved, Is.True); Assert.That(result.Conflicts, Is.Empty);
                Assert.That(action.bindings.Select(binding => binding.effectivePath), Is.EquivalentTo(new[] { "<Keyboard>/space", "<Keyboard>/i", "<Keyboard>/tab", "<Keyboard>/q", "<Keyboard>/1" }));
                _service.Dispose(); _provider.Dispose();
                _provider = new SettingsInputProvider("game.input", _source, new[] { "Gameplay" });
                _service = new SettingsService(); _service.Register(_provider); _service.RegisterRule(_provider);
                _service.ConfigureStorage(new SettingsFileStore(root)); await _service.InitializeAsync();
                action = _provider.RuntimeActions.FindAction("Jump"); Assert.That(action.bindings.Count, Is.EqualTo(5));
                Assert.That(action.bindings.Skip(1).Select(binding => binding.id), Is.EqualTo(bindings.Select(binding => binding.Key)));
                _service.Stage(setting.Definition.Id, SettingsInputProvider.EncodeAdditional(action.id, bindings.Take(2)));
                _service.Cancel(); Assert.That(action.bindings.Count, Is.EqualTo(5));
                _service.Stage(setting.Definition.Id, SettingsInputProvider.EncodeAdditional(action.id, bindings.Take(2)));
                await _service.ApplyAsync(); Assert.That(action.bindings.Count, Is.EqualTo(3)); Assert.That(_source.ToJson(), Is.EqualTo(authored));
            }
            finally { _service.Dispose(); if (Directory.Exists(root)) Directory.Delete(root, true); }
        }

        /// <summary>All alternate collisions remain independently editable and no conflicting draft reaches live controls.</summary>
        [Test] public async Task AlternateConflictsExposeBothFieldsAndBlockApply()
        {
            var jump = _provider.RuntimeActions.FindAction("Jump"); var use = _provider.RuntimeActions.FindAction("Use");
            var alternates = _provider.Settings.First(item => item.Definition.Label == "Jump / Additional bindings");
            _service.Stage(alternates.Definition.Id, SettingsInputProvider.EncodeAdditional(jump.id,
                new[] { new KeyValuePair<Guid, string>(Guid.NewGuid(), "<Keyboard>/e") }));
            var conflict = _service.Validate().Single(); Assert.That(conflict.Settings, Does.Contain(alternates.Definition.Id));
            Assert.That(conflict.Settings.Count, Is.EqualTo(2));
            var result = await _service.ApplyAsync(); Assert.That(result.Conflicts, Is.Not.Empty); Assert.That(jump.bindings.Count, Is.EqualTo(1));
            _service.Stage(_provider.Settings[1].Definition.Id, SettingsInputProvider.Encode(use.id, use.bindings[0].id, "<Keyboard>/space", "", ""));
            Assert.That(_service.Validate().Count, Is.EqualTo(1));
            _service.Stage(_provider.Settings[0].Definition.Id, SettingsInputProvider.Encode(jump.id, jump.bindings[0].id, "<Keyboard>/q", "", ""));
            Assert.That(_service.Validate(), Is.Empty); var accepted = await _service.ApplyAsync();
            Assert.That(_service.HasPending, Is.False, string.Join("; ", accepted.Outcomes.Values)); Assert.That(jump.bindings.Count, Is.EqualTo(2));
        }
        /// <summary>Cancellation releases capture without any staged override or authored mutation.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task CancelCaptureHasNoEffect()
        {
            string authored = _source.ToJson(); using (var cancellation = new CancellationTokenSource())
            { cancellation.Cancel(); await _service.CaptureAsync(_provider.Settings[0].Definition.Id, cancellation.Token); }
            Assert.That(_service.HasPending, Is.False); Assert.That(_service.IsBusy, Is.False); Assert.That(_source.ToJson(), Is.EqualTo(authored));
        }

        /// <summary>Shared modifiers are valid across different chords; a complete duplicate chord is rejected.</summary>
        [Test] public void ModifierConflictUsesWholeChord()
        {
            var source = ScriptableObject.CreateInstance<InputActionAsset>();
            try
            {
                var map = source.AddActionMap("Chords");
                map.AddAction("First", InputActionType.Button).AddCompositeBinding("ButtonWithOneModifier").With("Modifier", "<Keyboard>/leftShift").With("Button", "<Keyboard>/q");
                map.AddAction("Second", InputActionType.Button).AddCompositeBinding("ButtonWithOneModifier").With("Modifier", "<Keyboard>/leftShift").With("Button", "<Keyboard>/e");
                using (var provider = new SettingsInputProvider("game.chords", source, new[] { "Chords" }))
                {
                    var projected = provider.Settings.ToDictionary(item => item.Definition.Id, item => item.Definition.Default);
                    Assert.That(provider.Validate(projected), Is.Null);
                    var action = provider.RuntimeActions.FindAction("Second"); var binding = action.bindings[2];
                    string id = "game.chords.binding." + action.id.ToString("N") + "." + binding.id.ToString("N");
                    projected[id] = SettingsInputProvider.Encode(action.id, binding.id, "<Keyboard>/q", "", "");
                    Assert.That(provider.Validate(projected), Is.Not.Null);
                }
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>Declared coactive maps reject overlaps even while gameplay is suspended.</summary>
        [Test] public void SuspendedCoactiveMapsStillRejectDuplicates()
        {
            var source = ScriptableObject.CreateInstance<InputActionAsset>();
            try
            {
                source.AddActionMap("Character").AddAction("Jump", InputActionType.Button, "<Keyboard>/space");
                source.AddActionMap("Vehicle").AddAction("Exit", InputActionType.Button, "<Keyboard>/space");
                using (var isolated = new SettingsInputProvider("game.context", source, new[] { "Character", "Vehicle" }))
                    Assert.That(isolated.Validate(isolated.Settings.ToDictionary(item => item.Definition.Id, item => item.Definition.Default)), Is.Null);
                using (var coactive = new SettingsInputProvider("game.context", source, new[] { "Character", "Vehicle" }, simultaneousMaps: new[] { "Character", "Vehicle" }))
                    Assert.That(coactive.Validate(coactive.Settings.ToDictionary(item => item.Definition.Id, item => item.Definition.Default)), Is.Not.Null);
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>Swapping the two modifier slots does not disguise the same physical chord as a different binding.</summary>
        [Test] public void ReorderedModifierSlotsStillConflict()
        {
            var source = ScriptableObject.CreateInstance<InputActionAsset>();
            try
            {
                var map = source.AddActionMap("Chords");
                map.AddAction("First", InputActionType.Button).AddCompositeBinding("ButtonWithTwoModifiers").With("Modifier1", "<Keyboard>/leftShift").With("Modifier2", "<Keyboard>/leftCtrl").With("Button", "<Keyboard>/q");
                map.AddAction("Second", InputActionType.Button).AddCompositeBinding("ButtonWithTwoModifiers").With("Modifier1", "<Keyboard>/leftCtrl").With("Modifier2", "<Keyboard>/leftShift").With("Button", "<Keyboard>/q");
                using (var provider = new SettingsInputProvider("game.chords", source, new[] { "Chords" }))
                    Assert.That(provider.Validate(provider.Settings.ToDictionary(item => item.Definition.Id, item => item.Definition.Default)), Is.Not.Null);
            }
            finally { Object.DestroyImmediate(source); }
        }

        /// <summary>Safe start activates authored controls while keeping the player's saved override and source bytes intact.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task SafeStartPreservesSavedBindingWithoutActivatingIt()
        {
            string root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsInputTests", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(root);
            try
            {
                var registration = _provider.Settings[0]; var action = _provider.RuntimeActions.FindAction("Jump", true);
                var saved = SettingsInputProvider.Encode(action.id, action.bindings[0].id, "<Keyboard>/q", "", "");
                var document = new SettingsDocument { GameId = "geurts.game" };
                document.Values[registration.Definition.Id] = new SettingsStoredValue("game.input", registration.Definition.Version, saved);
                byte[] original = new SettingsXmlCodec().Encode(document); string path = Path.Combine(root, "CurrentSettings.xml"); File.WriteAllBytes(path, original);
                _service.ConfigureStorage(new SettingsFileStore(root)); _service.UseTemporaryDefaults(); await _service.InitializeAsync();
                var state = _service.Snapshot().Single(item => item.Definition.Id == registration.Definition.Id);
                Assert.That(state.Committed, Is.EqualTo(saved)); Assert.That(state.Persisted, Is.EqualTo(saved));
                Assert.That(state.Effective, Is.EqualTo(registration.Definition.Default)); Assert.That(state.Deferred, Is.True);
                Assert.That(action.bindings[0].effectivePath, Is.EqualTo("<Keyboard>/space")); Assert.That(File.ReadAllBytes(path), Is.EqualTo(original));
            }
            finally { _service.Dispose(); if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
