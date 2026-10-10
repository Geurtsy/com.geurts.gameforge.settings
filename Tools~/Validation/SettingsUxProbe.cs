// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using Geurts.GameForge.UserInterface;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

/// <summary>Self-running player acceptance. It never activates a desktop window or injects operating-system input.</summary>
public sealed class SettingsUxProbe : MonoBehaviour
{
    public SettingsUxConsumer Consumer;
    public SettingsTargetConnection AssetConnection;
    public SettingsTargetConnection ComponentConnection;
    public GameObject GameplayPrefab;
    public UserInterfaceHost PanelHost, DocumentHost;
    private int _menuCallbacks;
    private readonly List<string> _checks = new List<string>();
    /// <summary>Records a test menu callback for the owning no-code acceptance probe.</summary>
    public void RecordMenuCallback() { _menuCallbacks++; }
    private void Check(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); _checks.Add("PASS " + message); }
    private async Task Wait(Func<bool> ready, string message)
    { double deadline = Time.realtimeSinceStartupAsDouble + 20; while (!ready()) { if (Time.realtimeSinceStartupAsDouble > deadline) throw new TimeoutException(message + " / " + AssetConnection?.Status + " / " + PanelHost?.Status + " / " + DocumentHost?.Status); await Task.Yield(); } }
    private async void Start()
    {
        string evidence = Environment.GetCommandLineArgs().FirstOrDefault(arg => arg.StartsWith("--evidence=", StringComparison.Ordinal))?.Substring(11);
        try
        {
            if (!BrickHost.Current.TryGet<IForgeSettingsService>(out var service)) throw new InvalidOperationException("Settings service unavailable.");
            await Wait(() => service.Snapshot().Count >= 5 && service.Snapshot().All(state => state.Effective != null), "Connected fields did not activate");
            Check(Consumer.RedirectedBeforeAwake, "consumer reference redirected before Awake");
            Check(Consumer.Configuration == AssetConnection.RuntimeTarget && Consumer.Configuration != Consumer.Authored, "game consumes owned runtime ScriptableObject");
            Check(Consumer.Authored.Speed == 4, "authored source stays unchanged after startup");
            if (Environment.GetCommandLineArgs().Contains("--verify-persisted"))
            {
                Check(Consumer.Speed == 12.5f && Consumer.Count == 19, "fresh process activates durable numeric values");
                Check(Consumer.Configuration.ModeName == "Fast" && !Consumer.Configuration.Enabled && Consumer.Configuration.Text == "player text", "fresh process activates durable enum Boolean and text");
                Check(service.Snapshot().All(state => state.IsSaved && state.Pending == null), "fresh process restores saved state without a pending draft");
            }
            else
            {
                Check(service.Stage("game.asset.speed", ForgeSettingValue.Float(12.5)) == null, "stage float");
                Check(service.Stage("game.component.count", ForgeSettingValue.Integer(19)) == null, "stage nested integer");
                Check(service.Stage("game.asset.mode", ForgeSettingValue.String("Fast", true)) == null, "stage enum identity");
                Check(service.Stage("game.asset.enabled", ForgeSettingValue.Boolean(false)) == null, "stage Boolean");
                Check(service.Stage("game.asset.text", ForgeSettingValue.String("player text")) == null, "stage bounded string");
                var applied = await service.ApplyAsync(); Check(applied.Saved && string.IsNullOrEmpty(applied.Error), "accepted changes persisted: " + applied.Error + " " + string.Join("; ", applied.Outcomes.Select(pair => pair.Key + "=" + pair.Value)));
                Check(Consumer.Speed == 12.5f && Consumer.Count == 19, "real consumer and nested struct reflect Apply");
                Check(Consumer.Configuration.ModeName == "Fast" && !Consumer.Configuration.Enabled && Consumer.Configuration.Text == "player text", "all required types reach the consumed copy");
                Check(Consumer.Authored.Speed == 4, "source unchanged after Apply");
                service.Stage("game.asset.speed", ForgeSettingValue.Float(20)); service.Cancel(); Check(Consumer.Speed == 12.5f, "Cancel has no target effect");
            }
            await CheckMenu(PanelHost, service, "Panel Renderer");
            PanelHost.gameObject.SetActive(false); DocumentHost.gameObject.SetActive(true);
            await CheckMenu(DocumentHost, service, "UI Document");
            DocumentHost.gameObject.SetActive(false);
            if (!Environment.GetCommandLineArgs().Contains("--verify-persisted"))
            {
                service.Stage("game.asset.speed", ForgeSettingValue.Float(15)); var runtime = Consumer.Configuration; AssetConnection.enabled = false;
                Check(Consumer.Configuration == Consumer.Authored, "owned consumer reference restored on disable");
                await Task.Yield(); Check(runtime == null, "owned clone destroyed after restoration");
                AssetConnection.enabled = true; await Wait(() => Consumer.Speed == 12.5f, "Reconnected target did not reactivate accepted value");
                Check(service.Snapshot().Single(state => state.Definition.Id == "game.asset.speed").Pending?.AsNumber() == 15, "reconnect preserves but does not apply a pending edit"); service.Cancel();
                var replacement = Instantiate(Consumer.Authored); SettingsFieldPath.Resolve(typeof(SettingsUxConsumer), "_configuration", true).WriteObject(Consumer, replacement);
                Check(!service.Snapshot().Single(state => state.Definition.Id == "game.asset.speed").Available, "replacement consumer reference withdraws availability");
                AssetConnection.enabled = false; Check(Consumer.Configuration == replacement, "teardown preserves replacement owner's reference");
                SettingsFieldPath.Resolve(typeof(SettingsUxConsumer), "_tuning._count").Write(Consumer, ForgeSettingValue.Integer(23)); ComponentConnection.enabled = false;
                Check(Consumer.Count == 23, "component teardown preserves replacement owner's value"); Destroy(replacement);
                var scope = Consumer.transform.root.gameObject; var scene = SceneManager.CreateScene("settings_target_unload"); SceneManager.MoveGameObjectToScene(scope, scene);
                var unload = SceneManager.UnloadSceneAsync(scene); while (!unload.isDone) await Task.Yield();
                Check(!service.Snapshot().Single(state => state.Definition.Id == "game.component.count").Available, "scene unload withdraws target availability");
                var instance = Instantiate(GameplayPrefab); Consumer = instance.GetComponentInChildren<SettingsUxConsumer>();
                AssetConnection = instance.GetComponentsInChildren<SettingsTargetConnection>().Single(connection => connection.Source is ScriptableObject);
                ComponentConnection = instance.GetComponentsInChildren<SettingsTargetConnection>().Single(connection => connection.Source is Component);
                await Wait(() => Consumer.Speed == 12.5f && Consumer.Count == 19, "Prefab reconnection did not restore durable values");
                Check(Consumer.RedirectedBeforeAwake, "spawned provider prefab redirects its actual consumer before Awake");
                Check(instance.GetComponent<SettingsProviderHost>().Sources.Count == 2, "prefab retains one host and the exact source references");
                BrickHost.Current.SetEnabled(SettingsBrick.PackageId, false); await Task.Yield();
                Check(Consumer.Configuration == Consumer.Authored && Consumer.Count == 2 && AssetConnection.RuntimeTarget == null, "module stop releases owned values and clones");
                BrickHost.Current.SetEnabled(SettingsBrick.PackageId, true); await Wait(() => BrickHost.Current.TryGet<IForgeSettingsService>(out _) && Consumer.Speed == 12.5f && Consumer.Count == 19, "Module restart did not reactivate saved values");
                Check(Consumer.Authored.Speed == 4, "source unchanged through unload replacement and module restart");
                await CheckDisagreement();
            }
            if (evidence != null) File.WriteAllLines(evidence, new[] { "PASS", "Unity=" + Application.unityVersion, "Data=" + Application.persistentDataPath }.Concat(_checks));
            Application.Quit(0);
        }
        catch (Exception error) { if (evidence != null) File.WriteAllText(evidence, "FAIL\n" + string.Join("\n", _checks) + "\n" + error); ForgeLog.Exception(error, this, "Settings"); Application.Quit(1); }
    }
    private async Task CheckMenu(UserInterfaceHost host, IForgeSettingsService service, string path)
    {
        await Wait(() => host.Navigator != null && host.GetComponent<UiSettingsConnection>().Status.StartsWith("Ready", StringComparison.Ordinal), path + " did not connect");
        Check(host.Navigator.CurrentView.panel != null, path + " uses its actual runtime panel");
        var button = host.Navigator.CurrentView.Q<Button>("settings"); Check(button != null, path + " retains authored menu button");
        int priorCallbacks = _menuCallbacks;
        using (var submit = NavigationSubmitEvent.GetPooled()) button.SendEvent(submit);
        await Task.Yield();
        Check(host.Navigator.CurrentId == "auto_settings_menu", path + " selected route opens the real menu instead of Settings Demo");
        Check(_menuCallbacks == priorCallbacks + 1, path + " preserves unrelated persistent action callback exactly once");
        var view = host.Navigator.CurrentView; var rows = view.Q<ListView>().itemsSource.Cast<ForgeSettingState>().ToArray();
        Check(rows.Length == 2 && rows.Any(row => row.Definition.Id == "game.asset.speed") && rows.Any(row => row.Definition.Id == "game.asset.enabled"), path + " selected catalogue determines runtime rows");
        Check(view.Query<Button>().ToList().Any(item => item.text == "Apply Changes") && view.Query<Button>().ToList().Any(item => item.text == "Cancel Changes") && view.Query<Button>().ToList().Any(item => item.text == "Back"), path + " has Apply Cancel and Back");
        service.Stage("game.asset.speed", ForgeSettingValue.Float(25)); Check(service.Validate().Any(conflict => conflict.Settings.Contains("game.component.count")), path + " preserves hidden-definition validation"); service.Cancel();
        host.Back(); Check(host.Navigator.CurrentId == "main", path + " returns to the existing menu");
        host.OpenSettings(); Check(host.Navigator.CurrentId == "settings", path + " keeps Settings Demo separate"); host.Back();
    }
    private async Task CheckDisagreement()
    {
        using (var service = new SettingsService())
        using (var store = new SettingsMemoryStore())
        {
            var value = ForgeSettingValue.Float(1); var definition = new ForgeSettingDescriptor("game.readback.value", "game.readback", "Readback", "Owner disagreement", value, minimum: 0, maximum: 10);
            service.ConfigureStorage(store);
            using (service.Register(new SettingsProvider("game.readback", new[] { new ForgeSettingRegistration(definition, new SettingsValueAdapter(() => value, candidate => value = ForgeSettingValue.Float(Math.Min(2, candidate.AsNumber())))) })))
            {
                await service.InitializeAsync(); service.Stage(definition.Id, ForgeSettingValue.Float(8)); await service.ApplyAsync();
                Check(service.Snapshot().Single().Effective.AsNumber() != 8, "owner readback disagreement never falsely reports requested Applied Value");
            }
        }
    }
}
