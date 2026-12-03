// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using Geurts.GameForge.Settings.Editor;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UIElements;
namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises Settings Module Eligibility behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsModuleEligibilityTests
    {
        /// <summary>One panel poll publishes the same changed Settings blocker to setup, menu controls and feedback.</summary>
        [Test]
        public void PanelPollObservesSettingsPreferenceChangesAcrossAuthoringAreas()
        {
            string root = Path.Combine(Path.GetDirectoryName(Application.dataPath), "ProjectSettings/GeurtsGameForge");
            string path = Path.Combine(root, SettingsBrick.PackageId + ".json");
            byte[] prior = File.Exists(path) ? File.ReadAllBytes(path) : null;
            var store = new BrickSettingsStore(root);
            try
            {
                store.SetEnabled(SettingsBrick.PackageId, true);
                BrickHost.Initialize();
                using (var panel = new SettingsPanelView())
                {
                    panel.BeginDraft();
                    const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                    var nextCheck = typeof(SettingsPanelView).GetField("_nextCheck", flags);
                    var poll = (Action)typeof(SettingsPanelView).GetMethod("Poll", flags).CreateDelegate(typeof(Action), panel);
                    var feedback = (ForgeAuthoringValidation)typeof(SettingsPanelView).GetField("_validation", flags).GetValue(panel);
                    var setup = panel.Root.Q<Label>("setup_eligibility");
                    Assert.That(setup.text, Is.EqualTo("Settings authoring is available."));

                    store.SetEnabled(SettingsBrick.PackageId, false);
                    var commit = SettingsAuthoring.Commit(panel.Draft, null);
                    Assert.That(commit.Succeeded, Is.False);
                    Assert.That(commit.Issues.Any(issue => issue.Code == "module_disabled"), Is.True);
                    nextCheck.SetValue(panel, 0d);
                    poll();
                    Assert.That(setup.text, Does.Contain("Settings System is disabled"));
                    Assert.That(panel.Root.Q<Label>("menu_eligibility").text, Is.EqualTo(setup.text));
                    Assert.That(panel.Root.Q<Button>("review_menu").enabledSelf, Is.False);
                    Assert.That(feedback.Results.SelectMany(result => result.Findings)
                        .Any(finding => finding.Section == "Auto Settings Menu" && finding.Message.Contains("Settings System is disabled")), Is.True);
                    Assert.That(feedback.Results.SelectMany(result => result.Findings)
                        .Any(finding => finding.Section == "Connections" && finding.Message.Contains("Settings System is disabled")), Is.True);

                    store.SetEnabled(SettingsBrick.PackageId, true);
                    nextCheck.SetValue(panel, 0d);
                    poll();
                    Assert.That(setup.text, Is.EqualTo("Settings authoring is available."));
                    Assert.That(panel.Root.Q<Label>("menu_eligibility").text, Does.Not.Contain("Settings System is disabled"));
                }
            }
            finally
            {
                if (prior == null) { if (File.Exists(path)) File.Delete(path); }
                else File.WriteAllBytes(path, prior);
            }
        }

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
