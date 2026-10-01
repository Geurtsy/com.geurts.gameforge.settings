// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using UnityEngine;

/// <summary>Executes acceptance assertions in a real player and exits without desktop interaction.</summary>
public sealed class SettingsUxProbe : MonoBehaviour
{
    public SettingsUxConsumer Consumer;
    public SettingsTargetConnection AssetConnection;
    public SettingsTargetConnection ComponentConnection;
    private readonly List<string> _checks = new List<string>();
    private void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); _checks.Add("PASS " + message); }
    private async void Start()
    {
        string evidence = Environment.GetCommandLineArgs().FirstOrDefault(arg => arg.StartsWith("--evidence=", StringComparison.Ordinal))?.Substring(11);
        try
        {
            if (!BrickHost.Current.TryGet<IForgeSettingsService>(out var service)) throw new InvalidOperationException("Settings service unavailable.");
            float deadline = Time.realtimeSinceStartup + 20;
            while (service.Snapshot().Any(state => state.Effective == null) || service.Snapshot().Count < 5)
            { if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Settings startup did not activate the connected fields: " + string.Join("; ", service.Snapshot().Select(state => state.Definition.Id + ": " + state.Message)) + " / " + AssetConnection.Status + " / " + ComponentConnection.Status); await Task.Yield(); }
            Check(Consumer.RedirectedBeforeAwake, "consumer reference redirected before Awake");
            Check(Consumer.Configuration == AssetConnection.RuntimeTarget && Consumer.Configuration != Consumer.Authored, "game consumes owned runtime ScriptableObject");
            Check(Consumer.Authored.Speed == 4, "authored source remains unchanged after startup");
            Check(service.Stage("game.asset.speed", ForgeSettingValue.Float(12.5)) == null, "stage float");
            Check(service.Stage("game.component.count", ForgeSettingValue.Integer(19)) == null, "stage nested integer");
            Check(service.Stage("game.asset.mode", ForgeSettingValue.String("Fast", true)) == null, "stage enum identity");
            Check(service.Stage("game.asset.enabled", ForgeSettingValue.Boolean(false)) == null, "stage Boolean");
            Check(service.Stage("game.asset.text", ForgeSettingValue.String("player text")) == null, "stage bounded string");
            await service.ApplyAsync();
            Check(Consumer.Speed == 12.5f && Consumer.Count == 19, "real consumer and nested struct reflect Apply");
            Check(Consumer.Configuration.ModeName == "Fast" && !Consumer.Configuration.Enabled && Consumer.Configuration.Text == "player text", "enum, Boolean and string reflect Apply in the consumed copy");
            Check(Consumer.Authored.Speed == 4, "source remains unchanged after Apply");
            service.Stage("game.asset.speed", ForgeSettingValue.Float(20)); service.Cancel();
            Check(Consumer.Speed == 12.5f, "Cancel has no target effect");
            var runtime = Consumer.Configuration; AssetConnection.enabled = false;
            Check(Consumer.Configuration == Consumer.Authored, "owned consumer reference restored on disable");
            await Task.Yield(); Check(runtime == null, "owned clone destroyed after reference restoration");
            AssetConnection.enabled = true;
            deadline = Time.realtimeSinceStartup + 5;
            while (Consumer.Speed != 12.5f) { if (Time.realtimeSinceStartup > deadline) throw new TimeoutException("Reconnected target did not restore accepted value."); await Task.Yield(); }
            Check(Consumer.Speed == 12.5f, "reconnection activates accepted value");
            ComponentConnection.enabled = false; Check(Consumer.Count == 2, "component baseline restored by its owner");
            Check(Consumer.Authored.Speed == 4, "source unchanged through teardown/reconnect");
            if (evidence != null) File.WriteAllLines(evidence, new[] { "PASS", "Unity=" + Application.unityVersion }.Concat(_checks));
            Application.Quit(0);
        }
        catch (Exception error) { if (evidence != null) File.WriteAllText(evidence, "FAIL\n" + string.Join("\n", _checks) + "\n" + error); ForgeLog.Exception(error, this, "Settings"); Application.Quit(1); }
    }
}
