// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
using UnityEngine;

namespace Geurts.GameForge.Settings.Samples
{
    /// <summary>Opt-in demonstration receiver. Attach only to a separate demonstration object, never an existing game enemy.</summary>
    public sealed class EnemyAggressionDemo : MonoBehaviour
    {
        [SerializeField, Tooltip("A separate demonstration target. This component moves its own object only.")]
        private Transform _target;
        private float _aggression = 1;
        private BrickRegistry _registry;
        private IForgeSettingsProviderRegistry _settings;
        private IDisposable _registration;
        public float Aggression => _aggression;
        private void OnEnable() { _registry = BrickHost.Current; if (_registry != null) _registry.Changed += Connect; Connect(); }
        private void Start() { if (_registry == null) { _registry = BrickHost.Current; if (_registry != null) _registry.Changed += Connect; } Connect(); }
        private void Connect()
        {
            IForgeSettingsProviderRegistry settings = null; _registry?.TryGet(out settings); if (settings == _settings) return;
            _registration?.Dispose(); _registration = null; _settings = settings;
            if (settings == null) return;
            var definition = new ForgeSettingDescriptor("game.demo.enemyAggression", "game.demo", "Demo enemy aggression", "Changes only this demonstration object's detection radius and approach speed.", ForgeSettingValue.Float(1), "Gameplay demo", 0, 3, 0.1);
            _registration = settings.Register(new SettingsProvider("game.demo", new[] { new ForgeSettingRegistration(definition, new SettingsValueAdapter(() => ForgeSettingValue.Float(_aggression), value => _aggression = (float)value.AsNumber())) }));
        }
        private void Update() { if (_target != null && Vector3.Distance(transform.position, _target.position) < _aggression * 5) transform.position = Vector3.MoveTowards(transform.position, _target.position, _aggression * Time.deltaTime); }
        private void OnDisable() { if (_registry != null) _registry.Changed -= Connect; _registration?.Dispose(); _registration = null; _settings = null; _registry = null; }
    }
}
