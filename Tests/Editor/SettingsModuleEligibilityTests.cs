// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using NUnit.Framework;
using UnityEngine;
namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises Settings Module Eligibility behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsModuleEligibilityTests
    {
        /// <summary>Asserts installed Missing Incompatible Disabled And Malformed Evidence Remain Distinct using isolated fixture state.</summary>
        [Test] public void InstalledMissingIncompatibleDisabledAndMalformedEvidenceRemainDistinct()
        {
            var root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/GeurtsGameForge");
            var path = Path.Combine(root, SettingsBrick.PackageId + ".json"); var prior = File.Exists(path) ? File.ReadAllBytes(path) : null;
            try
            {
                var store = new BrickSettingsStore(root); store.SetEnabled(SettingsBrick.PackageId, true);
                BrickHost.Initialize();
                Assert.That(ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0)), Is.Null);
                BrickHost.Current.Unregister(SettingsBrick.PackageId);
                Assert.That(ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0)).Code, Is.EqualTo("module_not_running"));
                BrickHost.Initialize();
                Assert.That(ForgeSettingsAuthoring.ModuleIssue("com.geurts.gameforge.nonexistent_fixture", new Version(1, 0, 0)).Code, Is.EqualTo("module_unavailable"));
                Assert.That(ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(99, 0, 0)).Code, Is.EqualTo("module_incompatible"));
                store.SetEnabled(SettingsBrick.PackageId, false); Assert.That(ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0)).Code, Is.EqualTo("module_disabled"));
                File.WriteAllText(path, "{\"id\":\"" + SettingsBrick.PackageId + "\",\"json\":\"{}\"}");
                Assert.That(ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0)).Code, Is.EqualTo("module_unknown"));
                File.WriteAllText(path, "broken"); Assert.That(ForgeSettingsAuthoring.ModuleIssue(SettingsBrick.PackageId, new Version(0, 5, 0)).Code, Is.EqualTo("module_unknown"));
            }
            finally { if (prior == null) { if (File.Exists(path)) File.Delete(path); } else File.WriteAllBytes(path, prior); }
        }
    }
}
