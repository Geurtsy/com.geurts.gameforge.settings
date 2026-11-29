// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Geurts.GameForge.God;
using Geurts.GameForge.God.Editor;
using UnityEngine;

namespace Geurts.GameForge.Settings.Editor
{
    /// <summary>Unsaved authoring state. Discarding it creates no assets, components or registrations.</summary>
    public sealed class SettingsSetupDraft : IDisposable
    {
        public SettingDefinition Definition { get; private set; }
        public SettingDefinition ExistingDefinition { get; private set; }
        public string DefinitionPath = "Assets/_Project/Settings/Settings/DATA_Settings_CustomSetting.asset";
        public SettingsCatalogue Catalogue;
        public string CataloguePath = "";
        public GameObject Scope;
        public SettingsProviderHost Host;
        public SettingsProviderSource ExistingProvider;
        public UnityEngine.Object Target;
        public string MemberPath = "";
        public SettingsConsumerBinding[] Consumers = Array.Empty<SettingsConsumerBinding>();
        public bool ConsumersReadLive;
        public bool ReplaceConsumerReferences;
        public bool ReplaceBinding;
        public bool IsDisposed => Definition == null;
        /// <summary>Creates a new temporary definition or clones an existing authored definition for review.</summary>
        public SettingsSetupDraft(SettingDefinition existing = null)
        {
            ExistingDefinition = existing;
            Definition = existing == null ? ScriptableObject.CreateInstance<SettingDefinition>() : UnityEngine.Object.Instantiate(existing);
            Definition.hideFlags = HideFlags.HideAndDontSave;
            if (existing == null) Definition.Configure("game.settings.custom_setting", "game.settings", "Custom Setting", "Choose what this setting controls.", ForgeSettingValue.Float(1), SettingsTargetConnection.AdapterKey, 0, 30);
        }
        /// <summary>Releases this owner&apos;s subscriptions, views and disposable resources; repeated cleanup retains unrelated state.</summary>
        public void Dispose() { if (Definition != null) UnityEngine.Object.DestroyImmediate(Definition); Definition = null; }
        /// <summary>Records successfully committed assets as the draft's current sources.</summary>
        internal void Accept(SettingDefinition definition, SettingsCatalogue catalogue)
        { ExistingDefinition = definition; Catalogue = catalogue; }
    }
    /// <summary>Proposed Settings assets and connections with shared issues and a fingerprint for fresh commit validation.</summary>
    public sealed class SettingsSetupReview
    {
        public string Fingerprint { get; internal set; }
        public readonly List<string> Changes = new List<string>();
        public readonly List<ForgeAuthoringIssue> Issues = new List<ForgeAuthoringIssue>();
        public bool CanCommit => !string.IsNullOrEmpty(Fingerprint) && !Issues.Exists(issue => issue.Severity == FORGE_AUTHORING_SEVERITY.ERROR);
    }
}
