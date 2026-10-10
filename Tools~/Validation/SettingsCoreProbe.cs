// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using UnityEngine;

/// <summary>Supplies the isolated settings core probe validation workflow; it is not imported as ordinary package functionality.</summary>
public sealed class SettingsCoreProbe : MonoBehaviour
{
    private SettingsService _service;
    private int _value = 1;
    private async void Start()
    {
        string evidence = Path.GetFullPath(Path.Combine(Application.dataPath, "../Evidence")); Directory.CreateDirectory(evidence);
        try
        {
            _service = new SettingsService(); _service.ConfigureStorage(new SettingsFileStore(Path.Combine(evidence, "CorePlayerData")));
            _service.Register(new SettingsProvider("game.core", new[] { new ForgeSettingRegistration(new ForgeSettingDescriptor("game.core.value", "game.core", "Value", "Standalone core receiver", ForgeSettingValue.Integer(1)), new SettingsValueAdapter(() => ForgeSettingValue.Integer(_value), value => _value = value.AsInteger())) }));
            await _service.InitializeAsync();
            bool reload = Environment.GetCommandLineArgs().Contains("--verify-load");
            if (reload) { if (_value != 2) throw new Exception("Saved core value was not restored."); }
            else { _service.Stage("game.core.value", ForgeSettingValue.Integer(2)); if (_value != 1) throw new Exception("Staging changed the effect."); var result = await _service.ApplyAsync(); if (!result.Saved || _value != 2) throw new Exception("Apply/save failed."); }
            File.WriteAllText(Path.Combine(evidence, reload ? "reload.txt" : "core.txt"), "PASS: Settings + God IL2CPP player without UI, Audio, Diagnostics, Scene Loading or URP. " + (reload ? "New-process reload." : "Stage/Apply/save."));
            Application.Quit(0);
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(evidence, "failure.txt"), error.ToString()); Application.Quit(1); }
    }
    private void OnDestroy() { _service?.Dispose(); }
}
