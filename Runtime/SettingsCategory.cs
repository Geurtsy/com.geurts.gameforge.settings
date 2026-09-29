// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Reusable category identity, independent of its player-facing label.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Category", fileName = "SettingsCategory")]
    public sealed class SettingsCategory : ScriptableObject
    {
        [SerializeField, Required, Tooltip("Stable category identity; label changes do not change preset membership.")]
        private string _id = "game.general";
        [SerializeField, Required, Tooltip("Player-facing category heading.")]
        private string _label = "General";
        [SerializeField, Tooltip("Category ordering before individual control ordering.")]
        private int _order;
        public string Id => _id;
        public string Label => _label;
        public int Order => _order;
        /// <summary>Validates stable identity and readable label without changing the asset.</summary>
        public void Validate() { if (!God.ForgeSettingDescriptor.ValidId(_id) || string.IsNullOrWhiteSpace(_label)) throw new InvalidOperationException("A category needs a stable ID and label."); }
    }
}
