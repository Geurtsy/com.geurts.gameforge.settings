// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Reusable category identity, independent of its player-facing label.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Category", fileName = "DATA_Settings_Category")]
    public sealed class SettingsCategory : ScriptableObject
    {
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Required, Tooltip("Stable category identity; label changes do not change preset membership.")]
        private string _id = "game.general";
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Required, Tooltip("Player-facing category heading.")]
        private string _label = "General";
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Tooltip("Category ordering before individual control ordering.")]
        private int _order = default;
        public string Id => _id;
        public string Label => _label;
        public int Order => _order;
        /// <summary>Validates stable identity and readable label without changing the asset.</summary>
        public void Validate() { if (!God.ForgeSettingDescriptor.ValidId(_id) || string.IsNullOrWhiteSpace(_label)) throw new InvalidOperationException("A category needs a stable ID and label."); }
    }
}
