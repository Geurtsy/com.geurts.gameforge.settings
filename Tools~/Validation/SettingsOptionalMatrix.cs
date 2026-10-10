// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.IO;
using System.Linq;
using Geurts.GameForge.God.Editor;
using UnityEditor;
using PackageInfo = UnityEditor.PackageManager.PackageInfo;
using UnityEngine;
/// <summary>Supplies the isolated settings optional matrix validation workflow; it is not imported as ordinary package functionality.</summary>
public static class SettingsOptionalMatrix
{
    /// <summary>Checks the explicitly selected optional-package matrix in a disposable validation project and records real availability.</summary>
    public static void Check()
    {
        string root = Path.GetDirectoryName(Application.dataPath); string name = File.ReadAllText(Path.Combine(root, ".settings-optional-fixture"));
        try
        {
            bool settings = Type.GetType("Geurts.GameForge.Settings.SettingsBrick, Geurts.GameForge.Settings") != null;
            bool ui = Type.GetType("Geurts.GameForge.UserInterface.UserInterfaceBrick, Geurts.GameForge.UserInterface") != null;
            if (settings != (name == "SettingsOnly") || ui != (name == "UiOnly")) throw new InvalidOperationException("The compiled package combination differs from the requested fixture.");
            var issue = ForgeSettingsAuthoring.MenuEligibility(out var bridge);
            if (issue?.Code != "module_unavailable" || bridge != null) throw new InvalidOperationException("Missing peers must disable menu authoring with an unavailable message.");
            var installed = PackageInfo.GetAllRegisteredPackages().Where(package => package.name.StartsWith("com.geurts.", StringComparison.Ordinal)).Select(package => package.name + " " + package.version + " " + package.packageId);
            File.WriteAllLines(Path.Combine(root, "../Evidence/Optional-" + name + ".txt"), new[] { "PASS", "Unity=" + Application.unityVersion, "Eligibility=" + issue.Code + ": " + issue.Message, "Settings=" + settings, "UI=" + ui }.Concat(installed));
            EditorApplication.Exit(0);
        }
        catch (Exception error) { File.WriteAllText(Path.Combine(root, "../Evidence/Optional-" + name + ".txt"), "FAIL\n" + error); EditorApplication.Exit(1); }
    }
}
