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

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Reviewed, scope-limited authoring operations. The panel and automation use exactly this backend.</summary>
    public static class SettingsAuthoring
    {
        /// <summary>Test seam for rollback assertions; absent in ordinary execution.</summary>
        internal static Action<string> CommitCheckpoint = default;
        /// <summary>Builds an actionable review of the selected settings inputs without committing assets or consumer changes.</summary>
        /// <param name="draft">Caller-supplied SettingsSetupDraft input selecting the draft for this operation.</param>
        /// <returns>The SettingsSetupReview result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static SettingsSetupReview Review(SettingsSetupDraft draft)
            => Review(draft, true);
        /// <summary>Shared metadata admission for automatic feedback. Provider factories and operation fingerprints require explicit Review.</summary>
        /// <param name="draft">Caller-supplied SettingsSetupDraft input selecting the draft for this operation.</param>
        /// <returns>The SettingsSetupReview result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static SettingsSetupReview ReviewMetadata(SettingsSetupDraft draft)
            => Review(draft, false);
        /// <summary>Reviews panel feedback against the current setup eligibility observation.</summary>
        internal static SettingsSetupReview ReviewMetadata(SettingsSetupDraft draft, ForgeAuthoringIssue setupIssue)
            => Review(draft, false, setupIssue);

        /// <summary>Builds a read-only setup plan and checks provider metadata only when requested.</summary>
        private static SettingsSetupReview Review(SettingsSetupDraft draft, bool inspectProviders)
            => Review(draft, inspectProviders, ForgeSettingsAuthoring.MutationIssue() ??
                ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0)));

        /// <summary>Checks draft inputs against the supplied eligibility result and inspects providers only on request.</summary>
        private static SettingsSetupReview Review(SettingsSetupDraft draft, bool inspectProviders, ForgeAuthoringIssue setupIssue)
        {
            var review = new SettingsSetupReview();
            void Issue(string code, string message, string action, UnityEngine.Object context = null) => review.Issues.Add(new ForgeAuthoringIssue(code, message, action, context));
            if (setupIssue != null) review.Issues.Add(setupIssue);
            if (draft == null || draft.IsDisposed) { Issue("draft_missing", "Start a setting draft first.", "Choose Create Setting."); return review; }
            try
            {
                var metadata = draft.Definition.Describe();
                var existing = Existing(draft);
                if (existing != null && !AssetDatabase.GetAssetPath(existing).StartsWith("Assets/_Project/", StringComparison.Ordinal))
                    Issue("definition_read_only", "This definition belongs to a package or another asset owner.", "Create a first-party definition; do not edit an installed package.", existing);
                if (existing != null && existing != draft.ExistingDefinition && Json(existing) != Json(draft.Definition))
                    Issue("id_conflict", "This saved key already belongs to another definition.", "Select that definition or choose a new key.", existing);
                if (draft.ExistingDefinition != null)
                {
                    var prior = draft.ExistingDefinition.Describe();
                    if (prior.Id != metadata.Id || prior.Owner != metadata.Owner || prior.Default.Type != metadata.Default.Type || prior.Version != metadata.Version || !prior.Choices.SequenceEqual(metadata.Choices))
                        Issue("saved_value_incompatible", "The identity, type or enum contract changed. Existing bindings and saved values would be affected.", "Create a new setting, or use an explicit owner migration.", draft.ExistingDefinition);
                }
                if (existing == null) ValidateAssetPath(draft.DefinitionPath, false, review);
                review.Changes.Add(existing != null ? "Use definition: " + AssetDatabase.GetAssetPath(existing) : "Create definition: " + draft.DefinitionPath);
                if (draft.Catalogue == null) ValidateAssetPath(draft.CataloguePath, true, review);
                else if (!AssetDatabase.GetAssetPath(draft.Catalogue).StartsWith("Assets/_Project/", StringComparison.Ordinal) || !AssetDatabase.GetAssetPath(draft.Catalogue).Contains("/Resources/", StringComparison.Ordinal)) Issue("catalogue_not_included", "The selected catalogue must be a first-party asset in a Resources folder.", "Choose the runtime catalogue included by Settings.", draft.Catalogue);
                review.Changes.Add("Include in catalogue: " + (draft.Catalogue != null ? AssetDatabase.GetAssetPath(draft.Catalogue) : draft.CataloguePath));
                if (draft.ExistingProvider != null)
                {
                    if (inspectProviders)
                    {
                    var provider = draft.ExistingProvider.CreateProvider();
                    try
                    {
                        var registration = provider.Settings.SingleOrDefault(item => item.Definition.Id == metadata.Id);
                        if (registration == null || provider.Owner != metadata.Owner || !SameContract(registration.Definition, metadata))
                            Issue("provider_mismatch", "The selected provider does not own this exact setting contract.", "Select one of that provider's supported definitions.", draft.ExistingProvider);
                    }
                    finally { (provider as IDisposable)?.Dispose(); }
                    }
                    ValidateScope(draft, review, inspectProviders); review.Changes.Add("Register existing provider: " + draft.ExistingProvider.name);
                }
                else if (draft.Definition.Adapter == SettingsTargetConnection.AdapterKey)
                {
                    ValidateScope(draft, review, inspectProviders);
                    if (draft.Target == null) Issue("target_missing", metadata.Label + " isn't connected yet.", "Choose a ScriptableObject or Component target.");
                    else
                    {
                        var path = SettingsFieldPath.Resolve(draft.Target.GetType(), draft.MemberPath);
                        if (path.SettingType != metadata.Default.Type) Issue("type_mismatch", "The field and setting types differ.", "Choose a matching field or update the new draft's type.", draft.Target);
                        else path.ConvertValue(metadata.Default);
                        if (path.ValueType.IsEnum && !path.Choices.SequenceEqual(metadata.Choices)) Issue("enum_mismatch", "The definition's choices do not match the declared enum identities.", "Use the selected field's named enum choices.", draft.Target);
                        if (metadata.DisplayRisky || metadata.Group.Length > 0) Issue("owner_contract_required", "Generic fields cannot promise a display-risky or linked transaction.", "Use an owner-provided adapter.");
                        if (draft.Target is Component component && (EditorUtility.IsPersistent(component) || draft.Scope == null || component.gameObject.scene != draft.Scope.scene))
                            Issue("target_scope", "Select the actual scene or prefab-stage component in the provider's scope.", "Open the provider prefab for editing, or select its scene instance.", component);
                        if (draft.Target is ScriptableObject)
                        {
                            if (!AssetDatabase.Contains(draft.Target)) Issue("source_not_saved", "The selected source configuration has not been saved as an asset.", "Choose its saved ScriptableObject asset before connecting.", draft.Target);
                            if (!draft.ConsumersReadLive || draft.Consumers.Length == 0) Issue("consumer_unconnected", "A runtime copy needs consumers that read the selected reference live.", "Select their reference fields and confirm they do not cache values or load a separate copy.");
                            foreach (var consumer in draft.Consumers)
                            {
                                if (consumer?.Consumer == null) { Issue("consumer_missing", "A selected consumer is missing.", "Select it again."); continue; }
                                var reference = SettingsFieldPath.Resolve(consumer.Consumer.GetType(), consumer.Path, true);
                                var currentSource = reference.ReadObject(consumer.Consumer);
                                if (!reference.ValueType.IsInstanceOfType(draft.Target)) Issue("consumer_type_mismatch", "The consumer reference has an incompatible type.", "Choose its matching serialized reference field.", consumer.Consumer);
                                if (currentSource != null && !ReferenceEquals(currentSource, draft.Target) && !draft.ReplaceConsumerReferences)
                                    Issue("consumer_source_mismatch", "The selected consumer currently references another source.", "Review Replace Selected Consumer References to change it explicitly.", consumer.Consumer);
                                if (!ReferenceEquals(currentSource, draft.Target)) review.Changes.Add("Set authored consumer reference: " + consumer.Consumer.name + " → " + consumer.Path + " → " + draft.Target.name);
                                if (draft.Scope == null || consumer.Consumer.gameObject.scene != draft.Scope.scene || EditorUtility.IsPersistent(consumer.Consumer))
                                    Issue("consumer_scope", "The consumer must belong to the selected scene or prefab-stage scope.", "Select its actual instance.", consumer.Consumer);
                                if (consumer.Consumer is MonoBehaviour behaviour && MonoImporter.GetExecutionOrder(MonoScript.FromMonoBehaviour(behaviour)) <= -32000)
                                    Issue("consumer_initializes_early", consumer.Consumer.GetType().Name + " initializes before this connection can safely redirect it.", "Use an owner adapter, or give the consumer a later script execution order.", consumer.Consumer);
                                review.Changes.Add("Redirect at runtime: " + consumer.Consumer.name + " → " + consumer.Path);
                            }
                        }
                        review.Changes.Add("Connect: " + metadata.Label + " → " + draft.Target.name + " → " + draft.MemberPath);
                        var connections = SceneConnections(draft);
                        foreach (var connection in connections)
                        {
                            if (connection.Source == draft.Target && InScope(connection, draft) && connection.Bindings.Any(binding => binding.Definition != null && binding.Definition.Describe().Owner != metadata.Owner))
                                Issue("source_owner_conflict", "This target's connection already belongs to another settings owner.", "Use that owner for the new field or select another explicit scope.", connection);
                            if (draft.Target is ScriptableObject && connection.Source == draft.Target && InScope(connection, draft) && !ConsumersMatch(connection, draft))
                            {
                                if (!draft.ReplaceBinding) Issue("consumer_scope_conflict", "This source already has a runtime copy in the selected scope with different consumers.", "Select the same complete consumer list, or review Replace Selected Binding to change the shared list.", connection);
                                else review.Changes.Add("Replace the shared consumer list for: " + string.Join(", ", connection.Bindings.Select(binding => binding.Definition.Label)) + ". Keep one runtime copy in this scope.");
                            }
                            foreach (var binding in connection.Bindings)
                            {
                                bool sameId = binding.Definition != null && binding.Definition.Id == metadata.Id;
                                bool writer = connection.Source == draft.Target && binding.Path == draft.MemberPath;
                                if (!sameId && writer) Issue("writer_conflict", "Another setting already writes this target field.", "Reuse that definition or choose another field.", connection);
                                if (sameId && (!writer || !ConsumersMatch(connection, draft)) && !draft.ReplaceBinding)
                                    Issue("binding_conflict", "This setting has a different existing target or consumer connection.", "Review Replace Selected Binding to change it explicitly.", connection);
                                if (sameId && draft.ReplaceBinding && connection.gameObject.transform.parent != draft.Scope?.transform && connection.gameObject != draft.Scope)
                                    Issue("binding_scope", "The existing binding belongs to another authoring scope.", "Select its scope before replacing it.", connection);
                            }
                        }
                        if (draft.ReplaceBinding) review.Changes.Add("Replace the selected setting's existing binding; retain unrelated settings.");
                    }
                }
                else if (SettingsAdapters.Create(draft.Definition.Adapter) == null)
                    Issue("provider_missing", "This setting needs its owner's provider.", "Select Existing Provider or use a supported field connection.");
                if (draft.Host != null) review.Changes.Add("Use provider host: " + draft.Host.name);
                else if (draft.Target != null || draft.ExistingProvider != null) review.Changes.Add("Create provider host on: " + draft.Scope?.name);
                var stage = draft.Scope != null ? PrefabStageUtility.GetPrefabStage(draft.Scope) : null;
                if (stage != null)
                {
                    if (!stage.assetPath.StartsWith("Assets/_Project/", StringComparison.Ordinal)) Issue("provider_prefab_read_only", "This provider prefab belongs to another owner.", "Create or select a first-party provider prefab.");
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(stage.assetPath);
                    if (draft.Catalogue != null && draft.Catalogue.ProviderPrefab != null && draft.Catalogue.ProviderPrefab != prefab)
                        Issue("provider_prefab_conflict", "The catalogue already loads another dedicated provider prefab.", "Use its existing provider scope or a catalogue with the intended provider prefab.", draft.Catalogue);
                    review.Changes.Add("Include provider prefab: " + stage.assetPath + ". Save its Prefab Mode edits before building.");
                }
                if (draft.ExistingDefinition != null && Json(draft.ExistingDefinition) != Json(draft.Definition)) review.Changes.Add("Save reviewed definition changes; preserve its GUID and saved key.");
                if (inspectProviders) review.Fingerprint = Fingerprint(draft);
            }
            catch (Exception error) { Issue("setup_invalid", error.Message, "Correct the selected fields, then review again.", draft.Target); }
            return review;
        }
        /// <summary>Evaluates existing connection, provider and consumer ownership in the draft's exact scope.</summary>
        private static void ValidateScope(SettingsSetupDraft draft, SettingsSetupReview review, bool inspectProviders)
        {
            if (draft.Scope == null || EditorUtility.IsPersistent(draft.Scope) || !draft.Scope.scene.IsValid()) review.Issues.Add(new ForgeAuthoringIssue("scope_missing", "Choose a scene object or an object in an open provider prefab stage.", "Select where this provider belongs."));
            if (draft.Host != null && (draft.Scope == null || draft.Host.gameObject.scene != draft.Scope.scene)) review.Issues.Add(new ForgeAuthoringIssue("host_scope", "The provider host belongs to another scene.", "Select a host in the same scope.", draft.Host));
            if (draft.ExistingProvider != null && (draft.Scope == null || draft.ExistingProvider.gameObject.scene != draft.Scope.scene)) review.Issues.Add(new ForgeAuthoringIssue("provider_scope", "The selected provider belongs to another scope.", "Select its scene or open prefab-stage scope."));
            if (!inspectProviders || draft.Scope == null || !draft.Scope.scene.IsValid()) return;
            string owner = draft.Definition.Describe().Owner;
            foreach (var host in draft.Scope.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SettingsProviderHost>(true)))
            {
                if (host == draft.Host || (draft.Host == null && host.gameObject == draft.Scope)) continue;
                foreach (var source in host.Sources.Where(source => source != null))
                {
                    var provider = source.CreateProvider();
                    try { if (provider.Owner == owner) review.Issues.Add(new ForgeAuthoringIssue("owner_registration_conflict", "This settings owner is already registered by " + host.name + ".", "Select that existing provider host to combine its settings.", host)); }
                    finally { (provider as IDisposable)?.Dispose(); }
                }
            }
        }
        /// <summary>Adds actionable findings for invalid, occupied or unsupported asset destinations.</summary>
        private static void ValidateAssetPath(string path, bool catalogue, SettingsSetupReview review)
        {
            if (string.IsNullOrWhiteSpace(path) || !path.StartsWith("Assets/_Project/", StringComparison.Ordinal) || !path.EndsWith(".asset", StringComparison.OrdinalIgnoreCase) || path.Contains("..") || path.Contains('\\'))
                review.Issues.Add(new ForgeAuthoringIssue("asset_path_invalid", "Choose a first-party .asset path under Assets/_Project using forward slashes.", "Edit the destination path."));
            else
            {
                string reason = ForgeAssetDestination.InspectNew(path, true);
                if (reason != null) review.Issues.Add(new ForgeAuthoringIssue("asset_destination_blocked", reason, "Choose a safe unused first-party destination and refresh the review."));
            }
            if (catalogue && (path == null || !path.Contains("/Resources/", StringComparison.Ordinal))) review.Issues.Add(new ForgeAuthoringIssue("catalogue_not_included", "A new runtime catalogue must be in a Resources folder.", "Choose the Settings Resources destination."));
        }
        /// <summary>Finds the exact existing definition selected by the draft or its authored destination.</summary>
        private static SettingDefinition Existing(SettingsSetupDraft draft) => draft.ExistingDefinition != null ? draft.ExistingDefinition :
            AssetDatabase.FindAssets("t:SettingDefinition", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>).SingleOrDefault(definition => definition != null && definition.Id == draft.Definition.Id);
        /// <summary>Finds connections belonging to the loaded scene that contains the selected scope.</summary>
        private static SettingsTargetConnection[] SceneConnections(SettingsSetupDraft draft) => draft.Scope != null && draft.Scope.scene.IsValid() ?
            draft.Scope.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SettingsTargetConnection>(true)).ToArray() : Array.Empty<SettingsTargetConnection>();
        /// <summary>Compares the existing connection's consumer targets and live-read policy with the draft.</summary>
        private static bool ConsumersMatch(SettingsTargetConnection connection, SettingsSetupDraft draft) => connection.ConsumersReadLive == draft.ConsumersReadLive &&
            connection.Consumers.Count == draft.Consumers.Length && connection.Consumers.All(existing => draft.Consumers.Any(consumer => consumer.Consumer == existing.Consumer && consumer.Path == existing.Path));
        /// <summary>Checks whether a connection belongs to the selected scene or prefab scope object.</summary>
        private static bool InScope(Component connection, SettingsSetupDraft draft) => connection.gameObject == draft.Scope || connection.transform.parent == draft.Scope?.transform;
        /// <summary>Checks whether two descriptors use the same saved-value contract.</summary>
        private static bool SameContract(ForgeSettingDescriptor a, ForgeSettingDescriptor b)
        {
            foreach (var property in typeof(ForgeSettingDescriptor).GetProperties())
            {
                var left = property.GetValue(a); var right = property.GetValue(b);
                if (left is IReadOnlyList<string> values) { if (!values.SequenceEqual((IReadOnlyList<string>)right)) return false; }
                else if (!Equals(left, right)) return false;
            }
            return true;
        }
        /// <summary>Serializes the known authored contents for review snapshot comparison.</summary>
        private static string Json(UnityEngine.Object value) => value == null ? "null" : value is MonoBehaviour || value is ScriptableObject ? JsonUtility.ToJson(value) : EditorJsonUtility.ToJson(value);
        /// <summary>Captures stable and session object identity for freshness checks.</summary>
        private static string Identity(UnityEngine.Object value) => value == null ? "null" : GlobalObjectId.GetGlobalObjectIdSlow(value).ToString() + ":" + value.GetEntityId();
        /// <summary>Binds the reviewed setup to its exact draft, authorship and target state.</summary>
        private static string Fingerprint(SettingsSetupDraft draft)
        {
            var text = new StringBuilder(Json(draft.Definition));
            foreach (var value in new UnityEngine.Object[] { draft.ExistingDefinition, Existing(draft), draft.Scope, draft.Host, draft.Target, draft.Catalogue, draft.ExistingProvider }) text.Append('|').Append(Identity(value)).Append(Json(value));
            text.Append('|').Append(draft.DefinitionPath).Append('|').Append(draft.CataloguePath).Append('|').Append(draft.MemberPath).Append('|').Append(draft.ConsumersReadLive).Append('|').Append(draft.ReplaceBinding).Append('|').Append(draft.ReplaceConsumerReferences);
            foreach (var consumer in draft.Consumers) text.Append('|').Append(Identity(consumer.Consumer)).Append(Json(consumer.Consumer)).Append(consumer.Path);
            foreach (var connection in SceneConnections(draft)) text.Append('|').Append(Identity(connection)).Append(Json(connection));
            if (draft.Scope != null && draft.Scope.scene.IsValid())
                foreach (var host in draft.Scope.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SettingsProviderHost>(true)))
                { text.Append('|').Append(Identity(host)).Append(Json(host)); foreach (var source in host.Sources) text.Append('|').Append(Identity(source)).Append(Json(source)); }
            foreach (var value in new UnityEngine.Object[] { draft.ExistingDefinition, draft.Catalogue, draft.Target })
            { string path = AssetDatabase.GetAssetPath(value); if (File.Exists(path)) text.Append('|').Append(SettingsFileStore.Hash(File.ReadAllBytes(path))); }
            return SettingsFileStore.Hash(Encoding.UTF8.GetBytes(text.ToString()));
        }
        /// <summary>Commits one freshly revalidated review as one Undo group. Rollback touches only this operation's recorded objects and new assets.</summary>
        /// <param name="draft">Caller-supplied SettingsSetupDraft input selecting the draft for this operation.</param>
        /// <param name="reviewed">Previously inspected changes and fingerprint, checked again before any commit.</param>
        /// <returns>The ForgeAuthoringResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringResult Commit(SettingsSetupDraft draft, SettingsSetupReview reviewed)
        {
            var result = new ForgeAuthoringResult(); var fresh = Review(draft); result.Issues.AddRange(fresh.Issues);
            if (!fresh.CanCommit) return result;
            if (reviewed == null || reviewed.Fingerprint != fresh.Fingerprint) { result.Issues.Add(new ForgeAuthoringIssue("review_stale", "The setup changed after review.", "Review the current changes before Create and Connect.")); return result; }
            Undo.IncrementCurrentGroup(); int group = Undo.GetCurrentGroup(); Undo.SetCurrentGroupName("Create and Connect Setting");
            var assets = new List<(string path, string guid)>(); var folders = new List<string>();
            var before = new Dictionary<string, byte[]>(); var saved = new Dictionary<string, string>();
            var unsaved = new Dictionary<string, (UnityEngine.Object asset, string json)>();
            foreach (var asset in new UnityEngine.Object[] { Existing(draft), draft.Catalogue }.Where(value => value != null))
            { string path = AssetDatabase.GetAssetPath(asset); if (File.Exists(path)) before[path] = File.ReadAllBytes(path); if (EditorUtility.IsDirty(asset)) unsaved[path] = (asset, EditorJsonUtility.ToJson(asset)); }
            try
            {
                var definition = Existing(draft);
                if (definition == null)
                {
                    definition = UnityEngine.Object.Instantiate(draft.Definition); definition.hideFlags = HideFlags.None; definition.name = Path.GetFileNameWithoutExtension(draft.DefinitionPath);
                    CreateAsset(definition, draft.DefinitionPath, assets, folders); result.Created.Add(definition);
                }
                else if (Json(definition) == Json(draft.Definition)) result.Reused.Add(definition);
                else { Undo.RecordObject(definition, "Save setting changes"); string name = definition.name; EditorUtility.CopySerialized(draft.Definition, definition); definition.name = name; definition.hideFlags = HideFlags.None; EditorUtility.SetDirty(definition); result.Changed.Add(definition); }
                CommitCheckpoint?.Invoke("definition");
                var catalogue = draft.Catalogue;
                if (catalogue == null) { catalogue = ScriptableObject.CreateInstance<SettingsCatalogue>(); CreateAsset(catalogue, draft.CataloguePath, assets, folders); result.Created.Add(catalogue); }
                if (!catalogue.Definitions.Contains(definition)) { Undo.RecordObject(catalogue, "Include setting"); catalogue.Configure(catalogue.Definitions.Concat(new[] { definition }).Distinct().ToArray()); EditorUtility.SetDirty(catalogue); result.Changed.Add(catalogue); }
                else result.Reused.Add(catalogue);
                var stage = draft.Scope != null ? PrefabStageUtility.GetPrefabStage(draft.Scope) : null;
                if (stage != null && catalogue.ProviderPrefab == null)
                { Undo.RecordObject(catalogue, "Include provider prefab"); catalogue.ConfigureProvider(AssetDatabase.LoadAssetAtPath<GameObject>(stage.assetPath)); EditorUtility.SetDirty(catalogue); result.Changed.Add(catalogue); }
                SettingsProviderSource source = draft.ExistingProvider;
                if (draft.Definition.Adapter == SettingsTargetConnection.AdapterKey && source == null)
                {
                    foreach (var consumer in draft.Consumers)
                    {
                        var path = SettingsFieldPath.Resolve(consumer.Consumer.GetType(), consumer.Path, true);
                        if (ReferenceEquals(path.ReadObject(consumer.Consumer), draft.Target)) continue;
                        Undo.RecordObject(consumer.Consumer, "Connect consumer configuration"); path.WriteObject(consumer.Consumer, draft.Target); Record(consumer.Consumer); result.Changed.Add(consumer.Consumer);
                    }
                    var connection = SceneConnections(draft).FirstOrDefault(item => item.Source == draft.Target && ConsumersMatch(item, draft) && (item.gameObject == draft.Scope || item.transform.parent == draft.Scope.transform));
                    if (connection == null && draft.ReplaceBinding) connection = SceneConnections(draft).FirstOrDefault(item => item.Source == draft.Target && InScope(item, draft));
                    if (connection == null && draft.ReplaceBinding) connection = SceneConnections(draft).FirstOrDefault(item => item.Bindings.Count == 1 && item.Bindings[0].Definition == definition && (item.gameObject == draft.Scope || item.transform.parent == draft.Scope.transform));
                    foreach (var prior in SceneConnections(draft).Where(item => item != connection && item.Bindings.Any(binding => binding.Definition == definition)))
                    {
                        Undo.RecordObject(prior, "Replace setting binding"); prior.Configure(prior.Source, prior.Bindings.Where(binding => binding.Definition != definition).ToArray(), prior.Consumers.ToArray(), prior.ConsumersReadLive); Record(prior); result.Changed.Add(prior);
                    }
                    if (connection == null)
                    {
                        var owner = new GameObject("CTRL_Settings_TargetConnection"); Undo.RegisterCreatedObjectUndo(owner, "Create setting connection"); Undo.SetTransformParent(owner.transform, draft.Scope.transform, "Set provider scope");
                        connection = Undo.AddComponent<SettingsTargetConnection>(owner); result.Created.Add(owner); result.Created.Add(connection);
                        connection.Configure(draft.Target, new[] { new SettingsFieldBinding(definition, draft.MemberPath) }, draft.Consumers, draft.ConsumersReadLive);
                    }
                    else if (connection.Source == draft.Target && ConsumersMatch(connection, draft) && connection.Bindings.Any(binding => binding.Definition == definition && binding.Path == draft.MemberPath)) result.Reused.Add(connection);
                    else
                    {
                        Undo.RecordObject(connection, "Connect setting field"); connection.Configure(draft.Target, connection.Bindings.Where(binding => binding.Definition != definition).Concat(new[] { new SettingsFieldBinding(definition, draft.MemberPath) }).ToArray(), draft.Consumers, draft.ConsumersReadLive); result.Changed.Add(connection);
                    }
                    connection.ValidateConfiguration(); Record(connection); source = connection;
                }
                CommitCheckpoint?.Invoke("connection");
                if (source != null)
                {
                    var host = draft.Host != null ? draft.Host : draft.Scope.GetComponent<SettingsProviderHost>();
                    if (host == null) { host = Undo.AddComponent<SettingsProviderHost>(draft.Scope); result.Created.Add(host); }
                    if (!host.Sources.Contains(source)) { Undo.RecordObject(host, "Register setting provider"); host.Configure(host.Sources.Concat(new[] { source }).Distinct().ToArray()); Record(host); result.Changed.Add(host); }
                    else result.Reused.Add(host);
                }
                CommitCheckpoint?.Invoke("catalogue");
                foreach (var asset in result.Created.Concat(result.Changed).Distinct().Where(EditorUtility.IsPersistent))
                {
                    AssetDatabase.SaveAssetIfDirty(asset); string path = AssetDatabase.GetAssetPath(asset);
                    if (before.ContainsKey(path)) saved[path] = SettingsFileStore.Hash(File.ReadAllBytes(path));
                    CommitCheckpoint?.Invoke("saved_asset");
                }
                Undo.CollapseUndoOperations(group); draft.Accept(definition, catalogue); return result;
            }
            catch (Exception error)
            {
                try { Undo.RevertAllDownToGroup(group); }
                catch (Exception cleanup) { result.Issues.Add(new ForgeAuthoringIssue("cleanup_failed", cleanup.Message, "Review the affected objects before retrying.")); }
                foreach (var pair in saved)
                {
                    try
                    {
                        if (!File.Exists(pair.Key) || SettingsFileStore.Hash(File.ReadAllBytes(pair.Key)) != pair.Value) throw new IOException("The asset changed outside this operation: " + pair.Key);
                        File.WriteAllBytes(pair.Key, before[pair.Key]); AssetDatabase.ImportAsset(pair.Key, ImportAssetOptions.ForceUpdate);
                        if (unsaved.TryGetValue(pair.Key, out var original)) { EditorJsonUtility.FromJsonOverwrite(original.json, original.asset); EditorUtility.SetDirty(original.asset); }
                    }
                    catch (Exception cleanup) { result.Issues.Add(new ForgeAuthoringIssue("cleanup_failed", cleanup.Message, "Review this existing asset before retrying.")); }
                }
                foreach (var asset in assets.AsEnumerable().Reverse())
                    if (AssetDatabase.AssetPathToGUID(asset.path) == asset.guid && !AssetDatabase.DeleteAsset(asset.path)) result.Issues.Add(new ForgeAuthoringIssue("cleanup_failed", "Could not remove " + asset.path, "Inspect this operation's new asset."));
                foreach (string folder in folders.AsEnumerable().Reverse()) if (Directory.Exists(folder) && !Directory.EnumerateFileSystemEntries(folder).Any()) AssetDatabase.DeleteAsset(folder);
                result.Created.Clear(); result.Changed.Clear(); result.Issues.Add(new ForgeAuthoringIssue("commit_failed", error.Message, "Review the corrected setup and retry.")); return result;
            }
        }
        /// <summary>Creates one reviewed asset and records its identity and new parents for rollback.</summary>
        private static void CreateAsset(ScriptableObject asset, string path, List<(string path, string guid)> assets, List<string> folders)
        {
            string blocked = ForgeAssetDestination.InspectNew(path, true); if (blocked != null) throw new IOException(blocked);
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'), folders);
            blocked = ForgeAssetDestination.InspectNew(path, false); if (blocked != null) throw new IOException(blocked);
            AssetDatabase.CreateAsset(asset, path);
            string guid = AssetDatabase.AssetPathToGUID(path);
            if (string.IsNullOrEmpty(guid) || AssetDatabase.GUIDToAssetPath(guid) != path || AssetDatabase.LoadMainAssetAtPath(path) != asset) throw new IOException("Unity did not create the expected asset identity at " + path + ". Inspect the destination before retrying.");
            assets.Add((path, guid)); Undo.RegisterCreatedObjectUndo(asset, "Create setting asset");
        }
        /// <summary>Creates only missing asset parents and records the folders created by this operation.</summary>
        private static void EnsureFolder(string path, List<string> created)
        {
            string blocked = ForgeAssetDestination.InspectFolder(path); if (blocked != null) throw new IOException(blocked);
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/'); EnsureFolder(parent, created);
            blocked = ForgeAssetDestination.InspectFolder(path); if (blocked != null) throw new IOException(blocked);
            string guid = AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
            if (string.IsNullOrEmpty(guid) || AssetDatabase.GUIDToAssetPath(guid) != path || !AssetDatabase.IsValidFolder(path)) throw new IOException("Unity did not create the expected folder identity at " + path + ". Existing paths were preserved.");
            created.Add(path);
        }
        /// <summary>Marks an edited component dirty and preserves prefab override bookkeeping.</summary>
        private static void Record(Component component)
        { EditorUtility.SetDirty(component); if (PrefabUtility.IsPartOfPrefabInstance(component)) PrefabUtility.RecordPrefabInstancePropertyModifications(component); if (component.gameObject.scene.IsValid()) EditorSceneManager.MarkSceneDirty(component.gameObject.scene); }
    }
}
