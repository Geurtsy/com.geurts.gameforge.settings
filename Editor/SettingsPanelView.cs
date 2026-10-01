// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Beginner authoring view. All mutations and previews delegate to the same public operations used by automation.</summary>
    public sealed partial class SettingsPanelView : IDisposable
    {
        public VisualElement Root { get; } = new VisualElement { name = "settings_panel" };
        public SettingsSetupDraft Draft => _draft;
        private SettingsSetupDraft _draft;
        private readonly VisualElement[] _areas = { new VisualElement(), new VisualElement(), new VisualElement() };
        private readonly Label _status = Text("Choose Create Setting, or select an existing definition. Opening this panel is read-only.");
        private SerializedObject _serialized;
        private UnityEditor.Editor _inspector;
        private SettingsSetupReview _review;
        private VisualElement _reviewRoot;
        private SettingsPreviewController _preview;
        private IVisualElementScheduledItem _previewWork;
        private bool _disposed;
        private double _nextCheck;
        private int _area;
        public SettingsPanelView()
        {
            Root.style.flexGrow = 1;
            var scroll = new ScrollView { name = "settings-content" }; scroll.style.flexGrow = 1; Root.Add(scroll);
            var header = Card(scroll); header.Add(Text("Settings System", "forge-title"));
            header.Add(Text("Create a setting, connect what it controls, then add it to your menu."));
            _status.name = "authoring-status"; header.Add(_status);
            var tabs = new VisualElement(); tabs.style.flexDirection = FlexDirection.Row; tabs.style.flexWrap = Wrap.Wrap; header.Add(tabs);
            string[] names = { "Your Settings", "Connections", "Auto Settings Menu" };
            for (int index = 0; index < names.Length; index++) { int selected = index; tabs.Add(new Button(() => ShowArea(selected)) { text = names[index], name = "settings_area_" + index }); scroll.Add(_areas[index]); }
            BuildDefinitions(); BuildConnections(); BuildMenu(); ShowArea(0);
            EditorApplication.update += Poll; EditorApplication.projectChanged += ProjectChanged;
        }
        public void ShowArea(int area)
        {
            int next = Mathf.Clamp(area, 0, 2);
            if (next != _area) { if (next == 0) BuildDefinitions(); else if (next == 1) BuildConnections(); }
            _area = next; for (int i = 0; i < _areas.Length; i++) _areas[i].style.display = i == _area ? DisplayStyle.Flex : DisplayStyle.None;
        }
        public void BeginDraft(SettingDefinition existing = null)
        {
            ReleaseInspector(); var catalogue = _draft?.Catalogue ?? _menuRequest.Catalogue as SettingsCatalogue; _draft?.Dispose(); _draft = new SettingsSetupDraft(existing) { Catalogue = catalogue };
            if (_draft.Catalogue == null)
            {
                var catalogues = AssetDatabase.FindAssets("t:SettingsCatalogue", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => path.Contains("/Resources/", StringComparison.Ordinal)).Select(AssetDatabase.LoadAssetAtPath<SettingsCatalogue>).ToArray();
                if (catalogues.Length == 1) _draft.Catalogue = catalogues[0];
            }
            if (Selection.activeGameObject != null) _draft.Scope = Selection.activeGameObject;
            if (existing != null) LoadExistingConnection(existing);
            _review = null; BuildDefinitions(); BuildConnections(); ShowArea(0);
            Status(existing != null ? "Edit the draft, then review and Save Changes. The source stays unchanged until you save." : "1. Choose a starting setting. Set its type and Authored Default, then continue to Connections.");
        }
        private void LoadExistingConnection(SettingDefinition definition)
        {
            var connections = Resources.FindObjectsOfTypeAll<SettingsTargetConnection>().Where(connection => !EditorUtility.IsPersistent(connection) && connection.Bindings.Any(binding => binding.Definition == definition)).ToArray();
            if (connections.Length != 1) return;
            var connection = connections[0]; _draft.Target = connection.Source; _draft.MemberPath = connection.Bindings.Single(binding => binding.Definition == definition).Path;
            _draft.Consumers = connection.Consumers.ToArray(); _draft.ConsumersReadLive = connection.ConsumersReadLive; _draft.Scope = connection.transform.parent != null ? connection.transform.parent.gameObject : connection.gameObject;
            _draft.Host = Resources.FindObjectsOfTypeAll<SettingsProviderHost>().FirstOrDefault(host => !EditorUtility.IsPersistent(host) && host.Sources.Contains(connection));
        }
        private void BuildDefinitions()
        {
            ReleaseInspector(); var area = _areas[0]; area.Clear(); var browser = Card(area); browser.Add(Text("Your Settings", "forge-eyebrow"));
            browser.Add(new Button(() => BeginDraft()) { text = "Create Setting", name = "create_setting" });
            ObjectField(browser, "Edit an existing setting", typeof(SettingDefinition), _draft?.ExistingDefinition, value => { if (value != null) BeginDraft((SettingDefinition)value); }, false, "definition_selection");
            if (_draft == null) { browser.Add(Text("Start with a built-in setting, or create a custom setting for a game object.")); return; }
            var draft = _draft; _serialized = new SerializedObject(draft.Definition); var details = Card(area); details.name = "setting_details";
            if (draft.ExistingDefinition == null)
            {
                var choices = new List<string> { "Custom Setting", "Frame rate limit", "Run while unfocused" };
                int choice = draft.Definition.Adapter == "performance.foregroundFrameRateLimit" ? 1 : draft.Definition.Adapter == "performance.runInBackground" ? 2 : 0;
                var starter = new DropdownField("Start with", choices, choice) { name = "starter_choice" }; details.Add(starter);
                starter.RegisterValueChangedCallback(change =>
                {
                    if (change.newValue == choices[1]) draft.Definition.Configure(SettingsBrick.PackageId + ".frame_rate_limit", SettingsBrick.PackageId, "Frame rate limit", "Maximum frame rate. -1 means unlimited; vertical sync takes priority.", ForgeSettingValue.Integer(-1), "performance.foregroundFrameRateLimit", -1, 1000);
                    else if (change.newValue == choices[2]) draft.Definition.Configure(SettingsBrick.PackageId + ".run_while_unfocused", SettingsBrick.PackageId, "Run while unfocused", "Keep running when another window is active.", ForgeSettingValue.Boolean(true), "performance.runInBackground");
                    else draft.Definition.Configure("game.settings.custom_setting", "game.settings", "Custom Setting", "Choose what this setting controls.", ForgeSettingValue.Float(1), SettingsTargetConnection.AdapterKey, 0, 30);
                    draft.Target = null; draft.ExistingProvider = null; Changed(); BuildDefinitions(); BuildConnections();
                });
            }
            details.Add(Text("1. Name the setting and choose its starting value. Player changes never overwrite this Authored Default."));
            StringField(details, "Name", draft.Definition.Label, value =>
            {
                string previous = Slug(draft.Definition.Label); _serialized.Update(); _serialized.FindProperty("_label").stringValue = value;
                if (draft.ExistingDefinition == null && draft.Definition.Adapter == SettingsTargetConnection.AdapterKey)
                {
                    string suffix = Slug(value); var id = _serialized.FindProperty("_id");
                    if (id.stringValue == "game.settings." + previous) id.stringValue = "game.settings." + suffix;
                    if (draft.DefinitionPath == "Assets/_Project/Settings/Settings/setting.asset" || draft.DefinitionPath == "Assets/_Project/Settings/Settings/" + previous + ".asset") draft.DefinitionPath = "Assets/_Project/Settings/Settings/" + suffix + ".asset";
                }
                _serialized.ApplyModifiedProperties(); Changed();
            }, "setting_name"); Property(details, "_description", "What it changes");
            var types = new List<string> { "Boolean", "Integer", "Number", "Text", "Enum choices" };
            var type = (FORGE_SETTING_TYPE)_serialized.FindProperty("_type").enumValueIndex;
            if (type != FORGE_SETTING_TYPE.STRUCTURED)
            {
                var typeField = new DropdownField("Type", types, (int)type) { name = "setting_type" }; details.Add(typeField);
                typeField.SetEnabled(draft.ExistingDefinition == null && draft.Definition.Adapter == SettingsTargetConnection.AdapterKey);
                typeField.RegisterValueChangedCallback(change => { ChangeType((FORGE_SETTING_TYPE)types.IndexOf(change.newValue)); BuildDefinitions(); });
            }
            BuildDefault(details, type);
            if (type == FORGE_SETTING_TYPE.INTEGER || type == FORGE_SETTING_TYPE.FLOAT) { Property(details, "_minimum", "Lowest value"); Property(details, "_maximum", "Highest value"); Property(details, "_step", "Step (0 means any value)"); }
            if (type == FORGE_SETTING_TYPE.STRING) Property(details, "_maximumLength", "Maximum characters");
            if (type == FORGE_SETTING_TYPE.CHOICE) details.Add(Text("Connect an enum field to use its declared choice names. Changing an existing enum contract requires a saved-value migration."));
            Property(details, "_categoryAsset", "Category asset (optional)"); Property(details, "_category", "Category name"); Property(details, "_order", "Order in category"); Property(details, "_exposed", "Show in Auto Settings Menu");
            var advanced = new Foldout { text = "Advanced configuration", value = false }; details.Add(advanced);
            advanced.Add(Text("Keep existing saved keys. New keys use the owner prefix and lowercase words joined with underscores."));
            Property(advanced, "_id", "Saved key"); Property(advanced, "_owner", "Provider owner");
            if (draft.ExistingDefinition == null) StringField(advanced, "Definition asset path", draft.DefinitionPath, value => { draft.DefinitionPath = value; Changed(); });
            _inspector = UnityEditor.Editor.CreateEditor(draft.Definition);
            var odin = new Foldout { text = "All definition fields (Odin)", value = false }; advanced.Add(odin); odin.Add(new IMGUIContainer(() => { if (_inspector != null) _inspector.OnInspectorGUI(); }));
            details.Bind(_serialized); details.TrackSerializedObjectValue(_serialized, _ => Changed());
            CatalogueFields(details);
            details.Add(new Button(() => { BuildConnections(); ShowArea(1); }) { text = "Next: Connect Target", name = "connect_target" });
            details.Add(new Button(() => { ReleaseInspector(); _draft?.Dispose(); _draft = null; _review = null; BuildDefinitions(); BuildConnections(); Status("Draft discarded. No setup was created."); }) { text = "Cancel setup", name = "cancel_setup" });
        }
        private void BuildDefault(VisualElement parent, FORGE_SETTING_TYPE type)
        {
            var property = _serialized.FindProperty("_defaultValue"); string text = property.stringValue;
            void Set(string value) { if (_serialized == null) return; _serialized.Update(); _serialized.FindProperty("_defaultValue").stringValue = value; _serialized.ApplyModifiedProperties(); Changed(); }
            if (type == FORGE_SETTING_TYPE.BOOLEAN) { var field = new Toggle("Authored Default") { value = text == "true", name = "authored_default" }; field.RegisterValueChangedCallback(change => Set(change.newValue ? "true" : "false")); parent.Add(field); }
            else if (type == FORGE_SETTING_TYPE.INTEGER) { int.TryParse(text, out int value); var field = new IntegerField("Authored Default") { value = value, name = "authored_default" }; field.RegisterValueChangedCallback(change => Set(ForgeSettingValue.Integer(change.newValue).Text)); parent.Add(field); }
            else if (type == FORGE_SETTING_TYPE.FLOAT) { float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float value); var field = new FloatField("Authored Default") { value = value, name = "authored_default" }; field.RegisterValueChangedCallback(change => { try { Set(ForgeSettingValue.Float(change.newValue).Text); } catch (Exception error) { Status(error.Message); } }); parent.Add(field); }
            else if (type == FORGE_SETTING_TYPE.CHOICE)
            {
                var choices = _serialized.FindProperty("_choices"); var values = Enumerable.Range(0, choices.arraySize).Select(index => choices.GetArrayElementAtIndex(index).stringValue).ToList();
                var field = new DropdownField("Authored Default", values, Math.Max(0, values.IndexOf(text))) { name = "authored_default" }; field.RegisterValueChangedCallback(change => Set(change.newValue)); parent.Add(field);
            }
            else StringField(parent, "Authored Default", text, Set, "authored_default");
        }
        private void ChangeType(FORGE_SETTING_TYPE type, string[] choices = null)
        {
            using (var serialized = new SerializedObject(_draft.Definition))
            {
                var priorType = (FORGE_SETTING_TYPE)serialized.FindProperty("_type").enumValueIndex;
                string priorValue = serialized.FindProperty("_defaultValue").stringValue;
                serialized.FindProperty("_type").enumValueIndex = (int)type;
                string value = type == FORGE_SETTING_TYPE.BOOLEAN ? "true" : type == FORGE_SETTING_TYPE.STRING ? "" : type == FORGE_SETTING_TYPE.CHOICE ? (choices?.FirstOrDefault() ?? "option_one") : "1";
                if (type == priorType && (type != FORGE_SETTING_TYPE.CHOICE || choices?.Contains(priorValue) == true)) value = priorValue;
                serialized.FindProperty("_defaultValue").stringValue = value;
                if (type == FORGE_SETTING_TYPE.CHOICE) { var array = serialized.FindProperty("_choices"); choices ??= new[] { "option_one", "option_two" }; array.arraySize = choices.Length; for (int i = 0; i < choices.Length; i++) array.GetArrayElementAtIndex(i).stringValue = choices[i]; }
                serialized.ApplyModifiedPropertiesWithoutUndo();
            }
            Changed();
        }
        private static string Slug(string value) => System.Text.RegularExpressions.Regex.Replace((value ?? "setting").Trim().ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_') is string slug && slug.Length > 0 ? slug : "setting";
        private void CatalogueFields(VisualElement parent)
        {
            parent.Add(Text("Use one runtime catalogue for related settings. Add to an existing catalogue whenever possible.", "forge-secondary"));
            ObjectField(parent, "Runtime catalogue", typeof(SettingsCatalogue), _draft.Catalogue, value => { _draft.Catalogue = value as SettingsCatalogue; Changed(); }, false, "setup_catalogue");
            StringField(parent, "New catalogue path (only if none selected)", _draft.CataloguePath, value => { _draft.CataloguePath = value; Changed(); }, "catalogue_path");
            parent.Add(new Button(() => { _draft.Catalogue = null; _draft.CataloguePath = "Assets/_Project/Settings/Settings/Resources/catalogue.asset"; BuildDefinitions(); BuildConnections(); }) { text = "Prepare a new runtime catalogue" });
        }
        private void Property(VisualElement parent, string property, string label) { parent.Add(new PropertyField(_serialized.FindProperty(property), label)); }
        private void Changed()
        {
            _review = null;
            _reviewRoot?.Q<Button>("create_and_connect")?.SetEnabled(false);
            if (_preview?.Session != null) { _previewWork?.Pause(); _previewWork = Root.schedule.Execute(RefreshPreview).StartingIn(350); }
        }
        private void ProjectChanged() { if (!_disposed && _preview?.Session != null) { _previewWork?.Pause(); _previewWork = Root.schedule.Execute(RefreshPreview).StartingIn(350); } }
        private void Poll()
        {
            if (_disposed || EditorApplication.timeSinceStartup < _nextCheck) return; _nextCheck = EditorApplication.timeSinceStartup + 0.5;
            RefreshEligibility();
            var issue = SetupEligibility(); _reviewRoot?.Q<Button>("create_and_connect")?.SetEnabled(issue == null && _review?.CanCommit == true);
            var label = _areas[1].Q<Label>("setup_eligibility"); if (label != null) label.text = issue?.ToString() ?? "Settings authoring is available.";
        }
        private static ForgeAuthoringIssue SetupEligibility() => ForgeSettingsAuthoring.MutationIssue() ?? ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0));
        private void ReleaseInspector() { _areas[0].Unbind(); _serialized?.Dispose(); _serialized = null; if (_inspector != null) UnityEngine.Object.DestroyImmediate(_inspector); _inspector = null; }
        private void Status(string message) { _status.text = message; _status.style.color = ForgeEditorTheme.Text; }
        public void Dispose()
        { if (_disposed) return; _disposed = true; EditorApplication.update -= Poll; EditorApplication.projectChanged -= ProjectChanged; _previewWork?.Pause(); _preview?.Dispose(); ReleaseInspector(); _draft?.Dispose(); _draft = null; Root.RemoveFromHierarchy(); }
        private static VisualElement Card(VisualElement parent) { var card = new VisualElement(); card.AddToClassList("forge-card"); parent.Add(card); return card; }
        private static Label Text(string text, string style = null) { var label = new Label(text); label.style.whiteSpace = WhiteSpace.Normal; if (style != null) label.AddToClassList(style); return label; }
        private static ObjectField ObjectField(VisualElement parent, string label, Type type, UnityEngine.Object value, Action<UnityEngine.Object> changed, bool scene = true, string name = null)
        { var field = new ObjectField(label) { objectType = type, allowSceneObjects = scene, value = value, name = name }; field.RegisterValueChangedCallback(change => changed(change.newValue)); parent.Add(field); return field; }
        private static TextField StringField(VisualElement parent, string label, string value, Action<string> changed, string name = null)
        { var field = new TextField(label) { value = value ?? "", name = name }; field.RegisterValueChangedCallback(change => changed(change.newValue)); parent.Add(field); return field; }
    }
}
