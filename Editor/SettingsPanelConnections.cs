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
        private string _targetKind = "ScriptableObject";
        /// <summary>Builds the target, provider and review controls for the current draft.</summary>
        private void BuildConnections()
        {
            _setupEligibilityLabel = null;
            var area = ClearArea(1); var card = Section(area, 1, "Target and provider", "Connections"); card.Add(Text("Connections", "forge-eyebrow"));
            if (_draft == null) { card.Add(Text("Create or select a setting in Your Settings first.")); card.Add(new Button(() => ShowArea(0)) { text = "Your Settings" }); return; }
            var draft = _draft;
            _setupEligibilityIssue = SetupEligibility();
            _setupEligibilityLabel = Text(_setupEligibilityIssue?.ToString() ?? "Settings authoring is available.", "forge-secondary");
            _setupEligibilityLabel.name = "setup_eligibility";
            card.Add(_setupEligibilityLabel);
            card.Add(Text("2. Choose what this setting controls. Select a provider scope so setup can create and register the connection for you."));
            if (SettingsAdapters.Create(draft.Definition.Adapter) != null && draft.ExistingProvider == null) card.Add(Text("This built-in setting already has its engine effect. Choose its runtime catalogue, then review setup."));
            else
            {
                if (draft.Target is Component) _targetKind = "Component"; else if (draft.Target is ScriptableObject) _targetKind = "ScriptableObject"; else if (draft.ExistingProvider != null) _targetKind = "Existing Provider";
                var kinds = new List<string> { "ScriptableObject", "Component", "Existing Provider" }; var kind = new DropdownField("Connect Target", kinds, kinds.IndexOf(_targetKind)) { name = "target_kind" }; card.Add(kind);
                kind.RegisterValueChangedCallback(change => { _targetKind = change.newValue; draft.Target = null; draft.ExistingProvider = null; draft.Consumers = Array.Empty<SettingsConsumerBinding>(); Changed(); BuildConnections(); });
                ObjectField(card, "Provider scope", typeof(GameObject), draft.Scope, value => { draft.Scope = value as GameObject; draft.Host = draft.Scope != null ? draft.Scope.GetComponent<SettingsProviderHost>() : null; Changed(); }, true, "provider_scope");
                ObjectField(card, "Existing provider host (optional)", typeof(SettingsProviderHost), draft.Host, value => { draft.Host = value as SettingsProviderHost; Changed(); }, true, "provider_host");
                card.Add(Text("Use a scene object, or open a provider prefab in Prefab Mode and select an object inside it. Reuse the host already registering this settings owner.", "forge-secondary"));
                if (_targetKind == "Existing Provider") BuildProvider(card);
                else
                {
                    ObjectField(card, "Target", _targetKind == "Component" ? typeof(Component) : typeof(ScriptableObject), draft.Target, value => { draft.Target = value; draft.MemberPath = ""; Changed(); BuildConnections(); }, _targetKind == "Component", "binding_target");
                    if (draft.Target != null) BuildMembers(card);
                    if (_targetKind == "ScriptableObject") BuildConsumers(card);
                }
                var replace = new Toggle("Replace Selected Binding") { value = draft.ReplaceBinding }; replace.RegisterValueChangedCallback(change => { draft.ReplaceBinding = change.newValue; Changed(); }); card.Add(replace);
            }
            CatalogueFields(card);
            card.Add(new Button(CheckConnection) { text = "Check Connection", name = "check_connection" });
            if (_review != null) DrawReview();
        }
        /// <summary>Presents supported serialized fields and explains why other fields cannot be selected.</summary>
        private void BuildMembers(VisualElement parent)
        {
            var members = SettingsMemberDiscovery.Discover(_draft.Target.GetType()); var supported = members.Where(member => member.Supported).ToArray();
            if (supported.Length == 0) parent.Add(Text("No supported serialized fields were found. Use an existing owner provider for properties or custom behavior."));
            else
            {
                var names = new[] { "Choose a field" }.Concat(supported.Select(member => member.Path + " · " + member.ValueType.Name)).ToList();
                int selected = Array.FindIndex(supported, member => member.Path == _draft.MemberPath) + 1;
                var field = new DropdownField("Field", names, selected) { name = "binding_field" }; parent.Add(field);
                field.RegisterValueChangedCallback(change =>
                {
                    int index = names.IndexOf(change.newValue) - 1; _draft.MemberPath = index >= 0 ? supported[index].Path : "";
                    if (index >= 0 && _draft.ExistingDefinition == null)
                    {
                        var path = SettingsFieldPath.Resolve(_draft.Target.GetType(), _draft.MemberPath);
                        var type = _draft.Definition.Describe().Default.Type;
                        if (type != path.SettingType || path.ValueType.IsEnum) ChangeType(path.SettingType, path.Choices);
                    }
                    Changed(); BuildConnections();
                });
                if (!string.IsNullOrEmpty(_draft.MemberPath))
                {
                    try { var metadata = _draft.Definition.Describe(); parent.Add(Text(metadata.Label + " → " + _draft.Target.name + " → " + _draft.MemberPath + "\n" + metadata.Default.Type + " · Authored Default " + metadata.Default.Text + " · " + metadata.Timing)); }
                    catch (Exception error) { parent.Add(Text(error.Message)); }
                    parent.Add(new Button(() => ReviewTargetValue(parent)) { text = "Review target value as Authored Default" });
                }
            }
            var unsupported = new Foldout { text = "Unsupported members and reasons", value = false }; parent.Add(unsupported);
            foreach (var member in members.Where(member => !member.Supported)) unsupported.Add(Text(member.Path + ": " + member.Issue.Message));
        }
        /// <summary>Shows the selected target value and verifies its freshness before adopting it into the draft.</summary>
        private void ReviewTargetValue(VisualElement parent)
        {
            try
            {
                var adopted = SettingsMemberDiscovery.ReviewValue(_draft.Target, _draft.MemberPath);
                var review = Card(parent); review.Add(Text("Target value: " + adopted.Value.Text + ". Use this only if it should become the Authored Default."));
                review.Add(new Button(() =>
                {
                    try
                    {
                        var current = SettingsMemberDiscovery.ReviewValue(adopted.Target, adopted.Path);
                        if (_draft.Target != adopted.Target || _draft.MemberPath != adopted.Path || !current.Value.Equals(adopted.Value)) throw new InvalidOperationException("The reviewed target changed. Read it again before adopting.");
                        _draft.Definition.AdoptDefault(adopted.Value); Changed(); BuildDefinitions(); BuildConnections(); Status("The draft now uses the reviewed value. Save setup explicitly to change the authored asset.");
                    }
                    catch (Exception error) { Status(error.Message); }
                }) { text = "Use reviewed value" });
            }
            catch (Exception error) { Status("Could not read the selected field: " + error.Message); }
        }
        /// <summary>Builds typed consumer reference controls without modifying the authored consumers.</summary>
        private void BuildConsumers(VisualElement parent)
        {
            parent.Add(Text("Select each component that reads this configuration, then its reference field. Runtime values use a shared copy; the source asset stays unchanged."));
            for (int i = 0; i < _draft.Consumers.Length; i++)
            {
                int index = i; var consumer = _draft.Consumers[i]; var row = Card(parent);
                ObjectField(row, "Consumer", typeof(Component), consumer.Consumer, value => { _draft.Consumers[index] = new SettingsConsumerBinding(value as Component, ""); Changed(); BuildConnections(); }, true, "consumer_" + i);
                if (consumer.Consumer != null)
                {
                    var members = SettingsMemberDiscovery.Discover(consumer.Consumer.GetType(), true).Where(member => member.Supported && (_draft.Target == null || member.ValueType.IsInstanceOfType(_draft.Target))).ToArray();
                    var choices = new[] { "Choose reference field" }.Concat(members.Select(member => member.Path)).ToList(); int current = choices.IndexOf(consumer.Path);
                    var path = new DropdownField("Configuration reference", choices, Math.Max(0, current)); row.Add(path);
                    path.RegisterValueChangedCallback(change => { _draft.Consumers[index] = new SettingsConsumerBinding(consumer.Consumer, choices.IndexOf(change.newValue) == 0 ? "" : change.newValue); Changed(); });
                }
                row.Add(new Button(() => { _draft.Consumers = _draft.Consumers.Where((_, position) => position != index).ToArray(); Changed(); BuildConnections(); }) { text = "Remove consumer" });
            }
            parent.Add(new Button(() => { _draft.Consumers = _draft.Consumers.Concat(new[] { new SettingsConsumerBinding(null, "") }).ToArray(); Changed(); BuildConnections(); }) { text = "Add consumer", name = "add_consumer" });
            var live = new Toggle("These consumers read the reference live") { value = _draft.ConsumersReadLive, name = "live_consumers" }; live.RegisterValueChangedCallback(change => { _draft.ConsumersReadLive = change.newValue; Changed(); }); parent.Add(live);
            parent.Add(Text("Consumers that cache values, initialize before this connection, or load the asset separately need an owner-specific adapter. A copy alone does not connect those behaviors.", "forge-secondary"));
            var replace = new Toggle("Replace Selected Consumer References") { value = _draft.ReplaceConsumerReferences }; replace.RegisterValueChangedCallback(change => { _draft.ReplaceConsumerReferences = change.newValue; Changed(); }); parent.Add(replace);
        }
        /// <summary>Shows existing provider selection and offers an explicit metadata inspection action.</summary>
        private void BuildProvider(VisualElement parent)
        {
            ObjectField(parent, "Existing provider", typeof(SettingsProviderSource), _draft.ExistingProvider, value => { _draft.ExistingProvider = value as SettingsProviderSource; Changed(); BuildConnections(); }, true, "existing_provider");
            if (_draft.ExistingProvider == null) return;
            parent.Add(ForgeAuthoringPresentation.Callout("Provider operation not checked", "Review provider settings explicitly to inspect this owner's supported definitions. Switching tabs and routine feedback do not create provider leases.", FORGE_AUTHORING_SEVERITY.INFORMATION));
            var results = new VisualElement(); parent.Add(results);
            parent.Add(new Button(() => { results.Clear(); DrawProviderMetadata(results); }) { text = "Review provider settings", name = "review_provider_settings" });
        }
        /// <summary>Uses one owned provider lease to show metadata and connect selectable authored definitions.</summary>
        private void DrawProviderMetadata(VisualElement parent)
        {
            if (_draft?.ExistingProvider == null) return;
            try
            {
                var provider = _draft.ExistingProvider.CreateProvider();
                try
                {
                    var scannedDefinitions = new Dictionary<string, SettingDefinition>(StringComparer.Ordinal);
                    string[] assetGuids = null;
                    int nextAsset = 0;
                    foreach (var registration in provider.Settings)
                    {
                        var metadata = registration.Definition; parent.Add(Text(metadata.Label + " · " + metadata.Owner + " · " + metadata.Timing));
                        var definition = FindProviderDefinition(metadata.Id, scannedDefinitions, ref assetGuids, ref nextAsset);
                        if (definition != null) parent.Add(new Button(() =>
                        {
                            var source = _draft.ExistingProvider; var scope = _draft.Scope; var host = _draft.Host;
                            BeginDraft(definition); _draft.ExistingProvider = source; _draft.Scope = scope; _draft.Host = host; _targetKind = "Existing Provider"; _draft.Target = null; BuildConnections(); ShowArea(1);
                        }) { text = "Use " + metadata.Label });
                        else parent.Add(Text("This provider has no selectable saved definition for this identity. Its owner must expose an authored definition before the no-code setup can include it."));
                    }
                }
                finally { (provider as IDisposable)?.Dispose(); }
            }
            catch (Exception error) { parent.Add(Text("Provider metadata unavailable: " + error.Message)); }
        }

        /// <summary>Finds an authored setting while retaining the first match and the inventory cursor for this review.</summary>
        /// <param name="id">The exact setting identity declared by the provider.</param>
        /// <param name="scannedDefinitions">The first authored asset seen for each previously visited identity.</param>
        /// <param name="assetGuids">The review's lazily discovered Assets inventory.</param>
        /// <param name="nextAsset">The index of the next asset that has not been inspected.</param>
        /// <returns>The first matching definition, or null when the review has exhausted the inventory.</returns>
        private static SettingDefinition FindProviderDefinition(string id, Dictionary<string, SettingDefinition> scannedDefinitions,
            ref string[] assetGuids, ref int nextAsset)
        {
            if (scannedDefinitions.TryGetValue(id, out var match)) return match;
            assetGuids ??= AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" });
            // Advance only as far as needed and retain every earlier match for later registrations.
            while (nextAsset < assetGuids.Length)
            {
                var definition = AssetDatabase.LoadAssetAtPath<SettingDefinition>(AssetDatabase.GUIDToAssetPath(assetGuids[nextAsset++]));
                if (definition == null || definition.Id == null) continue;
                scannedDefinitions.TryAdd(definition.Id, definition);
                if (definition.Id == id) return definition;
            }
            return null;
        }
        /// <summary>Builds an actionable review of the selected settings inputs without committing assets or consumer changes.</summary>
        public void ReviewSetup() { if (_draft == null) return; _review = SettingsAuthoring.Review(_draft); _validation.Invalidate(); DrawReview(); }
        /// <summary>Presents the current setup review and exposes commit only when the review permits it.</summary>
        private void DrawReview()
        {
            if (_reviewRoot == null) return; _reviewRoot.Clear(); _reviewRoot.Add(Text("3. Review, then create and connect.", "forge-eyebrow"));
            var body = new ScrollView { name = "setup-review-details" }; body.style.maxHeight = 160; _reviewRoot.Add(body);
            foreach (string change in _review.Changes) body.Add(Text(change));
            foreach (var issue in _review.Issues) body.Add(ForgeAuthoringPresentation.Callout(issue.Code, issue.Message + " " + issue.Action, issue.Severity));
            var details = new Foldout { text = "Technical details", value = false }; body.Add(details); string report = string.Join("\n", _review.Issues.Select(issue => issue.Code + ": " + issue));
            details.Add(Text(report)); details.Add(new Button(() => EditorGUIUtility.systemCopyBuffer = report) { text = "Copy details" });
            var commit = new Button(CommitSetup) { text = _draft.ExistingDefinition != null ? "Save Changes and Connect" : "Create and Connect", name = "create_and_connect" }; commit.SetEnabled(_review.CanCommit); _reviewRoot.Add(commit);
        }
        /// <summary>Revalidates the selected Settings setup review and commits its owned asset and scene connections with Undo.</summary>
        public void CommitSetup()
        {
            var result = SettingsAuthoring.Commit(_draft, _review);
            if (!result.Succeeded) { Status(string.Join("\n", result.Issues.Select(issue => issue.ToString()))); ReviewSetup(); return; }
            _menuRequest.Catalogue = _draft.Catalogue; _areas[2].Q<UnityEditor.UIElements.ObjectField>("menu_catalogue")?.SetValueWithoutNotify(_draft.Catalogue); Changed(); BuildDefinitions(); BuildConnections();
            Status("Setup saved. Save your edited scene or prefab when ready. Next: configure Auto Settings Menu, preview it, then Connect to My Menu.");
        }
        /// <summary>Reports the draft's connection findings without applying settings or committing setup.</summary>
        private void CheckConnection()
        {
            Status(string.Join("\n", SettingsConnectionStatus.Inspect(_draft)));
        }
    }
}
