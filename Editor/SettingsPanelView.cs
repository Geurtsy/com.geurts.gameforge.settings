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
        private readonly ForgeAuthoringValidation _validation;
        private readonly List<ForgeAuthoringSection>[] _sections = { new List<ForgeAuthoringSection>(), new List<ForgeAuthoringSection>(), new List<ForgeAuthoringSection>() };
        private readonly Label[] _tabSummaries = new Label[3];
        private readonly Image[] _tabIcons = new Image[3];
        private IVisualElementScheduledItem _feedbackWork;
        private bool _refreshingFeedback;
        private IReadOnlyList<ForgeAuthoringObjectResult> _displayedFeedback;
        private Label _setupEligibilityLabel;
        private ForgeAuthoringIssue _setupEligibilityIssue;
        private static readonly Version MinimumSettingsAuthoringVersion = new Version(0, 5, 0);
        private string _lastSetupEligibility;
        private static readonly string[] _areaNames = { "Your Settings", "Connections", "Auto Settings Menu" };
        /// <summary>Creates the beginner Settings view and subscribes to the Editor events it owns.</summary>
        public SettingsPanelView()
        {
            _validation = new ForgeAuthoringValidation(EvaluateAuthoring);
            _validation.Invalidated += ScheduleFeedback;
            Root.style.flexGrow = 1;
            var header = Card(Root); header.name = "settings-header"; header.Add(Text("Settings System", "forge-title"));
            header.Add(Text("Create a setting, connect what it controls, then add it to your menu."));
            _status.name = "authoring-status"; header.Add(_status);
            var tabs = new VisualElement(); tabs.style.flexDirection = FlexDirection.Row; tabs.style.flexWrap = Wrap.Wrap; header.Add(tabs);
            var scroll = new ScrollView { name = "settings-content" }; scroll.style.flexGrow = 1; Root.Add(scroll);
            for (int index = 0; index < _areaNames.Length; index++)
            {
                int selected = index; var button = new Button(() => ShowArea(selected)) { text = _areaNames[index], name = "settings_area_" + index };
                _tabIcons[index] = new Image(); _tabIcons[index].style.width = 16; _tabIcons[index].style.height = 16; button.Add(_tabIcons[index]);
                _tabSummaries[index] = Text(""); button.Add(_tabSummaries[index]); tabs.Add(button); scroll.Add(_areas[index]);
            }
            var critical = Card(Root); critical.name = "settings-critical-controls";
            critical.Add(Text("Review creates no setup. Save and Connect runs only after an explicit current review.", "forge-secondary"));
            critical.Add(new Button(ReviewSetup) { text = "Review setup", name = "review_setup" });
            critical.Add(new Button(CancelDraft) { text = "Cancel setup", name = "cancel_setup" });
            _reviewRoot = new VisualElement { name = "setup_review" }; critical.Add(_reviewRoot);
            _menuReviewRoot = new VisualElement { name = "menu_review" }; critical.Add(_menuReviewRoot);
            BuildDefinitions(); BuildConnections(); BuildMenu(); ShowArea(0);
            EditorApplication.update += Poll; EditorApplication.projectChanged += ProjectChanged;
            AssemblyReloadEvents.beforeAssemblyReload += Dispose; EditorApplication.quitting += Dispose;
            RefreshFeedback();
        }
        /// <summary>Selects an existing Settings tool area without starting a settings transaction.</summary>
        /// <param name="area">Caller-supplied int input selecting the area for this operation.</param>
        public void ShowArea(int area)
        {
            int next = Mathf.Clamp(area, 0, 2);
            _area = next; for (int i = 0; i < _areas.Length; i++) _areas[i].style.display = i == _area ? DisplayStyle.Flex : DisplayStyle.None;
            if (_reviewRoot != null) _reviewRoot.style.display = _area == 2 ? DisplayStyle.None : DisplayStyle.Flex;
            if (_menuReviewRoot != null) _menuReviewRoot.style.display = _area == 2 ? DisplayStyle.Flex : DisplayStyle.None;
        }
        /// <summary>Creates an in-memory Settings authoring draft; no asset or scene changes are committed.</summary>
        /// <param name="existing">Caller-supplied SettingDefinition input selecting the existing for this operation.</param>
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
            Changed(); BuildDefinitions(); BuildConnections(); ShowArea(0);
            Status(existing != null ? "Edit the draft, then review and Save Changes. The source stays unchanged until you save." : "1. Choose a starting setting. Set its type and Authored Default, then continue to Connections.");
        }
        /// <summary>Copies an unambiguous existing connection into the editable draft.</summary>
        private void LoadExistingConnection(SettingDefinition definition)
        {
            var connections = Resources.FindObjectsOfTypeAll<SettingsTargetConnection>().Where(connection => !EditorUtility.IsPersistent(connection) && connection.Bindings.Any(binding => binding.Definition == definition)).ToArray();
            if (connections.Length != 1) return;
            var connection = connections[0]; _draft.Target = connection.Source; _draft.MemberPath = connection.Bindings.Single(binding => binding.Definition == definition).Path;
            _draft.Consumers = connection.Consumers.ToArray(); _draft.ConsumersReadLive = connection.ConsumersReadLive; _draft.Scope = connection.transform.parent != null ? connection.transform.parent.gameObject : connection.gameObject;
            _draft.Host = Resources.FindObjectsOfTypeAll<SettingsProviderHost>().FirstOrDefault(host => !EditorUtility.IsPersistent(host) && host.Sources.Contains(connection));
        }
        /// <summary>Builds individual and automatic settings authoring without changing project assets.</summary>
        private void BuildDefinitions()
        {
            ReleaseInspector(); var area = ClearArea(0); BuildAutomaticSetup(area); var browser = Section(area, 0, "Choose a setting", "Your Settings"); browser.Add(Text("Your Settings", "forge-eyebrow"));
            browser.Add(new Button(() => BeginDraft()) { text = "Create Setting", name = "create_setting" });
            ObjectField(browser, "Edit an existing setting", typeof(SettingDefinition), _draft?.ExistingDefinition, value => { if (value != null) BeginDraft((SettingDefinition)value); }, false, "definition_selection");
            if (_draft == null) { browser.Add(Text("Start with a built-in setting, or create a custom setting for a game object.")); return; }
            var draft = _draft; _serialized = new SerializedObject(draft.Definition); var details = Section(area, 0, "Setting and catalogue", "Your Settings"); details.name = "setting_details";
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
                    if (draft.DefinitionPath == "Assets/_Project/Settings/Settings/DATA_Settings_CustomSetting.asset" || draft.DefinitionPath == SettingsAssetNaming.DefinitionPath(previous)) draft.DefinitionPath = SettingsAssetNaming.DefinitionPath(suffix);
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
            var advanced = Section(details, 0, "Advanced configuration", "Your Settings/Advanced", false);
            advanced.Add(Text("Keep existing saved keys. New keys use the owner prefix and lowercase words joined with underscores."));
            Property(advanced, "_id", "Saved key"); Property(advanced, "_owner", "Provider owner");
            if (draft.ExistingDefinition == null) StringField(advanced, "Definition asset path", draft.DefinitionPath, value => { draft.DefinitionPath = value; Changed(); });
            _inspector = UnityEditor.Editor.CreateEditor(draft.Definition);
            var odin = new Foldout { text = "All definition fields (Odin)", value = false }; advanced.Add(odin); odin.Add(new IMGUIContainer(() => { if (_inspector != null) _inspector.OnInspectorGUI(); }));
            details.Bind(_serialized); details.TrackSerializedObjectValue(_serialized, _ => Changed());
            CatalogueFields(details);
            details.Add(new Button(() => { BuildConnections(); ShowArea(1); }) { text = "Next: Connect Target", name = "connect_target" });
        }
        /// <summary>Binds the authored-default control appropriate for the selected setting type.</summary>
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
        /// <summary>Changes the draft value type while retaining a previous default that remains valid.</summary>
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
        /// <summary>Normalizes draft-generated keys and names to the supported lowercase word format.</summary>
        private static string Slug(string value) => System.Text.RegularExpressions.Regex.Replace((value ?? "setting").Trim().ToLowerInvariant(), "[^a-z0-9]+", "_").Trim('_') is string slug && slug.Length > 0 ? slug : "setting";
        /// <summary>Shows catalogue selection and explicit draft destinations for a new catalogue.</summary>
        private void CatalogueFields(VisualElement parent)
        {
            parent.Add(Text("Use one runtime catalogue for related settings. Add to an existing catalogue whenever possible.", "forge-secondary"));
            ObjectField(parent, "Runtime catalogue", typeof(SettingsCatalogue), _draft.Catalogue, value => { _draft.Catalogue = value as SettingsCatalogue; Changed(); }, false, "setup_catalogue");
            StringField(parent, "New catalogue path (only if none selected)", _draft.CataloguePath, value => { _draft.CataloguePath = value; Changed(); }, "catalogue_path");
            parent.Add(new Button(() => { _draft.Catalogue = null; _draft.CataloguePath = "Assets/_Project/Settings/Settings/Resources/DATA_Settings_Catalogue.asset"; Changed(); BuildDefinitions(); BuildConnections(); }) { text = "Prepare a new runtime catalogue" });
        }
        /// <summary>Adds a bound field for one serialized property of the current draft.</summary>
        private void Property(VisualElement parent, string property, string label) { parent.Add(new PropertyField(_serialized.FindProperty(property), label)); }
        /// <summary>Invalidates stale setup evidence and schedules active preview work after a draft edit.</summary>
        private void Changed()
        {
            _review = null;
            _reviewRoot?.Clear();
            _validation.Invalidate();
            _reviewRoot?.Q<Button>("create_and_connect")?.SetEnabled(false);
            if (_preview?.Session != null) { _previewWork?.Pause(); _previewWork = Root.schedule.Execute(RefreshPreview).StartingIn(350); }
        }
        /// <summary>Invalidates review and preview evidence when project content changes.</summary>
        private void ProjectChanged() { if (_disposed) return; _review = null; _reviewRoot?.Clear(); _validation.Invalidate(); if (_preview?.Session != null) { _previewWork?.Pause(); _previewWork = Root.schedule.Execute(RefreshPreview).StartingIn(350); } }
        /// <summary>Periodically refreshes authoring availability and reports changes to the current view.</summary>
        private void Poll()
        {
            if (_disposed) return;
            double now = EditorApplication.timeSinceStartup;
            if (now < _nextCheck) return;
            _nextCheck = now + 0.5;

#if GEURTS_SHARED_SETTINGS_ELIGIBILITY
            var menuIssue = ForgeSettingsAuthoring.MenuEligibility(out var bridge, out var issue);
#else
            var menuIssue = ForgeSettingsAuthoring.MenuEligibility(out var bridge);
            var issue = SetupEligibility();
#endif
            _setupEligibilityIssue = issue;
            RefreshEligibility(menuIssue, bridge);
            if (_review != null)
            {
                var commit = _reviewRoot.Q<Button>("create_and_connect");
                bool canCommit = issue == null && _review.CanCommit;
                if (commit != null && commit.enabledSelf != canCommit) commit.SetEnabled(canCommit);
            }

            string setup = issue?.ToString();
            if (setup != _lastSetupEligibility)
            {
                _lastSetupEligibility = setup;
                _validation.Invalidate();
            }
            if (_setupEligibilityLabel != null)
            {
                string message = setup ?? "Settings authoring is available.";
                if (_setupEligibilityLabel.text != message) _setupEligibilityLabel.text = message;
            }

            RefreshFeedback();
        }
        /// <summary>Checks the shared mutation guard and the Settings module prerequisite.</summary>
        private static ForgeAuthoringIssue SetupEligibility() => ForgeSettingsAuthoring.MutationIssue() ?? ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, MinimumSettingsAuthoringVersion);
        /// <summary>Unbinds draft fields and releases the temporary serialized object and inspector.</summary>
        private void ReleaseInspector() { _areas[0].Unbind(); _serialized?.Dispose(); _serialized = null; if (_inspector != null) UnityEngine.Object.DestroyImmediate(_inspector); _inspector = null; }
        /// <summary>Shows the latest operation status using the shared theme text color.</summary>
        private void Status(string message) { _status.text = message; _status.style.color = ForgeEditorTheme.Text; }
        /// <summary>Discards the unsaved setup draft and rebuilds its controls without committing changes.</summary>
        private void CancelDraft() { ReleaseInspector(); _draft?.Dispose(); _draft = null; Changed(); BuildDefinitions(); BuildConnections(); Status("Draft discarded. No setup was created."); }
        /// <summary>Disposes current validation sections before rebuilding the selected area.</summary>
        private VisualElement ClearArea(int index) { foreach (var section in _sections[index]) section.Dispose(); _sections[index].Clear(); _areas[index].Clear(); return _areas[index]; }
        /// <summary>Adds an owned foldout backed by the shared authoring cache.</summary>
        private VisualElement Section(VisualElement parent, int area, string title, string scope, bool expanded = true)
        { var section = new ForgeAuthoringSection(title, scope, _validation, expanded); _sections[area].Add(section); parent.Add(section.Root); return section.Controls; }
        /// <summary>Aggregates individual, automatic and menu authoring findings for visible and hidden sections.</summary>
        private IEnumerable<ForgeAuthoringObjectResult> EvaluateAuthoring()
        {
            if (_automaticPlan != null) yield return new ForgeAuthoringObjectResult("Automatic setup", FORGE_AUTHORING_STATE.CHECKED,
                _automaticPlan.Errors.Select(error => new ForgeAuthoringFinding("Your Settings/Automatic setup", "Targets", error, FORGE_AUTHORING_SEVERITY.ERROR)), "Review is read-only; Create and Connect All rechecks freshness.");
            foreach (var result in SettingsAuthoringRules.Draft(_draft, _setupEligibilityIssue)) yield return result;
            var findings = new List<ForgeAuthoringFinding>();
            if (_menuEligibilityIssue != null) findings.Add(ForgeAuthoringFinding.FromIssue("Auto Settings Menu", "Availability", _menuEligibilityIssue));
            if (_menuReview != null) findings.AddRange(_menuReview.Issues.Select(problem => ForgeAuthoringFinding.FromIssue("Auto Settings Menu/Advanced", problem.Code, problem)));
            if (_menuRequest.Catalogue) findings.AddRange(SettingsAuthoringRules.Source(_menuRequest.Catalogue).Findings.Select(problem => new ForgeAuthoringFinding("Auto Settings Menu", problem.Field, problem.Message, problem.Severity)));
            yield return new ForgeAuthoringObjectResult("Menu authoring", FORGE_AUTHORING_STATE.CHECKED, findings, "Menu connections and previews require explicit review. Source metadata does not certify runtime effects or input.");
        }
        /// <summary>Coalesces validation events into one queued feedback refresh.</summary>
        private void ScheduleFeedback() { if (_disposed || _feedbackWork != null || _refreshingFeedback) return; _feedbackWork = Root.schedule.Execute(() => { _feedbackWork = null; RefreshFeedback(); }); }
        /// <summary>Applies each new shared validation snapshot to tab summaries and authoring sections.</summary>
        private void RefreshFeedback()
        {
            if (_disposed || _refreshingFeedback) return; _refreshingFeedback = true;
            try
            {
                // The shared validator publishes a new immutable result snapshot only after invalidation.
                var feedback = _validation.Results;
                if (ReferenceEquals(_displayedFeedback, feedback)) return;

                for (int i = 0; i < _areaNames.Length; i++)
                {
                    var summary = _validation.Summary(_areaNames[i]);
                    _tabSummaries[i].text = summary.Text;
                    _tabIcons[i].image = ForgeAuthoringPresentation.Icon(summary.Severity);
                }
                foreach (var sections in _sections)
                    foreach (var section in sections) section.Refresh();
                _displayedFeedback = feedback;
            }
            finally { _refreshingFeedback = false; }
        }
        /// <summary>Releases this owner&apos;s subscriptions, views and disposable resources; repeated cleanup retains unrelated state.</summary>
        public void Dispose()
        { if (_disposed) return; _disposed = true; InvalidateAutomaticSetup(); EditorApplication.update -= Poll; EditorApplication.projectChanged -= ProjectChanged; AssemblyReloadEvents.beforeAssemblyReload -= Dispose; EditorApplication.quitting -= Dispose; _previewWork?.Pause(); _feedbackWork?.Pause(); _preview?.Dispose(); ReleaseInspector(); foreach (var sections in _sections) foreach (var section in sections) section.Dispose(); _validation.Invalidated -= ScheduleFeedback; _validation.Dispose(); _displayedFeedback = null; _setupEligibilityLabel = null; _draft?.Dispose(); _draft = null; Root.RemoveFromHierarchy(); }
        /// <summary>Appends a themed content container to an existing view.</summary>
        private static VisualElement Card(VisualElement parent) { var card = new VisualElement(); card.AddToClassList("forge-card"); parent.Add(card); return card; }
        /// <summary>Creates a wrapping label with optional shared theme styling.</summary>
        private static Label Text(string text, string style = null) { var label = new Label(text); label.style.whiteSpace = WhiteSpace.Normal; if (style != null) label.AddToClassList(style); return label; }
        /// <summary>Adds an object picker that constrains target type and reports explicit selection changes.</summary>
        private static ObjectField ObjectField(VisualElement parent, string label, Type type, UnityEngine.Object value, Action<UnityEngine.Object> changed, bool scene = true, string name = null)
        { var field = new ObjectField(label) { objectType = type, allowSceneObjects = scene, value = value, name = name }; field.RegisterValueChangedCallback(change => changed(change.newValue)); parent.Add(field); return field; }
        /// <summary>Adds a text field that forwards edits to its draft owner.</summary>
        private static TextField StringField(VisualElement parent, string label, string value, Action<string> changed, string name = null)
        { var field = new TextField(label) { value = value ?? "", name = name }; field.RegisterValueChangedCallback(change => changed(change.newValue)); parent.Add(field); return field; }
    }
}
