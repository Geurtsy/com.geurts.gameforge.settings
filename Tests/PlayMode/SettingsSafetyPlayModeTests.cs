// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Collections;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Geurts.GameForge.Settings.Tests
{
    /// <summary>Runtime-frame tests for safety mechanisms; fake display effects are explicitly distinct from monitor tests.</summary>
    public sealed class SettingsSafetyPlayModeTests
    {
        /// <summary>The coordinator's real-time deadline restores an unconfirmed candidate while game time is stopped.</summary>
        /// <returns>The yielded validation routine; enumerate it to perform and observe the isolated workflow.</returns>
        [UnityTest] public IEnumerator ConfirmationTimeoutRestoresAtTimeScaleZero()
        {
            float previous = Time.timeScale; int actual = 1;
            using (var service = new SettingsService(new SettingsOptions { DisplayConfirmationSeconds = 1 }))
            {
                try
                {
                    Time.timeScale = 0;
                    var descriptor = new ForgeSettingDescriptor("game.test.display", "game.test", "Fake display", "Real-frame consent test with no monitor effect", ForgeSettingValue.Integer(1), displayRisky: true);
                    service.Register(new SettingsProvider("game.test", new[] { new ForgeSettingRegistration(descriptor, new SettingsValueAdapter(() => ForgeSettingValue.Integer(actual), value => actual = value.AsInteger())) }));
                    service.AttachPresenter(new SilentPresenter()); service.Stage(descriptor.Id, ForgeSettingValue.Integer(2));
                    var clock = Stopwatch.StartNew(); Task<ForgeSettingsResult> operation = service.ApplyAsync();
                    while (!operation.IsCompleted && clock.Elapsed.TotalSeconds < 5) yield return null;
                    Assert.That(operation.IsCompleted, Is.True, "A paused game must not stop the safety deadline.");
                    Assert.That(operation.IsFaulted, Is.False); Assert.That(actual, Is.EqualTo(1)); Assert.That(service.HasPending, Is.True);
                }
                finally { Time.timeScale = previous; }
            }
        }
        /// <summary>Supplies a controlled presenter for Play Mode settings safety checks.</summary>
        private sealed class SilentPresenter : IForgeSettingsPresenter
        {
            public bool Ready => true;
            /// <summary>Provides the fixture's explicit presenter response without requiring input.</summary>
            public Task<FORGE_SETTINGS_CHOICE> PresentAsync(ForgeSettingsRequest request, CancellationToken cancellation)
            { var answer = new TaskCompletionSource<FORGE_SETTINGS_CHOICE>(); cancellation.Register(() => answer.TrySetCanceled()); return answer.Task; }
        }
    }
}
