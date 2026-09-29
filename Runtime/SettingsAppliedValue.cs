// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Reusable verified configuration receiver. Gameplay reads its activated value; staging never changes it.</summary>
    public sealed class SettingsAppliedValue : SettingsProviderSource
    {
        [SerializeField, Required, Tooltip("The authored setting consumed by existing game behavior. Use adapter key game.appliedValue.")]
        private SettingDefinition _definition;
        private ForgeSettingValue _value;
        public SettingDefinition Definition => _definition;
        public bool IsActivated => _value != null;
        public ForgeSettingValue Value => _value ?? throw new InvalidOperationException("This receiver has not activated. The game must retain its baseline until activation.");
        public bool Boolean => Value.AsBoolean();
        public int Integer => Value.AsInteger();
        public float Number => (float)Value.AsNumber();
        public string Text => Value.Text;
        /// <summary>Assigns a definition before use. Does not capture or apply its default.</summary>
        /// <param name="definition">Immutable metadata governing the value.</param>
        public void Configure(SettingDefinition definition) { if (_value != null) throw new InvalidOperationException("An activated receiver cannot be reconfigured."); _definition = definition; }
        /// <summary>Exposes reversible configuration storage. This component does not generate a domain effect or invoke UnityEvents.</summary>
        /// <returns>An inert provider whose registration does not apply effects.</returns>
        public override IForgeSettingsProvider CreateProvider()
        {
            if (_definition == null) throw new InvalidOperationException("Assign a setting definition.");
            var descriptor = _definition.Describe();
            if (_definition.Adapter != "game.appliedValue") throw new InvalidOperationException("An applied-value receiver requires game.appliedValue.");
            if (descriptor.DisplayRisky || descriptor.Group.Length != 0) throw new InvalidOperationException("A generic receiver cannot coordinate linked or display-risky domain effects.");
            var adapter = new SettingsValueAdapter(() => _value, value => _value = value,
                availability: () => this == null || !isActiveAndEnabled ? "The explicit gameplay receiver is disabled." : null,
                timings: new[] { FORGE_SETTING_TIMING.AFTER_APPLY, FORGE_SETTING_TIMING.NEXT_SCENE, FORGE_SETTING_TIMING.NEXT_RUN, FORGE_SETTING_TIMING.RESTART });
            return new SettingsProvider(descriptor.Owner, new[] { new ForgeSettingRegistration(descriptor, adapter) });
        }
    }
}
