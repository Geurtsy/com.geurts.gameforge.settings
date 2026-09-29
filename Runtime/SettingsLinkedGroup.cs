// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using Geurts.GameForge.God;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>Reusable linked transaction identity and activation boundary. Each member still needs verified restoration.</summary>
    [CreateAssetMenu(menuName = "Geurts Game Forge/Settings/Linked Group", fileName = "SettingsLinkedGroup")]
    public sealed class SettingsLinkedGroup : ScriptableObject
    {
        [SerializeField, Required, Tooltip("Stable linked transaction identity. All members restore together when an application fails.")]
        private string _id = "game.linked";
        [SerializeField, Tooltip("Shared activation timing. Mixed timings are rejected.")]
        private FORGE_SETTING_TIMING _timing;
        public string Id => _id;
        public FORGE_SETTING_TIMING Timing => _timing;
    }
}
