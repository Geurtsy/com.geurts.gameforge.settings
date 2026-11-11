// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    /// <summary>Capture editors that extend the current shared draft rather than replacing it with the live value.</summary>
    internal interface ISettingsDraftCapture
    {
        /// <summary>Captures an inert proposal based on the supplied pending or committed value.</summary>
        Task<ForgeSettingValue> CaptureAsync(ForgeSettingValue current, CancellationToken cancellation);
    }
    public sealed partial class SettingsService : IForgeSettingsCapture
    {
        /// <summary>Checks an owner's capture capability without starting it.</summary>
        /// <param name="settingId">Stable identity of the setting to bind or edit.</param>
        /// <returns>The can capture result described above.</returns>
        public bool CanCapture(string settingId)
        { CheckThread(); return _entries.TryGetValue(settingId, out var entry) && entry.Adapter is IForgeSettingCapture && Availability(entry) == null; }
        /// <summary>Captures a proposal under the operation lifetime and stages only after the owner has released capture resources.</summary>
        /// <param name="settingId">Stable identity of the setting to bind or edit.</param>
        /// <param name="cancellation">Cancellation requested by the operation owner.</param>
        /// <returns>An awaitable result completing after the documented operation.</returns>
        public async Task<string> CaptureAsync(string settingId, CancellationToken cancellation = default)
        {
            CheckMutable(); if (!CanCapture(settingId)) return "Input capture is unavailable for this setting.";
            var entry = _entries[settingId]; var adapter = entry.Adapter; ForgeSettingValue candidate = null;
            IsBusy = true; Notify();
            using (var linked = CancellationTokenSource.CreateLinkedTokenSource(cancellation, _lifetime.Token))
            {
                _operation = linked;
                try
                {
                    candidate = adapter is ISettingsDraftCapture draft
                        ? await draft.CaptureAsync(entry.Pending ?? entry.Committed, linked.Token)
                        : await ((IForgeSettingCapture)adapter).CaptureAsync(linked.Token);
                    linked.Token.ThrowIfCancellationRequested();
                }
                catch (OperationCanceledException) { return "Input capture cancelled."; }
                catch (Exception error) { return error.Message; }
                finally { _operation = null; IsBusy = false; if (!_disposed) Notify(); }
            }
            if (_disposed || entry.Adapter != adapter) return "The input provider stopped during capture.";
            return candidate == null ? "Input capture cancelled or timed out." : Stage(settingId, candidate);
        }
    }
}
