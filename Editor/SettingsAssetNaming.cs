// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Defaults for new output only. Explicit destinations, existing assets and saved keys are never renamed.</summary>
    public static class SettingsAssetNaming
    {
        /// <summary>Builds the default destination for a new settings definition without renaming existing assets or saved keys.</summary>
        /// <param name="description">The user-facing purpose used to form a bounded PascalCase asset description.</param>
        /// <returns>A project-relative DATA_Settings asset path suitable for new output only.</returns>
        public static string DefinitionPath(string description)
        {
            string words = string.Concat(Regex.Split(description ?? "", "[^a-zA-Z0-9]+").Where(word => word.Length > 0)
                .Select(word => char.ToUpper(word[0], CultureInfo.InvariantCulture) + word.Substring(1)));
            if (words.Length == 0) words = "CustomSetting";
            if (words.Length > 64) words = words.Substring(0, 40) + SettingsFileStore.Hash(Encoding.UTF8.GetBytes(description ?? "")).Substring(0, 16);
            return "Assets/_Project/Settings/Settings/DATA_Settings_" + words + ".asset";
        }
    }
}
