// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine;

/// <summary>A supported game consumer reads its selected reference on each use; a separate component field exercises struct writeback.</summary>
public sealed class SettingsUxConsumer : MonoBehaviour
{
    [Serializable] private struct Tuning { [SerializeField] private int _count; public int Count => _count; public Tuning(int count) { _count = count; } }
    [SerializeField] private SettingsUxConfiguration _configuration;
    [SerializeField] private Tuning _tuning = new Tuning(2);
    public SettingsUxConfiguration Authored;
    public bool RedirectedBeforeAwake { get; private set; }
    public SettingsUxConfiguration Configuration => _configuration;
    public float Speed => _configuration.Speed;
    public int Count => _tuning.Count;
    private void Awake() { RedirectedBeforeAwake = _configuration != null && _configuration != Authored; }
    public void Configure(SettingsUxConfiguration source) { _configuration = source; Authored = source; }
}
