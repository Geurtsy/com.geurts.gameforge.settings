// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using Geurts.GameForge.God;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>God-owned developer policies, separate from player option XML and presets.</summary>
    [Serializable]
    public sealed class SettingsOptions : IValidatedBrickSettings
    {
        [ForgeSection("Safety"), BoxGroup("Safety/Values", false), MinValue(1), Tooltip("Real-time seconds before unconfirmed display changes revert.")]
        public double DisplayConfirmationSeconds = 15;
        [ForgeSection("Safety"), BoxGroup("Safety/Values", false), MinValue(1), Tooltip("Maximum time allowed for an adapter operation before cancellation.")]
        public double AdapterTimeoutSeconds = 10;
        [ForgeSection("Safety"), BoxGroup("Safety/Values", false), MinValue(0.1), Tooltip("Real-time transition deadline, distinct from the player's display confirmation countdown.")]
        public double DisplayTransitionSeconds = 5;
        [ForgeSection("Storage"), BoxGroup("Storage/Values", false), MinValue(0.05), Tooltip("Quiet interval between equal file fingerprints before presenting an external change.")]
        public double FileQuietSeconds = 0.5;
        [ForgeSection("Storage"), BoxGroup("Storage/Values", false), MinValue(0.1), Tooltip("Polling interval when native file notifications fail.")]
        public double FilePollSeconds = 2;
        [ForgeSection("Storage"), BoxGroup("Storage/Values", false), MinValue(1), Tooltip("Bounded retries for a partially written or temporarily locked external document.")]
        public int FileReadAttempts = 3;
        [ForgeSection("Storage"), BoxGroup("Storage/Values", false), MinValue(1), Tooltip("Validated prior versions retained for each mutable settings file.")]
        public int BackupCount = 3;
        [ForgeSection("Storage"), BoxGroup("Storage/Values", false), MinValue(1024), Tooltip("Maximum bytes accepted from one editable XML document.")]
        public int MaximumFileBytes = 8 * 1024 * 1024;
        [ForgeSection("Storage"), BoxGroup("Storage/Values", false), Tooltip("Stable application identity used to reject another game's settings.")]
        public string GameId = "geurts.game";
        /// <summary>Checks the owner's scalar policies without repairing fields, touching player files or starting adapters.</summary>
        /// <returns>The first unsupported configuration reason, or null for valid policies.</returns>
        public string ValidateSettings() { var findings = ValidateConfiguration(); return findings.Count == 0 ? null : findings[0]; }
        [ForgeSection("Storage"), BoxGroup("Storage/Values", false), Tooltip("Keep Editor Play data separate from distributed player settings.")]
        public bool IsolateEditorData = true;
        /// <summary>Returns a defensive copy for one service lifetime.</summary>
        /// <returns>The copy result described above.</returns>
        public SettingsOptions Copy() => (SettingsOptions)MemberwiseClone();
        /// <summary>Rejects invalid internal policies instead of silently changing them.</summary>
        public void Validate()
        {
            if (ValidateConfiguration().Count > 0) throw new ArgumentException("Invalid Settings safety or storage policy.");
        }
        /// <summary>The same admission predicates used by Validate, without changing policies, storage or runtime services.</summary>
        /// <returns>The IReadOnlyList&lt;string&gt; result of the operation described above; absence and failures retain this owner&apos;s documented contract.</returns>
        public IReadOnlyList<string> ValidateConfiguration()
        {
            var issues = new List<string>();
            bool Below(double value, double minimum) => value < minimum || double.IsNaN(value) || double.IsInfinity(value);
            if (Below(DisplayConfirmationSeconds, 1)) issues.Add(nameof(DisplayConfirmationSeconds) + ": choose a finite value of at least 1 second.");
            if (Below(AdapterTimeoutSeconds, 1)) issues.Add(nameof(AdapterTimeoutSeconds) + ": choose a finite value of at least 1 second.");
            if (Below(DisplayTransitionSeconds, 0.1)) issues.Add(nameof(DisplayTransitionSeconds) + ": choose a finite value of at least 0.1 second.");
            if (Below(FileQuietSeconds, 0.05)) issues.Add(nameof(FileQuietSeconds) + ": choose a finite value of at least 0.05 second.");
            if (Below(FilePollSeconds, 0.1)) issues.Add(nameof(FilePollSeconds) + ": choose a finite value of at least 0.1 second.");
            if (FileReadAttempts < 1 || FileReadAttempts > 100) issues.Add(nameof(FileReadAttempts) + ": choose from 1 to 100 attempts.");
            if (BackupCount < 1) issues.Add(nameof(BackupCount) + ": retain at least one backup.");
            if (MaximumFileBytes < 1024) issues.Add(nameof(MaximumFileBytes) + ": allow at least 1024 bytes.");
            if (string.IsNullOrWhiteSpace(GameId)) issues.Add(nameof(GameId) + ": enter the stable application identity.");
            return issues.AsReadOnly();
        }
    }
}
