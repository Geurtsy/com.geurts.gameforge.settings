// IMPORTANT: This script must comply with GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeDocumentation/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Geurts.GameForge.Settings
{
    /// <summary>God-owned developer policies, separate from player option XML and presets.</summary>
    [Serializable]
    public sealed class SettingsOptions
    {
        [BoxGroup("Safety"), MinValue(1), Tooltip("Real-time seconds before unconfirmed display changes revert.")]
        public double DisplayConfirmationSeconds = 15;
        [BoxGroup("Safety"), MinValue(1), Tooltip("Maximum time allowed for an adapter operation before cancellation.")]
        public double AdapterTimeoutSeconds = 10;
        [BoxGroup("Safety"), MinValue(0.1), Tooltip("Real-time transition deadline, distinct from the player's display confirmation countdown.")]
        public double DisplayTransitionSeconds = 5;
        [BoxGroup("Storage"), MinValue(0.05), Tooltip("Quiet interval between equal file fingerprints before presenting an external change.")]
        public double FileQuietSeconds = 0.5;
        [BoxGroup("Storage"), MinValue(0.1), Tooltip("Polling interval when native file notifications fail.")]
        public double FilePollSeconds = 2;
        [BoxGroup("Storage"), MinValue(1), Tooltip("Bounded retries for a partially written or temporarily locked external document.")]
        public int FileReadAttempts = 3;
        [BoxGroup("Storage"), MinValue(1), Tooltip("Validated prior versions retained for each mutable settings file.")]
        public int BackupCount = 3;
        [BoxGroup("Storage"), MinValue(1024), Tooltip("Maximum bytes accepted from one editable XML document.")]
        public int MaximumFileBytes = 8 * 1024 * 1024;
        [BoxGroup("Storage"), Tooltip("Stable application identity used to reject another game's settings.")]
        public string GameId = "geurts.game";
        [BoxGroup("Storage"), Tooltip("Keep Editor Play data separate from distributed player settings.")]
        public bool IsolateEditorData = true;
        /// <summary>Returns a defensive copy for one service lifetime.</summary>
        /// <returns>The copy result described above.</returns>
        public SettingsOptions Copy() => (SettingsOptions)MemberwiseClone();
        /// <summary>Rejects invalid internal policies instead of silently changing them.</summary>
        public void Validate()
        {
            if (DisplayConfirmationSeconds < 1 || double.IsNaN(DisplayConfirmationSeconds) || double.IsInfinity(DisplayConfirmationSeconds)
                || AdapterTimeoutSeconds < 1 || double.IsNaN(AdapterTimeoutSeconds) || double.IsInfinity(AdapterTimeoutSeconds)
                || DisplayTransitionSeconds < 0.1 || double.IsNaN(DisplayTransitionSeconds) || double.IsInfinity(DisplayTransitionSeconds)
                || FileQuietSeconds < 0.05 || double.IsNaN(FileQuietSeconds) || double.IsInfinity(FileQuietSeconds)
                || FilePollSeconds < 0.1 || double.IsNaN(FilePollSeconds) || double.IsInfinity(FilePollSeconds) || FileReadAttempts < 1 || FileReadAttempts > 100
                || BackupCount < 1 || MaximumFileBytes < 1024 || string.IsNullOrWhiteSpace(GameId)) throw new ArgumentException("Invalid Settings safety or storage policy.");
        }
    }
}
