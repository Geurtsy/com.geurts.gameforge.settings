// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using UnityEditor;
using UnityEngine;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>One independently verified part of a connection; an unchecked runtime never reports success.</summary>
    public sealed class SettingsConnectionCheck
    {
        public string Area { get; }
        public string State { get; }
        public string Message { get; }
        /// <summary>Captures one nonmutating connection check and its explanation.</summary>
        public SettingsConnectionCheck(string area, string state, string message) { Area = area; State = state; Message = message; }
        /// <summary>Returns the current result&apos;s readable detail without performing another operation.</summary>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override string ToString() => Area + ": " + State + " — " + Message;
    }
    /// <summary>Read-only checks shared by the panel and automation, with separate authored and running evidence.</summary>
    public static class SettingsConnectionStatus
    {
        /// <summary>Inspects the supplied configuration through the owner&apos;s shared rules without committing authoring changes.</summary>
        /// <param name="draft">Caller-supplied SettingsSetupDraft input selecting the draft for this operation.</param>
        /// <returns>The IReadOnlyList&lt;SettingsConnectionCheck&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static IReadOnlyList<SettingsConnectionCheck> Inspect(SettingsSetupDraft draft)
        {
            var checks = new List<SettingsConnectionCheck>();
            void Add(string area, bool valid, string message) => checks.Add(new SettingsConnectionCheck(area, valid ? "Verified" : "Needs attention", message));
            if (draft == null || draft.IsDisposed) { Add("Definition", false, "Create or select a setting first."); return checks; }
            ForgeSettingDescriptor metadata;
            try { metadata = draft.Definition.Describe(); Add("Value type", true, metadata.Default.Type + "; Authored Default " + metadata.Default.Text + "; " + metadata.Timing); }
            catch (Exception error) { Add("Value type", false, error.Message); return checks; }
            Add("Definition references", draft.ExistingDefinition != null && draft.Catalogue != null && draft.Catalogue.Definitions.Contains(draft.ExistingDefinition), "Save the definition and include it in the selected runtime catalogue.");
            var source = draft.ExistingProvider;
            if (source == null && draft.Scope != null)
                source = draft.Scope.scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<SettingsTargetConnection>(true)).FirstOrDefault(connection => connection.Bindings.Any(binding => binding.Definition == draft.ExistingDefinition));
            bool builtIn = SettingsAdapters.Create(draft.Definition.Adapter) != null;
            var host = draft.Host != null ? draft.Host : draft.Scope != null ? draft.Scope.GetComponent<SettingsProviderHost>() : null;
            Add("Provider registration", builtIn || source != null && host != null && host.Sources.Contains(source) && source.isActiveAndEnabled && host.isActiveAndEnabled, builtIn ? "The engine provider supplies this setting." : "Use a live source registered once by the selected provider host.");
            try
            {
                if (!builtIn && source == null) throw new InvalidOperationException("Choose Connect Target or Use Existing Provider.");
                if (source != null && !Application.isPlaying)
                {
                    var provider = source.CreateProvider();
                    try { Add("Provider ownership", provider.Owner == metadata.Owner && provider.Settings.Any(item => item.Definition.Id == metadata.Id), metadata.Owner); }
                    finally { (provider as IDisposable)?.Dispose(); }
                }
                else Add("Provider ownership", builtIn || source != null, metadata.Owner);
            }
            catch (Exception error) { Add("Provider ownership", false, error.Message); }
            if (!Application.isPlaying) checks.Add(new SettingsConnectionCheck("Runtime target", "Not checked", "Enter the game to verify the actual target and applied value. Authored references alone do not prove activation."));
            else
            {
                IForgeSettingsService service = null; BrickHost.Current?.TryGet(out service);
                var state = service?.Snapshot().FirstOrDefault(item => item.Definition.Id == metadata.Id);
                Add("Runtime target", state?.Available == true && state.Effective != null, state == null ? "This definition is not registered in the running service." : "Pending Value " + (state.Pending?.Text ?? "None") + "; Applied Value " + (state.Effective?.Text ?? "Unavailable") + ". " + state.Message);
                if (source is SettingsTargetConnection connection) checks.Add(new SettingsConnectionCheck("Consumed instance", connection.RuntimeTarget != null ? "Resolved" : "Unavailable", "Source " + connection.Source?.name + "; live instance " + (connection.RuntimeTarget != null ? connection.RuntimeTarget.name : "None") + "; consumers " + string.Join(", ", connection.Consumers.Select(consumer => consumer.Consumer?.name + "." + consumer.Path))));
            }
            return checks.AsReadOnly();
        }
    }
}
