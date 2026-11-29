// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Coherent owner transaction tests never call display APIs.</summary>
    public sealed class SettingsGroupTests
    {
        /// <summary>One grouped request applies every member together and failed readback restores every member.</summary>
        /// <param name="mismatch">Caller-supplied bool input selecting the mismatch for this operation.</param>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [TestCase(false)] [TestCase(true)] public async Task GroupHasOneOperationAndWholeSnapshotRestoration(bool mismatch)
        {
            var group = new Group { Mismatch = mismatch };
            using (var service = new SettingsService())
            {
                service.Register(new SettingsProvider("game.group", new[] { Register("game.group.first", group), Register("game.group.second", group) }));
                service.Stage("game.group.first", ForgeSettingValue.Integer(2)); service.Stage("game.group.second", ForgeSettingValue.Integer(2));
                Assert.That(group.Value, Is.EqualTo(1)); await service.ApplyAsync();
                Assert.That(group.Applications, Is.EqualTo(1)); Assert.That(group.Value, Is.EqualTo(mismatch ? 1 : 2));
                Assert.That(service.HasPending, Is.EqualTo(mismatch)); Assert.That(group.Restorations, Is.EqualTo(mismatch ? 1 : 0));
                Assert.That(service.Snapshot().All(row => row.Effective.AsInteger() == group.Value), Is.True);
            }
        }
        /// <summary>Registers one link in the test group using the shared group-member contract.</summary>
        private static ForgeSettingRegistration Register(string id, Group group)
            => new ForgeSettingRegistration(new ForgeSettingDescriptor(id, "game.group", id, "Coherent test value", ForgeSettingValue.Integer(1), group: "game.transaction"), new Member(group));
        /// <summary>A noncooperative late group is quarantined and restored once before another proposal can apply.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task LateGroupRestoresEveryMemberBeforeUnblocking()
        {
            var group = new Group { Completion = new TaskCompletionSource<bool>() };
            using (var service = new SettingsService(new SettingsOptions { AdapterTimeoutSeconds = 1 }))
            {
                service.Register(new SettingsProvider("game.group", new[] { Register("game.group.first", group), Register("game.group.second", group) }));
                service.Stage("game.group.first", ForgeSettingValue.Integer(2)); await service.ApplyAsync();
                Assert.That(service.HasPending, Is.True); Assert.That(service.Snapshot().All(state => !state.Available), Is.True);
                group.Completion.SetResult(true);
                for (int attempt = 0; attempt < 100 && group.Restorations == 0; attempt++) await Task.Delay(10);
                Assert.That(group.Restorations, Is.EqualTo(1)); Assert.That(group.Value, Is.EqualTo(1));
                Assert.That(service.Snapshot().All(state => state.Committed.AsInteger() == 1), Is.True);
            }
        }

        /// <summary>Withdrawal while a group runs cannot accept its late result or call a stopped owner to restore it.</summary>
        /// <returns>The task completing with the operation&apos;s documented result; cancellation and failures propagate through its supported async contract.</returns>
        [Test] public async Task LostGroupCannotCommitOrInvokeStoppedOwner()
        {
            var group = new Group { Completion = new TaskCompletionSource<bool>() };
            using (var service = new SettingsService())
            {
                var token = service.Register(new SettingsProvider("game.group", new[] { Register("game.group.first", group), Register("game.group.second", group) }));
                service.Stage("game.group.first", ForgeSettingValue.Integer(2)); var apply = service.ApplyAsync();
                token.Dispose(); group.Completion.SetResult(true); await apply;
                Assert.That(group.Restorations, Is.Zero); Assert.That(service.Snapshot().All(state => !state.Available && state.Committed.AsInteger() == 1), Is.True);
            }
        }
        /// <summary>Records staged application and restoration for a linked settings transaction.</summary>
        private sealed class Group : IForgeSettingsGroup
        {
            internal int Value = 1, Applications, Restorations;
            internal bool Mismatch;
            internal TaskCompletionSource<bool> Completion;
            /// <summary>Applies the grouped projection and optionally reproduces a failure after an effect.</summary>
            public async Task ApplyAsync(IReadOnlyDictionary<string, ForgeSettingValue> values, CancellationToken cancellation)
            { Applications++; Assert.That(values.Count, Is.EqualTo(2)); if (Completion != null) await Completion.Task; Value = Mismatch ? 3 : values.Values.First().AsInteger(); }
            /// <summary>Restores the previous group snapshot and records the rollback call.</summary>
            public Task RestoreAsync(IReadOnlyDictionary<string, ForgeSettingValue> values, CancellationToken cancellation)
            { Restorations++; Assert.That(values.Count, Is.EqualTo(2)); Value = values.Values.First().AsInteger(); return Task.CompletedTask; }
        }
        /// <summary>Exposes the grouped test adapter and rejects accidental single-member mutation.</summary>
        private sealed class Member : IForgeSettingAdapter, IForgeSettingGroupMember
        {
            private readonly Group _owner;
            /// <summary>Binds the test member to its owning group state.</summary>
            internal Member(Group group) { _owner = group; }
            public IForgeSettingsGroup Coordinator => _owner;
            public bool CanRestore => true;
            /// <summary>Reports that the fixture member is available for a grouped transaction.</summary>
            public string UnavailableReason(ForgeSettingDescriptor definition) => null;
            /// <summary>Admits the fixture projection without adding an unrelated preflight constraint.</summary>
            public string Preflight(ForgeSettingDescriptor definition, ForgeSettingValue value, IReadOnlyDictionary<string, ForgeSettingValue> projected) => null;
            /// <summary>Allows each timing value used in the group fixture.</summary>
            public bool Supports(FORGE_SETTING_TIMING timing) => true;
            /// <summary>Returns the current integer owned by the test group.</summary>
            public ForgeSettingValue Read() => ForgeSettingValue.Integer(_owner.Value);
            /// <summary>Rejects single-member application because the fixture requires a grouped effect.</summary>
            public Task ApplyAsync(ForgeSettingValue value, CancellationToken cancellation) => throw new InvalidOperationException("Individual operations are forbidden.");
            /// <summary>Rejects single-member restoration because the fixture requires grouped rollback.</summary>
            public Task RestoreAsync(ForgeSettingValue value, CancellationToken cancellation) => throw new InvalidOperationException("Individual restoration is forbidden.");
        }
    }
}
