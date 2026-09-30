// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Labelled fake Sound contract evidence. These tests do not run or certify FMOD.</summary>
    public sealed class SettingsSoundContractTests
    {
        /// <summary>Optional fake Sound does not receive early writes, and withdrawal preserves its desired value.</summary>
        [Test] public async Task FakeSoundProviderOnlyReceivesAcceptedValues()
        {
            float fakeBus = 0.5f; int writes = 0;
            var definition = new ForgeSettingDescriptor("geurts.audio.musicVolume", "game.fakeSound", "Music volume", "Fake bus contract fixture, not production audio.", ForgeSettingValue.Float(0.5), minimum: 0, maximum: 1);
            var provider = new SettingsProvider(definition.Owner, new[] { new ForgeSettingRegistration(definition, new SettingsValueAdapter(() => ForgeSettingValue.Float(fakeBus), value => { fakeBus = (float)value.AsNumber(); writes++; })) });
            using (var service = new SettingsService())
            {
                var connection = service.Register(provider); service.Stage(definition.Id, ForgeSettingValue.Float(0.25)); Assert.That(writes, Is.Zero);
                service.Cancel(); Assert.That(writes, Is.Zero); service.Stage(definition.Id, ForgeSettingValue.Float(0.25)); await service.ApplyAsync(); Assert.That(writes, Is.EqualTo(1));
                connection.Dispose(); Assert.That(service.Snapshot().Single().Committed.AsNumber(), Is.EqualTo(0.25)); Assert.That(service.Snapshot().Single().Available, Is.False);
                connection = service.Register(provider); Assert.That(writes, Is.EqualTo(1)); connection.Dispose();
            }
        }
    }
}
