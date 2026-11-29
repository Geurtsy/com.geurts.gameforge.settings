// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Editor-authored common dependency rules using the same pure runtime validator.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Rule", fileName = "DATA_Settings_Rule")]
    public sealed class SettingsRuleDefinition : ScriptableObject
    {
        [SerializeField, Tooltip("Safe built-in rule operation."), ForgeSection("Rule"), BoxGroup("Rule/Values", false)]
        private SETTINGS_RULE_KIND _kind = default;
        [SerializeField, Tooltip("First participating setting."), Required, ForgeSection("Rule"), BoxGroup("Rule/Values", false)]
        private SettingDefinition _left = default;
        [SerializeField, Tooltip("Second participating setting."), Required, ForgeSection("Rule"), BoxGroup("Rule/Values", false)]
        private SettingDefinition _right = default;
        [SerializeField, Tooltip("Invariant first-setting value that activates Requires or Incompatible With."), ForgeSection("Rule"), BoxGroup("Rule/Values", false)]
        private string _when = "true";
        [SerializeField, Tooltip("Required or incompatible second-setting value."), ForgeSection("Rule"), BoxGroup("Rule/Values", false)]
        private string _comparison = "true";
        [SerializeField, Tooltip("Player-facing explanation naming both choices and why they conflict."), Required, TextArea, ForgeSection("Rule"), BoxGroup("Rule/Values", false)]
        private string _reason = "These choices cannot be used together.";
        [SerializeField, Tooltip("Additional typed activation conditions. At most sixteen; no code expressions are evaluated."), ForgeSection("Conditions"), BoxGroup("Conditions/Values", false)]
        private Condition[] _conditions = Array.Empty<Condition>();
        [SerializeField, Tooltip("Any condition, including the first setting's When value, activates the rule. Otherwise all must match."), ForgeSection("Conditions"), BoxGroup("Conditions/Values", false)]
        private bool _anyCondition = default;
        /// <summary>One declarative condition controlling when the containing settings rule applies.</summary>
        [Serializable]
        public sealed class Condition
        {
            [Tooltip("Definition whose typed value participates in the rule.")] public SettingDefinition Definition;
            [Tooltip("Invariant typed comparison value.")] public string Value = "true";
            [Tooltip("Match values other than the comparison value.")] public bool Negated;
        }
        /// <summary>Creates a validated rule without changing settings or source assets.</summary>
        /// <returns>The compile result described above.</returns>
        public ISettingsRule Compile()
        {
            if (!_left || !_right) throw new InvalidOperationException("Assign both setting definitions.");
            var left = _left.Describe(); var right = _right.Describe();
            if (!Enum.IsDefined(typeof(SETTINGS_RULE_KIND), _kind)) throw new InvalidOperationException("Select a supported rule operation.");
            if (_kind == SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL && ((left.Default.Type != FORGE_SETTING_TYPE.INTEGER && left.Default.Type != FORGE_SETTING_TYPE.FLOAT) || (right.Default.Type != FORGE_SETTING_TYPE.INTEGER && right.Default.Type != FORGE_SETTING_TYPE.FLOAT)))
                throw new InvalidOperationException("Numeric bounds require numeric definitions on both sides.");
            if (_kind != SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL && (left.Validate(ForgeSettingValue.Parse(left.Default.Codec, _when)) != null || right.Validate(ForgeSettingValue.Parse(right.Default.Codec, _comparison)) != null))
                throw new InvalidOperationException("Rule comparison values must be valid for their definitions.");
            var simple = new SettingsRule(_kind, left.Id, right.Id, _reason,
                _kind == SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL ? null : ForgeSettingValue.Parse(left.Default.Codec, _when),
                _kind == SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL ? null : ForgeSettingValue.Parse(right.Default.Codec, _comparison));
            if (_conditions.Length == 0) return simple;
            if (_conditions.Length > 16 || _conditions.Any(condition => condition == null || !condition.Definition)) throw new InvalidOperationException("Assign between one and sixteen complete extra conditions.");
            var conditions = _conditions.Select(condition =>
            {
                var definition = condition.Definition.Describe(); var value = ForgeSettingValue.Parse(definition.Default.Codec, condition.Value);
                if (definition.Validate(value) != null) throw new InvalidOperationException("Invalid condition value for " + definition.Id);
                return (definition.Id, value, condition.Negated);
            }).ToList();
            if (_kind != SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL) conditions.Insert(0, (left.Id, ForgeSettingValue.Parse(left.Default.Codec, _when), false));
            return new ConditionalRule(conditions.ToArray(), _anyCondition, _kind, left.Id, right.Id, ForgeSettingValue.Parse(right.Default.Codec, _kind == SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL ? right.Default.Text : _comparison), _reason);
        }
        /// <summary>Enforces a configured relationship over the complete proposed settings.</summary>
        private sealed class ConditionalRule : ISettingsRule
        {
            private readonly (string id, ForgeSettingValue value, bool negated)[] _conditions;
            private readonly bool _any;
            private readonly SETTINGS_RULE_KIND _kind;
            private readonly string _left, _right, _reason;
            private readonly ForgeSettingValue _required;
            public IReadOnlyList<string> Settings { get; }
            /// <summary>Captures the rule predicates, activation policy and exact setting identities.</summary>
            /// <param name="conditions">The authored conditions and optional negations.</param>
            /// <param name="any">Whether one matching condition activates the rule.</param>
            /// <param name="kind">The comparison or requirement to enforce.</param>
            /// <param name="left">The left-hand setting identity.</param>
            /// <param name="right">The right-hand setting identity.</param>
            /// <param name="required">The configured value for a requirement or exclusion.</param>
            /// <param name="reason">The authored conflict message.</param>
            internal ConditionalRule((string id, ForgeSettingValue value, bool negated)[] conditions, bool any, SETTINGS_RULE_KIND kind, string left, string right, ForgeSettingValue required, string reason)
            { _conditions = conditions; _any = any; _kind = kind; _left = left; _right = right; _required = required; _reason = reason; Settings = Array.AsReadOnly(conditions.Select(condition => condition.id).Concat(new[] { left, right }).Distinct().ToArray()); }
            /// <summary>Checks required definitions and evaluates the active rule against the proposal.</summary>
            /// <param name="values">The complete proposed configuration keyed by definition identity.</param>
            /// <returns>The recorded conflict or null when the proposal passes.</returns>
            public ForgeSettingsConflict Validate(IReadOnlyDictionary<string, ForgeSettingValue> values)
            {
                if (Settings.Any(id => !values.ContainsKey(id))) return new ForgeSettingsConflict(Settings, "Conditional rule references a missing definition: " + _reason);
                bool Match((string id, ForgeSettingValue value, bool negated) condition) => condition.value.Equals(values[condition.id]) != condition.negated;
                bool active = _any ? _conditions.Any(Match) : _conditions.All(Match);
                if (!active) return null;
                bool invalid = _kind == SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL ? values[_left].AsNumber() > values[_right].AsNumber() : _kind == SETTINGS_RULE_KIND.REQUIRES ? !values[_right].Equals(_required) : values[_right].Equals(_required);
                return invalid ? new ForgeSettingsConflict(Settings, _reason) : null;
            }
        }
    }
}
