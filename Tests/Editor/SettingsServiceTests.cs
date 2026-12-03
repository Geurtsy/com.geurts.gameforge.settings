// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Behavioral tests against real state transitions and an isolated Windows filesystem.</summary>
    public sealed class SettingsServiceTests
    {
        private string _root;
        private SettingsService _service;
        private int _first, _second, _calls;
        private SettingsFileStore _store;

        /// <summary>Creates isolated local test data without touching player preferences.</summary>
        [SetUp]
        public void SetUp()
        {
            _root = Path.Combine(Path.GetTempPath(), "GeurtsSettingsTests", Guid.NewGuid().ToString("N"));
            _service = new SettingsService(); _store = new SettingsFileStore(_root); _service.ConfigureStorage(_store);
            _first = 1; _second = 2; _calls = 0;
        }
        /// <summary>Releases handles before removing the exact generated test directory.</summary>
        [TearDown]
        public void TearDown() { _service.Dispose(); if (Directory.Exists(_root)) Directory.Delete(_root, true); }

        /// <summary>Verifies unscaled runtime observation stops with its host and preserves one in-flight provider activation.</summary>
        /// <returns>The isolated host lifecycle checks across Unity's Play Mode boundary.</returns>
        [UnityTest]
        public IEnumerator RuntimeObservationFollowsHostEnablementWithoutOverlappingActivation()
        {
            bool previousEnabled = EditorSettings.enterPlayModeOptionsEnabled;
            var previousOptions = EditorSettings.enterPlayModeOptions;
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
            try
            {
                yield return new EnterPlayMode(expectDomainReload: false);
                var options = new SettingsOptions { IsolateEditorData = true };
                using (var service = new SettingsService(options, () => Time.realtimeSinceStartupAsDouble))
                {
                    var owner = new GameObject("CTRL_SettingsObservationFixture");
                    var host = owner.AddComponent<SettingsRuntimeHost>();
                    var timer = typeof(SettingsRuntimeHost).GetField("_observation", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    var work = typeof(SettingsRuntimeHost).GetField("_observationWork", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    var watcher = typeof(SettingsRuntimeHost).GetField("_fileChanges", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                    float previousTimeScale = Time.timeScale;
                    var adapter = new DelayedAdapter();
                    try
                    {
                        Time.timeScale = 0;
                        host.Initialize(service, options, Array.Empty<SettingsCatalogue>());
                        yield return WaitForObservation(() => timer.GetValue(host) != null, "Settings must start observation after initialization.");
                        Assert.That(watcher.GetValue(host), Is.Not.Null);

                        host.enabled = false;
                        Assert.That(timer.GetValue(host), Is.Null);
                        var definition = new ForgeSettingDescriptor("game.runtime_probe", "game.runtime", "Late provider", "Runtime observation fixture", ForgeSettingValue.Integer(5));
                        using var provider = service.Register(new SettingsProvider("game.runtime", new[] { new ForgeSettingRegistration(definition, adapter) }));
                        yield return new WaitForSecondsRealtime(0.4f);
                        Assert.That(service.IsBusy, Is.False);
                        Assert.That(adapter.Current, Is.EqualTo(1));

                        host.enabled = true;
                        yield return WaitForObservation(() => service.IsBusy, "A late provider must activate even at time scale zero.");
                        var inFlight = (Task)work.GetValue(host);
                        Assert.That(inFlight.IsCompleted, Is.False);
                        host.enabled = false;
                        host.enabled = true;
                        yield return new WaitForSecondsRealtime(0.4f);
                        Assert.That(work.GetValue(host), Is.SameAs(inFlight), "Re-enabling must not replace an unfinished pass.");
                        adapter.Finish();
                        yield return WaitForObservation(() => inFlight.IsCompleted, "The original provider activation must finish.");
                        Assert.That(service.IsBusy, Is.False);
                        Assert.That(adapter.Current, Is.EqualTo(5));

                        host.Shutdown();
                        Assert.That(timer.GetValue(host), Is.Null);
                        Assert.That(watcher.GetValue(host), Is.Null);
                        host.enabled = false;
                        host.enabled = true;
                        Assert.That(timer.GetValue(host), Is.Null);
                    }
                    finally
                    {
                        adapter.Finish();
                        Time.timeScale = previousTimeScale;
                        UnityEngine.Object.DestroyImmediate(owner);
                    }
                }
                yield return new ExitPlayMode();
            }
            finally
            {
                EditorSettings.enterPlayModeOptions = previousOptions;
                EditorSettings.enterPlayModeOptionsEnabled = previousEnabled;
            }
        }

        /// <summary>Waits for a real Unity host observation with a finite unscaled timeout.</summary>
        /// <param name="ready">The observed lifecycle condition.</param>
        /// <param name="message">The assertion to report if the observation never arrives.</param>
        /// <returns>The bounded fixture wait.</returns>
        private static IEnumerator WaitForObservation(Func<bool> ready, string message)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 5;
            while (!ready() && Time.realtimeSinceStartupAsDouble < deadline) yield return null;
            Assert.That(ready(), Is.True, message);
        }

        /// <summary>Creates the first test adapter with optional dependency, timing and failure behavior.</summary>
        /// <param name="group">The coherent group identity, when selected.</param>
        /// <param name="dependencies">The setting identities required before applying.</param>
        /// <param name="fail">Whether to inject failure on a changed value.</param>
        /// <param name="timing">The activation boundary used by the first setting.</param>
        /// <returns>The first fixture registration.</returns>
        private ForgeSettingRegistration First(string group = "", string[] dependencies = null, bool fail = false, FORGE_SETTING_TIMING timing = FORGE_SETTING_TIMING.AFTER_APPLY) => new ForgeSettingRegistration(
            new ForgeSettingDescriptor("game.first", "game.tests", "First", "First test effect", ForgeSettingValue.Integer(1), minimum: 0, maximum: 100, group: group, dependencies: dependencies, timing: timing),
            new SettingsValueAdapter(() => ForgeSettingValue.Integer(_first), value => { _calls++; if (fail && value.AsInteger() != 1) throw new InvalidOperationException("Injected first failure"); _first = value.AsInteger(); }, timings: new[] { FORGE_SETTING_TIMING.AFTER_APPLY, FORGE_SETTING_TIMING.NEXT_RUN }));
        /// <summary>Creates the second test adapter with optional dependency and failure behavior.</summary>
        /// <param name="group">The coherent group identity, when selected.</param>
        /// <param name="dependencies">The setting identities required before applying.</param>
        /// <param name="fail">Whether to inject failure on a changed value.</param>
        /// <returns>The second fixture registration.</returns>
        private ForgeSettingRegistration Second(string group = "", string[] dependencies = null, bool fail = false) => new ForgeSettingRegistration(
            new ForgeSettingDescriptor("game.second", "game.tests", "Second", "Second test effect", ForgeSettingValue.Integer(2), minimum: 0, maximum: 100, group: group, dependencies: dependencies),
            new SettingsValueAdapter(() => ForgeSettingValue.Integer(_second), value => { _calls++; if (fail && value.AsInteger() != 2) throw new InvalidOperationException("Injected second failure"); _second = value.AsInteger(); }));
        /// <summary>Registers the selected fixture settings under the test provider identity.</summary>
        /// <param name="settings">The owned registrations to connect.</param>
        /// <returns>The provider's registration token.</returns>
        private IDisposable Register(params ForgeSettingRegistration[] settings) => _service.Register(new SettingsProvider("game.tests", settings));
        /// <summary>Finds one setting's current snapshot row.</summary>
        /// <param name="id">The exact fixture setting identity.</param>
        /// <returns>The row captured by the service.</returns>
        private ForgeSettingState State(string id) => _service.Snapshot().Single(state => state.Definition.Id == id);

        /// <summary>Uses a fresh availability observation for each snapshot and captures a consistent flag and reason.</summary>
        [Test] public void SnapshotReadsAvailabilityOnceAndKeepsPriorRows()
        {
            int observations = 0;
            const string unavailable = "Provider stopped after the first read.";
            var definition = new ForgeSettingDescriptor("game.changing", "game.tests", "Changing", "Changes availability between snapshots.",
                ForgeSettingValue.Integer(1));
            var adapter = new SettingsValueAdapter(() => definition.Default, _ => { },
                availability: () => ++observations == 1 ? null : unavailable);
            using var registration = Register(new ForgeSettingRegistration(definition, adapter));

            var first = _service.Snapshot();
            var second = _service.Snapshot();

            Assert.That(observations, Is.EqualTo(2));
            Assert.That(first[0].Available, Is.True);
            Assert.That(first[0].Message, Is.EqualTo("Not initialized; effects have not been read or applied."));
            Assert.That(second[0].Available, Is.False);
            Assert.That(second[0].Message, Is.EqualTo(unavailable));
        }

        /// <summary>Checks that declarations, registration and metadata refresh rebuild snapshot ordering.</summary>
        [Test] public void SnapshotOrderFollowsDefinitionAndMembershipChanges()
        {
            var first = new ForgeSettingDescriptor("game.first", "game.tests", "First", "First effect.",
                ForgeSettingValue.Integer(1), category: "display", order: 1);
            var second = new ForgeSettingDescriptor("game.second", "game.tests", "Second", "Second effect.",
                ForgeSettingValue.Integer(2), category: "display", order: 2);
            _service.Declare(new[] { second });
            var original = _service.Snapshot();

            _service.Declare(new[] { first });
            CollectionAssert.AreEqual(new[] { "game.first", "game.second" }, _service.Snapshot().Select(row => row.Definition.Id));

            var adopted = new ForgeSettingDescriptor("game.first", "game.tests", "First", "Adopted effect.",
                ForgeSettingValue.Integer(1), category: "sound", order: 1);
            var third = new ForgeSettingDescriptor("game.third", "game.tests", "Third", "New effect.",
                ForgeSettingValue.Integer(3), category: "display", order: 2);
            using var registration = Register(
                new ForgeSettingRegistration(adopted, new SettingsValueAdapter(() => adopted.Default, _ => { })),
                new ForgeSettingRegistration(third, new SettingsValueAdapter(() => third.Default, _ => { })));
            CollectionAssert.AreEqual(new[] { "game.second", "game.third", "game.first" }, _service.Snapshot().Select(row => row.Definition.Id));

            var revised = new ForgeSettingDescriptor("game.first", "game.tests", "First", "Refreshed effect.",
                ForgeSettingValue.Integer(1), category: "display", order: 3);
            _service.RefreshDefinitions(new[] { revised });
            CollectionAssert.AreEqual(new[] { "game.second", "game.third", "game.first" }, _service.Snapshot().Select(row => row.Definition.Id));
            Assert.That(_service.Snapshot()[2].Definition, Is.SameAs(revised));
            CollectionAssert.AreEqual(new[] { "game.second" }, original.Select(row => row.Definition.Id));

            var reordered = new ForgeSettingDescriptor("game.first", "game.tests", "First", "Reordered effect.",
                ForgeSettingValue.Integer(1), category: "display", order: 0);
            _service.RefreshDefinitions(new[] { reordered });
            CollectionAssert.AreEqual(new[] { "game.first", "game.second", "game.third" }, _service.Snapshot().Select(row => row.Definition.Id));
        }

        /// <summary>Preset capture distinguishes pending, accepted deferred and actual applied values, and rejects unknown applied state.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A049_PresetCaptureSeparatesDeferredPendingAndAppliedValues()
        {
            var provider = Register(First(timing: FORGE_SETTING_TIMING.NEXT_RUN), Second());
            await _service.InitializeAsync();
            _service.Stage("game.first", ForgeSettingValue.Integer(5)); _service.Stage("game.second", ForgeSettingValue.Integer(6));
            await _service.ApplyAsync();
            _service.Stage("game.first", ForgeSettingValue.Integer(7)); _service.Stage("game.second", ForgeSettingValue.Integer(8));
            int calls = _calls;
            var pending = _service.CreatePreset("Pending values", "", new[] { "game.first", "game.second" });
            var applied = _service.CreatePreset("Applied values", "", new[] { "game.first", "game.second" }, FORGE_PRESET_SOURCE.APPLIED_SETTINGS);
            var codec = new SettingsXmlCodec();
            var pendingData = codec.Decode(_service.ExportPreset(pending.Id), "geurts.game", true);
            var appliedData = codec.Decode(_service.ExportPreset(applied.Id), "geurts.game", true);
            Assert.That(pendingData.Values["game.first"].Value.AsInteger(), Is.EqualTo(7));
            Assert.That(pendingData.Values["game.second"].Value.AsInteger(), Is.EqualTo(8));
            Assert.That(appliedData.Values["game.first"].Value.AsInteger(), Is.EqualTo(1));
            Assert.That(appliedData.Values["game.second"].Value.AsInteger(), Is.EqualTo(6));
            Assert.That(State("game.first").Committed.AsInteger(), Is.EqualTo(5));
            Assert.That(_calls, Is.EqualTo(calls));
            provider.Dispose();
            Assert.Throws<InvalidOperationException>(() => _service.CreatePreset("Unknown values", "", new[] { "game.first" }, FORGE_PRESET_SOURCE.APPLIED_SETTINGS));
            Assert.That(_service.ListPresets("", 0, 10).Count, Is.EqualTo(3));
        }


        /// <summary>A registered compatible definition migration preserves the original bytes before activating the renamed value.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task CompatibleMigrationPreservesOriginalAndRenamesIdentity()
        {
            var old = new SettingsDocument { GameId = "geurts.game" }; old.Values["game.old"] = Stored(7);
            byte[] original = new SettingsXmlCodec().Encode(old); File.WriteAllBytes(_store.Resolve("CurrentSettings.xml"), original);
            Register(First()); _service.RegisterMigration(new RenameMigration()); await _service.InitializeAsync();
            Assert.That(_first, Is.EqualTo(7)); Assert.That(State("game.first").IsSaved, Is.True);
            Assert.That(File.ReadAllBytes(Directory.GetFiles(Path.Combine(_root, "Recovery")).Single()), Is.EqualTo(original));
            var migrated = new SettingsXmlCodec().Decode(_store.Read("CurrentSettings.xml"), "geurts.game");
            Assert.That(migrated.Values.ContainsKey("game.old"), Is.False); Assert.That(migrated.Values["game.first"].Value.AsInteger(), Is.EqualTo(7));
        }
        /// <summary>Renames a simulated legacy persisted identity without changing its stored value.</summary>
        private sealed class RenameMigration : ISettingsMigration
        {
            /// <summary>Selects fixture documents containing the legacy identity.</summary>
            /// <param name="document">The current loaded settings.</param>
            /// <returns>Whether the document contains the legacy setting.</returns>
            public bool Applies(SettingsDocument document) => document.Values.ContainsKey("game.old");
            /// <summary>Moves the legacy entry to the new fixture identity.</summary>
            /// <param name="document">The working document supplied for migration.</param>
            /// <returns>The same working document with the renamed entry.</returns>
            public SettingsDocument Convert(SettingsDocument document) { document.Values["game.first"] = document.Values["game.old"]; document.Values.Remove("game.old"); return document; }
        }

        /// <summary>Write failures preserve the accepted runtime state and original file; retry saves without repeating effects.</summary>
        /// <param name="code">Caller-supplied int input selecting the code for this operation.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [TestCase(112)] [TestCase(5)] [TestCase(999)] public async Task StorageFailureRetainsTruthfulUnsavedStateAndRetry(int code)
        {
            _service.Dispose(); _service = new SettingsService(); var storage = new FailingStore(new SettingsFileStore(_root)); _service.ConfigureStorage(storage);
            Register(First()); await _service.InitializeAsync(); _service.Stage("game.first", ForgeSettingValue.Integer(4));
            storage.Failure = new IOException("Injected Windows I/O failure " + code, unchecked((int)0x80070000) | code);
            var result = await _service.ApplyAsync(); Assert.That(result.Saved, Is.False); Assert.That(_first, Is.EqualTo(4)); Assert.That(State("game.first").IsSaved, Is.False);
            Assert.That(storage.Read("CurrentSettings.xml"), Is.Null); int calls = _calls;
            string message = _service.Requests.Last().Message; Assert.That(message, Does.Contain("not saved"));
            if (code != 112) Assert.That(message, Does.Not.Contain("Insufficient disk space"));
            storage.Failure = null; Assert.That(await _service.RetrySaveAsync(), Is.True); Assert.That(_calls, Is.EqualTo(calls)); Assert.That(State("game.first").IsSaved, Is.True);
        }
        /// <summary>Wraps a real file store and allows tests to inject a write failure.</summary>
        private sealed class FailingStore : ISettingsFileStore
        {
            private readonly SettingsFileStore _inner;
            internal Exception Failure;
            /// <summary>Retains the scoped store that owns fixture files.</summary>
            /// <param name="inner">The real fixture storage implementation.</param>
            internal FailingStore(SettingsFileStore inner) { _inner = inner; }
            public bool ReadOnly => _inner.ReadOnly;
            public string Root => _inner.Root;
            /// <summary>Reads a requested file through the real store.</summary>
            /// <param name="path">The store-relative path.</param>
            /// <returns>The stored bytes, when present.</returns>
            public byte[] Read(string path) => _inner.Read(path);
            /// <summary>Writes through the real store after applying the configured failure injection.</summary>
            /// <param name="path">The selected store-relative path.</param>
            /// <param name="bytes">The proposed bytes.</param>
            /// <param name="hash">The expected previous fingerprint.</param>
            /// <param name="validate">The validation callback for prior bytes.</param>
            public void Write(string path, byte[] bytes, string hash, Action<byte[]> validate) { if (Failure != null) throw Failure; _inner.Write(path, bytes, hash, validate); }
            /// <summary>Returns the real fixture preset paths.</summary>
            /// <returns>The available preset files.</returns>
            public IEnumerable<string> PresetFiles() => _inner.PresetFiles();
            /// <summary>Delegates scoped deletion to the real store.</summary>
            /// <param name="path">The selected file path.</param>
            /// <param name="hash">The exact expected fingerprint.</param>
            public void Delete(string path, string hash) => _inner.Delete(path, hash);
            /// <summary>Returns the available fixture backup paths.</summary>
            /// <returns>The retained backup files.</returns>
            public IEnumerable<string> BackupFiles() => _inner.BackupFiles();
            /// <summary>Delegates recovery and prior-file validation to the real store.</summary>
            /// <param name="path">The scoped recovery target.</param>
            /// <param name="bytes">The reviewed recovery bytes.</param>
            /// <param name="hash">The expected previous file fingerprint.</param>
            /// <param name="validate">The callback that checks the previous file.</param>
            public void Recover(string path, byte[] bytes, string hash, Action<byte[]> validate) => _inner.Recover(path, bytes, hash, validate);
            /// <summary>Closes the real store and releases its writer lease.</summary>
            public void Dispose() => _inner.Dispose();
        }

        /// <summary>Default refresh stages a new source default without effects, while explicit equal-valued overrides remain explicit.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task AuthoringRefreshPreservesOverrideProvenanceAndApplyBoundary()
        {
            Register(First()); await _service.InitializeAsync(); int calls = _calls;
            var revised = new ForgeSettingDescriptor("game.first", "game.tests", "Renamed", "Updated authoring metadata", ForgeSettingValue.Integer(3), minimum: 0, maximum: 100);
            _service.RefreshDefinitions(new[] { revised });
            Assert.That(_first, Is.EqualTo(1)); Assert.That(_calls, Is.EqualTo(calls));
            Assert.That(State("game.first").Pending, Is.EqualTo(ForgeSettingValue.Integer(3)));
            await _service.ApplyAsync(); Assert.That(_first, Is.EqualTo(3));
            _service.Stage("game.first", ForgeSettingValue.Integer(3)); await _service.ApplyAsync();
            _service.RefreshDefinitions(new[] { new ForgeSettingDescriptor("game.first", "game.tests", "Renamed again", "Updated metadata", ForgeSettingValue.Integer(4), minimum: 0, maximum: 100) });
            Assert.That(_service.HasPending, Is.False); Assert.That(_first, Is.EqualTo(3)); Assert.That(State("game.first").FollowsDefault, Is.False);
        }

        /// <summary>A repaired external write is offered only after equal byte fingerprints span the quiet interval.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task ExternalPartialWriteWaitsForStableValidBytes()
        {
            _service.Dispose(); double clock = 0;
            _service = new SettingsService(clock: () => clock); _store = new SettingsFileStore(_root); _service.ConfigureStorage(_store);
            Register(First()); await _service.InitializeAsync();
            string path = Path.Combine(_root, "CurrentSettings.xml"); File.WriteAllText(path, "<partial>");
            _service.CheckExternalChanges(); clock = 1; _service.CheckExternalChanges(); Assert.That(_service.Requests, Is.Empty);
            var document = new SettingsDocument { GameId = "geurts.game" }; document.Values["game.first"] = Stored(9);
            File.WriteAllBytes(path, new SettingsXmlCodec().Encode(document)); clock = 2; _service.CheckExternalChanges(); Assert.That(_service.Requests, Is.Empty);
            clock = 3; _service.CheckExternalChanges(); Assert.That(_service.Requests.Single().Kind, Is.EqualTo(FORGE_SETTINGS_REQUEST.EXTERNAL_CHANGE));
            Assert.That(_first, Is.EqualTo(1)); Assert.That(_service.HasPending, Is.False);
        }

        /// <summary>After a reverted display trial, a successful explicit retry no longer presents the old failure.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task SuccessfulDisplayRetryClearsPreviousFailureNotice()
        {
            Register(Risky()); var choice = FORGE_SETTINGS_CHOICE.REVERT;
            _service.AttachPresenter(new Presenter(() => choice)); _service.Stage("game.risky", ForgeSettingValue.Integer(5));
            await _service.ApplyAsync(); Assert.That(_service.Requests.Any(request => request.Kind == FORGE_SETTINGS_REQUEST.ERROR), Is.True);
            choice = FORGE_SETTINGS_CHOICE.KEEP; await _service.ApplyAsync();
            Assert.That(_first, Is.EqualTo(5)); Assert.That(_service.Requests, Is.Empty); Assert.That(_service.HasPending, Is.False);
        }

        /// <summary>A blank import name uses the file's validated name while retaining new identity and duplicate-name protection.</summary>
        [Test] public void ImportUsesValidatedFileNameWhenNoReplacementIsEntered()
        {
            Register(First()); var document = new SettingsDocument { GameId = "geurts.game", IsPreset = true, Name = "Imported" };
            document.Values["game.first"] = Stored(5); byte[] bytes = new SettingsXmlCodec().Encode(document);
            var imported = _service.ImportPreset(bytes, ""); Assert.That(imported.Name, Is.EqualTo("Imported")); Assert.That(imported.Id, Is.Not.EqualTo(document.Id));
            Assert.Throws<ArgumentException>(() => _service.ImportPreset(bytes, "")); Assert.That(_calls, Is.Zero);
        }

        /// <summary>External edits after selecting a preset cannot silently replace, delete or stage different bytes.</summary>
        [Test] public void PresetSelectionFingerprintGuardsEveryExistingFileAction()
        {
            Register(First()); var created = _service.CreatePreset("Guarded", "Original", new[] { "game.first" });
            var selected = _service.ListPresets("Guarded", 0, 10).Single();
            string path = Path.Combine(_root, "Presets", created.Id.ToString("D") + ".xml");
            Assert.That(selected.Fingerprint, Is.EqualTo(SettingsFileStore.Hash(File.ReadAllBytes(path))));
            var codec = new SettingsXmlCodec(); var document = codec.Decode(File.ReadAllBytes(path), "geurts.game", true); document.Description = "External change";
            byte[] external = codec.Encode(document); File.WriteAllBytes(path, external);
            Assert.Throws<InvalidOperationException>(() => _service.StagePreset(created.Id, selected.Fingerprint));
            Assert.Throws<InvalidOperationException>(() => _service.RenamePreset(created.Id, "Renamed", "", selected.Fingerprint));
            Assert.Throws<InvalidOperationException>(() => _service.DeletePreset(created.Id, true, selected.Fingerprint));
            Assert.Throws<InvalidOperationException>(() => _service.DuplicatePreset(created.Id, "Duplicate", selected.Fingerprint));
            Assert.Throws<InvalidOperationException>(() => _service.ExportPreset(created.Id, selected.Fingerprint));
            var refreshed = _service.ListPresets("Guarded", 0, 10).Single();
            Assert.That(refreshed.Fingerprint, Is.EqualTo(SettingsFileStore.Hash(external)));
            Assert.That(codec.Decode(_service.ExportPreset(created.Id, refreshed.Fingerprint), "geurts.game", true).Description, Is.EqualTo("External change"));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(external)); Assert.That(_service.HasPending, Is.False); Assert.That(_calls, Is.Zero);
        }

        /// <summary>An owner connecting after the file load retains its accepted saved value; registration itself remains inert.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task LateProviderRestoresSavedDesiredAtOwnedActivation()
        {
            var document = new SettingsDocument { GameId = "geurts.game" };
            document.Values["game.first"] = new SettingsStoredValue("game.tests", 1, ForgeSettingValue.Integer(7));
            File.WriteAllBytes(Path.Combine(_root, "CurrentSettings.xml"), new SettingsXmlCodec().Encode(document));
            await _service.InitializeAsync(); Register(First()); Assert.That(_calls, Is.Zero);
            Assert.That(State("game.first").Committed.AsInteger(), Is.EqualTo(7)); Assert.That(State("game.first").Deferred, Is.True);
            await _service.ActivateAsync(FORGE_SETTING_TIMING.AFTER_APPLY); Assert.That(_first, Is.EqualTo(7));
        }

        /// <summary>Creates a mock risky display setting for testing the confirmation boundary.</summary>
        /// <returns>A fixture registration that stores an in-memory display value.</returns>
        private ForgeSettingRegistration Risky() => new ForgeSettingRegistration(new ForgeSettingDescriptor("game.risky", "game.tests", "Risky display test", "Fake display owner for consent semantics only", ForgeSettingValue.Integer(1), displayRisky: true), new SettingsValueAdapter(() => ForgeSettingValue.Integer(_first), value => { _first = value.AsInteger(); _calls++; }));

        /// <summary>A risky proposal is rejected before effects when a compatible presenter is absent.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task RiskyApplyWithoutPresenterHasNoEffect()
        { Register(Risky()); _service.Stage("game.risky", ForgeSettingValue.Integer(5)); await _service.ApplyAsync(); Assert.That(_calls, Is.Zero); Assert.That(_service.HasPending, Is.True); }

        /// <summary>Revert restores actual state and leaves the unconfirmed proposal out of current XML.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task RiskyRevertRestoresAndNeverSavesCandidate()
        {
            Register(Risky()); _service.AttachPresenter(new Presenter(() => FORGE_SETTINGS_CHOICE.REVERT));
            _service.Stage("game.risky", ForgeSettingValue.Integer(5)); await _service.ApplyAsync();
            Assert.That(_first, Is.EqualTo(1)); Assert.That(State("game.risky").Committed.AsInteger(), Is.EqualTo(1)); Assert.That(_service.HasPending, Is.True);
            Assert.That(File.Exists(Path.Combine(_root, "CurrentSettings.xml")), Is.False);
        }

        /// <summary>The candidate becomes durable only after an explicit Keep and successful readback.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task RiskyKeepPersistsOnlyAfterAnswer()
        {
            Register(Risky()); _service.AttachPresenter(new Presenter(() => { Assert.That(File.Exists(Path.Combine(_root, "CurrentSettings.xml")), Is.False); Assert.That(_first, Is.EqualTo(5)); return FORGE_SETTINGS_CHOICE.KEEP; }));
            _service.Stage("game.risky", ForgeSettingValue.Integer(5)); var result = await _service.ApplyAsync();
            Assert.That(result.Saved, Is.True); Assert.That(State("game.risky").IsSaved, Is.True); Assert.That(_service.HasPending, Is.False);
        }

        /// <summary>A stopped provider cannot turn a pending Keep into consent; the captured owner restores the previous effective state.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task ProviderWithdrawalDuringConsentRestoresCapturedOwner()
        {
            var provider = Register(Risky()); _service.AttachPresenter(new Presenter(() => { provider.Dispose(); return FORGE_SETTINGS_CHOICE.KEEP; }));
            _service.Stage("game.risky", ForgeSettingValue.Integer(5)); await _service.ApplyAsync();
            Assert.That(_first, Is.EqualTo(1)); Assert.That(State("game.risky").Committed.AsInteger(), Is.EqualTo(1)); Assert.That(File.Exists(Path.Combine(_root, "CurrentSettings.xml")), Is.False);
        }

        /// <summary>Supplies an explicitly controlled answer to display confirmation tests.</summary>
        private sealed class Presenter : IForgeSettingsPresenter
        {
            private readonly Func<FORGE_SETTINGS_CHOICE> _answer;
            /// <summary>Retains the fixture's answer callback.</summary>
            /// <param name="answer">The action returning the test's consent choice.</param>
            internal Presenter(Func<FORGE_SETTINGS_CHOICE> answer) { _answer = answer; }
            public bool Ready => true;
            /// <summary>Invokes the test's configured response for an owning presentation request.</summary>
            /// <param name="request">The request issued by the coordinator.</param>
            /// <param name="cancellation">The coordinator's cancellation token.</param>
            /// <returns>The completed task carrying the test answer.</returns>
            public Task<FORGE_SETTINGS_CHOICE> PresentAsync(ForgeSettingsRequest request, CancellationToken cancellation) => Task.FromResult(_answer());
        }

        /// <summary>An owner that ignores cancellation cannot keep Apply busy forever or commit a late candidate.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task NonCooperativeAdapterIsBoundedAndLateEffectRestored()
        {
            _service.Dispose(); _service = new SettingsService(new SettingsOptions { AdapterTimeoutSeconds = 1 });
            var adapter = new DelayedAdapter(); var definition = new ForgeSettingDescriptor("game.late", "game.tests", "Late owner", "Tests a delayed owner", ForgeSettingValue.Integer(1));
            Register(new ForgeSettingRegistration(definition, adapter)); _service.Stage(definition.Id, ForgeSettingValue.Integer(5));
            var watch = System.Diagnostics.Stopwatch.StartNew(); var result = await _service.ApplyAsync();
            Assert.That(watch.Elapsed.TotalSeconds, Is.LessThan(4)); Assert.That(_service.IsBusy, Is.False); Assert.That(State(definition.Id).Available, Is.False);
            Assert.That(State(definition.Id).Committed.AsInteger(), Is.EqualTo(1)); Assert.That(State(definition.Id).Pending.AsInteger(), Is.EqualTo(5));
            adapter.Finish(); for (int index = 0; index < 20 && !State(definition.Id).Available; index++) await Task.Delay(10);
            Assert.That(adapter.Current, Is.EqualTo(1)); Assert.That(State(definition.Id).Available, Is.True);
        }

        /// <summary>Simulates a noncooperative owner that completes an effect only when the test releases it.</summary>
        private sealed class DelayedAdapter : IForgeSettingAdapter
        {
            private readonly TaskCompletionSource<bool> _completion = new TaskCompletionSource<bool>();
            internal int Current = 1;
            public bool CanRestore => true;
            /// <summary>Reports this simulated provider as available before an unresolved operation blocks it.</summary>
            /// <param name="definition">The simulated setting metadata.</param>
            /// <returns>Null while the mock owner is available.</returns>
            public string UnavailableReason(ForgeSettingDescriptor definition) => null;
            /// <summary>Accepts the proposed setting for the delayed-effect fixture.</summary>
            /// <param name="definition">The simulated setting metadata.</param>
            /// <param name="value">The proposed value.</param>
            /// <param name="projected">The complete projected configuration.</param>
            /// <returns>Null for the accepted mock proposal.</returns>
            public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => null;
            /// <summary>Allows the fixture operation at any requested activation timing.</summary>
            /// <param name="timing">The requested activation boundary.</param>
            /// <returns>True for the simulated adapter.</returns>
            public bool Supports(FORGE_SETTING_TIMING timing) => true;
            /// <summary>Reads the simulated owner's current integer effect.</summary>
            /// <returns>The observed fixture value.</returns>
            public ForgeSettingValue Read() => ForgeSettingValue.Integer(Current);
            /// <summary>Waits for the fixture signal before applying the value, simulating an owner that ignores cancellation.</summary>
            /// <param name="value">The proposed value to apply late.</param>
            /// <param name="cancellation">The cancellation request this test owner ignores.</param>
            /// <returns>The task that settles after the fixture releases the effect.</returns>
            public async Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation) { await _completion.Task; Current = value.AsInteger(); }
            /// <summary>Restores the simulated owner's previous effect immediately.</summary>
            /// <param name="captured">The effective value to restore.</param>
            /// <param name="cancellation">The restoration token.</param>
            /// <returns>The completed restoration task.</returns>
            public Task RestoreAsync(ForgeSettingValue captured, CancellationToken cancellation) { Current = captured.AsInteger(); return Task.CompletedTask; }
            /// <summary>Releases the fixture-controlled delayed operation.</summary>
            internal void Finish() => _completion.TrySetResult(true);
        }

        /// <summary>Explicit recovery remains staged until Apply, preserves damaged bytes, and then saves accepted defaults.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task RecoveryRequiresApplyAndPreservesOriginal()
        {
            Register(First()); byte[] original = Encoding.UTF8.GetBytes("damaged XML"); string path = Path.Combine(_root, "CurrentSettings.xml"); File.WriteAllBytes(path, original);
            await _service.InitializeAsync(); _service.PrepareRecovery(FORGE_SETTINGS_RECOVERY.RESET);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(original)); Assert.That(_service.HasPending, Is.True);
            Assert.That((await _service.ApplyAsync()).Saved, Is.True);
            Assert.That(new SettingsXmlCodec().Decode(File.ReadAllBytes(path), "geurts.game").Values, Is.Empty);
            Assert.That(Directory.GetFiles(Path.Combine(_root, "Recovery")).Any(file => File.ReadAllBytes(file).SequenceEqual(original)), Is.True);
            Assert.That(_service.Requests.Any(request => request.Kind == FORGE_SETTINGS_REQUEST.RECOVERY), Is.False);
        }

        /// <summary>Cancel disarms a recovery proposal and Retry Save cannot replace its damaged source.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task CancelRecoveryKeepsDamagedSource()
        {
            Register(First()); string path = Path.Combine(_root, "CurrentSettings.xml"); File.WriteAllText(path, "damaged");
            await _service.InitializeAsync(); _service.PrepareRecovery(FORGE_SETTINGS_RECOVERY.RESET); _service.Cancel();
            Assert.That(await _service.RetrySaveAsync(), Is.False); Assert.That(File.ReadAllText(path), Is.EqualTo("damaged"));
        }

        /// <summary>A reviewed backup is only a pending proposal until its effects and durable write both succeed.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task BackupRecoveryRestoresSelectedRevision()
        {
            Register(First()); _service.Stage("game.first", ForgeSettingValue.Integer(4)); await _service.ApplyAsync();
            _service.Stage("game.first", ForgeSettingValue.Integer(8)); await _service.ApplyAsync();
            _service.PrepareRecovery(FORGE_SETTINGS_RECOVERY.BACKUP, _service.AvailableBackups().Single());
            Assert.That(_first, Is.EqualTo(8)); Assert.That(State("game.first").Pending.AsInteger(), Is.EqualTo(4));
            Assert.That((await _service.ApplyAsync()).Saved, Is.True); Assert.That(_first, Is.EqualTo(4));
        }

        /// <summary>A newer external write invalidates a reviewed merge before any draft is replaced.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task ExternalReviewRejectsStaleDisk()
        {
            Register(First()); _service.Stage("game.first", ForgeSettingValue.Integer(4)); await _service.ApplyAsync();
            string path = Path.Combine(_root, "CurrentSettings.xml"); string original = File.ReadAllText(path);
            File.WriteAllText(path, original.Replace("<Value>4</Value>", "<Value>6</Value>")); _service.BeginExternalReview();
            File.WriteAllText(path, original.Replace("<Value>4</Value>", "<Value>7</Value>"));
            Assert.Throws<InvalidOperationException>(() => _service.CompleteExternalReview(new Dictionary<string, ForgeSettingValue>()));
            Assert.That(_service.HasPending, Is.False); Assert.That(_first, Is.EqualTo(4));
        }

        /// <summary>Overlapping local and file edits require a choice; accepting file values only stages them.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task ExternalMergeRequiresChoiceAndStagesOnly()
        {
            Register(First()); _service.Stage("game.first", ForgeSettingValue.Integer(4)); await _service.ApplyAsync();
            _service.Stage("game.first", ForgeSettingValue.Integer(5)); string path = Path.Combine(_root, "CurrentSettings.xml");
            File.WriteAllText(path, File.ReadAllText(path).Replace("<Value>4</Value>", "<Value>6</Value>"));
            var conflicts = _service.BeginExternalReview(); Assert.That(conflicts.Count, Is.EqualTo(1));
            Assert.Throws<InvalidOperationException>(() => _service.CompleteExternalReview(new Dictionary<string, ForgeSettingValue>()));
            _service.CompleteExternalReview(new Dictionary<string, ForgeSettingValue> { ["game.first"] = conflicts[0].External });
            Assert.That(_first, Is.EqualTo(4)); Assert.That(State("game.first").Pending.AsInteger(), Is.EqualTo(6));
            Assert.That((await _service.ApplyAsync()).Saved, Is.True); Assert.That(_first, Is.EqualTo(6));
        }

        /// <summary>Engine float values use a stable binary32 representation across storage and readback.</summary>
        [Test] public void FloatReadbackHasCanonicalPrecision()
        { Assert.That(ForgeSettingValue.Float(0.1), Is.EqualTo(ForgeSettingValue.Float(0.1f))); }

        /// <summary>Registration, staging and cancellation do not apply effects or write options.</summary>
        [Test] public void A008_A011_RegistrationStageAndCancelHaveNoEffects()
        { Register(First()); Assert.That(_calls, Is.Zero); _service.Stage("game.first", ForgeSettingValue.Integer(5)); Assert.That(_first, Is.EqualTo(1)); _service.Cancel(); Assert.That(_calls, Is.Zero); Assert.That(_service.HasPending, Is.False); Assert.That(File.Exists(Path.Combine(_root, "CurrentSettings.xml")), Is.False); }

        /// <summary>Apply performs one effect and persists it; an empty repeat never replays it.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A011_A024_ApplySavesExactlyOnce()
        { Register(First()); await _service.InitializeAsync(); _service.Stage("game.first", ForgeSettingValue.Integer(5)); var result = await _service.ApplyAsync(); Assert.That(result.Saved, Is.True); Assert.That(_first, Is.EqualTo(5)); Assert.That(State("game.first").IsSaved, Is.True); await _service.ApplyAsync(); Assert.That(_calls, Is.EqualTo(1)); }

        /// <summary>An explicit override equal to Default is distinct from a committed reset.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A012_DefaultProvenanceSurvivesEqualNumbers()
        { Register(First()); _service.Stage("game.first", ForgeSettingValue.Integer(1)); await _service.ApplyAsync(); Assert.That(State("game.first").FollowsDefault, Is.False); _service.Reset("game.first"); Assert.That(_service.HasPending, Is.True); await _service.ApplyAsync(); Assert.That(State("game.first").FollowsDefault, Is.True); var document = new SettingsXmlCodec().Decode(File.ReadAllBytes(Path.Combine(_root, "CurrentSettings.xml")), "geurts.game"); Assert.That(document.Values, Is.Empty); }

        /// <summary>Invalid local values are rejected without losing a previous valid draft.</summary>
        [Test] public void A019_LocalValidationRetainsValidDraft()
        { Register(First()); Assert.That(_service.Stage("game.first", ForgeSettingValue.Integer(5)), Is.Null); Assert.That(_service.Stage("game.first", ForgeSettingValue.Integer(200)), Is.Not.Null); Assert.That(State("game.first").Pending.AsInteger(), Is.EqualTo(5)); Assert.Throws<ArgumentOutOfRangeException>(() => ForgeSettingValue.Float(double.NaN)); }

        /// <summary>The whole candidate is validated before any setter is called.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A022_ConflictsBlockAllEffects()
        { Register(First(), Second()); _service.RegisterRule(new SettingsRule(SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL, "game.first", "game.second", "First cannot exceed Second")); _service.Stage("game.first", ForgeSettingValue.Integer(10)); var result = await _service.ApplyAsync(); Assert.That(result.Conflicts.Count, Is.EqualTo(1)); Assert.That(result.Conflicts[0].Settings.Count, Is.EqualTo(2)); Assert.That(_calls, Is.Zero); }

        /// <summary>Independent failures retain their proposals while successful values remain durable.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A023_A024_IndependentSuccessSurvivesFailure()
        { Register(First(), Second(fail: true)); _service.Stage("game.first", ForgeSettingValue.Integer(5)); _service.Stage("game.second", ForgeSettingValue.Integer(6)); await _service.ApplyAsync(); Assert.That(_first, Is.EqualTo(5)); Assert.That(_second, Is.EqualTo(2)); Assert.That(State("game.first").IsSaved, Is.True); Assert.That(State("game.second").Pending.AsInteger(), Is.EqualTo(6)); _service.Cancel(); Assert.That(_first, Is.EqualTo(5)); }

        /// <summary>A failed prerequisite prevents a dependent effect even if its setter would succeed.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A025_FailedDependencySkipsDependent()
        { Register(First(fail: true), Second(dependencies: new[] { "game.first" })); _service.Stage("game.first", ForgeSettingValue.Integer(5)); _service.Stage("game.second", ForgeSettingValue.Integer(6)); await _service.ApplyAsync(); Assert.That(_second, Is.EqualTo(2)); Assert.That(State("game.second").Message, Does.Contain("prerequisite")); }

        /// <summary>A failure after one linked member restores that member and commits neither proposal.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A026_LinkedGroupRestoresEarlierEffects()
        { Register(First("pair"), Second("pair", fail: true)); _service.Stage("game.first", ForgeSettingValue.Integer(5)); _service.Stage("game.second", ForgeSettingValue.Integer(6)); await _service.ApplyAsync(); Assert.That(_first, Is.EqualTo(1)); Assert.That(State("game.first").Pending, Is.Not.Null); Assert.That(State("game.first").Committed.AsInteger(), Is.EqualTo(1)); }

        /// <summary>Desired and effective values remain separate until an explicit new-run boundary.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A033_A084_DeferredValuesNeedExplicitBoundary()
        { Register(First(timing: FORGE_SETTING_TIMING.NEXT_RUN)); _service.Stage("game.first", ForgeSettingValue.Integer(5)); await _service.ApplyAsync(); Assert.That(_first, Is.EqualTo(1)); Assert.That(State("game.first").IsSaved, Is.True); _service.Cancel(); await _service.ActivateAsync(FORGE_SETTING_TIMING.NEXT_SCENE); Assert.That(_first, Is.EqualTo(1)); await _service.ActivateAsync(FORGE_SETTING_TIMING.NEXT_RUN); Assert.That(_first, Is.EqualTo(5)); }

        /// <summary>Withdrawing a provider retains its draft but prevents any adapter execution.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A007_ProviderWithdrawalPreservesInertValues()
        { var token = Register(First()); _service.Stage("game.first", ForgeSettingValue.Integer(5)); token.Dispose(); Assert.That(State("game.first").Available, Is.False); await _service.ApplyAsync(); Assert.That(_calls, Is.Zero); Assert.That(State("game.first").Pending, Is.Not.Null); }

        /// <summary>Registration rejects ambiguity atomically.</summary>
        [Test] public void A009_DuplicateOwnerAndIdentityAreRejected()
        { Register(First()); Assert.Throws<ArgumentException>(() => Register(Second())); Assert.That(_service.Snapshot().Count, Is.EqualTo(1)); }

        /// <summary>No file on first launch is a default state without a corruption alert.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A034_FirstLaunchDoesNotCreatePreferenceXml()
        { Register(First()); await _service.InitializeAsync(); Assert.That(_service.Requests, Is.Empty); Assert.That(File.Exists(Path.Combine(_root, "CurrentSettings.xml")), Is.False); }

        /// <summary>Known external changes cannot be overwritten; active and durable facets diverge truthfully.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A099_ExternalDriftBlocksSave()
        { Register(First()); _service.Stage("game.first", ForgeSettingValue.Integer(5)); await _service.ApplyAsync(); string path = Path.Combine(_root, "CurrentSettings.xml"); byte[] external = Encoding.UTF8.GetBytes(File.ReadAllText(path).Replace("<Value>5</Value>", "<Value>9</Value>")); File.WriteAllBytes(path, external); _service.Stage("game.first", ForgeSettingValue.Integer(7)); var result = await _service.ApplyAsync(); Assert.That(_first, Is.EqualTo(7)); Assert.That(result.Saved, Is.False); Assert.That(State("game.first").IsSaved, Is.False); Assert.That(File.ReadAllBytes(path), Is.EqualTo(external)); }

        /// <summary>A second store cannot compete for writes.</summary>
        [Test] public void A098_SecondWriterIsReadOnly()
        { using (var second = new SettingsFileStore(_root)) Assert.That(second.ReadOnly, Is.True); }

        /// <summary>Repeated writes retain only three validated normal backups.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A041_BackupRotationRetainsThree()
        { Register(First()); for (int value = 3; value < 10; value++) { _service.Stage("game.first", ForgeSettingValue.Integer(value)); Assert.That((await _service.ApplyAsync()).Saved, Is.True); } Assert.That(Directory.GetFiles(Path.Combine(_root, "Backups")).Length, Is.EqualTo(3)); }

        /// <summary>Damaged configuration stays byte-identical and blocks later overwrite.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A042_CorruptionNeverSilentlyReplacesOriginal()
        { byte[] damaged = Encoding.UTF8.GetBytes("<broken>"); File.WriteAllBytes(Path.Combine(_root, "CurrentSettings.xml"), damaged); Register(First()); await _service.InitializeAsync(); _service.Stage("game.first", ForgeSettingValue.Integer(5)); Assert.That((await _service.ApplyAsync()).Saved, Is.False); Assert.That(File.ReadAllBytes(Path.Combine(_root, "CurrentSettings.xml")), Is.EqualTo(damaged)); Assert.That(_service.TemporaryDefaults, Is.True); }

        /// <summary>Preset capture is pending by default and has no runtime effect.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task A045_A048_PartialPresetStagesWithoutEffects()
        { Register(First(), Second()); _service.Stage("game.first", ForgeSettingValue.Integer(5)); var preset = _service.CreatePreset("Evening", "Partial", new[] { "game.first" }); _service.Cancel(); _service.Stage("game.second", ForgeSettingValue.Integer(8)); _service.StagePreset(preset.Id); Assert.That(State("game.first").Pending.AsInteger(), Is.EqualTo(5)); Assert.That(State("game.second").Pending.AsInteger(), Is.EqualTo(8)); Assert.That(_calls, Is.Zero); Assert.Throws<InvalidOperationException>(() => _service.DeletePreset(Guid.Empty, true)); await _service.ApplyAsync(); }

        /// <summary>Rename retains identity and duplicate receives a new one; deletion does not apply or cancel edits.</summary>
        [Test] public void A050_A052_PresetIdentityAndDeleteScope()
        { Register(First()); var preset = _service.CreatePreset("One", "", new[] { "game.first" }); _service.RenamePreset(preset.Id, "Two", "Description"); var copy = _service.DuplicatePreset(preset.Id, "Three"); Assert.That(copy.Id, Is.Not.EqualTo(preset.Id)); _service.DeletePreset(copy.Id, false); Assert.That(_service.ListPresets("", 0, 10).Count, Is.EqualTo(3)); _service.DeletePreset(copy.Id, true); Assert.That(_service.ListPresets("", 0, 10).Count, Is.EqualTo(2)); Assert.Throws<ArgumentException>(() => _service.CreatePreset("two", "", new[] { "game.first" })); }

        /// <summary>Secure XML rejects entity expansion before reading external resources.</summary>
        [Test] public void A095_DtdIsRejected()
        { Assert.Throws<System.Xml.XmlException>(() => new SettingsXmlCodec().Decode(Encoding.UTF8.GetBytes("<!DOCTYPE a [<!ENTITY x SYSTEM 'file:///not-read'>]><a>&x;</a>"), "geurts.game")); }

        /// <summary>Unknown nodes and Unicode values survive a legitimate encode.</summary>
        [Test] public void A035_A101_UnknownDataAndCommentsRoundTrip()
        { var codec = new SettingsXmlCodec(); var document = new SettingsDocument { GameId = "geurts.game" }; document.Values.Add("absent.owner.value", new SettingsStoredValue("absent.owner", 1, ForgeSettingValue.String("é & <value>"))); byte[] bytes = codec.Encode(document); string text = Encoding.UTF8.GetString(bytes).Replace("</GeurtsSettings>", "<!--keep--><Extensions><Future value=\"inert\" /></Extensions></GeurtsSettings>"); var read = codec.Decode(Encoding.UTF8.GetBytes(text), "geurts.game"); string result = Encoding.UTF8.GetString(codec.Encode(read)); Assert.That(result, Does.Contain("<!--keep-->")); Assert.That(result, Does.Contain("Future")); Assert.That(read.Values.Single().Value.Value.Text, Is.EqualTo("é & <value>")); }

        /// <summary>Newer schemas, duplicate IDs and traversal remain rejected.</summary>
        [Test] public void A096_A097_A101_UnsafeDocumentsAreRejected()
        { var codec = new SettingsXmlCodec(); var document = new SettingsDocument { GameId = "geurts.game" }; byte[] bytes = codec.Encode(document); Assert.Throws<InvalidDataException>(() => codec.Decode(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(bytes).Replace("schemaVersion=\"1\"", "schemaVersion=\"2\"")), "geurts.game")); Assert.Throws<IOException>(() => _store.Read("../outside.xml")); Assert.Throws<InvalidDataException>(() => new SettingsXmlCodec(1024).Decode(new byte[1025], "geurts.game")); }

        /// <summary>Three-way merging preserves independent local and external changes.</summary>
        [Test] public void A109_A110_ThreeWayMergeDoesNotReplaceWholeState()
        { var baseline = new SettingsDocument { GameId = "geurts.game" }; baseline.Values["game.first"] = Stored(1); baseline.Values["game.second"] = Stored(2); var local = baseline.Copy(); local.Values["game.first"] = Stored(5); var external = baseline.Copy(); external.Values["game.second"] = Stored(8); var merge = new SettingsMerge(baseline, local, external, "hash", 0); Assert.That(merge.Conflicts, Is.Empty); var result = merge.Resolve(null); Assert.That(result.Values["game.first"].Value.AsInteger(), Is.EqualTo(5)); Assert.That(result.Values["game.second"].Value.AsInteger(), Is.EqualTo(8)); }

        /// <summary>External removal conflicts with a local change and needs an explicit reset resolution.</summary>
        [Test] public void A111_DeletionIsAnExplicitResetConflict()
        { var baseline = new SettingsDocument { GameId = "geurts.game" }; baseline.Values["game.first"] = Stored(1); var local = baseline.Copy(); local.Values["game.first"] = Stored(5); var external = baseline.Copy(); external.Values.Clear(); var merge = new SettingsMerge(baseline, local, external, "hash", 0); Assert.That(merge.Conflicts.Count, Is.EqualTo(1)); Assert.Throws<InvalidOperationException>(() => merge.Resolve(null)); Assert.That(merge.Resolve(new Dictionary<string, SettingsStoredValue> { ["game.first"] = null }).Values, Is.Empty); }
        /// <summary>Creates a persisted integer value using the fixture owner and definition version.</summary>
        /// <param name="value">The setting's numeric value.</param>
        /// <returns>The stored value for use in fixture documents.</returns>
        private static SettingsStoredValue Stored(int value) => new SettingsStoredValue("game.tests", 1, ForgeSettingValue.Integer(value));
    }
}
