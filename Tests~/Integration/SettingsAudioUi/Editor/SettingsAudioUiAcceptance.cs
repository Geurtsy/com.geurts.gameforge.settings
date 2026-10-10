// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.Audio;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using Geurts.GameForge.UserInterface;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.UIElements;
using SettingsService = Geurts.GameForge.Settings.SettingsService;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;

namespace Geurts.ReleaseIntegration
{
    /// <summary>Opt-in background acceptance across immutable Git-installed production packages and a real native FMOD VCA backend.</summary>
    public sealed class SettingsAudioUiAcceptance
    {
        private const string Music = "geurts.audio.musicVolume";
        private string _root, _company, _product;
        private FMOD.Studio.System _system;
        private BrickRegistry _registry;
        private AudioService _audio;
        private SettingsService _settings;
        private FMOD.Studio.VCA[] _mixers;

        /// <summary>Creates isolated fixture inputs and captures state needed for restoration after this test.</summary>
        [SetUp]
        public void SetUp()
        {
            Assert.That(Application.isBatchMode, Is.True, "This suite must remain in an isolated background Editor.");
            _company = PlayerSettings.companyName; _product = PlayerSettings.productName;
            PlayerSettings.companyName = "GeurtsReleaseValidation";
            PlayerSettings.productName = "SettingsAudioUiAcceptance";
            _root = Path.Combine(Path.GetTempPath(), "GeurtsReleaseIntegration", Guid.NewGuid().ToString("N"));
            Check(FMOD.Studio.System.create(out _system));
            Check(_system.getCoreSystem(out var core)); Check(core.setOutput(FMOD.OUTPUTTYPE.NOSOUND_NRT));
            Check(_system.initialize(64, FMOD.Studio.INITFLAGS.SYNCHRONOUS_UPDATE, FMOD.INITFLAGS.NORMAL, IntPtr.Zero));
            string banks = Environment.GetEnvironmentVariable("GEURTS_AUDIO_TEST_BANKS");
            Assert.That(Directory.Exists(banks), Is.True, "Use an owned FMOD 2.03.14 synthetic-bank fixture.");
            foreach (string bank in Directory.GetFiles(banks, "*.bank")) Check(_system.loadBankFile(bank, FMOD.Studio.LOAD_BANK_FLAGS.NORMAL, out _));
        }

        /// <summary>Restores retained fixture state and removes only resources created by this test.</summary>
        [TearDown]
        public void TearDown()
        {
            try
            {
                if (_audio != null) SetField(_audio, "_backend", null);
                _registry?.Dispose(); _registry = null; _settings = null; _audio = null;
                if (_system.isValid()) Check(_system.release());
            }
            finally
            {
                PlayerSettings.companyName = _company; PlayerSettings.productName = _product;
                string parent = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "GeurtsReleaseIntegration")) + Path.DirectorySeparatorChar;
                Assert.That(Path.GetFullPath(_root).StartsWith(parent, StringComparison.OrdinalIgnoreCase), Is.True);
                if (Directory.Exists(_root)) Directory.Delete(_root, true);
            }
        }

        /// <summary>Asserts real Ui Views Stage Cancel Apply And Reload Native Volume With One Writer using isolated fixture state.</summary>
        /// <param name="settingsFirst">Caller-supplied bool input selecting the settings first for this operation.</param>
        [TestCase(true), TestCase(false)]
        public void RealUiViewsStageCancelApplyAndReloadNativeVolumeWithOneWriter(bool settingsFirst)
        {
            StartBricks(settingsFirst);
            AttachNativeBackend();
            Complete(_settings.InitializeAsync());
            string settingsFile = Path.Combine(_root, "Settings", "CurrentSettings.xml");
            string audioFolder = Path.Combine(Application.persistentDataPath, "GeurtsGameForge");
            string[] audioFilesBefore = Fingerprints(audioFolder);
            Assert.That(_settings.Snapshot().Count, Is.EqualTo(6));
            Assert.That(File.Exists(settingsFile), Is.False, "Startup activation does not create a preference override.");
            AssertGain(1);

            var window = ScriptableObject.CreateInstance<ReleaseAcceptanceWindow>();
            window.Show(); // Hidden batch Editor panel for real event dispatch; no desktop input or visual acceptance claim.
            try
            {
                using (var first = new UiSettingsBinding(_settings, Music))
                using (var second = new UiSettingsBinding(_settings, Music))
                {
                    window.rootVisualElement.Add(first.Root); window.rootVisualElement.Add(second.Root);
                    var firstSlider = first.Root.Q<Slider>("value"); var secondSlider = second.Root.Q<Slider>("value");
                    Assert.That(firstSlider, Is.Not.Null, "The Audio descriptor must select the existing slider renderer.");
                    Assert.That(secondSlider, Is.Not.Null);
                    Assert.That(_settings.HasPending, Is.False, "UI hydration must remain silent.");
                    firstSlider.value = .65f;
                    Assert.That(secondSlider.value, Is.EqualTo(.65f));
                    Assert.That(_settings.HasPending, Is.True); AssertGain(1);
                    Assert.That(File.Exists(settingsFile), Is.False, "Moving a slider stages only.");
                    _settings.Cancel(); Assert.That(firstSlider.value, Is.EqualTo(1)); AssertGain(1);
                    Assert.That(File.Exists(settingsFile), Is.False, "Cancel must not write preferences.");
                    firstSlider.value = .65f;
                    var apply = _settings.ApplyAsync(); Complete(apply);
                    Assert.That(apply.Result.Saved, Is.True, apply.Result.Error);
                    Assert.That(apply.Result.Outcomes[Music], Is.EqualTo("Applied"));
                    Assert.That(_settings.HasPending, Is.False); AssertGain(.65f);
                    Assert.That(File.ReadAllText(settingsFile), Does.Contain(Music));
                    Assert.That(_audio.Preferences.SetVolume(FORGE_AUDIO_CATEGORY.MUSIC, .1f).Accepted, Is.False);
                    Assert.That(Fingerprints(audioFolder), Is.EqualTo(audioFilesBefore), "Only Settings owns persistence while connected.");
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(window); }

            byte[] acceptedFile = File.ReadAllBytes(settingsFile);
            _registry.Unregister(SettingsBrick.PackageId);
            _registry.Register(new SettingsBrick());
            Assert.That(_registry.TryGet<IForgeSettingsService>(out var replacement), Is.True);
            _settings = (SettingsService)replacement;
            _settings.ConfigureStorage(new SettingsFileStore(Path.Combine(_root, "Settings")));
            Check(_mixers[1].setVolume(.25f));
            Complete(_settings.InitializeAsync());
            AssertGain(.65f);
            Assert.That(File.ReadAllBytes(settingsFile), Is.EqualTo(acceptedFile), "Reload must preserve accepted bytes.");
            Assert.That(Fingerprints(audioFolder), Is.EqualTo(audioFilesBefore));
        }

        /// <summary>Asserts backend Prepared After Settings Initialization Activates Accepted Values And Retains Draft using isolated fixture state.</summary>
        /// <param name="settingsFirst">Caller-supplied bool input selecting the settings first for this operation.</param>
        [TestCase(true), TestCase(false)]
        public void BackendPreparedAfterSettingsInitializationActivatesAcceptedValuesAndRetainsDraft(bool settingsFirst)
        {
            StartBricks(settingsFirst);
            Complete(_settings.InitializeAsync());
            Assert.That(_settings.Snapshot().All(s => !s.Available), Is.True);
            Assert.That(_settings.Stage(Music, ForgeSettingValue.Float(.4)), Is.Null);
            AttachNativeBackend();
            Assert.That((bool)typeof(SettingsService).GetProperty("HasNewProviders", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(_settings), Is.True,
                "Audio becoming READY must notify the Settings provider lifecycle.");
            Complete((Task)typeof(SettingsService).GetMethod("ActivateNewProvidersAsync", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_settings, new object[] { CancellationToken.None }));
            AssertGain(1);
            var state = _settings.Snapshot().Single(s => s.Definition.Id == Music);
            Assert.That(state.Available, Is.True); Assert.That(state.Pending, Is.EqualTo(ForgeSettingValue.Float(.4)));
            Assert.That(state.Effective, Is.EqualTo(ForgeSettingValue.Float(1)));
            Assert.That(File.Exists(Path.Combine(_root, "Settings", "CurrentSettings.xml")), Is.False);
            _registry.Unregister(AudioBrick.PackageId); _audio = null;
            state = _settings.Snapshot().Single(s => s.Definition.Id == Music);
            Assert.That(state.Available, Is.False); Assert.That(state.Pending, Is.EqualTo(ForgeSettingValue.Float(.4)));
        }

        /// <summary>Asserts installed Peers Resolve From Immutable Git Sources using isolated fixture state.</summary>
        [Test]
        public void InstalledPeersResolveFromImmutableGitSources()
        {
            var packages = PackageInfo.GetAllRegisteredPackages().Where(p => p.name.StartsWith("com.geurts.gameforge.", StringComparison.Ordinal)).ToArray();
            foreach (string required in new[] { "com.geurts.gameforge.god", "com.geurts.gameforge.settings", "com.geurts.gameforge.audio", "com.geurts.gameforge.audio.fmod", "com.geurts.gameforge.userinterface" })
                Assert.That(packages.Any(package => package.name == required), Is.True, required + " must be explicitly installed in this integration fixture.");
            foreach (var package in packages)
            {
                Assert.That(package.source, Is.EqualTo(PackageSource.Git), package.name);
                Assert.That(package.packageId, Does.Match("#[0-9a-f]{40}$"), package.name);
            }
        }

        private void StartBricks(bool settingsFirst)
        {
            _registry = new BrickRegistry(new BrickSettingsStore(Path.Combine(_root, "God")));
            _registry.Register(new TestGod());
            if (settingsFirst) _registry.Register(new SettingsBrick());
            _registry.Register(new AudioBrick());
            if (!settingsFirst) _registry.Register(new SettingsBrick());
            Assert.That(_registry.TryGet<IForgeAudioPlayback>(out var audio), Is.True);
            Assert.That(_registry.TryGet<IForgeSettingsService>(out var settings), Is.True);
            _audio = (AudioService)audio; _settings = (SettingsService)settings;
            _settings.ConfigureStorage(new SettingsFileStore(Path.Combine(_root, "Settings")));
        }

        private void AttachNativeBackend()
        {
            var backend = new FmodAudioBackend(); SetField(_audio, "_backend", backend);
            _mixers = (FMOD.Studio.VCA[])typeof(FmodAudioBackend).GetField("_mixers", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(backend);
            string[] names = { "Master", "Music", "SoundEffects", "Ambience", "Interface", "Dialogue" };
            for (int i = 0; i < names.Length; i++) { Check(_system.getVCA("vca:/Geurts" + names[i], out _mixers[i])); Check(_mixers[i].setVolume(.25f)); }
            typeof(AudioService).GetMethod("SetState", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_audio, new object[] { FORGE_AUDIO_STATE.READY });
        }

        private void AssertGain(float expected)
        { Check(_mixers[1].getVolume(out float volume)); Assert.That(volume, Is.EqualTo(expected).Within(.00001)); }
        private static void Complete(Task task)
        { Assert.That(task.IsCompleted, Is.True, "Synchronous native VCA/file operation unexpectedly requires an Editor frame."); task.GetAwaiter().GetResult(); }
        private static void SetField(object owner, string name, object value)
            => owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(owner, value);
        private static void Check(FMOD.RESULT result) => Assert.That(result, Is.EqualTo(FMOD.RESULT.OK));
        private static string[] Fingerprints(string folder)
        {
            if (!Directory.Exists(folder)) return Array.Empty<string>();
            using (var hash = System.Security.Cryptography.SHA256.Create())
                return Directory.GetFiles(folder, "*", SearchOption.AllDirectories).OrderBy(p => p, StringComparer.Ordinal)
                    .Select(p => p + ":" + Convert.ToBase64String(hash.ComputeHash(File.ReadAllBytes(p)))).ToArray();
        }
        private sealed class TestGod : IBrick
        {
            public string Id => BrickHost.GodId; public string DisplayName => "Isolated God contracts"; public string Version => "0.20.0";
            public string[] Dependencies => Array.Empty<string>(); public void Start(BrickContext context) { } public void Stop() { }
        }
    }
    /// <summary>Exercises Release Acceptance Window behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class ReleaseAcceptanceWindow : EditorWindow { }
}
