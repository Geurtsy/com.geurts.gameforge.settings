// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System.Linq;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using Geurts.GameForge.Settings.Editor;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Verifies real Inspector-wired configuration receivers across staging and provider replacement.</summary>
    public sealed class SettingsAuthoringTests
    {
        /// <summary>Stop withdraws runtime providers synchronously, so deferred Unity destruction cannot continue using a disposed service.</summary>
        [Test] public void RuntimeShutdownWithdrawsProvidersBeforeServiceDisposal()
        {
            var target = new GameObject("Settings shutdown fixture");
            var definition = ScriptableObject.CreateInstance<SettingDefinition>();
            var catalogue = ScriptableObject.CreateInstance<SettingsCatalogue>();
            var service = new SettingsService();
            try
            {
                definition.Configure("game.lifecycle.background", "game.lifecycle", "Background", "Shutdown fixture", ForgeSettingValue.Boolean(true), "performance.runInBackground");
                catalogue.Configure(definition);
                var host = target.AddComponent<SettingsRuntimeHost>();
                host.Initialize(service, new SettingsOptions(), new[] { catalogue });
                Assert.That(service.Snapshot().Single().Available, Is.True);
                host.Shutdown();
                Assert.That(service.Snapshot().Single().Available, Is.False);
                service.Dispose();
                Assert.DoesNotThrow(host.Shutdown);
            }
            finally { Object.DestroyImmediate(target); service.Dispose(); Object.DestroyImmediate(catalogue); Object.DestroyImmediate(definition); }
        }

        /// <summary>A catalogue reference alone cannot satisfy a required adapter; an explicitly connected prefab source can.</summary>
        [Test] public void RequiredAdapterNeedsConnectedHostSource()
        {
            string folder = "Assets/_Project/Settings/SettingsGate" + System.Guid.NewGuid().ToString("N");
            bool projectCreated = !AssetDatabase.IsValidFolder("Assets/_Project"); if (projectCreated) AssetDatabase.CreateFolder("Assets", "_Project");
            bool settingsCreated = !AssetDatabase.IsValidFolder("Assets/_Project/Settings"); if (settingsCreated) AssetDatabase.CreateFolder("Assets/_Project", "Settings");
            AssetDatabase.CreateFolder("Assets/_Project/Settings", System.IO.Path.GetFileName(folder)); AssetDatabase.CreateFolder(folder, "Resources");
            var instance = new GameObject("Required provider");
            try
            {
                var definition = ScriptableObject.CreateInstance<SettingDefinition>(); definition.Configure("game.gate.value", "game.gate", "Gate", "Required effect", ForgeSettingValue.Float(1), "game.appliedValue"); AssetDatabase.CreateAsset(definition, folder + "/Definition.asset");
                var catalogue = ScriptableObject.CreateInstance<SettingsCatalogue>(); catalogue.Configure(definition); AssetDatabase.CreateAsset(catalogue, folder + "/Resources/Catalogue.asset");
                Assert.That(SettingsBuildValidation.ValidateDefinitions().Any(error => error.Contains("game.gate.value") && error.Contains("required external adapter")), Is.True);
                var receiver = instance.AddComponent<SettingsAppliedValue>(); receiver.Configure(definition); var host = instance.AddComponent<SettingsProviderHost>(); host.Configure(receiver);
                var prefab = PrefabUtility.SaveAsPrefabAsset(instance, folder + "/Provider.prefab");
                using (var serialized = new SerializedObject(catalogue)) { serialized.FindProperty("_providerPrefab").objectReferenceValue = prefab; serialized.ApplyModifiedPropertiesWithoutUndo(); }
                Assert.That(SettingsBuildValidation.ValidateDefinitions().Where(error => error.Contains("game.gate.value")), Is.Empty);
            }
            finally { Object.DestroyImmediate(instance); AssetDatabase.DeleteAsset(folder); if (settingsCreated) AssetDatabase.DeleteAsset("Assets/_Project/Settings"); if (projectCreated) AssetDatabase.DeleteAsset("Assets/_Project"); }
        }
        /// <summary>Authored ALL and ANY conditions evaluate the full typed proposal and identify every participating definition.</summary>
        /// <param name="any">Caller-supplied bool input selecting the any for this operation.</param>
        [TestCase(false)] [TestCase(true)] public void ConditionalRulesRetainAllParticipants(bool any)
        {
            var left = ScriptableObject.CreateInstance<SettingDefinition>(); var right = ScriptableObject.CreateInstance<SettingDefinition>(); var extra = ScriptableObject.CreateInstance<SettingDefinition>(); var rule = ScriptableObject.CreateInstance<SettingsRuleDefinition>();
            try
            {
                left.Configure("game.rule.left", "game.rule", "Left", "Activating condition", ForgeSettingValue.Boolean(false), "game.appliedValue");
                right.Configure("game.rule.right", "game.rule", "Right", "Required value", ForgeSettingValue.Boolean(false), "game.appliedValue");
                extra.Configure("game.rule.extra", "game.rule", "Extra", "Second condition", ForgeSettingValue.Boolean(false), "game.appliedValue");
                using (var serialized = new SerializedObject(rule))
                {
                    serialized.FindProperty("_left").objectReferenceValue = left; serialized.FindProperty("_right").objectReferenceValue = right;
                    serialized.FindProperty("_anyCondition").boolValue = any;
                    var conditions = serialized.FindProperty("_conditions"); conditions.arraySize = 1;
                    var condition = conditions.GetArrayElementAtIndex(0); condition.FindPropertyRelative("Definition").objectReferenceValue = extra; condition.FindPropertyRelative("Value").stringValue = "true";
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
                var compiled = rule.Compile(); Assert.That(compiled.Settings.Count, Is.EqualTo(3));
                var values = new Dictionary<string, ForgeSettingValue> { [left.Id] = ForgeSettingValue.Boolean(true), [right.Id] = ForgeSettingValue.Boolean(false), [extra.Id] = ForgeSettingValue.Boolean(false) };
                Assert.That(compiled.Validate(values) != null, Is.EqualTo(any));
                values[extra.Id] = ForgeSettingValue.Boolean(true); Assert.That(compiled.Validate(values), Is.Not.Null);
                values[right.Id] = ForgeSettingValue.Boolean(true); Assert.That(compiled.Validate(values), Is.Null);
            }
            finally { Object.DestroyImmediate(rule); Object.DestroyImmediate(left); Object.DestroyImmediate(right); Object.DestroyImmediate(extra); }
        }
        /// <summary>Definition discovery remains visible without a provider; activation reaches only the assigned receiver.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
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
