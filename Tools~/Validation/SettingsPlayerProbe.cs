// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using Geurts.GameForge.UserInterface;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Supplies the isolated settings player probe validation workflow; it is not imported as ordinary package functionality.</summary>
public sealed class SettingsPlayerProbe : MonoBehaviour
{
    public PanelSettings Panel;
    private SettingsService _service;
    private ScreenNavigator _navigator;
    private UiSettingsScreen _screen;
    private UiSettingsBinding _manual;
    private UiAppearanceService _appearance;
    private UiTheme _theme;
    public SettingsAppliedValue Receiver;
    public Transform Demo;
    private float _aggression => Receiver.Number;
    private string _evidence;
    private async void Start()
    {
        try
        {
            Application.runInBackground = true;
            _evidence = Path.GetFullPath(Path.Combine(Application.dataPath, "../Evidence")); Directory.CreateDirectory(_evidence);
            string session = Environment.GetCommandLineArgs().FirstOrDefault(arg => arg.StartsWith("--session="))?.Substring(10) ?? "interactive";
            _service = new SettingsService(new SettingsOptions { GameId = "geurts.validation.settings" });
            _service.ConfigureStorage(new SettingsFileStore(Path.Combine(_evidence, session)));
            var display = new SettingsDisplayAdapter();
            _service.Register(Receiver.CreateProvider());
            _service.Register(new SettingsProvider("game.validation", new[] {
                new ForgeSettingRegistration(new ForgeSettingDescriptor("game.demo.background", "game.validation", "Run while unfocused", "Keep this validation player running while another window is active.", ForgeSettingValue.Boolean(true), "Performance"), SettingsAdapters.Create("performance.runInBackground")),
                new ForgeSettingRegistration(new ForgeSettingDescriptor("game.demo.display", "game.validation", "Display", "Primary Windows display trial with Keep / Revert and a real-time deadline.", SettingsDisplayAdapter.Encode(960, 720, FullScreenMode.Windowed), "Display", displayRisky: true), new SettingsValueAdapter(() => SettingsDisplayAdapter.Encode(960, 720, FullScreenMode.Windowed), value => { }, availability: () => "Desktop checks were waived; display effects are excluded from this automated player fixture."))
            }));
            await _service.InitializeAsync();
            bool load = Environment.GetCommandLineArgs().Contains("--verify-load");
            if (load)
            { Require(Math.Abs(_aggression - 2) < 0.001f, "Cross-process saved value"); File.WriteAllText(Path.Combine(_evidence, "reload.txt"), "PASS: aggression restored to 2 in a new Windows process."); Application.Quit(0); return; }
            if (Environment.GetCommandLineArgs().Contains("--self-test"))
            {
                var probeDocument = gameObject.AddComponent<UIDocument>(); probeDocument.panelSettings = Panel;
                _manual = new UiSettingsBinding(_service, "game.demo.aggression");
                probeDocument.rootVisualElement.Add(_manual.Root);
                using (var second = new UiSettingsBinding(_service, "game.demo.aggression"))
                {
                    probeDocument.rootVisualElement.Add(second.Root);
                    await Awaitable.NextFrameAsync();
                    var value = _manual.Root.Q<DoubleField>("value");
                    Require(value != null && value.value == 1, "Player UI binding hydrates the authored value");
                    value.value = 2;
                    Require(second.Root.Q<DoubleField>("value").value == 2, "Player UI bindings share pending edits");
                    Require(_aggression == 1, "UI Stage must be inert");
                }
                var result = await _service.ApplyAsync(); Require(result.Saved && _aggression == 2, "Apply and save");
                _service.Stage("game.demo.aggression", ForgeSettingValue.Float(3)); _service.Cancel(); Require(_aggression == 2, "Cancel retains accepted value");
                for (int frame = 0; frame < 15; frame++) await Awaitable.NextFrameAsync(); Require(Demo.position.x > 0, "Authored sample consumes the real applied receiver");
                var preset = _service.CreatePreset("Validation partial", "One setting only", new[] { "game.demo.aggression" });
                Require(_service.ExportPreset(preset.Id).Length > 0, "Validated preset export");
                File.WriteAllText(Path.Combine(_evidence, "player-tests.txt"), "PASS: Windows Player shared UI bindings / Stage / Apply / save / Cancel / preset export. Unity " + Application.unityVersion + ". Display " + display.Read().Text);
                Application.Quit(0); return;
            }
            var document = gameObject.AddComponent<UIDocument>(); document.panelSettings = Panel;
            _theme = ScriptableObject.CreateInstance<UiTheme>(); _appearance = new UiAppearanceService(_theme, new BrickSettingsStore(Path.Combine(_evidence, "Appearance")));
            _navigator = new ScreenNavigator(document.rootVisualElement);
            _navigator.Register(new ScreenDefinition("caller", () =>
            {
                var root = new VisualElement(); root.style.flexGrow = 1; root.style.backgroundColor = new Color(0.04f, 0.07f, 0.09f); root.style.paddingLeft = 18; root.style.paddingTop = 18;
                root.Add(new Label("Settings validation - isolated Windows player"));
                root.Add(new Button(() => _screen.Open()) { text = "Open Settings" });
                root.Add(new Label("Manual view of the same aggression setting")); _manual = new UiSettingsBinding(_service, "game.demo.aggression"); root.Add(_manual.Root);
                _appearance.Apply(root); return root;
            }));
            _screen = new UiSettingsScreen(_navigator, _service, appearance: _appearance); _navigator.Open("caller"); _screen.Open();
        }
        catch (Exception error) { Debug.LogException(error); if (_evidence != null) File.WriteAllText(Path.Combine(_evidence, "failure.txt"), error.ToString()); Application.Quit(1); }
    }
    private static void Require(bool condition, string label) { if (!condition) throw new InvalidOperationException("Failed: " + label); }
    private void OnDestroy() { _manual?.Dispose(); _screen?.Dispose(); _navigator?.Dispose(); _appearance?.Dispose(); _service?.Dispose(); if (_theme != null) Destroy(_theme); }
}
