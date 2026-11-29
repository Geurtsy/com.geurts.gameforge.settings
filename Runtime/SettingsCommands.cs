// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Linq;
using Geurts.GameForge.God;
using QFSW.QC;
using UnityEngine.Scripting;

namespace Geurts.GameForge.Settings
{
    /// <summary>Developer-only bounded inspection commands. No command silently applies values or edits source assets.</summary>
    [Preserve]
    public static class SettingsCommands
    {
        /// <summary>Resolves the active neutral Settings capability for an explicit console command.</summary>
        /// <returns>The running service, when available.</returns>
        private static IForgeSettingsService Service()
        { if (BrickHost.Current != null && BrickHost.Current.TryGet<IForgeSettingsService>(out var service)) return service; throw new InvalidOperationException("Settings is not running."); }
        /// <summary>Inspects up to 100 matching state rows without changing values.</summary>
        /// <param name="search">Case-insensitive library search text.</param>
        /// <returns>At most 100 matching state rows as readable text.</returns>
        [Command("GeurtsSettings.Inspect", "Inspect matching settings. Read-only, at most 100 rows."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        public static string Inspect(string search = "")
        {
            var service = Service();
            return string.Join("\n", service.Snapshot().Where(row => row.Definition.Id.IndexOf(search ?? "", StringComparison.OrdinalIgnoreCase) >= 0).Take(100)
                .Select(row => row.Definition.Id + ": active=" + (row.Effective?.Text ?? "Unknown") + ", desired=" + row.Committed.Text + ", pending=" + (row.Pending?.Text ?? "None") + ", saved=" + row.IsSaved + ". " + row.Message));
        }
        /// <summary>Runs the same pure proposal validation used by Apply.</summary>
        /// <returns>A readable validation result without applying changes.</returns>
        [Command("GeurtsSettings.Validate", "Validate pending settings without applying or saving."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        public static string Validate()
        { var conflicts = Service().Validate(); return conflicts.Count == 0 ? "No pending configuration conflicts." : string.Join("\n", conflicts.Select(conflict => conflict.Reason)); }
        /// <summary>Reports lifecycle health without requiring the Diagnostics brick.</summary>
        /// <returns>Current provider, draft and persistence health counts.</returns>
        [Command("GeurtsSettings.Health", "Inspect provider, pending and persistence counts."), ForgeCommand(FORGE_AUDIENCE.DEVELOPER), Preserve]
        public static string Health()
        { var service = Service(); var states = service.Snapshot(); return "Settings " + SettingsBrick.PackageVersion + "; available=" + states.Count(state => state.Available) + "/" + states.Count + "; unsaved=" + states.Count(state => !state.IsSaved) + "; pending=" + service.HasPending + "; busy=" + service.IsBusy; }
    }
}
