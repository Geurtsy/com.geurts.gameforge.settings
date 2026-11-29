// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using UnityEditor;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Revalidates explicitly edited authoring assets during Play without applying effects or writing player data.</summary>
    public sealed class SettingsAuthoringRefresh : AssetPostprocessor
    {
        private static readonly HashSet<string> _pending = new HashSet<string>(StringComparer.Ordinal);
        /// <summary>Queues validation refresh for setting definitions imported during Play Mode.</summary>
        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (!EditorApplication.isPlaying) return;
            foreach (string path in imported) if (AssetDatabase.LoadAssetAtPath<SettingDefinition>(path) != null) _pending.Add(path);
            if (_pending.Count > 0) { EditorApplication.update -= Refresh; EditorApplication.update += Refresh; }
        }
        /// <summary>Refreshes the queued source records after asset processing settles.</summary>
        private static void Refresh()
        {
            if (!EditorApplication.isPlaying || BrickHost.Current == null) { Release(); return; }
            if (!BrickHost.Current.TryGet<IForgeSettingsService>(out var service) || !(service is SettingsService settings)) { Release(); return; }
            if (service.IsBusy) return;
            try
            {
                var known = new HashSet<string>(service.Snapshot().Select(state => state.Definition.Id));
                settings.RefreshDefinitions(_pending.Select(AssetDatabase.LoadAssetAtPath<SettingDefinition>).Where(definition => definition != null && known.Contains(definition.Id)).Select(definition => definition.Describe()));
            }
            catch (Exception error) { ForgeLog.Warning("Settings authoring refresh: " + error.Message, FORGE_AUDIENCE.DEVELOPER, null, "Settings"); }
            finally { Release(); }
        }
        /// <summary>Releases the deferred update subscription and discards queued refreshes.</summary>
        private static void Release() { EditorApplication.update -= Refresh; _pending.Clear(); }
    }
}
