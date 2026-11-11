// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    /// <summary>Pure rules that expose every conflicting pair so nested editors can resolve newly introduced collisions.</summary>
    public interface ISettingsConflictCollection : ISettingsRule
    {
        /// <summary>Returns all independent conflicts without changing the projected values.</summary>
        IReadOnlyList<ForgeSettingsConflict> ValidateAll(IReadOnlyDictionary<string, ForgeSettingValue> values);
    }
    /// <summary>Pure extension point shared by authoring, staged edits, presets and Apply.</summary>
    public interface ISettingsRule
    {
        IReadOnlyList<string> Settings { get; }
        /// <summary>Returns a complete conflict or null; never mutates any value.</summary>
        /// <param name="values">Complete typed candidate values keyed by stable setting identity.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        ForgeSettingsConflict Validate(IReadOnlyDictionary<string, ForgeSettingValue> values);
    }
    /// <summary>Safe built-in rule vocabulary, without expression execution.</summary>
    public enum SETTINGS_RULE_KIND { REQUIRES, INCOMPATIBLE, LESS_THAN_OR_EQUAL }
    /// <summary>Two-setting typed rule; arbitrary domain validators implement ISettingsRule.</summary>
    public sealed class SettingsRule : ISettingsRule
    {
        private readonly SETTINGS_RULE_KIND _kind;
        private readonly string _left, _right, _reason;
        private readonly ForgeSettingValue _when, _required;
        public IReadOnlyList<string> Settings { get; }
        /// <summary>Creates an inert rule. Requires and incompatible compare exact typed values.</summary>
        /// <param name="kind">Closed rule or request operation.</param>
        /// <param name="left">Stable identity of the left participant.</param>
        /// <param name="right">Stable identity of the right participant.</param>
        /// <param name="reason">Actionable explanation for the conflict.</param>
        /// <param name="when">Typed left value that activates this rule.</param>
        /// <param name="required">Typed right value required or forbidden by the rule.</param>
        public SettingsRule(SETTINGS_RULE_KIND kind, string left, string right, string reason, ForgeSettingValue when = null, ForgeSettingValue required = null)
        {
            if (!ForgeSettingDescriptor.ValidId(left) || !ForgeSettingDescriptor.ValidId(right) || left == right || string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("Two distinct setting identities and an explanation are required.");
            if (kind != SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL && (when == null || required == null)) throw new ArgumentException("Typed comparison values are required.");
            _kind = kind; _left = left; _right = right; _reason = reason; _when = when; _required = required; Settings = Array.AsReadOnly(new[] { left, right });
        }
        /// <summary>Reports missing members and invalid combinations without silently correcting choices.</summary>
        /// <param name="values">Complete typed candidate values keyed by stable setting identity.</param>
        /// <returns>An actionable reason or conflict, or null when the candidate is supported.</returns>
        public ForgeSettingsConflict Validate(IReadOnlyDictionary<string, ForgeSettingValue> values)
        {
            if (!values.TryGetValue(_left, out var left) || !values.TryGetValue(_right, out var right)) return new ForgeSettingsConflict(Settings, "Rule references a missing setting: " + _reason);
            bool invalid = _kind == SETTINGS_RULE_KIND.LESS_THAN_OR_EQUAL ? left.AsNumber() > right.AsNumber()
                : left.Equals(_when) && (_kind == SETTINGS_RULE_KIND.REQUIRES ? !right.Equals(_required) : right.Equals(_required));
            return invalid ? new ForgeSettingsConflict(Settings, _reason) : null;
        }
    }
}
