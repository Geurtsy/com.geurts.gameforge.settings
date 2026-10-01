// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Reflection;
using Geurts.GameForge.God.Editor;
using UnityEngine;

namespace Geurts.GameForge.Settings.Editor
{
    public sealed class SettingsMember
    {
        public string Path;
        public Type ValueType;
        public ForgeAuthoringIssue Issue;
        public bool Supported => Issue == null;
        public override string ToString() => Path + (Supported ? " · " + ValueType.Name : " · " + Issue.Message);
    }
    /// <summary>Metadata-only field discovery shared by Codex and the panel. No target values, constructors, getters or setters are evaluated.</summary>
    public static class SettingsMemberDiscovery
    {
        public static IReadOnlyList<SettingsMember> Discover(Type targetType, bool consumerReferences = false)
        {
            var result = new List<SettingsMember>();
            if (targetType != null) Walk(targetType, "", new HashSet<Type>(), result, consumerReferences);
            return result.AsReadOnly();
        }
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
        public static ForgeSettingValueAdoption ReviewValue(UnityEngine.Object target, string path)
        {
            if (target == null) throw new ArgumentException("Choose a target first.");
            return new ForgeSettingValueAdoption { Target = target, Path = path, Value = SettingsFieldPath.Resolve(target.GetType(), path).Read(target) };
        }
    }
    public sealed class ForgeSettingValueAdoption
    {
        public UnityEngine.Object Target;
        public string Path;
        public Geurts.GameForge.God.ForgeSettingValue Value;
    }
}
