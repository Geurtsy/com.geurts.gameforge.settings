// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Reusable linked transaction identity and activation boundary. Each member still needs verified restoration.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Linked Group", fileName = "DATA_Settings_LinkedGroup")]
    public sealed class SettingsLinkedGroup : ScriptableObject
    {
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Required, Tooltip("Stable linked transaction identity. All members restore together when an application fails.")]
        private string _id = "game.linked";
        [SerializeField, ForgeSection("Authoring"), BoxGroup("Authoring/Values", false), Tooltip("Shared activation timing. Mixed timings are rejected.")]
        private FORGE_SETTING_TIMING _timing = default;
        public string Id => _id;
        public FORGE_SETTING_TIMING Timing => _timing;
    }
}
