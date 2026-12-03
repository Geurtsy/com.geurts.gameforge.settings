// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Settings.Editor
{
    public sealed partial class SettingsPanelView
    {
        private readonly ForgeSettingsMenuRequest _menuRequest = new ForgeSettingsMenuRequest();
        private ForgeSettingsMenuReview _menuReview;
        private IForgeSettingsMenuAuthoring _bridge;
        private Label _menuEligibility, _previewStatus;
        private VisualElement _menuReviewRoot, _previewRoot;
        private readonly List<Button> _menuActions = new List<Button>();
        private string _lastEligibility;
        private ForgeAuthoringIssue _menuEligibilityIssue;
        /// <summary>Builds menu authoring and isolated preview controls for the current optional bridge.</summary>
        private void BuildMenu()
        {
            var issue = ForgeSettingsAuthoring.MenuEligibility(out var bridge);
            BuildMenu(issue, bridge);
        }

        /// <summary>Builds the menu controls from the current eligibility observation.</summary>
        /// <param name="issue">The observed menu blocker, if present.</param>
        /// <param name="bridge">The observed UI authoring bridge, if available.</param>
        private void BuildMenu(ForgeAuthoringIssue issue, IForgeSettingsMenuAuthoring bridge)
        {
            _bridge = bridge;
            _preview?.Dispose(); _preview = null; _menuActions.Clear();
            var area = ClearArea(2); var card = Section(area, 2, "Menu connection", "Auto Settings Menu"); card.Add(Text("Auto Settings Menu", "forge-eyebrow"));
            card.Add(Text("4. Choose the runtime catalogue and your existing menu. Preview it here, then review Connect to My Menu."));
            _menuEligibility = Text(""); _menuEligibility.name = "menu_eligibility"; card.Add(_menuEligibility);
            ObjectField(card, "Runtime catalogue", typeof(SettingsCatalogue), _menuRequest.Catalogue, value => { _menuRequest.Catalogue = value as SettingsCatalogue; MenuChanged(); }, false, "menu_catalogue");
            ObjectField(card, "UI host", _bridge?.HostType ?? typeof(Component), _menuRequest.Host, value =>
            {
                _menuRequest.Host = value as Component; _menuRequest.Menu = _bridge?.MenuFor(_menuRequest.Host); _menuRequest.Appearance = _bridge?.AppearanceFor(_menuRequest.Menu);
                _menuRequest.Screen = null; _menuRequest.ControlName = null; MenuChanged(); BuildMenu();
            }, true, "menu_host");
            ObjectField(card, "Existing menu", _bridge?.MenuType ?? typeof(ScriptableObject), _menuRequest.Menu, value => { _menuRequest.Menu = value as ScriptableObject; _menuRequest.Appearance = _bridge?.AppearanceFor(_menuRequest.Menu); _menuRequest.Screen = null; MenuChanged(); BuildMenu(); }, false, "existing_menu");
            ObjectField(card, "Appearance", _bridge?.AppearanceType ?? typeof(ScriptableObject), _menuRequest.Appearance, value => { _menuRequest.Appearance = value as ScriptableObject; MenuChanged(); }, false, "menu_appearance");
            var controls = _bridge?.Controls(_menuRequest.Menu).ToArray() ?? Array.Empty<ForgeSettingsMenuControl>();
            var names = new[] { "Choose Settings button" }.Concat(controls.Select(control => control.Label)).ToList();
            int selected = Array.FindIndex(controls, control => control.Screen == _menuRequest.Screen && control.Name == _menuRequest.ControlName) + 1;
            var button = new DropdownField("Settings button", names, selected) { name = "settings_button" }; card.Add(button);
            button.RegisterValueChangedCallback(change => { int index = names.IndexOf(change.newValue) - 1; _menuRequest.Screen = index < 0 ? null : controls[index].Screen; _menuRequest.ControlName = index < 0 ? null : controls[index].Name; MenuChanged(); });
            var replace = new Toggle("Replace Selected Route") { value = _menuRequest.ReplaceSelectedRoute, name = "replace_selected_route" }; replace.RegisterValueChangedCallback(change => { _menuRequest.ReplaceSelectedRoute = change.newValue; MenuChanged(); }); card.Add(replace);
            card.Add(Text("Replacement applies only to the reviewed navigation for this selection. Other callbacks and Settings Demo assets stay intact.", "forge-secondary"));
            var advanced = Section(card, 2, "Advanced menu connection", "Auto Settings Menu/Advanced", false);
            StringField(advanced, "New menu screen ID", _menuRequest.ScreenId, value => { _menuRequest.ScreenId = value; MenuChanged(); }, "menu_screen_id");
            ObjectField(advanced, "Action instead of a button (optional)", typeof(ScriptableObject), _menuRequest.Action, value => { _menuRequest.Action = value as ScriptableObject; _menuRequest.Screen = null; _menuRequest.ControlName = null; MenuChanged(); }, false, "menu_action");
            AddMenuAction(card, "Review Connect to My Menu", ReviewMenu, "review_menu");
            _menuReviewRoot.Clear();
            var preview = Section(area, 2, "Isolated preview", "Auto Settings Menu/Preview"); preview.Add(Text("Preview", "forge-eyebrow"));
            _previewStatus = Text("Select a catalogue, then Refresh Preview. Preview values are separate from your game."); preview.Add(_previewStatus);
            var width = new DropdownField("Preview width", new List<string> { "Normal · 720", "Narrow · 360" }, 0); preview.Add(width);
            _previewRoot = new VisualElement { name = "inline_preview" }; _previewRoot.style.width = 720; _previewRoot.style.maxWidth = Length.Percent(100); _previewRoot.style.minHeight = 460;
            width.RegisterValueChangedCallback(change => _previewRoot.style.width = change.newValue.StartsWith("Narrow", StringComparison.Ordinal) ? 360 : 720);
            AddMenuAction(preview, "Refresh Preview", RefreshPreview, "refresh_preview");
            AddMenuAction(preview, "Pop Out Preview", () => _preview?.PopOut(), "pop_out_preview"); preview.Add(_previewRoot);
            _preview = new SettingsPreviewController(_previewRoot, message => _previewStatus.text = message);
            RefreshEligibility(issue, bridge);
        }
        /// <summary>Adds one menu action to the collection governed by shared eligibility.</summary>
        private void AddMenuAction(VisualElement parent, string text, Action action, string name)
        { var button = new Button(action) { text = text, name = name }; parent.Add(button); _menuActions.Add(button); }
        /// <summary>Invalidates menu review evidence and schedules a refresh of the owned preview when active.</summary>
        private void MenuChanged()
        { _menuReview = null; _menuReviewRoot?.Clear(); _validation.Invalidate(); if (_preview?.Session != null) { _previewWork?.Pause(); _previewWork = Root.schedule.Execute(RefreshPreview).StartingIn(350); } }
        /// <summary>Applies one current menu observation to controls, findings and preview availability.</summary>
        /// <param name="issue">The observed menu blocker, if present.</param>
        /// <param name="bridge">The observed UI authoring bridge, if available.</param>
        private void RefreshEligibility(ForgeAuthoringIssue issue, IForgeSettingsMenuAuthoring bridge)
        {
            if ((bridge == null) != (_bridge == null)) { BuildMenu(issue, bridge); return; }
            _menuEligibilityIssue = issue;
            string reason = issue?.ToString();
            _bridge = bridge;
            string message = reason ?? "Settings and UI Foundations are ready for menu authoring.";
            if (_menuEligibility != null && _menuEligibility.text != message) _menuEligibility.text = message;
            if (reason != _lastEligibility) _validation.Invalidate();
            foreach (var action in _menuActions) action.SetEnabled(issue == null);
            _menuReviewRoot?.Q<Button>("connect_to_my_menu")?.SetEnabled(issue == null && _menuReview?.CanCommit == true);
            if (reason != null && reason != _lastEligibility) _preview?.Suspend(reason);
            _lastEligibility = reason;
        }
        /// <summary>Builds a current menu review and exposes its guarded commit action.</summary>
        private void ReviewMenu()
        {
            var issue = ForgeSettingsAuthoring.MenuEligibility(out var bridge);
            if (issue != null) { Status(issue.ToString()); RefreshEligibility(issue, bridge); return; }
            _bridge = bridge;
            _menuReview = _bridge.Inspect(_menuRequest); _menuReviewRoot.Clear();
            _validation.Invalidate();
            var body = new ScrollView { name = "menu-review-details" }; body.style.maxHeight = 160; _menuReviewRoot.Add(body);
            foreach (var change in _menuReview.Changes) body.Add(Text(change));
            foreach (var problem in _menuReview.Issues) body.Add(ForgeAuthoringPresentation.Callout(problem.Code, problem.ToString(), problem.Severity));
            var commit = new Button(() =>
            {
                var eligibility = ForgeSettingsAuthoring.MenuEligibility(out var bridge); if (eligibility != null) { Status(eligibility.ToString()); return; }
                var result = bridge.Commit(_menuRequest, _menuReview);
                Status(result.Succeeded ? "Auto Settings Menu connected. Save your scene or prefab, then check the menu and its effects in the game." : string.Join("\n", result.Issues.Select(problem => problem.ToString())));
                if (result.Succeeded) _menuReviewRoot.Clear();
            }) { text = "Connect to My Menu", name = "connect_to_my_menu" }; commit.SetEnabled(_menuReview.CanCommit); _menuReviewRoot.Add(commit);
        }
        /// <summary>Refreshes the isolated Settings preview from its current selection without applying player values.</summary>
        public void RefreshPreview()
        {
            var issue = ForgeSettingsAuthoring.MenuEligibility(out _bridge); if (issue != null) { _preview?.Suspend(issue.ToString()); return; }
            var selected = _menuRequest.Catalogue as SettingsCatalogue;
            if (selected == null) { _preview?.Suspend("Choose a runtime catalogue before previewing."); return; }
            try
            {
                var catalogues = AssetDatabase.FindAssets("t:SettingsCatalogue", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Where(path => path.Contains("/Resources/", StringComparison.Ordinal)).Select(AssetDatabase.LoadAssetAtPath<SettingsCatalogue>).Where(catalogue => catalogue != null).Append(selected).Distinct().ToArray();
                var definitions = catalogues.SelectMany(catalogue => catalogue.Definitions).Where(definition => definition != null).Distinct().Select(definition => definition.Describe()).ToDictionary(definition => definition.Id, StringComparer.Ordinal);
                var selection = new HashSet<string>(selected.Definitions.Where(definition => definition != null).Select(definition => definition.Id), StringComparer.Ordinal);
                if (_draft != null && (_draft.Catalogue == selected || selection.Contains(_draft.Definition.Id))) { var metadata = _draft.Definition.Describe(); definitions[metadata.Id] = metadata; selection.Add(metadata.Id); }
                var rules = catalogues.SelectMany(catalogue => catalogue.Rules).Where(rule => rule != null).Distinct().Select(rule => rule.Compile()).ToArray();
                _preview.Refresh(definitions.Values, rules, selection, _menuRequest.Appearance);
            }
            catch (Exception error) { _preview?.Suspend("Preview configuration needs attention: " + error.Message); }
        }
    }
}
