# Practical game integration

Select the latest compatible released package and its exact immutable Git source from the [current Commandments catalogue](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsBrickCatalogue.json). Install through God or Unity Package Manager, then verify resolved package versions and compilation. Catalogue refresh alone does not install packages. Dependency versions below are minimum requirements, not current installation recommendations.

## Author settings or extend a game target

1. Enable Settings and configure its no-code assets, menu presentation and supported built-in providers through [Settings authoring](Authoring.md#quick-start). Complete bootstrap startup and [storage readiness](StorageAndApi.md#files-and-defaults). Audio is an optional provider; see [sound integration](SoundIntegration.md) for the built-in default.
2. Use the existing service for game extensions. GameEffectSetting registers a concrete custom visual-effect intensity with target read/apply/restore callbacks. Construct once per live target; default construction only registers metadata, while Settings controls initialization and retained-value application. New custom IDs use lower_snake_case segments in the required owner-qualified schema.
3. Stage a value from zero to one, inspect the returned rejection string and let the user review the draft. Stage changes no target. Cancel discards the whole Settings draft through the owner. Only call ApplyReviewedDraftAsync after the user confirms that draft: Apply commits all pending settings, including other providers' proposals.
4. Inspect Saved, Error, Conflicts, per-setting Outcomes and Snapshot effective/persisted values. Display errors independently of optional logging. Dispose the registration when the target disappears; saved values remain owned by Settings. Recreate the target provider on its next lifecycle.

Scene Settings provider hosts and target connections follow God 0.49.0 registry notifications. On shutdown they release borrowed registrations and restore owned scene references. On startup they reconnect and use the existing activation boundary. Disabling a scene component releases its registry subscriptions. The Settings runtime host uses a 250 ms unscaled observation interval after startup. It handles late provider activation and external-file review while enabled, and releases the timer on disable or shutdown.

The code recipe is the supported special case for a game-specific effect, not a replacement Settings framework. The test uses real file storage in a disposable directory to exercise Stage/Cancel, explicit Apply, provider withdrawal and reload into a fresh service. It does not test actual display-device confirmation or platform persistence permissions. Existing game services and user save directories are never used by that fixture.

## Checked source and fixture

This standalone example is outside normal package import. For a deliberate custom extension, adapt the source into the game's existing Scripts location, with the owning package assembly reference. For Editor-only workflows use its Editor subfolder. Create only missing folder-template paths; reuse existing ones and keep foreseeable absolute/generated paths below 260 characters. No example installs optional peers, rewrites scenes or invents game policy. Test source belongs only in a disposable test assembly, never in shipped game code.

<!-- GEURTS-EXAMPLE: Tools~/Examples/GameIntegrationRecipe.cs -->
```csharp
// IMPORTANT: This script must comply with GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsTechnicalTechnique.md and folder placement rules in GeurtsGameForgeCommandments/GeurtsTechniques/GeurtsFolderStructureTechnique.md.
using System;
using System.Threading;
using System.Threading.Tasks;
using Geurts.GameForge.God;
using Geurts.GameForge.Settings;
namespace Geurts.GameForge.Examples
{
    /// <summary>Registers a game-owned effect setting whose application remains an explicit global Settings transaction.</summary>
    public sealed class GameEffectSetting : IDisposable
    {
        public const string Id = "game.example.effect_intensity";
        private readonly SettingsService _service;
        private IDisposable _registration;
        /// <summary>Registers callbacks to the real game target; construction alone does not apply or save a proposal.</summary>
        /// <param name="service">Existing ready Settings service, owned by the bootstrap.</param>
        /// <param name="read">Reads the game target's effective intensity.</param>
        /// <param name="apply">Applies and restores intensity to the same game target.</param>
        public GameEffectSetting(SettingsService service, Func<float> read, Action<float> apply)
        {
            this._service = service ?? throw new ArgumentNullException(nameof(service));
            if (read == null || apply == null) throw new ArgumentNullException("Assign target read and apply callbacks.");
            var definition = new ForgeSettingDescriptor(Id, "game.example", "Effect intensity", "Controls the game's visual effect intensity.",
                ForgeSettingValue.Float(1), minimum: 0, maximum: 1);
            var adapter = new SettingsValueAdapter(() => ForgeSettingValue.Float(read()), value => apply((float)value.AsNumber()));
            _registration = service.Register(new SettingsProvider("game.example", new[] { new ForgeSettingRegistration(definition, adapter) }));
        }
        /// <summary>Stages one value without changing the target, ready for a user-confirmed Apply or Cancel.</summary>
        /// <param name="intensity">Value from zero to one.</param>
        /// <returns>Null when staged; otherwise an actionable rejection.</returns>
        public string Stage(float intensity)
        {
            if (_registration == null) return "This game target is no longer registered.";
            return _service.Stage(Id, ForgeSettingValue.Float(intensity));
        }
        /// <summary>Commits the user's reviewed Settings draft, which may include other settings; never call automatically.</summary>
        /// <param name="cancellation">Cancels the Settings transaction through its supported owner.</param>
        /// <returns>The actual persistence, conflict and per-setting outcomes.</returns>
        public Task<ForgeSettingsResult> ApplyReviewedDraftAsync(CancellationToken cancellation = default) => _service.ApplyAsync(cancellation);
        /// <summary>Withdraws only this provider; saved user values remain owned by Settings.</summary>
        public void Dispose() { var owned = _registration; _registration = null; owned?.Dispose(); }
    }
}
```

### Reproduce the recipe test (maintainers)

Complete the [account-free Steamworks.NET prerequisite](https://github.com/Geurtsy/GeurtsGameForge_Commandments/blob/main/GeurtsTechniques/GeurtsSteamIntegrationTechnique.md#package-prerequisite-and-installation) as part of fixture project setup; native Steam remains off.

Use a disposable Unity 6000.6.3f1 project with God, this package's exact catalogue Git pin, licensed Odin Inspector/Quantum Console and Test Framework 1.8.0. Add `com.geurts.gameforge.settings` to the disposable manifest's `testables`. In an existing test folder under `Assets/_Project/Scripts/Testing/EditMode/`, import exactly [the recipe source](../Tools~/Examples/GameIntegrationRecipe.cs) and [its test](../Tools~/Examples/GameIntegrationRecipeTests.cs); create `Recipe.asmref` containing `{"reference":"Geurts.GameForge.Settings.Editor.Tests"}`. This targets the owner's Editor test assembly, with its actual references and player exclusion. Never overwrite existing scripts or import into a shipped assembly.

Run the installed `Unity.exe` with `-batchmode -nographics -disable-audio -projectPath <ShortFixtureRoot> -runTests -testPlatform EditMode -testFilter Geurts.GameForge.Examples.Tests.SettingsIntegrationRecipeTests.ReviewedSettingPersistsWithoutImplicitApplication -testResults <ShortFixtureRoot>/recipe-results.xml -logFile <ShortFixtureRoot>/recipe.log`. Omit `-quit`; require completed exit code 0 and the named non-skipped passing XML case. This recipe needs no separately authored scenes or project marker. Keep logs/temporary storage under the task's short root. Release Git pins, test results and limits are in [AIUsabilityValidation.json](AIUsabilityValidation.json).


<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.settings",
  "packageVersion": "0.9.12",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.inputsystem": "1.20.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
