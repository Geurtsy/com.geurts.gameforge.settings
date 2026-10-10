// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Real scene component tests use only created, transient objects.</summary>
    public sealed class SettingsSceneProviderTests
    {
        /// <summary>Only explicit Apply changes the camera; disposal restores ownership, and external edits are preserved.</summary>
        /// <param name="externalChange">Caller-supplied bool input selecting the external change for this operation.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [TestCase(false)] [TestCase(true)] public async Task CameraOwnershipAndExternalChangesRemainDistinct(bool externalChange)
        {
            var target = new GameObject("Isolated camera"); var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                var camera = target.AddComponent<Camera>(); camera.fieldOfView = 60;
                definition.Configure("game.camera.fov", "game.camera", "Field of view", "Explicit test camera", ForgeSettingValue.Float(60), "camera.fieldOfView", 1, 179);
                using (var provider = new SettingsSceneProvider("game.camera", new[] { definition }, camera))
                using (var service = new SettingsService())
                {
                    service.Register(provider); service.Stage(definition.Id, ForgeSettingValue.Float(80)); Assert.That(camera.fieldOfView, Is.EqualTo(60));
                    await service.ApplyAsync(); Assert.That(camera.fieldOfView, Is.EqualTo(80)); Assert.That(service.Snapshot().Single().Effective.AsNumber(), Is.EqualTo(80));
                    if (externalChange) camera.fieldOfView = 70;
                }
                Assert.That(camera.fieldOfView, Is.EqualTo(externalChange ? 70 : 60));
            }
            finally { Object.DestroyImmediate(definition); Object.DestroyImmediate(target); }
        }
    }
}
