// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEngine;

namespace Geurts.GameForge.Settings.Samples
{
    /// <summary>Game-owned example behavior consuming a reusable Inspector-wired applied-value receiver.</summary>
    public sealed class EnemyAggressionDemo : MonoBehaviour
    {
        [SerializeField, Tooltip("A separate demonstration target; this example moves only its own object.")]
        private Transform _target;
        [SerializeField, Tooltip("An explicit SettingsAppliedValue using a float definition and game.appliedValue adapter.")]
        private SettingsAppliedValue _aggression;
        private void Update()
        {
            if (!_target || !_aggression || !_aggression.IsActivated) return;
            float aggression = _aggression.Number;
            if (Vector3.Distance(transform.position, _target.position) < aggression * 5)
                transform.position = Vector3.MoveTowards(transform.position, _target.position, aggression * Time.deltaTime);
        }
    }
}
