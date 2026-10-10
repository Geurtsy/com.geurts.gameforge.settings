// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine;

/// <summary>Private serialized data exercises real reflection metadata after player stripping.</summary>
public sealed class SettingsUxConfiguration : ScriptableObject
{
    [Serializable] private struct Movement { [Tooltip("Serialized speed used by Settings Ux Configuration. Retain existing authored identities when changing related settings.")] [SerializeField] private float _speed; public float Speed => _speed; public Movement(float speed) { _speed = speed; } }
    [Tooltip("Serialized movement used by Settings Ux Configuration. Retain existing authored identities when changing related settings.")] [SerializeField] private Movement _movement = new Movement(4);
    private enum Mode { Slow = -1, Normal = 8, Fast = 42 }
    [Tooltip("Serialized mode used by Settings Ux Configuration. Retain existing authored identities when changing related settings.")] [SerializeField] private Mode _mode = Mode.Slow;
    [Tooltip("Serialized enabled used by Settings Ux Configuration. Retain existing authored identities when changing related settings.")] [SerializeField] private bool _enabled;
    [Tooltip("Serialized text used by Settings Ux Configuration. Retain existing authored identities when changing related settings.")] [SerializeField] private string _text = "authored";
    public float Speed => _movement.Speed;
    public string ModeName => _mode.ToString();
    public bool Enabled => _enabled;
    public string Text => _text;
}
