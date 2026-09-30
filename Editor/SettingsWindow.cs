// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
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
        private SettingDefinition[] _definitions = Array.Empty<SettingDefinition>();
        /// <summary>Opens the existing primary window without creating files or changing scenes.</summary>
        [MenuItem("Tools/Geurts Game Forge/Settings System"), BrickEditorMenu(SettingsBrick.PackageId)]
        public static void Open() => ForgeEditorTheme.OpenWindow<SettingsWindow>(new Vector2(480, 380), "Settings System");
        /// <summary>Builds themed definition discovery, explicit draft authoring and runtime inspection.</summary>
        public void CreateGUI()
        {
            rootVisualElement.Clear(); ForgeEditorTheme.ApplyToolkit(rootVisualElement);
            var scroll = new ScrollView { name = "settings-content" }; scroll.style.flexGrow = 1; rootVisualElement.Add(scroll);
            var header = Card(scroll); header.Add(Text("Settings System", "forge-title")); header.Add(Text("Version " + SettingsBrick.PackageVersion + " - Definitions and staged player preferences", "forge-secondary"));
            var search = new TextField("Search definitions"); search.RegisterValueChangedCallback(change => { _search = change.newValue; RefreshDefinitions(); }); header.Add(search);
            var actions = new VisualElement(); actions.style.flexDirection = FlexDirection.Row; actions.style.flexWrap = Wrap.Wrap; header.Add(actions);
            actions.Add(new Button(PrepareDraft) { text = "Prepare definition" }); actions.Add(new Button(RefreshDefinitions) { text = "Refresh" }); actions.Add(new Button(ValidateAll) { text = "Validate all" });
            actions.Add(new Button(CreateCatalogue) { text = "Create runtime catalogue from selected" });
            actions.Add(new Button(ShowAuthoringAssets) { text = "Catalogues, categories, rules and groups" });
            actions.Add(new Button(PreviewDefault) { text = "Preview Default and generated menu" });
            actions.Add(new Button(ShowCoverage) { text = "Inspect provider and UI coverage" });
            _status = Text("Opening is read-only. Prepare and edit a draft, then explicitly create its asset."); _status.name = "authoring-status"; header.Add(_status);
            _list = new ListView { fixedItemHeight = 28, selectionType = SelectionType.Single }; _list.style.height = 180;
            _list.makeItem = () => new Label(); _list.bindItem = (element, index) => ((Label)element).text = _definitions[index].name + " - " + _definitions[index].Id;
            _list.selectionChanged += selected => Inspect(selected.OfType<SettingDefinition>().FirstOrDefault()); scroll.Add(_list);
            _details = Card(scroll); RefreshDefinitions();
            var coverage = Card(scroll); coverage.Add(Text("Provider and UI coverage", "forge-eyebrow"));
            coverage.Add(Text("Definitions describe values. Real adapters apply their effects. Audio remains an optional external provider; its starter does not implement sound."));
            coverage.Add(Text("Connect UI Foundations through UiSettingsConnection for a generated screen, or UiSettingsBinding for manual placement. Existing menus, demos and Appearance remain independent."));
            var runtime = Card(scroll); runtime.Add(new Button(() => ShowRuntime(runtime)) { text = "Inspect runtime state" });
            runtime.Add(Text("Explicit Resources catalogues select runtime definitions. Editor Play data is isolated under Library. No source asset stores player edits."));
        }
        private void RefreshDefinitions()
        {
            _definitions = AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>)
                .Where(asset => asset != null && (string.IsNullOrEmpty(_search) || (asset.name + " " + asset.Id + " " + SearchMetadata(asset)).IndexOf(_search, StringComparison.OrdinalIgnoreCase) >= 0)).OrderBy(asset => asset.Id, StringComparer.Ordinal).ToArray();
            if (_list != null) { _list.itemsSource = _definitions; _list.Rebuild(); }
        }
        private void PrepareDraft()
        {
            ReleaseDraft(); _draft = CreateInstance<SettingDefinition>(); _draft.name = "SettingDefinition"; _draft.hideFlags = HideFlags.DontSave;
            Inspect(_draft); _status.text = "Draft only: no files have been created.";
        }
        private void Inspect(SettingDefinition definition)
        {
            if (_inspector != null) DestroyImmediate(_inspector); _inspector = null; _details.Clear(); if (definition == null) return;
            _inspector = UnityEditor.Editor.CreateEditor(definition);
            _details.Add(new IMGUIContainer(() => { if (_inspector != null) _inspector.OnInspectorGUI(); }));
            if (definition == _draft)
            {
                _details.Add(new Button(CreateDraft) { text = "Create definition asset" });
                _details.Add(new Button(() => { ReleaseDraft(); _details.Clear(); _status.text = "Draft discarded; no files were created."; }) { text = "Discard draft" });
            }
            else
            {
                _details.Add(new Button(() => { ReleaseDraft(); _draft = Instantiate(definition); _draft.hideFlags = HideFlags.DontSave; _draft.AssignDuplicateIdentity(); Inspect(_draft); }) { text = "Prepare duplicate with new identity" });
                _details.Add(new Button(() => { EditorGUIUtility.PingObject(definition); Selection.activeObject = definition; }) { text = "Select source asset" });
                _details.Add(new Button(() => FindUsages(definition)) { text = "Find references" });
                _details.Add(new Button(() => Remove(definition)) { text = "Remove definition..." });
                var label = new TextField("Rename label") { value = definition.Label };
                var category = new ObjectField("Move category") { objectType = typeof(SettingsCategory), allowSceneObjects = false, value = definition.CategoryAsset };
                _details.Add(label); _details.Add(category);
                _details.Add(new Button(() => { Undo.RecordObject(definition, "Change setting presentation"); definition.ConfigurePresentation(label.value, category.value as SettingsCategory); EditorUtility.SetDirty(definition); AssetDatabase.SaveAssetIfDirty(definition); RefreshDefinitions(); }) { text = "Save label and category" });
                _details.Add(new Button(() => PreviewCapture(definition)) { text = "Preview current engine value as Default" });
            }
        }
        private static string SearchMetadata(SettingDefinition definition)
        { try { var metadata = definition.Describe(); return metadata.Label + " " + metadata.CategoryLabel + " " + metadata.SearchTerms; } catch { return "Invalid definition"; } }
        private void ClearDetails()
        { if (_inspector != null) DestroyImmediate(_inspector); _inspector = null; _details.Clear(); }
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
            try
            {
                var descriptor = _draft.Describe();
                if (AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>).Any(asset => asset.Id == descriptor.Id)) throw new InvalidOperationException("This stable ID already exists. Choose another before creating.");
                string path = EditorUtility.SaveFilePanelInProject("Create Settings definition", _draft.name, "asset", "Choose a new asset in Assets/_Project/Settings.", "Assets/_Project/Settings");
                if (string.IsNullOrEmpty(path)) return;
                if (!path.StartsWith("Assets/_Project/Settings/", StringComparison.Ordinal) || AssetDatabase.LoadMainAssetAtPath(path) != null) throw new InvalidOperationException("Choose an unused asset path under Assets/_Project/Settings.");
                var created = _draft; _draft = null; created.hideFlags = HideFlags.None;
                AssetDatabase.CreateAsset(created, path); Undo.RegisterCreatedObjectUndo(created, "Create Settings definition"); AssetDatabase.SaveAssetIfDirty(created);
                RefreshDefinitions(); Inspect(created); _status.text = "Created " + path + ". Add it to an explicit catalogue and connect its owner adapter.";
            }
            catch (Exception error) { _status.text = "Failed: " + error.Message; }
        }
        private void ValidateAll()
        {
            var issues = SettingsBuildValidation.ValidateDefinitions();
            _status.text = issues.Length == 0 ? "Definition metadata is valid. Runtime, UI and target-player gates remain separate." : string.Join("\n", issues);
        }
        private void CreateCatalogue()
        {
            try
            {
                var selected = _list.selectedItem as SettingDefinition;
                if (selected == null) throw new InvalidOperationException("Select a saved definition first. Add further definitions and rules through the catalogue's inspector.");
                selected.Describe();
                string path = EditorUtility.SaveFilePanelInProject("Create runtime Settings catalogue", "GeurtsSettingsCatalogue", "asset", "Choose an unused path under Assets/_Project/Settings/Resources.", "Assets/_Project/Settings");
                if (string.IsNullOrEmpty(path)) return;
                if (!path.StartsWith("Assets/_Project/Settings/Resources/", StringComparison.Ordinal) || AssetDatabase.LoadMainAssetAtPath(path) != null || System.IO.File.Exists(path)) throw new InvalidOperationException("Choose a new path under Assets/_Project/Settings/Resources. Existing catalogues are edited explicitly in their inspector.");
                var catalogue = CreateInstance<SettingsCatalogue>(); catalogue.Configure(selected);
                try { AssetDatabase.CreateAsset(catalogue, path); Undo.RegisterCreatedObjectUndo(catalogue, "Create runtime Settings catalogue"); AssetDatabase.SaveAssetIfDirty(catalogue); Selection.activeObject = catalogue; }
                catch { if (!AssetDatabase.Contains(catalogue)) DestroyImmediate(catalogue); throw; }
                _status.text = "Created " + path + ". This catalogue opts the selected definition into runtime initialization. Validate all before building, then explicitly connect a Settings UI.";
            }
            catch (Exception error) { _status.text = "Failed: " + error.Message; }
        }
        private static string[] Usages(SettingDefinition definition)
        {
            string path = AssetDatabase.GetAssetPath(definition);
            return AssetDatabase.GetAllAssetPaths().Where(candidate => candidate.StartsWith("Assets/_Project/", StringComparison.Ordinal) && candidate != path && !AssetDatabase.IsValidFolder(candidate) && AssetDatabase.GetDependencies(candidate, false).Contains(path)).ToArray();
        }
        private void FindUsages(SettingDefinition definition) { var uses = Usages(definition); _status.text = uses.Length == 0 ? "No direct asset references found. Code and stable string IDs also need review." : string.Join("\n", uses); }
        private void Remove(SettingDefinition definition)
        {
            var uses = Usages(definition); if (uses.Length > 0) { _status.text = "Remove inbound references first:\n" + string.Join("\n", uses); return; }
            string path = AssetDatabase.GetAssetPath(definition);
            if (!EditorUtility.DisplayDialog("Remove Settings definition", "Delete only " + path + "? Saved player keys remain. Check code and string-ID references first.", "Remove definition", "Cancel")) return;
            if (_inspector != null) DestroyImmediate(_inspector); _inspector = null;
            AssetDatabase.DeleteAsset(path); _details.Clear(); RefreshDefinitions(); _status.text = "Removed " + path;
        }
        private static void ShowRuntime(VisualElement parent)
        {
            parent.Q<Label>("runtime-state")?.RemoveFromHierarchy(); string text = "Settings service is stopped.";
            if (BrickHost.Current != null && BrickHost.Current.TryGet<IForgeSettingsService>(out var service)) text = string.Join("\n", service.Snapshot().Select(state => state.Definition.Label + ": desired=" + state.Committed + ", effective=" + (state.Effective?.Text ?? "Unknown") + ", pending=" + (state.Pending?.Text ?? "None") + (state.IsSaved ? ", saved" : ", NOT SAVED") + ". " + state.Message));
            var label = Text(text); label.name = "runtime-state"; parent.Add(label);
        }
        private void ReleaseDraft() { if (_draft != null) DestroyImmediate(_draft); _draft = null; }
        private void OnDisable() { if (_inspector != null) DestroyImmediate(_inspector); _inspector = null; ReleaseDraft(); }
        private static VisualElement Card(VisualElement parent) { var card = new VisualElement(); card.AddToClassList("forge-card"); parent.Add(card); return card; }
        private static Label Text(string text, string style = null) { var label = new Label(text); label.style.whiteSpace = WhiteSpace.Normal; if (style != null) label.AddToClassList(style); return label; }
    }
}
