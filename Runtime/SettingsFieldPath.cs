// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>A validated, cached serialized field path. Discovery never reads a target or invokes properties.</summary>
    public sealed class SettingsFieldPath
    {
        private readonly FieldInfo[] _fields;
        public Type RootType { get; }
        public Type ValueType => _fields[_fields.Length - 1].FieldType;
        public string Path { get; }
        public IReadOnlyList<FieldInfo> Fields => Array.AsReadOnly(_fields);
        /// <summary>Retains the exact reflected field chain selected for a supported target type.</summary>
        /// <param name="root">The allowed root type.</param>
        /// <param name="path">The selected member path.</param>
        /// <param name="fields">The validated field segments in traversal order.</param>
        private SettingsFieldPath(Type root, string path, FieldInfo[] fields) { RootType = root; Path = path; _fields = fields; }

        /// <summary>Resolves metadata only. Intermediate Unity objects and polymorphic/collection paths are excluded.</summary>
        /// <param name="root">Explicit ownership root used to contain this operation&apos;s filesystem access.</param>
        /// <param name="path">Explicit destination or lookup path interpreted by this owner&apos;s documented asset or filesystem contract.</param>
        /// <param name="reference">Caller-supplied bool input selecting the reference for this operation.</param>
        /// <returns>The SettingsFieldPath result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static SettingsFieldPath Resolve(Type root, string path, bool reference = false)
        {
            if (root == null || string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Choose a target and serialized field.");
            var fields = new List<FieldInfo>(); var seen = new HashSet<Type> { root }; var current = root;
            foreach (var part in path.Split('.'))
            {
                var field = FindField(current, part);
                string issue = FieldIssue(field);
                if (issue != null) throw new ArgumentException(part + ": " + issue);
                fields.Add(field); current = field.FieldType;
                if (fields.Count < path.Split('.').Length)
                {
                    if (!IsContainer(current) || !seen.Add(current)) throw new ArgumentException(part + ": nested Unity objects, collections, polymorphic and cyclic paths are unsupported.");
                }
            }
            if (reference ? !typeof(ScriptableObject).IsAssignableFrom(current) : ValueIssue(current) != null)
                throw new ArgumentException(reference ? "Choose a serialized ScriptableObject reference." : ValueIssue(current));
            return new SettingsFieldPath(root, path, fields.ToArray());
        }
        /// <summary>Finds the named field along the type hierarchy up to Unity's object base.</summary>
        /// <param name="type">The starting type for lookup.</param>
        /// <param name="name">The exact field name.</param>
        /// <returns>The first matching declared field, when available.</returns>
        private static FieldInfo FindField(Type type, string name)
        {
            for (var current = type; current != null && current != typeof(UnityEngine.Object); current = current.BaseType)
            {
                var field = current.GetField(name, BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
                if (field != null) return field;
            }
            return null;
        }
        /// <summary>Inspects the selected settings member path and reports unsupported binding metadata without changing its target.</summary>
        /// <param name="field">Caller-supplied FieldInfo input selecting the field for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string FieldIssue(FieldInfo field)
        {
            if (field == null) return "The field is missing. Properties require an owner-supplied adapter.";
            if (field.IsStatic || field.IsLiteral || field.IsInitOnly) return "Static, constant and read-only fields cannot be connected.";
            if (field.IsNotSerialized || (!field.IsPublic && !field.IsDefined(typeof(SerializeField), false))) return "This field is not serialized by Unity.";
            if (field.IsDefined(typeof(SerializeReference), false)) return "Managed-reference and polymorphic fields require an owner-supplied adapter.";
            return null;
        }
        /// <summary>Checks whether the selected field type is a supported traversal container for settings bindings.</summary>
        /// <param name="type">Caller-supplied Type input selecting the type for this operation.</param>
        /// <returns>True when the supplied value meets the shared predicate; otherwise false.</returns>
        public static bool IsContainer(Type type) => type != typeof(string) && !type.IsPrimitive && !type.IsEnum && !type.IsAbstract &&
            !typeof(UnityEngine.Object).IsAssignableFrom(type) && !typeof(IEnumerable).IsAssignableFrom(type) && !type.IsGenericType && type.IsSerializable;
        /// <summary>Checks whether the proposed setting value is compatible with the selected member type before assignment.</summary>
        /// <param name="type">Caller-supplied Type input selecting the type for this operation.</param>
        /// <returns>The string result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public static string ValueIssue(Type type)
        {
            if (type == typeof(bool) || type == typeof(int) || type == typeof(float) || type == typeof(string)) return null;
            if (type.IsEnum && Enum.GetUnderlyingType(type) == typeof(int) && !type.IsDefined(typeof(FlagsAttribute), false) &&
                Enum.GetValues(type).Cast<object>().Select(Convert.ToInt32).Distinct().Count() == Enum.GetNames(type).Length) return null;
            return "Supported values are Boolean, Int32, finite float, bounded string and non-flag Int32 enums without aliases.";
        }

        /// <summary>Reads an explicitly selected field; callers must request adoption separately from discovery.</summary>
        /// <param name="target">Caller-supplied object input selecting the target for this operation.</param>
        /// <returns>The object result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public object ReadObject(object target)
        {
            CheckRoot(target); object value = target;
            for (int i = 0; i < _fields.Length; i++) { CheckParent(value, _fields[i]); value = _fields[i].GetValue(value); if (i < _fields.Length - 1) CheckShape(value, _fields[i].FieldType); }
            return value;
        }
        /// <summary>Rejects a missing or incompatible runtime root before using its reflected field path.</summary>
        /// <param name="target">The selected target instance.</param>
        private void CheckRoot(object target)
        { if (target == null || !RootType.IsInstanceOfType(target) || (target is UnityEngine.Object unity && unity == null)) throw new InvalidOperationException("The selected runtime target is unavailable or has changed type."); }
        /// <summary>Rejects traversal into a missing nested parent.</summary>
        /// <param name="value">The current parent instance.</param>
        /// <param name="field">The field that would be read from that parent.</param>
        private static void CheckParent(object value, FieldInfo field)
        { if (value == null) throw new InvalidOperationException("The parent of " + field.Name + " is null. Initialize it in the authored target first."); }
        /// <summary>Rejects a nested runtime object whose shape differs from the declared type.</summary>
        /// <param name="value">The nested runtime value.</param>
        /// <param name="declared">The exact declared field type.</param>
        private static void CheckShape(object value, Type declared)
        { if (value != null && value.GetType() != declared) throw new InvalidOperationException("A nested field contains a polymorphic value. Use an owner-supplied adapter."); }

        /// <summary>Writes through the cached field chain, copying nested structs back into their owners.</summary>
        /// <param name="target">Caller-supplied object input selecting the target for this operation.</param>
        /// <param name="value">The object value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        public void WriteObject(object target, object value)
        {
            CheckRoot(target);
            if (value == null ? ValueType.IsValueType : !ValueType.IsInstanceOfType(value)) throw new ArgumentException("The value does not match the selected field type.");
            var parents = new object[_fields.Length]; object parent = target;
            for (int i = 0; i < _fields.Length; i++) { CheckParent(parent, _fields[i]); parents[i] = parent; if (i < _fields.Length - 1) { parent = _fields[i].GetValue(parent); CheckShape(parent, _fields[i].FieldType); } }
            _fields[_fields.Length - 1].SetValue(parents[parents.Length - 1], value);
            for (int i = _fields.Length - 2; i >= 0; i--) if (_fields[i].FieldType.IsValueType) _fields[i].SetValue(parents[i], parents[i + 1]);
        }
        public FORGE_SETTING_TYPE SettingType => ValueType == typeof(bool) ? FORGE_SETTING_TYPE.BOOLEAN : ValueType == typeof(int) ? FORGE_SETTING_TYPE.INTEGER :
            ValueType == typeof(float) ? FORGE_SETTING_TYPE.FLOAT : ValueType == typeof(string) ? FORGE_SETTING_TYPE.STRING : FORGE_SETTING_TYPE.CHOICE;
        public string[] Choices => ValueType.IsEnum ? Enum.GetNames(ValueType) : Array.Empty<string>();
        /// <summary>Reads the requested owned value through this implementation&apos;s path and type checks without changing it.</summary>
        /// <param name="target">Caller-supplied object input selecting the target for this operation.</param>
        /// <returns>The ForgeSettingValue result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public ForgeSettingValue Read(object target)
        {
            object value = ReadObject(target);
            if (ValueType == typeof(bool)) return ForgeSettingValue.Boolean((bool)value);
            if (ValueType == typeof(int)) return ForgeSettingValue.Integer((int)value);
            if (ValueType == typeof(float)) return ForgeSettingValue.Float((float)value);
            if (ValueType == typeof(string)) return ForgeSettingValue.String((string)value ?? "");
            string name = Enum.GetName(ValueType, value);
            if (name == null) throw new InvalidOperationException("The enum field contains an undeclared value.");
            return ForgeSettingValue.String(name, true);
        }
        /// <summary>Converts a validated setting value to the selected member type before the explicit write boundary.</summary>
        /// <param name="value">The ForgeSettingValue value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        /// <returns>The object result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public object ConvertValue(ForgeSettingValue value)
        {
            if (value == null || value.Type != SettingType) throw new ArgumentException("The setting type does not match the target field.");
            switch (value.Type)
            {
                case FORGE_SETTING_TYPE.BOOLEAN: return value.AsBoolean();
                case FORGE_SETTING_TYPE.INTEGER: return value.AsInteger();
                case FORGE_SETTING_TYPE.FLOAT:
                    double number = value.AsNumber(); float converted = (float)number;
                    if (float.IsNaN(converted) || float.IsInfinity(converted)) throw new ArgumentException("The value exceeds the finite float range.");
                    return converted;
                case FORGE_SETTING_TYPE.STRING: return value.Text;
                case FORGE_SETTING_TYPE.CHOICE:
                    if (!Choices.Contains(value.Text)) throw new ArgumentException("Choose a declared enum identity.");
                    return Enum.Parse(ValueType, value.Text, false);
                default: throw new ArgumentException("Unsupported field value.");
            }
        }
        /// <summary>Writes the explicitly selected owned value through this implementation&apos;s validation and storage boundary.</summary>
        /// <param name="target">Caller-supplied object input selecting the target for this operation.</param>
        /// <param name="value">The ForgeSettingValue value checked or used by this operation; invalid inputs follow the owner&apos;s reported failure contract.</param>
        public void Write(object target, ForgeSettingValue value) => WriteObject(target, ConvertValue(value));
    }
}
