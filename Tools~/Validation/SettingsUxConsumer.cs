// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using UnityEngine;

/// <summary>A supported game consumer reads its selected reference on each use; a separate component field exercises struct writeback.</summary>
public sealed class SettingsUxConsumer : MonoBehaviour
{
    [Serializable] private struct Tuning { [Tooltip("Serialized count used by Settings Ux Consumer. Retain existing authored identities when changing related settings.")] [SerializeField] private int _count; public int Count => _count; public Tuning(int count) { _count = count; } }
    [Tooltip("Serialized configuration used by Settings Ux Consumer. Retain existing authored identities when changing related settings.")] [SerializeField] private SettingsUxConfiguration _configuration;
    [Tooltip("Serialized tuning used by Settings Ux Consumer. Retain existing authored identities when changing related settings.")] [SerializeField] private Tuning _tuning = new Tuning(2);
    public SettingsUxConfiguration Authored;
    public bool RedirectedBeforeAwake { get; private set; }
    public SettingsUxConfiguration Configuration => _configuration;
    public float Speed => _configuration.Speed;
    public int Count => _tuning.Count;
    private void Awake() { RedirectedBeforeAwake = _configuration != null && _configuration != Authored; }
    /// <summary>Assigns the explicit isolated validation configuration without starting its runtime workflow.</summary>
    /// <param name="source">Caller-supplied SettingsUxConfiguration input selecting the source for this operation.</param>
    public void Configure(SettingsUxConfiguration source) { _configuration = source; Authored = source; }
}
