// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine;

/// <summary>Private serialized data exercises real reflection metadata after player stripping.</summary>
public sealed class SettingsUxConfiguration : ScriptableObject
{
    [Serializable] private struct Movement { [SerializeField] private float _speed; public float Speed => _speed; public Movement(float speed) { _speed = speed; } }
    [SerializeField] private Movement _movement = new Movement(4);
    public float Speed => _movement.Speed;
}
