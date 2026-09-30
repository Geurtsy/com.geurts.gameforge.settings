// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;
using UnityEditor.UIElements;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Read-only discovery and explicit authoring with the shared Forge theme and Odin inspector.</summary>
    public sealed class SettingsWindow : EditorWindow
    {
        private ListView _list;
        private Label _status;
        private VisualElement _details;
        private UnityEditor.Editor _inspector;
        private SettingDefinition _draft;
        private string _search = "";
        private SettingDefinition _selectedDefinition;
        private SerializedObject _serializedDefinition;
        private VisualElement _guide;
        private bool _starterDraft;
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        /// <summary>Opens the existing primary window without creating files or changing scenes.</summary>
        [MenuItem("Tools/Geurts Game Forge/Settings System"), BrickEditorMenu(SettingsBrick.PackageId)]
        public static void Open() => ForgeEditorTheme.OpenWindow<SettingsWindow>(new Vector2(480, 380), "Settings System");
        /// <summary>Builds a three-step setup guide, simple authoring and optional advanced tools.</summary>
        public void CreateGUI()
        {
            ClearDetails(); rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView { name = "settings-content" }; scroll.style.flexGrow = 1; rootVisualElement.Add(scroll);
            var header = Card(scroll); header.Add(Text("Settings System", "forge-title"));
            header.Add(Text("Create settings your players can change, then test them in your game."));
            header.Add(Text("Version " + SettingsBrick.PackageVersion, "forge-secondary"));
            _status = Text("Start with step 1, or choose an existing setting. Opening this window is read-only."); _status.name = "authoring-status"; header.Add(_status);
            _guide = Card(scroll); _guide.name = "setup_guide";
            var browser = Card(scroll); browser.Add(Text("Your settings", "forge-eyebrow"));
            var search = new TextField("Search") { value = _search }; search.RegisterValueChangedCallback(change => { _search = change.newValue; RefreshDefinitions(); }); browser.Add(search);
            _list = new ListView { name = "setting_list", fixedItemHeight = 28, selectionType = SelectionType.Single }; _list.style.height = 180;
            _list.makeItem = () => new Label(); _list.bindItem = (element, index) => ((Label)element).text = _definitions[index].Label + " (" + _definitions[index].name + ")";
            _list.selectionChanged += selected => { _selectedDefinition = selected.OfType<SettingDefinition>().FirstOrDefault(); Inspect(_selectedDefinition); RefreshGuide(); }; browser.Add(_list);
            browser.Add(new Button(RefreshDefinitions) { text = "Refresh settings and steps" });
            _details = Card(scroll); _details.name = "setting_details"; RefreshDefinitions(); Inspect(_selectedDefinition);
            var advanced = new Foldout { text = "Advanced tools", value = false, name = "advanced_tools" }; scroll.Add(advanced);
            advanced.Add(new Button(ValidateAll) { text = "Check all settings" });
            advanced.Add(new Button(ShowAuthoringAssets) { text = "Runtime lists, categories, rules and groups" });
            advanced.Add(new Button(PreviewDefault) { text = "Preview player controls" });
            advanced.Add(new Button(ShowCoverage) { text = "Inspect effect and menu connections" });
            advanced.Add(new Button(() => ShowRuntime(advanced)) { text = "Inspect runtime values" });
            RefreshGuide();
        }
        private void RefreshDefinitions()
        {
            _definitions = AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>)
                .Where(asset => asset != null && (string.IsNullOrEmpty(_search) || (asset.name + " " + asset.Id + " " + SearchMetadata(asset)).IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0)).OrderBy(asset => asset.Id, StringComparer.Ordinal).ToArray();
            if (_list != null) { _list.itemsSource = _definitions; _list.Rebuild(); }
            RefreshGuide();
        }
        private void PrepareDraft()
        {
            _status.style.color = ForgeEditorTheme.Text;
            ClearDetails(); ReleaseDraft(); _selectedDefinition = null; _list.ClearSelection();
            _draft = CreateInstance<SettingDefinition>(); _draft.name = "SettingDefinition"; _draft.hideFlags = HideFlags.DontSave;
            _starterDraft = true; ConfigureStarter(false); Inspect(_draft); RefreshGuide();
            _status.text = "Choose a starting setting, edit its details, then select Save setting.";
        }
        private void ConfigureStarter(bool background)
        {
            if (background) _draft.Configure(SettingsBrick.PackageId + ".run_while_unfocused", SettingsBrick.PackageId, "Run while unfocused", "Keep the game running when another window is active.", ForgeSettingValue.Boolean(true), "performance.runInBackground");
            else _draft.Configure(SettingsBrick.PackageId + ".frame_rate_limit", SettingsBrick.PackageId, "Frame rate limit", "Maximum frame rate. -1 means unlimited; vertical sync takes priority.", ForgeSettingValue.Integer(-1), "performance.foregroundFrameRateLimit", -1, 1000);
        }
        private void Inspect(SettingDefinition definition)
        {
            ClearDetails(); if (definition == null) { _details.Add(Text("Choose a setting above to edit it.")); return; }
            _serializedDefinition = new SerializedObject(definition);
            if (definition == _draft && _starterDraft)
            {
                var template = new DropdownField("Start with", new List<string> { "Frame rate limit", "Run while unfocused" }, definition.Adapter == "performance.runInBackground" ? 1 : 0) { name = "starter_choice" };
                template.RegisterValueChangedCallback(change => { ClearDetails(); ConfigureStarter(change.newValue == "Run while unfocused"); Inspect(_draft); });
                _details.Add(template); _details.Add(Text("Changing the starting setting replaces this unsaved draft's fields.", "forge-secondary"));
            }
            _details.Add(Text(definition == _draft ? "Setting details" : definition.Label, "forge-eyebrow"));
            AddField("_label", "Name players see"); AddField("_description", "What it changes");
            try
            {
                var descriptor = definition.Describe(); var type = descriptor.Default.Type;
                if (type == FORGE_SETTING_TYPE.BOOLEAN)
                {
                    var serialized = _serializedDefinition;
                    var toggle = new Toggle("Start enabled") { value = descriptor.Default.AsBoolean(), name = "starting_toggle" };
                    toggle.RegisterValueChangedCallback(change => { if (!ReferenceEquals(serialized, _serializedDefinition)) return; serialized.Update(); serialized.FindProperty("_defaultValue").stringValue = change.newValue ? "true" : "false"; serialized.ApplyModifiedProperties(); });
                    _details.Add(toggle);
                }
                else AddField("_defaultValue", "Starting value");
                if (type == FORGE_SETTING_TYPE.INTEGER || type == FORGE_SETTING_TYPE.FLOAT) { AddField("_minimum", "Lowest value"); AddField("_maximum", "Highest value"); }
            }
            catch (Exception error) { AddField("_defaultValue", "Starting value"); _details.Add(Text("Needs attention: " + error.Message)); }
            _details.Bind(_serializedDefinition);
            _inspector = UnityEditor.Editor.CreateEditor(definition);
            var configuration = new Foldout { text = "Advanced definition", value = false, name = "advanced_definition" }; _details.Add(configuration);
            configuration.Add(Text("Keep the saved key once players use this setting. Keys retain the required owner prefix; use lowercase words joined by underscores after the final dot.", "forge-secondary"));
            configuration.Add(new IMGUIContainer(() => { if (_inspector != null) _inspector.OnInspectorGUI(); }));
            if (definition == _draft)
            {
                _details.Add(new Button(CreateDraft) { text = "Save setting", name = "save_setting" });
                _details.Add(new Button(() => { ClearDetails(); ReleaseDraft(); _status.text = "Draft discarded; no files were created."; }) { text = "Discard draft", name = "discard_draft" });
            }
            else
            {
                _details.Add(new Button(() => { _serializedDefinition.ApplyModifiedProperties(); EditorUtility.SetDirty(definition); AssetDatabase.SaveAssetIfDirty(definition); RefreshDefinitions(); _status.text = "Saved setting details."; _status.style.color = ForgeEditorTheme.Text; }) { text = "Save changes" });
                var tools = new Foldout { text = "More setting actions", value = false }; _details.Add(tools);
                tools.Add(new Button(() => DuplicateDraft(definition)) { text = "Duplicate setting" });
                tools.Add(new Button(() => { EditorGUIUtility.PingObject(definition); Selection.activeObject = definition; }) { text = "Select source asset" });
                tools.Add(new Button(() => FindUsages(definition)) { text = "Find references" });
                tools.Add(new Button(() => Remove(definition)) { text = "Remove definition..." });
                tools.Add(new Button(() => PreviewCapture(definition)) { text = "Review engine value as starting value" });
            }
        }
        private void DuplicateDraft(SettingDefinition definition)
        {
            ClearDetails(); ReleaseDraft(); _starterDraft = false; _draft = Instantiate(definition); _draft.hideFlags = HideFlags.DontSave;
            using (var serialized = new SerializedObject(_draft)) { serialized.FindProperty("_id").stringValue = _draft.Describe().Owner + ".setting_copy_" + Guid.NewGuid().ToString("N"); serialized.ApplyModifiedPropertiesWithoutUndo(); }
            _draft.ConfigurePresentation(definition.Label + " Copy", definition.CategoryAsset); _selectedDefinition = null;
            _list.ClearSelection(); Inspect(_draft); RefreshGuide();
        }
        private void AddField(string property, string label) => _details.Add(new PropertyField(_serializedDefinition.FindProperty(property), label));
        private void RefreshGuide()
        {
            if (_guide == null) return;
            _guide.Clear();
            bool saved = _selectedDefinition != null && AssetDatabase.Contains(_selectedDefinition);
            bool valid = false; if (saved) { try { _selectedDefinition.Describe(); valid = true; } catch { } }
            bool included = saved && IsIncluded(_selectedDefinition);
            AddStep("1. Create a setting", valid ? "✓ Saved setting selected" : saved ? "Needs attention" : "Not started", "Choose Add setting. Pick a starting setting, edit the name and value, then save.", "Add setting", PrepareDraft, true, "create_step");
            if (saved && !valid) _guide.Add(Text("Fix the selected setting's fields before continuing.", "forge-secondary"));
            AddStep("2. Include it in your game", included ? "✓ Included in a runtime list" : "Not included", "Select a saved setting below, then create its runtime list. It is saved in the correct Resources folder for you.", "Create runtime list", CreateCatalogue, valid && !included, "include_step");
            if (!saved) _guide.Add(Text("Step 2 needs a saved setting selected below.", "forge-secondary"));
            if (included) _guide.Add(Text("Already included. To add more settings, open the existing runtime list under Advanced tools.", "forge-secondary"));
            AddStep("3. Test the setting", "Not checked", "Check setup, enter Play Mode, change the value in your Settings menu and press Apply. Confirm the effect, then press Cancel on another edit.", "Check setup", CheckSetup, valid && included, "test_step");
            if (!included) _guide.Add(Text("Step 3 needs the selected setting in a runtime list.", "forge-secondary"));
            _guide.Add(Text("Need a player menu? Add UI Foundations' UiSettingsConnection to the object with your UserInterfaceHost. Connect your menu's Settings button to Open Settings. Built-in settings already have effects; custom settings need their own provider.", "forge-secondary"));
            _guide.Add(Text("Check setup verifies configuration. It does not confirm that you tested the game.", "forge-secondary"));
        }
        private void AddStep(string title, string state, string instruction, string action, Action callback, bool enabled, string name)
        {
            var step = Card(_guide); step.name = name; step.Add(Text(title, "forge-eyebrow")); step.Add(Text(state)); step.Add(Text(instruction));
            var button = new Button(callback) { text = action }; button.SetEnabled(enabled); step.Add(button);
            if (state.StartsWith("✓", StringComparison.Ordinal)) { step.style.borderLeftColor = ForgeEditorTheme.Green; step.style.borderLeftWidth = 3; }
        }
        private void CheckSetup() { ValidateAll(); RefreshGuide(); }
        private static bool IsIncluded(SettingDefinition definition) => AssetDatabase.FindAssets("t:SettingsCatalogue", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath)
            .Where(path => path.Contains("/Resources/", StringComparison.Ordinal)).Select(AssetDatabase.LoadAssetAtPath<SettingsCatalogue>)
            .Any(catalogue => catalogue != null && catalogue.Definitions.Contains(definition));
        private static string SearchMetadata(SettingDefinition definition)
        { try { var metadata = definition.Describe(); return metadata.Label + " " + metadata.CategoryLabel + " " + metadata.SearchTerms; } catch { return "Invalid definition"; } }
        private void ClearDetails()
        { _details?.Unbind(); _serializedDefinition?.Dispose(); _serializedDefinition = null; if (_inspector != null) DestroyImmediate(_inspector); _inspector = null; _details?.Clear(); }
        private void ShowAuthoringAssets()
        {
            ClearDetails();
            foreach (var type in new[] { typeof(SettingsCatalogue), typeof(SettingsCategory), typeof(SettingsRuleDefinition), typeof(SettingsLinkedGroup) })
            {
                _details.Add(Text(type.Name, "forge-eyebrow"));
                _details.Add(new Button(() => CreateAuthoringAsset(type)) { text = "Create " + type.Name });
                foreach (string guid in AssetDatabase.FindAssets("t:" + type.Name, new[] { "Assets" }))
                {
                    var asset = AssetDatabase.LoadMainAssetAtPath(AssetDatabase.GUIDToAssetPath(guid));
                    _details.Add(new Button(() => { ClearDetails(); _inspector = UnityEditor.Editor.CreateEditor(asset); _details.Add(new IMGUIContainer(() => { if (_inspector != null) _inspector.OnInspectorGUI(); })); }) { text = asset.name });
                }
            }
        }
        private void CreateAuthoringAsset(Type type)
        {
            string path = EditorUtility.SaveFilePanelInProject("Create " + type.Name, type.Name, "asset", "Choose a new Settings authoring asset.", "Assets/_Project/Settings");
            if (string.IsNullOrEmpty(path)) return;
            if (!path.StartsWith("Assets/_Project/Settings/", StringComparison.Ordinal) || System.IO.File.Exists(path)) { _status.text = "Choose a new path under Assets/_Project/Settings."; return; }
            var asset = CreateInstance(type);
            try { AssetDatabase.CreateAsset(asset, path); Undo.RegisterCreatedObjectUndo(asset, "Create " + type.Name); AssetDatabase.SaveAssetIfDirty(asset); ShowAuthoringAssets(); _status.text = "Created " + path; }
            catch (Exception error) { if (!AssetDatabase.Contains(asset)) DestroyImmediate(asset); _status.text = error.Message; }
        }
        private void PreviewDefault()
        {
            ClearDetails(); _details.Add(Text("Protected Default / generated menu preview", "forge-eyebrow"));
            _details.Add(Text("Read-only authoring preview. This does not register providers, stage player values, or save defaults."));
            string category = null;
            foreach (var source in _definitions.OrderBy(definition => { try { return definition.Describe().CategoryOrder; } catch { return 0; } }))
            {
                try
                {
                    var definition = source.Describe();
                    if (category != definition.Category) { category = definition.Category; _details.Add(Text(definition.CategoryLabel, "forge-eyebrow")); }
                    var row = Card(_details); row.Add(Text(definition.Label)); row.Add(Text(definition.Description));
                    row.Add(Text("Default: " + definition.Default.Text + " " + definition.Units + ". " + definition.Timing + ". Adapter: " + source.Adapter));
                    row.Add(Text(definition.Exposed ? "Included in generated menu; every edit supports Reset to Default." : "Excluded from generated menu; manual binding remains available."));
                }
                catch (Exception error) { _details.Add(Text(source.name + ": " + error.Message)); }
            }
        }
        private void ShowCoverage()
        {
            ClearDetails(); _details.Add(Text("Provider and UI binding inspection", "forge-eyebrow"));
            foreach (var definition in _definitions)
            {
                var row = Card(_details); row.Add(Text(definition.Id));
                row.Add(Text(SettingsAdapters.ExpectedCodec(definition.Adapter) != null ? "Built-in adapter: " + definition.Adapter : (definition.OptionalProvider ? "Optional external adapter: " : "Required external adapter: ") + definition.Adapter));
                var references = Usages(definition); row.Add(Text(references.Length == 0 ? "No asset references. Add a catalogue, provider and UI setting row or generated screen." : string.Join("\n", references)));
                row.Add(Text("Stable string bindings and custom code require owner validation; asset references above are inspected without opening scenes."));
            }
        }
        private void PreviewCapture(SettingDefinition definition)
        {
            try
            {
                var adapter = SettingsAdapters.Create(definition.Adapter);
                if (adapter == null) throw new InvalidOperationException("This baseline belongs to an external owner. Use its explicit capture tool.");
                var descriptor = definition.Describe(); string reason = adapter.UnavailableReason(descriptor);
                if (reason != null) throw new InvalidOperationException(reason);
                var value = adapter.Read(); string invalid = descriptor.Validate(value); if (invalid != null) throw new InvalidOperationException(invalid);
                _status.text = "Reviewed engine value: " + value.Text + ". Existing Default: " + descriptor.Default.Text + ". No source has changed.";
                _details.Add(new Button(() => { Undo.RecordObject(definition, "Adopt reviewed settings Default"); definition.AdoptDefault(value); EditorUtility.SetDirty(definition); AssetDatabase.SaveAssetIfDirty(definition); _status.text = "Adopted reviewed Default. Player overrides remain unchanged."; }) { text = "Adopt reviewed value as Default" });
            }
            catch (Exception error) { _status.text = error.Message; }
        }
        private void CreateDraft()
        {
            _status.style.color = ForgeEditorTheme.Text;
            try
            {
                var descriptor = _draft.Describe();
                if (AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>).Any(asset => asset.Id == descriptor.Id)) throw new InvalidOperationException("This saved key already exists. Select that setting below, or change the key under Advanced definition.");
                EnsureAuthoringFolder("Assets/_Project/Settings");
                string path = AssetDatabase.GenerateUniqueAssetPath("Assets/_Project/Settings/SettingDefinition.asset");
                var created = _draft; _draft = null; created.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(created, path); Undo.RegisterCreatedObjectUndo(created, "Create Settings definition"); AssetDatabase.SaveAssetIfDirty(created);
                _selectedDefinition = created; RefreshDefinitions(); Inspect(created); _status.text = "Saved " + created.Label + ". Next: include it in your game (step 2).";
            }
            catch (Exception error) { _status.text = "Failed: " + error.Message; _status.style.color = ForgeEditorTheme.Error; }
        }
        private void ValidateAll()
        {
            try
            {
                var issues = SettingsBuildValidation.ValidateDefinitions();
                _status.text = issues.Length == 0 ? "Configuration checks passed. Next: test Apply and Cancel in your game." : "Needs attention:\n" + string.Join("\n", issues);
                _status.style.color = issues.Length == 0 ? ForgeEditorTheme.Text : ForgeEditorTheme.Warning;
            }
            catch (Exception error)
            {
                _status.text = "Check failed: " + error.Message + "\nFix the reported project configuration, then select Check setup again.";
                _status.style.color = ForgeEditorTheme.Error;
            }
        }
        private void CreateCatalogue()
        {
            _status.style.color = ForgeEditorTheme.Text;
            try
            {
                var selected = _selectedDefinition;
                if (selected == null || !AssetDatabase.Contains(selected)) throw new InvalidOperationException("Select a saved setting below first.");
                selected.Describe();
                if (IsIncluded(selected)) { RefreshGuide(); _status.text = "Already included. Edit the existing runtime list under Advanced tools."; return; }
                EnsureAuthoringFolder("Assets/_Project/Settings/Resources");
                string path = AssetDatabase.GenerateUniqueAssetPath("Assets/_Project/Settings/Resources/GeurtsSettingsCatalogue.asset");
                var catalogue = CreateInstance<SettingsCatalogue>(); catalogue.Configure(selected);
                try { AssetDatabase.CreateAsset(catalogue, path); Undo.RegisterCreatedObjectUndo(catalogue, "Create runtime Settings catalogue"); AssetDatabase.SaveAssetIfDirty(catalogue); Selection.activeObject = catalogue; }
                catch { if (!AssetDatabase.Contains(catalogue)) DestroyImmediate(catalogue); throw; }
                RefreshGuide(); _status.text = "Created runtime list. Next: check setup and test the setting (step 3).";
            }
            catch (Exception error) { _status.text = "Failed: " + error.Message; _status.style.color = ForgeEditorTheme.Error; }
        }
        private static string[] Usages(SettingDefinition definition)
        {
            string path = AssetDatabase.GetAssetPath(definition);
            return AssetDatabase.GetAllAssetPaths().Where(candidate => candidate.StartsWith("Assets/_Project/", StringComparison.Ordinal) && candidate != path && !AssetDatabase.IsValidFolder(candidate) && AssetDatabase.GetDependencies(candidate, false).Contains(path)).ToArray();
        }
        // Only explicit Save setting/Create runtime list actions create their fixed authoring parents.
        private static void EnsureAuthoringFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureAuthoringFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(path))))
                throw new InvalidOperationException("Could not create " + path + ". Check for an existing file or a read-only folder.");
        }
        private void FindUsages(SettingDefinition definition) { var uses = Usages(definition); _status.text = uses.Length == 0 ? "No direct asset references found. Code and stable string IDs also need review." : string.Join("\n", uses); }
        private void Remove(SettingDefinition definition)
        {
            var uses = Usages(definition); if (uses.Length > 0) { _status.text = "Remove inbound references first:\n" + string.Join("\n", uses); return; }
            string path = AssetDatabase.GetAssetPath(definition);
            if (!EditorUtility.DisplayDialog("Remove Settings definition", "Delete only " + path + "? Saved player keys remain. Check code and string-ID references first.", "Remove definition", "Cancel")) return;
            ClearDetails(); _selectedDefinition = null;
            AssetDatabase.DeleteAsset(path); RefreshDefinitions(); _status.text = "Removed " + path;
        }
        private static void ShowRuntime(VisualElement parent)
        {
            parent.Q<Label>("runtime-state")?.RemoveFromHierarchy(); string text = "Settings service is stopped.";
            if (BrickHost.Current != null && BrickHost.Current.TryGet<IForgeSettingsService>(out var service)) text = string.Join("\n", service.Snapshot().Select(state => state.Definition.Label + ": desired=" + state.Committed + ", effective=" + (state.Effective?.Text ?? "Unknown") + ", pending=" + (state.Pending?.Text ?? "None") + (state.IsSaved ? ", saved" : ", NOT SAVED") + ". " + state.Message));
            var label = Text(text); label.name = "runtime-state"; parent.Add(label);
        }
        private void ReleaseDraft() { if (_draft != null) DestroyImmediate(_draft); _draft = null; }
        private void OnDisable() { ClearDetails(); ReleaseDraft(); }
        private static VisualElement Card(VisualElement parent) { var card = new VisualElement(); card.AddToClassList("forge-card"); parent.Add(card); return card; }
        private static Label Text(string text, string style = null) { var label = new Label(text); label.style.whiteSpace = WhiteSpace.Normal; if (style != null) label.AddToClassList(style); return label; }
    }
}
