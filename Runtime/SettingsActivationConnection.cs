// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Explicit scene/run completion hooks for game-owned lifecycles. No arbitrary scene-load event is treated as success.</summary>
    public sealed class SettingsActivationConnection : MonoBehaviour
    {
        /// <summary>Call only after the chosen scene transition and its game setup have succeeded.</summary>
        public void SceneTransitionSucceeded() => Activate(FORGE_SETTING_TIMING.NEXT_SCENE);
        /// <summary>Call only when the game explicitly starts a new run, after its setup succeeds.</summary>
        public void NewRunSucceeded() => Activate(FORGE_SETTING_TIMING.NEXT_RUN);
        private async void Activate(FORGE_SETTING_TIMING timing)
        {
            try { if (BrickHost.Current != null && BrickHost.Current.TryGet<IForgeSettingsActivation>(out var service)) await service.ActivateAsync(timing); }
            catch (Exception error) { ForgeLog.Warning("Settings activation boundary: " + error.Message, FORGE_AUDIENCE.DEVELOPER, this, "Settings"); }
        }
    }
}
