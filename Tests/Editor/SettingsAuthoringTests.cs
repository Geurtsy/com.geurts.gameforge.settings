// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Verifies real Inspector-wired configuration receivers across staging and provider replacement.</summary>
    public sealed class SettingsAuthoringTests
    {
        /// <summary>Definition discovery remains visible without a provider; activation reaches only the assigned receiver.</summary>
        [Test] public async Task AuthoredReceiverActivatesOnlyAcceptedValuesAndReconnects()
        {
            var target = new GameObject("Isolated settings receiver"); var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                definition.Configure("game.enemy.aggression", "game.enemy", "Aggression", "Configuration read by the game's enemy behavior.", ForgeSettingValue.Float(1), "game.appliedValue", 0, 3);
                var receiver = target.AddComponent<SettingsAppliedValue>(); receiver.Configure(definition);
                using (var service = new SettingsService())
                {
                    service.Declare(new[] { definition.Describe() }); Assert.That(service.Snapshot().Single().Available, Is.False);
                    var connection = service.Register(receiver.CreateProvider());
                    Assert.That(receiver.IsActivated, Is.False);
                    await service.InitializeAsync(); Assert.That(receiver.Number, Is.EqualTo(1));
                    service.Stage(definition.Id, ForgeSettingValue.Float(2)); Assert.That(receiver.Number, Is.EqualTo(1));
                    service.Cancel(); Assert.That(receiver.Number, Is.EqualTo(1));
                    service.Stage(definition.Id, ForgeSettingValue.Float(2)); await service.ApplyAsync(); Assert.That(receiver.Number, Is.EqualTo(2));
                    connection.Dispose(); Assert.That(service.Snapshot().Single().Available, Is.False);
                    connection = service.Register(receiver.CreateProvider()); Assert.That(service.Snapshot().Single().Committed.AsNumber(), Is.EqualTo(2));
                    connection.Dispose();
                }
            }
            finally { Object.DestroyImmediate(target); Object.DestroyImmediate(definition); }
        }

        /// <summary>Presentation metadata and bounded text constraints survive a neutral reference without touching runtime effects.</summary>
        [Test] public void DefinitionReferenceRetainsIdentityWhenLabelChanges()
        {
            var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            try
            {
                string id = definition.Id; definition.ConfigurePresentation("Renamed label", null);
                IForgeSettingReference reference = definition; Assert.That(reference.Id, Is.EqualTo(id)); Assert.That(reference.Describe().Label, Is.EqualTo("Renamed label"));
                var text = new ForgeSettingDescriptor("game.text.name", "game.text", "Name", "Bounded text", ForgeSettingValue.String("yes"), maximumLength: 3);
                Assert.That(text.Validate(ForgeSettingValue.String("long")), Is.Not.Null);
            }
            finally { Object.DestroyImmediate(definition); }
        }
    }
}
