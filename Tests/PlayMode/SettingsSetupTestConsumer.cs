// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using UnityEngine;
namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Exercises Settings Setup Test Consumer behavior with isolated inputs and owned fixture cleanup.</summary>
    public sealed class SettingsSetupTestConsumer : MonoBehaviour
    {
        public SettingsSetupTestConfiguration Configuration;
        public float Speed = 3;
        /// <summary>Records an unrelated callback so the test can verify that authoring preserves it.</summary>
        public void UnrelatedCallback() { }
    }
}