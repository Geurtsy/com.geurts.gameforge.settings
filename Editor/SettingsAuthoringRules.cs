// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Actual pure source rules; never starts providers, previews, adapters or player storage.</summary>
    public static class SettingsAuthoringRules
    {
        /// <summary>Reads the selected authored source and returns owner findings without creating native views or runtime services.</summary>
        /// <param name="source">Caller-supplied Object input selecting the source for this operation.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Source(Object source)
        {
            if (!source) return new ForgeAuthoringObjectResult("Missing Settings source", FORGE_AUTHORING_STATE.UNAVAILABLE);
            var findings = new List<ForgeAuthoringFinding>();
            void Check(string section, string field, Action evaluate)
            {
                try { evaluate(); }
                catch (Exception error) when (error is ArgumentException || error is InvalidOperationException || error is FormatException || error is OverflowException)
                { findings.Add(ForgeAuthoringFinding.Detailed(section, field, error.Message, ruleId: "source_configuration", ownerPackageId: "com.geurts.gameforge.settings", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.")); }
            }
            if (source is SettingDefinition definition) Check("Identity", "Definition", () => definition.Describe());
            else if (source is SettingsRuleDefinition rule) Check("Rule", "Configuration", () => rule.Compile());
            else if (source is SettingsCategory category) Check("Authoring", "Category", category.Validate);
            else if (source is SettingsLinkedGroup group)
            {
                if (!ForgeSettingDescriptor.ValidId(group.Id)) findings.Add(ForgeAuthoringFinding.Detailed("Authoring", "Id", "Choose a stable linked group identity.", ruleId: "linked_group_identity", ownerPackageId: "com.geurts.gameforge.settings", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            }
            else if (source is SettingsCatalogue catalogue)
            {
                var ids = new HashSet<string>(StringComparer.Ordinal);
                for (int i = 0; i < catalogue.Definitions.Count; i++)
                {
                    int index = i; var item = catalogue.Definitions[i];
                    Check("Authoring", "Definition " + index, () =>
                    {
                        if (!item) throw new InvalidOperationException("Assign or remove this missing definition.");
                        var metadata = item.Describe();
                        if (!ids.Add(metadata.Id)) throw new InvalidOperationException(item.name + ": duplicate saved key " + metadata.Id + ".");
                    });
                }
                for (int i = 0; i < catalogue.Rules.Count; i++)
                {
                    var item = catalogue.Rules[i];
                    Check("Authoring", "Rule " + i, () =>
                    {
                        if (!item) throw new InvalidOperationException("Assign or remove this missing rule.");
                        item.Compile();
                    });
                }
                string path = AssetDatabase.GetAssetPath(catalogue);
                if (path.Length > 0 && !path.Contains("/Resources/", StringComparison.Ordinal)) findings.Add(ForgeAuthoringFinding.Detailed("Authoring", "Runtime inclusion", "Keep the runtime catalogue in a Resources folder. Inspection moves nothing.", ruleId: "catalogue_inclusion", ownerPackageId: "com.geurts.gameforge.settings", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            }
            else if (source is SettingsTargetConnection connection) Check("Authoring source", "Connection", connection.ValidateConfiguration);
            else if (source is SettingsProviderHost host)
            {
                for (int i = 0; i < host.Sources.Count; i++)
                    if (!host.Sources[i]) findings.Add(ForgeAuthoringFinding.Detailed("Authoring source", "Source " + i, "Assign or remove this missing provider source.", ruleId: "provider_source_reference", ownerPackageId: "com.geurts.gameforge.settings", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing."));
            }
            else if (source is SettingsProviderSource) return new ForgeAuthoringObjectResult(source.name, FORGE_AUTHORING_STATE.NOT_CHECKED,
                detail: "Owner provider factories require explicit Review setup or Check Connection. Automatic inspection never creates a provider or reads game values.");
            else return new ForgeAuthoringObjectResult(source.name, FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "No Settings source rule applies.");
            return ForgeAuthoringObjectResult.Checked(source, findings.Select(finding => finding.ForObject(source, finding.Field == "Id" ? "_id" : finding.Field)).ToArray());
        }

        /// <summary>Inspects the supplied options source using the owner rules without applying changes.</summary>
        /// <param name="options">Caller-supplied SettingsOptions input selecting the options for this operation.</param>
        /// <returns>The ForgeAuthoringObjectResult result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeAuthoringObjectResult Options(SettingsOptions options)
        {
            if (options == null) return new ForgeAuthoringObjectResult("Settings policies", FORGE_AUTHORING_STATE.UNAVAILABLE);
            return new ForgeAuthoringObjectResult("Settings policies", FORGE_AUTHORING_STATE.CHECKED,
                options.ValidateConfiguration().Select(message => ForgeAuthoringFinding.Detailed(message.StartsWith("Display", StringComparison.Ordinal) || message.StartsWith("Adapter", StringComparison.Ordinal) ? "Safety" : "Storage", message.Split(':')[0], message, ruleId: "policy_configuration", ownerPackageId: "com.geurts.gameforge.settings", remedy: "Correct the indicated source using the owner rule detail; inspection changes nothing.")));
        }

        /// <summary>Inspects the supplied draft source using the owner rules without applying changes.</summary>
        /// <param name="draft">Caller-supplied SettingsSetupDraft input selecting the draft for this operation.</param>
        /// <returns>The IEnumerable&lt;ForgeAuthoringObjectResult&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static IEnumerable<ForgeAuthoringObjectResult> Draft(SettingsSetupDraft draft)
            => Draft(draft, null, false);

        /// <summary>Checks panel draft feedback using the observed setup eligibility.</summary>
        internal static IEnumerable<ForgeAuthoringObjectResult> Draft(SettingsSetupDraft draft, ForgeAuthoringIssue setupIssue)
            => Draft(draft, setupIssue, true);

        /// <summary>Classifies metadata findings for each affected authoring area.</summary>
        private static IEnumerable<ForgeAuthoringObjectResult> Draft(SettingsSetupDraft draft, ForgeAuthoringIssue setupIssue, bool useObservation)
        {
            if (draft == null || draft.IsDisposed) { yield return new ForgeAuthoringObjectResult("Setting draft", FORGE_AUTHORING_STATE.NOT_CHECKED, detail: "Create or select a setting first."); yield break; }
            var review = useObservation ? SettingsAuthoring.ReviewMetadata(draft, setupIssue) : SettingsAuthoring.ReviewMetadata(draft);
            yield return new ForgeAuthoringObjectResult(draft.Definition.Label, FORGE_AUTHORING_STATE.CHECKED,
                review.Issues.Select(issue => ForgeAuthoringFinding.FromIssue(
                    issue.Code.StartsWith("asset_", StringComparison.Ordinal) || issue.Code.StartsWith("saved_", StringComparison.Ordinal) || issue.Code.StartsWith("id_", StringComparison.Ordinal) || issue.Code == "setup_invalid" ? "Your Settings/Advanced" : issue.Code.StartsWith("catalogue_", StringComparison.Ordinal) || issue.Code.StartsWith("definition_", StringComparison.Ordinal) ? "Your Settings" : "Connections", issue.Code, issue)));
        }
    }

    /// <summary>Registers Settings policy findings with the shared authoring registry during the Editor session.</summary>
    [InitializeOnLoad]
    internal static class SettingsPoliciesValidation
    {
        private static IDisposable _registration;
        /// <summary>Installs one policy validator and registers cleanup for reload and shutdown.</summary>
        static SettingsPoliciesValidation() { _registration = ForgeSettingsValidationRegistry.Register<SettingsOptions>(SettingsAuthoringRules.Options); AssemblyReloadEvents.beforeAssemblyReload += Dispose; EditorApplication.quitting += Dispose; }
        /// <summary>Removes the registered policy validator and its Editor lifetime callbacks.</summary>
        private static void Dispose() { AssemblyReloadEvents.beforeAssemblyReload -= Dispose; EditorApplication.quitting -= Dispose; _registration?.Dispose(); _registration = null; }
    }
}
