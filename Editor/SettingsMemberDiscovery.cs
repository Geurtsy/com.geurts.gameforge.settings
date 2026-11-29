// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Reflection;
using Geurts.GameForge.God.Editor;
using UnityEngine;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Describes one discovered writable settings field, its type and the member path used by the shared authoring workflow.</summary>
    public sealed class SettingsMember
    {
        public string Path;
        public Type ValueType;
        public ForgeAuthoringIssue Issue;
        public bool Supported => Issue == null;
        /// <summary>Returns the current result&apos;s readable detail without performing another operation.</summary>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public override string ToString() => Path + (Supported ? " · " + ValueType.Name : " · " + Issue.Message);
    }
    /// <summary>Metadata-only field discovery shared by Codex and the panel. No target values, constructors, getters or setters are evaluated.</summary>
    public static class SettingsMemberDiscovery
    {
        /// <summary>Discovers supported settings members on the supplied target without assigning their values.</summary>
        /// <param name="targetType">Caller-supplied Type input selecting the target type for this operation.</param>
        /// <param name="consumerReferences">Caller-supplied bool input selecting the consumer references for this operation.</param>
        /// <returns>The IReadOnlyList&lt;SettingsMember&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static IReadOnlyList<SettingsMember> Discover(Type targetType, bool consumerReferences = false)
        {
            var result = new List<SettingsMember>();
            if (targetType != null) Walk(targetType, "", new HashSet<Type>(), result, consumerReferences);
            return result.AsReadOnly();
        }
        /// <summary>Discovers serializable member paths while stopping recursive type cycles.</summary>
        private static void Walk(Type type, string prefix, HashSet<Type> ancestors, List<SettingsMember> result, bool references)
        {
            if (ancestors.Count >= 8 || !ancestors.Add(type)) return;
            for (Type current = type; current != null && current != typeof(MonoBehaviour) && current != typeof(ScriptableObject) && current != typeof(UnityEngine.Object); current = current.BaseType)
            {
                foreach (var field in current.GetFields(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                {
                    string path = prefix + field.Name, issue = SettingsFieldPath.FieldIssue(field);
                    if (issue == null && SettingsFieldPath.IsContainer(field.FieldType))
                    {
                        if (ancestors.Contains(field.FieldType)) issue = "Cyclic paths are unsupported.";
                        else if (ancestors.Count >= 8) issue = "Nested paths deeper than eight containers require an owner adapter.";
                        else { Walk(field.FieldType, path + ".", new HashSet<Type>(ancestors), result, references); continue; }
                    }
                    issue ??= references ? (typeof(ScriptableObject).IsAssignableFrom(field.FieldType) ? null : "Choose a ScriptableObject reference field.") : SettingsFieldPath.ValueIssue(field.FieldType);
                    result.Add(new SettingsMember { Path = path, ValueType = field.FieldType, Issue = issue == null ? null : new ForgeAuthoringIssue("member_unsupported", issue, "Choose another field or use an existing owner provider.") });
                }
                foreach (var property in current.GetProperties(BindingFlags.DeclaredOnly | BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic))
                    result.Add(new SettingsMember { Path = prefix + property.Name, ValueType = property.PropertyType, Issue = new ForgeAuthoringIssue("member_unsupported", "Properties require an explicit owner adapter with validation, restoration and AOT support.", "Use Existing Provider, or select a serialized backing field.") });
            }
        }
        /// <summary>Builds an actionable review of the selected settings inputs without committing assets or consumer changes.</summary>
        /// <param name="target">Caller-supplied UnityEngine.Object input selecting the target for this operation.</param>
        /// <param name="path">Explicit destination or lookup path interpreted by this owner&apos;s documented asset or filesystem contract.</param>
        /// <returns>The ForgeSettingValueAdoption result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static ForgeSettingValueAdoption ReviewValue(UnityEngine.Object target, string path)
        {
            if (target == null) throw new ArgumentException("Choose a target first.");
            return new ForgeSettingValueAdoption { Target = target, Path = path, Value = SettingsFieldPath.Resolve(target.GetType(), path).Read(target) };
        }
    }
    /// <summary>A reviewed adoption of an existing configured value into a Settings definition without applying it to consumers.</summary>
    public sealed class ForgeSettingValueAdoption
    {
        public UnityEngine.Object Target;
        public string Path;
        public Geurts.GameForge.God.ForgeSettingValue Value;
    }
}
