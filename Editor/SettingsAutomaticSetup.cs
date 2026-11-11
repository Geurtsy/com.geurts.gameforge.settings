// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Explicit targets for a bulk setup; opening the panel never creates these objects.</summary>
    [Serializable]
    public sealed class SettingsAutomaticSetupRequest
    {
        public GameObject Scope;
        public Camera Camera;
        public Terrain Terrain;
        public PlayerInput Player;
        public string[] GameplayMaps = Array.Empty<string>();
        public SettingsCatalogue Catalogue;
        public string AssetFolder = "Assets/_Project/Settings/Settings";
        public bool IncludeDisplay = true;
        public bool IncludeInput = true;
        public bool IncludeRendering = true;
    }

    /// <summary>Optional package-owned contribution to the same automatic setup transaction.</summary>
    public interface ISettingsAutomaticSetupExtension
    {
        /// <summary>Adds supported definitions and serialized provider wiring without changing the project.</summary>
        void Contribute(SettingsAutomaticSetupPlan plan);
    }

    /// <summary>Disposable read-only proposal with explicit definitions, provider targets and freshness evidence.</summary>
    public sealed class SettingsAutomaticSetupPlan : IDisposable
    {
        public SettingsAutomaticSetupRequest Request { get; internal set; }
        public readonly List<SettingDefinition> Definitions = new List<SettingDefinition>();
        public readonly List<string> Findings = new List<string>();
        public readonly List<string> Errors = new List<string>();
        internal readonly List<SettingsAutomaticSource> Sources = new List<SettingsAutomaticSource>();
        internal readonly List<UnityEngine.Object> Dependencies = new List<UnityEngine.Object>();
        internal SettingsAutomaticSetupConnection Existing;
        internal string Fingerprint;
        public bool CanCommit => Fingerprint != null && Errors.Count == 0;

        /// <summary>Adds an inert definition with a captured baseline; nothing is applied to Unity.</summary>
        public SettingDefinition Add(string identifier, string owner, string label, string category, string adapter, ForgeSettingValue value,
            double minimum = 0, double maximum = 100, string[] choices = null, string group = "", bool displayRisky = false)
        {
            var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            definition.hideFlags = HideFlags.HideAndDontSave;
            definition.Configure(identifier, owner, label, "Controls " + label.ToLowerInvariant() + ". Changes take effect through Apply.", value, adapter, minimum, maximum, choices, group, displayRisky);
            definition.ConfigureMenu(category, Definitions.Count, true);
            definition.Describe(); Definitions.Add(definition); return definition;
        }

        /// <summary>Records one provider's supported serialized wiring and the objects included in stale-review checks.</summary>
        public void Connect(Type sourceType, IEnumerable<SettingDefinition> definitions, Dictionary<string, object> configuration, params UnityEngine.Object[] dependencies)
        {
            if (!typeof(SettingsProviderSource).IsAssignableFrom(sourceType)) throw new ArgumentException("A Settings provider source is required.");
            Sources.Add(new SettingsAutomaticSource { Type = sourceType, Definitions = definitions.ToArray(), Configuration = configuration });
            Dependencies.AddRange(dependencies.Where(value => value != null));
        }

        /// <summary>Releases only temporary definition drafts.</summary>
        public void Dispose()
        { foreach (var definition in Definitions) if (definition != null) UnityEngine.Object.DestroyImmediate(definition); Definitions.Clear(); Fingerprint = null; }
    }

    /// <summary>Internal provider proposal; assets replace draft references only during the guarded commit.</summary>
    internal sealed class SettingsAutomaticSource
    {
        internal Type Type;
        internal SettingDefinition[] Definitions;
        internal Dictionary<string, object> Configuration;
    }

    /// <summary>Creates built-in settings and real provider connections as one reviewed, repeatable Unity authoring operation.</summary>
    public static class SettingsAutomaticSetup
    {
        private const string EngineOwner = "automatic.settings.engine";
        private const string SceneOwner = "automatic.settings.scene";
        private const string InputOwner = "automatic.settings.input";

        /// <summary>Suggests only unambiguous loaded targets; ambiguous targets remain explicit author choices.</summary>
        public static SettingsAutomaticSetupRequest Suggest()
        {
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var objects = scene.IsValid() && scene.isLoaded ? scene.GetRootGameObjects() : Array.Empty<GameObject>();
            var existing = objects.SelectMany(root => root.GetComponentsInChildren<SettingsAutomaticSetupConnection>(true)).ToArray();
            var bootstrap = objects.SelectMany(root => root.GetComponentsInChildren<ForgeBootstrap>(true)).ToArray();
            var request = new SettingsAutomaticSetupRequest { Scope = existing.Length == 1 ? existing[0].transform.parent?.gameObject : bootstrap.Length == 1 ? bootstrap[0].gameObject : Selection.activeGameObject };
            request.Camera = Single(objects.SelectMany(root => root.GetComponentsInChildren<Camera>(true)).Where(camera => !camera.orthographic));
            request.Terrain = Single(objects.SelectMany(root => root.GetComponentsInChildren<Terrain>(true)));
            request.Player = Single(objects.SelectMany(root => root.GetComponentsInChildren<PlayerInput>(true)));
            if (request.Player != null && !string.IsNullOrEmpty(request.Player.defaultActionMap)) request.GameplayMaps = new[] { request.Player.defaultActionMap };
            if (existing.Length == 1) request.Catalogue = existing[0].Catalogue;
            return request;
        }

        /// <summary>Inspects current values and proposes complete wiring without creating assets, clones with effects, or scene objects.</summary>
        public static SettingsAutomaticSetupPlan Review(SettingsAutomaticSetupRequest request)
        {
            var plan = new SettingsAutomaticSetupPlan { Request = request };
            try
            {
                if (request == null) throw new ArgumentNullException(nameof(request));
                var blocked = ForgeSettingsAuthoring.MutationIssue() ?? ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0));
                if (blocked != null) plan.Errors.Add(blocked.ToString());
                if (request.Scope == null || EditorUtility.IsPersistent(request.Scope) || !request.Scope.scene.IsValid() || !request.Scope.scene.isLoaded)
                    throw new InvalidOperationException("Choose a loaded scene root for the providers, normally the retained bootstrap root.");
                if (!request.Scope.activeInHierarchy) plan.Errors.Add("Enable the selected provider scope before setup.");
                if (string.IsNullOrEmpty(request.AssetFolder) || !request.AssetFolder.StartsWith("Assets/_Project/", StringComparison.Ordinal)) plan.Errors.Add("Choose the new asset folder below Assets/_Project/.");
                var existing = request.Scope.GetComponentsInChildren<SettingsAutomaticSetupConnection>(true);
                if (existing.Length > 1) throw new InvalidOperationException("This scope contains multiple automatic setups. Select their individual parent scopes.");
                plan.Existing = existing.SingleOrDefault();
                if (plan.Existing != null && (plan.Existing.Catalogue == null || plan.Existing.Catalogue != request.Catalogue || plan.Existing.Host == null)) plan.Errors.Add("Select this setup's existing catalogue and repair any missing catalogue or host before continuing.");
                if (request.Catalogue != null && Resources.FindObjectsOfTypeAll<SettingsAutomaticSetupConnection>().Any(connection => connection != plan.Existing && connection.Catalogue == request.Catalogue && connection.gameObject.scene.IsValid() && connection.gameObject.scene.isLoaded)) plan.Errors.Add("This catalogue already has an automatic provider setup in another loaded scope. Select its owning scope to avoid duplicate runtime registration.");
                if (plan.Existing != null && (!plan.Existing.gameObject.activeInHierarchy || plan.Existing.Host == null || !plan.Existing.Host.enabled)) plan.Errors.Add("Enable this setup's existing provider root and host before continuing.");
                if (request.Catalogue != null && (!AssetDatabase.GetAssetPath(request.Catalogue).StartsWith("Assets/_Project/", StringComparison.Ordinal) || !AssetDatabase.GetAssetPath(request.Catalogue).Contains("/Resources/", StringComparison.Ordinal))) plan.Errors.Add("Choose a first-party Resources catalogue.");
                Engine(plan);
                Scene(plan);
                if (request.IncludeDisplay) Display(plan);
                if (request.IncludeInput) Input(plan);
                if (request.IncludeRendering)
                {
                    var extensions = TypeCache.GetTypesDerivedFrom<ISettingsAutomaticSetupExtension>().Where(type => !type.IsAbstract && !type.IsInterface).ToArray();
                    if (extensions.Length == 0) plan.Findings.Add("URP integration is unavailable. Install a compatible official URP package to create rendering settings.");
                    foreach (var type in extensions) ((ISettingsAutomaticSetupExtension)Activator.CreateInstance(type)).Contribute(plan);
                }
                ValidateDestinations(plan);
                plan.Findings.Add("Display/HDR and queued-frame controls retain their Windows, hardware and graphics-backend availability checks. Setup never changes those capabilities.");
                plan.Findings.Add("Scene connections live in the selected scope. Save that scene and keep it loaded while its settings are needed. Connect the catalogue to your UI; Apply/Cancel retain the shared transaction.");
                plan.Fingerprint = Fingerprint(plan);
            }
            catch (Exception error) { plan.Errors.Add(error.Message); }
            return plan;
        }

        /// <summary>Commits a fresh review with Undo and targeted asset saves; reused definitions and unrelated scene state are preserved.</summary>
        public static ForgeAuthoringResult Commit(SettingsAutomaticSetupPlan reviewed)
        {
            var result = new ForgeAuthoringResult();
            if (reviewed == null || !reviewed.CanCommit) { Fail(result, "Review a valid automatic setup before creating it."); return result; }
            using (var fresh = Review(reviewed.Request))
            {
                if (!fresh.CanCommit || fresh.Fingerprint != reviewed.Fingerprint) { Fail(result, "The setup or project changed after review. Review Automatic Setup again."); return result; }
                Undo.IncrementCurrentGroup(); int undo = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Automatic Settings Setup");
                var createdPaths = new List<string>(); var createdFolders = new List<string>();
                try
                {
                    var request = fresh.Request; var catalogue = request.Catalogue;
                    var definitions = new Dictionary<SettingDefinition, SettingDefinition>();
                    foreach (var draft in fresh.Definitions)
                    {
                        var existing = ExistingDefinition(draft.Id);
                        if (existing != null) { definitions.Add(draft, existing); result.Reused.Add(existing); continue; }
                        var asset = UnityEngine.Object.Instantiate(draft); asset.hideFlags = HideFlags.None;
                        CreateAsset(asset, DefinitionPath(request, draft), createdPaths, createdFolders); definitions.Add(draft, asset); result.Created.Add(asset);
                    }
                    if (catalogue == null) { catalogue = ScriptableObject.CreateInstance<SettingsCatalogue>(); CreateAsset(catalogue, CataloguePath(request), createdPaths, createdFolders); result.Created.Add(catalogue); }
                    var merged = catalogue.Definitions.Concat(definitions.Values).Distinct().ToArray();
                    if (!merged.SequenceEqual(catalogue.Definitions)) { Undo.RecordObject(catalogue, "Include automatic settings"); catalogue.Configure(merged); EditorUtility.SetDirty(catalogue); result.Changed.Add(catalogue); }
                    if (request.IncludeInput)
                    {
                        // Menu membership needs the same typed action source as the runtime provider, not duplicate definition assets.
                        Undo.RecordObject(catalogue, "Include gameplay controls");
                        catalogue.ConfigureInput(request.Player.actions, InputOwner, request.GameplayMaps);
                        EditorUtility.SetDirty(catalogue); if (!result.Changed.Contains(catalogue)) result.Changed.Add(catalogue);
                    }
                    var connection = fresh.Existing;
                    if (connection == null)
                    {
                        var root = new GameObject("CTRL_Settings_AutomaticSetup"); Undo.RegisterCreatedObjectUndo(root, "Create settings providers");
                        UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(root, request.Scope.scene);
                        Undo.SetTransformParent(root.transform, request.Scope.transform, "Set settings scope");
                        var host = Undo.AddComponent<SettingsProviderHost>(root); connection = Undo.AddComponent<SettingsAutomaticSetupConnection>(root); connection.Configure(catalogue, host); result.Created.Add(root);
                    }
                    var sources = connection.Host.Sources.ToList();
                    foreach (var proposal in fresh.Sources)
                    {
                        var matches = connection.GetComponents(proposal.Type).Cast<SettingsProviderSource>().ToArray();
                        // Volume and pipeline providers share a class; partition them by definition identity.
                        var actual = proposal.Definitions.Select(definition => definitions[definition]).ToArray();
                        var source = matches.FirstOrDefault(candidate => SourceMatches(candidate, actual));
                        if (source == null)
                        {
                            source = (SettingsProviderSource)Undo.AddComponent(connection.gameObject, proposal.Type);
                            using (var serialized = new SerializedObject(source))
                            {
                                var array = serialized.FindProperty("_definitions");
                                if (array != null) { array.arraySize = actual.Length; for (int index = 0; index < actual.Length; index++) array.GetArrayElementAtIndex(index).objectReferenceValue = actual[index]; }
                                Configure(serialized, proposal.Configuration); serialized.ApplyModifiedProperties();
                            }
                            sources.Add(source); result.Created.Add(source);
                        }
                        else
                        {
                            using (var serialized = new SerializedObject(source))
                            {
                                var array = serialized.FindProperty("_definitions");
                                if (array != null)
                                {
                                    var prior = Enumerable.Range(0, array.arraySize).Select(index => array.GetArrayElementAtIndex(index).objectReferenceValue as SettingDefinition).ToArray();
                                    var combined = prior.Concat(actual).Distinct().ToArray();
                                    if (combined.Length != prior.Length)
                                    {
                                        Undo.RecordObject(source, "Extend automatic provider"); array.arraySize = combined.Length;
                                        for (int index = 0; index < combined.Length; index++) array.GetArrayElementAtIndex(index).objectReferenceValue = combined[index];
                                        serialized.ApplyModifiedProperties(); EditorUtility.SetDirty(source); result.Changed.Add(source);
                                    }
                                    else result.Reused.Add(source);
                                }
                                else result.Reused.Add(source);
                            }
                        }
                    }
                    if (!sources.SequenceEqual(connection.Host.Sources)) { Undo.RecordObject(connection.Host, "Connect automatic providers"); connection.Host.Configure(sources.ToArray()); EditorUtility.SetDirty(connection.Host); }
                    EditorSceneManager.MarkSceneDirty(request.Scope.scene);
                    foreach (var asset in result.Created.Concat(result.Changed).Distinct().Where(EditorUtility.IsPersistent)) AssetDatabase.SaveAssetIfDirty(asset);
                    Undo.CollapseUndoOperations(undo); request.Catalogue = catalogue; result.Changed.Add(connection); return result;
                }
                catch (Exception error)
                {
                    Undo.RevertAllDownToGroup(undo);
                    foreach (string path in createdPaths.AsEnumerable().Reverse()) AssetDatabase.DeleteAsset(path);
                    foreach (string folder in createdFolders.AsEnumerable().Reverse()) if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any()) AssetDatabase.DeleteAsset(folder);
                    result.Created.Clear(); result.Changed.Clear(); Fail(result, error.Message); return result;
                }
            }
        }

        /// <summary>Adds all native scalar settings using explicit current engine baselines.</summary>
        private static void Engine(SettingsAutomaticSetupPlan plan)
        {
            string[] keys = { "performance.verticalSync", "performance.foregroundFrameRateLimit", "performance.runInBackground", "performance.renderQueueDepth", "performance.textureStreaming", "performance.textureMemoryBudget", "performance.textureStreamingConcurrency", "performance.asynchronousUploadBudget", "performance.asynchronousUploadBuffer", "graphics.textureQuality", "graphics.anisotropicFiltering", "graphics.levelOfDetailBias", "graphics.maximumLevelOfDetail" };
            string[] labels = { "Vertical sync", "Frame rate limit", "Run in background", "Render queue depth", "Texture streaming", "Texture memory budget", "Texture streaming concurrency", "Asynchronous upload time", "Asynchronous upload buffer", "Texture quality", "Anisotropic filtering", "Level of detail bias", "Maximum level of detail" };
            double[] minimum = { 0, -1, 0, -1, 0, 1, 1, 1, 2, 0, 0, 0.01, 0 };
            double[] maximum = { 4, 1000, 1, 4, 1, float.MaxValue, 1024, 33, 2047, 14, 2, 100, 7 };
            for (int index = 0; index < keys.Length; index++)
            {
                // VSync's legacy identity is required by the existing frame-cap adapter contract.
                string identifier = index == 0 ? "geurts.performance.verticalSync" : "automatic.settings." + Slug(labels[index]);
                plan.Add(identifier, EngineOwner, labels[index], index < 9 ? "Performance" : "Graphics", keys[index], SettingsAdapters.Create(keys[index]).Read(), minimum[index], maximum[index]);
            }
        }

        /// <summary>Adds camera and optional terrain settings and records their explicit scene references.</summary>
        private static void Scene(SettingsAutomaticSetupPlan plan)
        {
            var request = plan.Request; var definitions = new List<SettingDefinition>();
            if (request.Camera == null) plan.Errors.Add("Choose the camera whose field of view, view distance and occlusion culling should be controlled.");
            else
            {
                if (request.Camera.gameObject.scene != request.Scope.scene) plan.Errors.Add("Choose a camera in the selected scope's scene.");
                definitions.Add(plan.Add("automatic.settings.field_of_view", SceneOwner, "Field of view", "Camera", "camera.fieldOfView", ForgeSettingValue.Float(request.Camera.fieldOfView), 1, 179));
                definitions.Add(plan.Add("automatic.settings.view_distance", SceneOwner, "View distance", "Graphics", "camera.viewDistance", ForgeSettingValue.Float(request.Camera.farClipPlane), 0.1, 100000));
                definitions.Add(plan.Add("automatic.settings.occlusion_culling", SceneOwner, "Occlusion culling", "Graphics", "camera.occlusionCulling", ForgeSettingValue.Boolean(request.Camera.useOcclusionCulling)));
                if (request.Camera.orthographic) plan.Findings.Add("The selected camera is orthographic; field of view remains unavailable until a perspective camera is selected.");
            }
            if (request.Terrain != null)
            {
                if (request.Terrain.gameObject.scene != request.Scope.scene) plan.Errors.Add("Choose a terrain in the selected scope's scene.");
                string[] keys = { "detail", "basemapDistance", "detailDistance", "detailDensity", "treeDistance", "treeBillboardDistance", "treeMeshBudget" };
                string[] labels = { "Terrain detail", "Terrain basemap distance", "Terrain detail distance", "Terrain detail density", "Tree distance", "Tree billboard distance", "Tree mesh budget" };
                double[] minima = { 1, 0, 0, 0, 0, 5, 0 }; double[] maxima = { 200, 20000, 1000, 1, 10000, 2000, 10000 };
                for (int index = 0; index < keys.Length; index++)
                {
                    var draft = plan.Add("automatic.settings." + Slug(labels[index]), SceneOwner, labels[index], "Graphics", "terrain." + keys[index], index == 6 ? ForgeSettingValue.Integer(0) : ForgeSettingValue.Float((float)minima[index]), minima[index], maxima[index]);
                    using (var provider = new SettingsSceneProvider(SceneOwner, new[] { draft }, request.Camera, request.Terrain)) draft.AdoptDefault(provider.Settings[0].Adapter.Read()); definitions.Add(draft);
                }
            }
            if (definitions.Count > 0) plan.Connect(typeof(SettingsSceneConnection), definitions, new Dictionary<string, object> { ["_camera"] = request.Camera, ["_terrain"] = request.Terrain }, request.Camera, request.Terrain);
        }

        /// <summary>Creates one coherent display group; its size field controls resolution and window size according to mode.</summary>
        private static void Display(SettingsAutomaticSetupPlan plan)
        {
            const string group = "automatic.settings.display_configuration";
            var mode = Screen.fullScreenMode; if (mode == FullScreenMode.MaximizedWindow) mode = FullScreenMode.Windowed;
            plan.Add("automatic.settings.display_mode", EngineOwner, "Window mode", "Display", "display.mode", ForgeSettingValue.String(mode.ToString(), true), choices: new[] { "Windowed", "FullScreenWindow", "ExclusiveFullScreen" }, group: group, displayRisky: true);
            plan.Add("automatic.settings.display_size", EngineOwner, "Resolution / window size", "Display", "display.resolution", ForgeSettingValue.Structured("DisplaySize", Math.Max(320, Screen.width) + ";" + Math.Max(200, Screen.height)), group: group, displayRisky: true);
            var refresh = Screen.currentResolution.refreshRateRatio;
            plan.Add("automatic.settings.refresh_rate", EngineOwner, "Refresh rate", "Display", "display.refreshRate", ForgeSettingValue.Structured("RefreshRate", mode == FullScreenMode.ExclusiveFullScreen && refresh.denominator > 0 ? refresh.numerator + ";" + refresh.denominator : "0;1"), group: group, displayRisky: true);
            var displays = new List<DisplayInfo>(); Screen.GetDisplayLayout(displays); string monitor = Screen.mainWindowDisplayInfo.name;
            if (!string.IsNullOrEmpty(monitor)) plan.Add("automatic.settings.monitor", EngineOwner, "Monitor", "Display", "display.monitor", ForgeSettingValue.String(monitor, true), choices: displays.Select(display => display.name).Append(monitor).Distinct().ToArray(), group: group, displayRisky: true);
            else plan.Findings.Add("Monitor enumeration is unavailable in this Editor session; monitor selection was omitted. Review setup in a normal Windows Editor session to add it.");
            plan.Add("automatic.settings.high_dynamic_range", EngineOwner, "HDR output", "Display", "display.highDynamicRange", ForgeSettingValue.Boolean(HDROutputSettings.main != null && HDROutputSettings.main.active), displayRisky: true);
        }

        /// <summary>Wires existing authored gameplay bindings through their provider; never invents controls or includes UI navigation maps.</summary>
        private static void Input(SettingsAutomaticSetupPlan plan)
        {
            var request = plan.Request;
            if (request.Player == null || request.Player.actions == null || request.GameplayMaps.Length == 0) { plan.Errors.Add("Choose PlayerInput with authored actions and at least one gameplay map. Existing composites, modifiers and gamepad bindings are reused."); return; }
            if (request.Player.gameObject.scene != request.Scope.scene) plan.Errors.Add("Choose PlayerInput in the selected scope's scene.");
            var navigation = request.Player.uiInputModule;
            var uiMaps = navigation == null ? Array.Empty<string>() : new[] { navigation.move, navigation.submit, navigation.cancel, navigation.point, navigation.leftClick, navigation.scrollWheel }.Where(reference => reference != null && reference.action != null).Select(reference => reference.action.actionMap.name).Distinct().ToArray();
            var selectedMaps = request.GameplayMaps.Select(map => request.Player.actions.FindActionMap(map, true).name).ToArray();
            if (selectedMaps.Any(map => uiMaps.Contains(map) || map.Equals("UI", StringComparison.OrdinalIgnoreCase))) { plan.Errors.Add("Remove UI navigation maps from the rebindable gameplay selection."); return; }
            using (var provider = new SettingsInputProvider(InputOwner, request.Player.actions, request.GameplayMaps))
            {
                if (provider.Settings.Count == 0) plan.Errors.Add("The selected gameplay maps contain no rebindable bindings.");
                plan.Findings.Add("Input: " + provider.Settings.Count + " authored bindings will register dynamically, including composite parts and gamepad bindings. No duplicate definition assets are required.");
            }
            plan.Connect(typeof(SettingsInputConnection), Array.Empty<SettingDefinition>(), new Dictionary<string, object> { ["_owner"] = InputOwner, ["_player"] = request.Player, ["_source"] = request.Player.actions, ["_gameplayMaps"] = request.GameplayMaps }, request.Player, request.Player.actions);
        }

        /// <summary>Rejects duplicate identities, incompatible reuse, unsafe destinations and existing connection replacements before mutation.</summary>
        private static void ValidateDestinations(SettingsAutomaticSetupPlan plan)
        {
            if (plan.Definitions.Select(definition => definition.Id).Distinct().Count() != plan.Definitions.Count) plan.Errors.Add("Automatic setup contains duplicate setting identities.");
            foreach (var definition in plan.Definitions)
            {
                var existing = ExistingDefinition(definition.Id);
                if (existing != null)
                {
                    var actual = existing.Describe(); var expected = definition.Describe();
                    if (existing.Adapter != definition.Adapter || actual.Owner != expected.Owner || actual.Default.Codec != expected.Default.Codec || actual.Group != expected.Group || actual.DisplayRisky != expected.DisplayRisky || !actual.Choices.SequenceEqual(expected.Choices)) plan.Errors.Add("Existing setting has an incompatible owner or adapter: " + definition.Id);
                    if (plan.Request.Catalogue == null || !plan.Request.Catalogue.Definitions.Contains(existing)) plan.Errors.Add("Select the existing catalogue containing " + definition.Id + " to avoid duplicate runtime registration.");
                }
                else { string reason = ForgeAssetDestination.InspectNew(DefinitionPath(plan.Request, definition), true); if (reason != null) plan.Errors.Add(reason); }
            }
            if (plan.Request.Catalogue == null) { string reason = ForgeAssetDestination.InspectNew(CataloguePath(plan.Request), true); if (reason != null) plan.Errors.Add(reason); }
            if (plan.Existing != null)
            {
                foreach (var proposal in plan.Sources)
                {
                    var matches = plan.Existing.GetComponents(proposal.Type).Cast<SettingsProviderSource>().Where(source => SourceMatches(source, proposal.Definitions, true)).ToArray();
                    if (matches.Length > 1) plan.Errors.Add("Duplicate automatic provider connections: " + proposal.Type.Name);
                    if (matches.Length == 1)
                    {
                        var source = matches[0];
                        using (var actual = new SerializedObject(source))
                        {
                            foreach (var pair in proposal.Configuration)
                            {
                                if (!Matches(actual.FindProperty(pair.Key), pair.Value)) { plan.Errors.Add("Existing " + proposal.Type.Name + " targets differ. Preserve them or explicitly repair the connection before rerunning setup."); break; }
                            }
                            if (!source.enabled || !plan.Existing.Host.Sources.Contains(source)) plan.Errors.Add("Enable and reconnect the existing automatic provider: " + proposal.Type.Name);
                        }
                    }
                }
            }
        }

        /// <summary>Writes only declared provider fields through Unity serialization.</summary>
        private static void Configure(SerializedObject serialized, Dictionary<string, object> configuration)
        {
            foreach (var pair in configuration)
            {
                var property = serialized.FindProperty(pair.Key) ?? throw new InvalidOperationException("Missing provider field: " + pair.Key);
                if (pair.Value is string[] values) { property.arraySize = values.Length; for (int index = 0; index < values.Length; index++) property.GetArrayElementAtIndex(index).stringValue = values[index]; }
                else if (pair.Value is string text) property.stringValue = text;
                else if (pair.Value is bool flag) property.boolValue = flag;
                else property.objectReferenceValue = pair.Value as UnityEngine.Object;
            }
        }

        /// <summary>Checks existing provider assignments without changing serialized state or creating temporary scene objects.</summary>
        private static bool Matches(SerializedProperty property, object expected)
        {
            if (property == null) return false;
            if (expected is string[] values) return property.arraySize == values.Length && Enumerable.Range(0, values.Length).All(index => property.GetArrayElementAtIndex(index).stringValue == values[index]);
            if (expected is string text) return property.stringValue == text;
            if (expected is bool flag) return property.boolValue == flag;
            return property.objectReferenceValue == expected as UnityEngine.Object;
        }

        /// <summary>Compares serialized definition membership without executing a provider.</summary>
        private static bool SourceMatches(SettingsProviderSource source, SettingDefinition[] definitions, bool compareIdentifiers = false)
        {
            using (var serialized = new SerializedObject(source))
            {
                var array = serialized.FindProperty("_definitions"); if (array == null) return definitions.Length == 0;
                var actual = Enumerable.Range(0, array.arraySize).Select(index => array.GetArrayElementAtIndex(index).objectReferenceValue as SettingDefinition).ToArray();
                return compareIdentifiers ? actual.All(definition => definition != null) && actual.Any(definition => definitions.Any(expected => expected.Id == definition.Id)) : actual.Any(definition => definitions.Contains(definition));
            }
        }

        /// <summary>Resolves an existing persistent setting identity, rejecting ambiguity rather than overwriting assets.</summary>
        private static SettingDefinition ExistingDefinition(string identifier)
        {
            var values = AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>).Where(definition => definition != null && definition.Id == identifier).ToArray();
            if (values.Length > 1) throw new InvalidOperationException("Duplicate setting identity: " + identifier); return values.SingleOrDefault();
        }

        /// <summary>Binds review authority to the request, authored data, scene connections, asset destinations and current baselines.</summary>
        private static string Fingerprint(SettingsAutomaticSetupPlan plan)
        {
            var text = new StringBuilder(JsonUtility.ToJson(plan.Request)).Append('|').Append(plan.Request.AssetFolder);
            foreach (var definition in plan.Definitions) text.Append('|').Append(JsonUtility.ToJson(definition));
            var objects = plan.Dependencies.Concat(new UnityEngine.Object[] { plan.Request.Scope, plan.Request.Catalogue, plan.Existing }).Where(value => value != null).Distinct();
            foreach (var value in objects) text.Append('|').Append(EntityId.ToULong(value.GetEntityId())).Append(EditorJsonUtility.ToJson(value));
            foreach (string guid in AssetDatabase.FindAssets("t:SettingDefinition t:SettingsCatalogue", new[] { "Assets" }).OrderBy(value => value, StringComparer.Ordinal))
            { string path = AssetDatabase.GUIDToAssetPath(guid); text.Append('|').Append(guid).Append(EditorJsonUtility.ToJson(AssetDatabase.LoadMainAssetAtPath(path))); }
            if (plan.Existing != null) foreach (var component in plan.Existing.GetComponents<Component>()) text.Append('|').Append(EditorJsonUtility.ToJson(component));
            return SettingsFileStore.Hash(Encoding.UTF8.GetBytes(text.ToString()));
        }

        /// <summary>Creates only absent first-party asset parents through Unity, verifying exact destinations.</summary>
        private static void EnsureFolder(string path, List<string> created)
        {
            string blocked = ForgeAssetDestination.InspectFolder(path); if (blocked != null) throw new IOException(blocked);
            if (AssetDatabase.IsValidFolder(path)) return;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'), created);
            string guid = AssetDatabase.CreateFolder(Path.GetDirectoryName(path).Replace('\\', '/'), Path.GetFileName(path));
            if (AssetDatabase.GUIDToAssetPath(guid) != path) throw new IOException("Unity did not create the exact settings folder: " + path); created.Add(path);
        }

        /// <summary>Creates a new definition or catalogue through native serialization and records its Undo ownership.</summary>
        private static void CreateAsset(ScriptableObject asset, string path, List<string> created, List<string> folders)
        {
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'), folders);
            string blocked = ForgeAssetDestination.InspectNew(path, false); if (blocked != null) throw new IOException(blocked);
            asset.name = Path.GetFileNameWithoutExtension(path);
            AssetDatabase.CreateAsset(asset, path); created.Add(path); Undo.RegisterCreatedObjectUndo(asset, "Create automatic settings asset");
        }

        /// <summary>Returns the exact first-party definition destination for this stable automatic identity.</summary>
        private static string DefinitionPath(SettingsAutomaticSetupRequest request, SettingDefinition definition) => request.AssetFolder.TrimEnd('/') + "/DATA_Settings_" + string.Concat(definition.Id.Split('.', '_').Select(word => word.Length == 0 ? "" : char.ToUpperInvariant(word[0]) + word.Substring(1))) + ".asset";
        /// <summary>Returns the Resources catalogue included by the existing runtime host.</summary>
        private static string CataloguePath(SettingsAutomaticSetupRequest request) => request.AssetFolder.TrimEnd('/') + "/Resources/DATA_Settings_AutomaticCatalogue.asset";
        /// <summary>Returns one unambiguous target or leaves selection to the author.</summary>
        private static T Single<T>(IEnumerable<T> values) where T : UnityEngine.Object { var array = values.ToArray(); return array.Length == 1 ? array[0] : null; }
        /// <summary>Creates a stable lowercase identity fragment for new settings.</summary>
        private static string Slug(string value) => value.ToLowerInvariant().Replace(' ', '_');
        /// <summary>Reports an actionable authoring failure without writing to the Console.</summary>
        private static void Fail(ForgeAuthoringResult result, string message) => result.Issues.Add(new ForgeAuthoringIssue("automatic_setup_failed", message, "Correct the setup and review again."));
    }
}
