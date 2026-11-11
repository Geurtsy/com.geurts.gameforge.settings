// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using Geurts.GameForge.God.Editor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Geurts.GameForge.Settings.Editor
{
    public sealed partial class SettingsPanelView
    {
        private SettingsAutomaticSetupRequest _automaticRequest;
        private SettingsAutomaticSetupPlan _automaticPlan;
        private VisualElement _automaticReview;

        /// <summary>Prepares explicit automatic setup targets in this view without creating assets or authorizing a commit.</summary>
        /// <param name="request">Scene targets and options that remain editable until the user reviews them.</param>
        public void PrepareAutomaticSetup(SettingsAutomaticSetupRequest request)
        {
            _automaticRequest = request ?? throw new ArgumentNullException(nameof(request));
            InvalidateAutomaticSetup(); BuildDefinitions(); ShowArea(0);
        }

        /// <summary>Builds the bulk workflow using the existing themed section and shared review/commit API.</summary>
        private void BuildAutomaticSetup(VisualElement area)
        {
            var section = Section(area, 0, "Automatic Unity settings setup", "Your Settings/Automatic setup");
            section.Add(Text("Create the supported settings and connect their Unity providers together. Your settings UI remains yours to connect."));
            section.Add(new Button(() => PrepareAutomaticSetup(SettingsAutomaticSetup.Suggest())) { text = "Find Unity targets", name = "automatic_find_targets" });
            if (_automaticRequest == null) { section.Add(Text("Find Unity targets to prepare setup. Opening this section changes nothing.")); return; }
            var request = _automaticRequest;
            ObjectField(section, "Provider scope (loaded scene)", typeof(GameObject), request.Scope, value => { request.Scope = value as GameObject; InvalidateAutomaticSetup(); }, name: "automatic_scope");
            ObjectField(section, "Camera", typeof(Camera), request.Camera, value => { request.Camera = value as Camera; InvalidateAutomaticSetup(); }, name: "automatic_camera");
            ObjectField(section, "Terrain (when used)", typeof(Terrain), request.Terrain, value => { request.Terrain = value as Terrain; InvalidateAutomaticSetup(); }, name: "automatic_terrain");
            ObjectField(section, "Player Input", typeof(PlayerInput), request.Player, value => { request.Player = value as PlayerInput; InvalidateAutomaticSetup(); }, name: "automatic_player");
            StringField(section, "Gameplay maps (comma separated)", string.Join(", ", request.GameplayMaps), value => { request.GameplayMaps = value.Split(',').Select(map => map.Trim()).Where(map => map.Length > 0).Distinct().ToArray(); InvalidateAutomaticSetup(); }, "automatic_maps");
            ObjectField(section, "Existing runtime catalogue (optional)", typeof(SettingsCatalogue), request.Catalogue, value => { request.Catalogue = value as SettingsCatalogue; InvalidateAutomaticSetup(); }, false, "automatic_catalogue");
            StringField(section, "New asset folder", request.AssetFolder, value => { request.AssetFolder = value; InvalidateAutomaticSetup(); }, "automatic_folder");
            AutomaticToggle(section, "Include display and HDR", request.IncludeDisplay, value => request.IncludeDisplay = value);
            AutomaticToggle(section, "Include gameplay rebinding", request.IncludeInput, value => request.IncludeInput = value);
            AutomaticToggle(section, "Include supported URP controls", request.IncludeRendering, value => request.IncludeRendering = value);
            section.Add(new Button(() =>
            {
                InvalidateAutomaticSetup(); _automaticPlan = SettingsAutomaticSetup.Review(request); RenderAutomaticReview(); _validation.Invalidate();
            }) { text = "Review Automatic Setup", name = "automatic_review" });
            _automaticReview = new VisualElement { name = "automatic_review_result" }; section.Add(_automaticReview); RenderAutomaticReview();
            var help = new Foldout { text = "Help", value = false }; section.Add(help);
            help.Add(Text("Find Unity targets selects only unambiguous loaded objects. Choose the owning scene scope, camera and authored gameplay maps; UI navigation maps stay excluded. Review shows the definitions, hardware limits and missing prerequisites. Create and Connect All creates assets and provider components with Undo, retaining existing defaults. Save the affected scene, then connect the resulting catalogue and Apply/Cancel to your UI. Missing or ambiguous owners require a selection; setup never invents game controls or changes a render pipeline."));
        }

        /// <summary>Shows the complete reviewed asset scope, useful findings and explicit commit action.</summary>
        private void RenderAutomaticReview()
        {
            if (_automaticReview == null) return; _automaticReview.Clear();
            if (_automaticPlan == null) return;
            foreach (string error in _automaticPlan.Errors) _automaticReview.Add(new HelpBox("Error: " + error, HelpBoxMessageType.Error));
            foreach (string finding in _automaticPlan.Findings) _automaticReview.Add(new HelpBox("Information: " + finding, HelpBoxMessageType.Info));
            var list = new Foldout { text = "Settings to create or reuse (" + _automaticPlan.Definitions.Count + ")" }; _automaticReview.Add(list);
            foreach (var definition in _automaticPlan.Definitions) list.Add(Text(definition.Describe().Category + " — " + definition.Label));
            var create = new Button(() =>
            {
                var result = SettingsAutomaticSetup.Commit(_automaticPlan);
                Status(result.Succeeded ? "Automatic setup saved. Unity providers are connected; save the scene and connect your settings UI." : string.Join("\n", result.Issues.Select(issue => issue.ToString())));
                if (result.Succeeded) { _menuRequest.Catalogue = _automaticRequest.Catalogue; InvalidateAutomaticSetup(); BuildDefinitions(); BuildConnections(); BuildMenu(); }
            }) { text = "Create and Connect All", name = "automatic_commit" };
            create.SetEnabled(_automaticPlan.CanCommit); _automaticReview.Add(create);
            _automaticReview.Add(new Button(() => { InvalidateAutomaticSetup(); _validation.Invalidate(); }) { text = "Cancel automatic setup", name = "automatic_cancel" });
        }

        /// <summary>Discards only transient review authority when inputs or project state change.</summary>
        private void InvalidateAutomaticSetup()
        { _automaticPlan?.Dispose(); _automaticPlan = null; _automaticReview?.Clear(); }

        /// <summary>Adds a normal labelled option that always invalidates its prior review.</summary>
        private void AutomaticToggle(VisualElement parent, string label, bool value, Action<bool> assign)
        { var toggle = new Toggle(label) { value = value }; toggle.RegisterValueChangedCallback(change => { assign(change.newValue); InvalidateAutomaticSetup(); }); parent.Add(toggle); }
    }
}
