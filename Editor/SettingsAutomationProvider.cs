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
    /// <summary>Installed owner automation over existing source rules and explicit authoring services.</summary>
    public sealed class SettingsAutomationProvider : ForgeAutomationProvider
    {
        public override string OwnerPackageId => SettingsBrick.PackageId;
        /// <summary>Reads metadata only; no provider factory, target getter, preview or player storage is opened.</summary>
        /// <param name="targets">Caller-supplied IEnumerable&lt;Object&gt; input selecting the targets for this operation.</param>
        /// <returns>The IEnumerable&lt;ForgeAuthoringObjectResult&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override IEnumerable<ForgeAuthoringObjectResult> Inspect(IEnumerable<Object> targets)
        {
            var values = ForgeAutomationUtility.Targets<SettingDefinition>(targets).Cast<Object>().Concat(ForgeAutomationUtility.Targets<SettingsRuleDefinition>(targets))
                .Concat(ForgeAutomationUtility.Targets<SettingsCategory>(targets)).Concat(ForgeAutomationUtility.Targets<SettingsLinkedGroup>(targets))
                .Concat(ForgeAutomationUtility.Targets<SettingsCatalogue>(targets)).Concat(ForgeAutomationUtility.Targets<SettingsTargetConnection>(targets))
                .Concat(ForgeAutomationUtility.Targets<SettingsProviderHost>(targets)).Concat(ForgeAutomationUtility.Targets<SettingsProviderSource>(targets));
            foreach (var value in values.Distinct()) yield return Owned(SettingsAuthoringRules.Source(value));
        }
        /// <summary>Exposes explicit reviewed authoring operations over the same services used by the Editor.</summary>
        protected override IEnumerable<ForgeOperation> Actions()
        {
            yield return new ForgeOperation("commit_automatic_setup", "Create and connect a caller-reviewed automatic Unity settings setup.",
                request =>
                {
                    var plan = request.RequirePayload<SettingsAutomaticSetupPlan>();
                    return new ForgeOperationResult(OwnerPackageId, request.OperationId, plan.CanCommit ? FORGE_OPERATION_STATUS.SUCCEEDED : FORGE_OPERATION_STATUS.BLOCKED,
                        "The supplied review contains " + plan.Definitions.Count + " definitions. Execution rechecks all targets and freshness.", checkedState: FORGE_VERIFICATION.NOT_APPLICABLE);
                },
                request => ForgeOperationResult.FromAuthoring(request, SettingsAutomaticSetup.Commit(request.RequirePayload<SettingsAutomaticSetupPlan>())));
            yield return new ForgeOperation("commit_setup", "Commit an explicit Settings draft and its owner-generated review; stale fingerprints are rechecked.",
                r => { var input = r.RequirePayload<SettingsAutomationCommit>(); var review = SettingsAuthoring.ReviewMetadata(input.Draft); return new ForgeOperationResult(OwnerPackageId, r.OperationId, review.Issues.Any(issue => issue.Severity == FORGE_AUTHORING_SEVERITY.ERROR) ? FORGE_OPERATION_STATUS.BLOCKED : FORGE_OPERATION_STATUS.SUCCEEDED, string.Join("\n", review.Changes), checkedState: FORGE_VERIFICATION.NOT_APPLICABLE, findings: review.Issues.Select(issue => ForgeAuthoringFinding.FromIssue("Setup", issue.Code, issue))); },
                r => { var input = r.RequirePayload<SettingsAutomationCommit>(); return ForgeOperationResult.FromAuthoring(r, SettingsAuthoring.Commit(input.Draft, input.Review)); });
        }
    }
    /// <summary>Caller-owned draft and explicit owner Review result; commit never silently generates acceptance.</summary>
    public sealed class SettingsAutomationCommit { public SettingsSetupDraft Draft; public SettingsSetupReview Review; }
}
