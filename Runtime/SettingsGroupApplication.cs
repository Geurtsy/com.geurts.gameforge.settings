// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;

namespace Geurts.GameForge.Settings
{
    public sealed partial class SettingsService
    {
        /// <summary>Applies the complete proposal through one group coordinator and verifies every member's readback.</summary>
        /// <param name="unit">The entries sharing a coherent coordinator.</param>
        /// <param name="values">The proposed values keyed by entry.</param>
        /// <param name="cancellation">The caller's cancellation token.</param>
        /// <returns>A combined failure and recovery result, or null on success.</returns>
        private async Task<string> ExecuteCoherentGroup(Entry[] unit, Dictionary<Entry, ForgeSettingValue> values, CancellationToken cancellation)
        {
            var owners = unit.ToDictionary(entry => entry, entry => entry.Adapter);
            var captured = unit.ToDictionary(entry => entry, SafeRead);
            var group = ((IForgeSettingGroupMember)unit[0].Adapter).Coordinator;
            if (captured.Any(pair => pair.Value == null) || unit.Any(entry => !entry.Adapter.CanRestore)) return "The coherent group has no verified restoration snapshot.";
            try
            {
                if (unit.Any(entry => !values[entry].Equals(captured[entry])))
                    await BoundGroupOperation(unit, owners, group, values, captured, false, cancellation);
                if (_disposed || unit.Any(entry => entry.Adapter != owners[entry])) throw new InvalidOperationException("Group provider stopped during application; actual owner state is unknown.");
                foreach (var entry in unit)
                { entry.Effective = owners[entry].Read(); if (!values[entry].Equals(entry.Effective)) throw new InvalidOperationException("Group readback differs for " + entry.Definition.Label); }
                return null;
            }
            catch (Exception error)
            {
                string recovery = await RestoreCoherentGroup(unit, captured, owners);
                return error.Message + (recovery == null ? " Previous group restored." : " Group recovery incomplete: " + recovery);
            }
        }
        /// <summary>Restores a linked group through its original coordinator and verifies the captured member values.</summary>
        /// <param name="unit">The group entries to restore.</param>
        /// <param name="captured">The previously observed values.</param>
        /// <param name="owners">The original member adapters, when retained.</param>
        /// <returns>The recovery failure, or null when restoration was verified.</returns>
        private async Task<string> RestoreCoherentGroup(Entry[] unit, Dictionary<Entry, ForgeSettingValue> captured, Dictionary<Entry, IForgeSettingAdapter> owners)
        {
            owners = owners ?? unit.ToDictionary(entry => entry, entry => entry.Adapter);
            try
            {
                if (_disposed || unit.Any(entry => entry.Adapter != owners[entry] || !owners[entry].CanRestore)) throw new InvalidOperationException("Group provider is no longer available for restoration.");
                if (unit.Any(entry => entry.OperationUncertain)) throw new InvalidOperationException("An unfinished group operation prevents safe restoration.");
                var group = (owners[unit[0]] as IForgeSettingGroupMember)?.Coordinator ?? throw new InvalidOperationException("Group owner unavailable.");
                await BoundGroupOperation(unit, owners, group, captured, captured, true, CancellationToken.None);
                foreach (var entry in unit) { entry.Effective = owners[entry].Read(); if (!captured[entry].Equals(entry.Effective)) throw new InvalidOperationException("Group restoration readback differs."); }
                return null;
            }
            catch (Exception error)
            { foreach (var entry in unit) entry.Effective = entry.OperationUncertain ? null : SafeRead(entry); return error.Message; }
        }
        /// <summary>Runs a group transition under a deadline and blocks its members while a timed-out owner remains active.</summary>
        /// <param name="unit">The entries controlled by the group.</param>
        /// <param name="owners">The exact participating member adapters.</param>
        /// <param name="group">The group coordinator.</param>
        /// <param name="values">The proposed values for the transition.</param>
        /// <param name="captured">The previous group values used for recovery.</param>
        /// <param name="restoring">Whether this operation restores an earlier state.</param>
        /// <param name="cancellation">The caller's cancellation token.</param>
        private async Task BoundGroupOperation(Entry[] unit, Dictionary<Entry, IForgeSettingAdapter> owners, IForgeSettingsGroup group,
            Dictionary<Entry, ForgeSettingValue> values, Dictionary<Entry, ForgeSettingValue> captured, bool restoring, CancellationToken cancellation)
        {
            using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellation))
            {
                var proposal = values.ToDictionary(pair => pair.Key.Definition.Id, pair => pair.Value, StringComparer.Ordinal);
                Task operation = restoring ? group.RestoreAsync(proposal, timeout.Token) : group.ApplyAsync(proposal, timeout.Token);
                if (await Task.WhenAny(operation, Task.Delay(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds), cancellation)) != operation)
                {
                    timeout.Cancel(); foreach (var entry in unit) { entry.OperationUncertain = true; entry.Effective = null; }
                    ObserveLateGroup(unit, owners, group, operation, captured, restoring);
                    throw new TimeoutException("Group operation exceeded its deadline; every member remains blocked until restoration is verified.");
                }
                await operation; cancellation.ThrowIfCancellationRequested();
            }
        }
        /// <summary>Waits for a timed-out group operation to finish before attempting or verifying recovery.</summary>
        /// <param name="unit">The entries affected by the unresolved operation.</param>
        /// <param name="owners">The adapters that owned the original operation.</param>
        /// <param name="group">The group coordinator.</param>
        /// <param name="operation">The unresolved owner task.</param>
        /// <param name="captured">The expected restored values.</param>
        /// <param name="restoring">Whether the outstanding operation is already restoration.</param>
        private async void ObserveLateGroup(Entry[] unit, Dictionary<Entry, IForgeSettingAdapter> owners, IForgeSettingsGroup group, Task operation,
            Dictionary<Entry, ForgeSettingValue> captured, bool restoring)
        {
            try
            {
                try { await operation; } catch { }
                if (_disposed || unit.Any(entry => entry.Adapter != owners[entry] || !owners[entry].CanRestore)) return;
                if (!restoring)
                {
                    using (var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds)))
                    {
                        var restore = group.RestoreAsync(captured.ToDictionary(pair => pair.Key.Definition.Id, pair => pair.Value), timeout.Token);
                        if (await Task.WhenAny(restore, Task.Delay(TimeSpan.FromSeconds(_options.AdapterTimeoutSeconds))) != restore)
                        { ObserveLateGroup(unit, owners, group, restore, captured, true); return; }
                        await restore;
                    }
                }
                if (_disposed) return;
                bool restored = unit.All(entry => captured[entry].Equals(owners[entry].Read()));
                foreach (var entry in unit)
                {
                    if (entry.Adapter != owners[entry]) continue;
                    entry.OperationUncertain = !restored; entry.Effective = SafeRead(entry);
                    entry.Message = restored ? "Late group operation ended and previous values were restored. Proposal remains pending." : "Late group restoration differs; safe start may be required.";
                }
                Notify();
            }
            catch (Exception error) { if (!_disposed) { foreach (var entry in unit) entry.Message = "Late group recovery failed: " + error.Message; Notify(); } }
        }
    }
}
