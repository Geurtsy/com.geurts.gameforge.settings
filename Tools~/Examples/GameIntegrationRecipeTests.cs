// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.Settings;
using NUnit.Framework;
namespace Geurts.GameForge.Examples.Tests
{
    /// <summary>Exercises custom game callbacks with real Settings application and persistent storage.</summary>
    public sealed class SettingsIntegrationRecipeTests
    {
        /// <summary>Verifies Stage/Cancel, explicit Apply, persisted values and provider withdrawal.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task ReviewedSettingPersistsWithoutImplicitApplication()
        {
            string root = Path.Combine(Path.GetTempPath(), "ggf_setting_" + Guid.NewGuid().ToString("N"));
            try
            {
                using var service = new SettingsService(); service.ConfigureStorage(new SettingsFileStore(root));
                float target = 1; var setting = new GameEffectSetting(service, () => target, value => target = value);
                await service.InitializeAsync(); Assert.That(setting.Stage(.25f), Is.Null); Assert.That(target, Is.EqualTo(1));
                service.Cancel(); Assert.That(target, Is.EqualTo(1)); Assert.That(service.HasPending, Is.False);
                Assert.That(setting.Stage(.25f), Is.Null); var result = await setting.ApplyReviewedDraftAsync();
                Assert.That(result.Saved, Is.True, result.Error); Assert.That(target, Is.EqualTo(.25f));
                Assert.That(service.Snapshot().Single(value => value.Definition.Id == GameEffectSetting.Id).IsSaved, Is.True);
                setting.Dispose(); setting.Dispose(); Assert.That(setting.Stage(.5f), Is.Not.Null);
                service.Dispose();
                using var second = new SettingsService(); second.ConfigureStorage(new SettingsFileStore(root));
                float nextTarget = 1; using var secondSetting = new GameEffectSetting(second, () => nextTarget, value => nextTarget = value);
                await second.InitializeAsync(); Assert.That(nextTarget, Is.EqualTo(.25f));
            }
            finally { if (Directory.Exists(root)) Directory.Delete(root, true); }
        }
    }
}
