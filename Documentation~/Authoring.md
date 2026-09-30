# Authoring and integration — 0.4.0

## Quick start

Open **Tools → Geurts Game Forge → Settings System**.

1. **Create a setting.** Select **Add setting**, choose **Frame rate limit** or **Run while unfocused**, edit its name and starting value, then select **Save setting**. Each starter already has a saved key. For further copies, use **Advanced definition** to choose a unique key.
2. **Include it in your game.** Select the saved setting and choose **Create runtime list**. It is saved in the correct Resources folder. To include more settings, edit that list under **Advanced tools** rather than creating overlapping lists.
3. **Test it.** Select **Check setup**. In Play Mode, open your Settings menu, change a value and press **Apply**. Confirm the effect. Make another edit and press **Cancel** to check that it is discarded.

Need a player menu? If UI Foundations is installed, add **UiSettingsConnection** to the object with your **UserInterfaceHost**, then connect your Settings button to its **Open Settings** action. Custom game settings also need their own effect provider. The two starters already use built-in effects.

Green ticks reflect the selected asset and its current runtime-list reference. **Check setup** validates configuration; it does not certify gameplay testing. Opening the window and preparing/changing a draft create no assets or effects. **Save setting** and **Create runtime list** create new assets with Undo support, preserving existing assets and creating only missing authoring parents. The complete Odin configuration remains under **Advanced definition**.

Player values live in XML. Definitions, categories, groups and catalogues are project-owned assets. Runtime interaction never saves source assets.

## Create a gameplay setting with existing code

1. Open Tools > Geurts Game Forge > Settings System. Select Add setting and expand Advanced definition. For a custom setting, use a unique saved key such as `game.enemy.enemy_aggression`, owner `game.enemy`, Float, Default `1`, range `0`–`3`, adapter `game.appliedValue`. The current God contract requires an owner-qualified key; retain that protocol prefix and use lowercase underscore-separated words for its authored suffix. Choose `slider` as the UI hint if wanted. Save setting creates a new asset under `Assets/_Project/Settings`.
2. Create a catalogue in an explicit Resources folder and reference the definition. Add existing rules, a reusable category and a linked group only when its real owner supports coherent restoration. Generic gameplay receivers deliberately reject linked and display-risky promises.
3. On a dedicated game-owned object, add `SettingsAppliedValue`, assign the definition, and add `SettingsProviderHost` with that receiver in Sources. The host combines same-owner sources. A catalogue may explicitly reference a dedicated provider prefab, or a scene may own its host. Opening an Editor window never creates either.
4. Existing gameplay behavior reads `IsActivated` and the typed `Number`, `Integer`, `Boolean`, `Text` or `Value` property. The imported Enemy Aggression sample demonstrates this exact receiver pattern. A new gameplay algorithm still belongs to the game; configuration storage does not generate AI.
5. Add `UiSettingsConnection` beside an existing UI Foundations host. Use a `UiActionListener` to connect a selected menu action to `OpenSettings`. For manual placement, select control kind **Setting** in an existing Screen asset and assign the definition to Setting Reference, or supply its stable ID. Connect manual Apply/Cancel actions to `ApplyChanges`/`CancelChanges` on the same connection. Do not add a second direct gameplay listener to a Settings row.
6. Check all settings under Advanced tools. In Play, stage a value, verify the receiver is unchanged, Apply, verify the receiver, then stage another value and Cancel. Reset stages a Default-following marker. Reload using the same isolated data directory to verify persistence.

The initial receiver stays unactivated until Settings initializes. Late receivers obtain accepted values through the next explicit provider activation tick. Reconnecting a provider preserves the accepted desired value. The model reports active and desired values independently.

Connect an explicit Quit action to `UiSettingsConnection.RequestQuit` to reuse Apply/Discard/Keep Editing. Other game quit routes remain owned by the game. The generated menu provides category filtering; manual Setting rows use the same proposal and validation state.

## Central authoring tools

The primary window searches IDs, labels, categories and search terms. It prepares duplicates with fresh IDs, renames labels without changing identity, moves categories with Undo, exposes category/rule/group/catalogue inspectors, previews Default and generated-menu metadata, inspects asset references, and reports live state. Remove is refused while asset references remain and otherwise requires explicit confirmation. String IDs and custom code references need owner review.

Baseline adoption is a two-step operation under **More setting actions**: **Review engine value as starting value**, then **Adopt reviewed value as Default**. It uses Undo and a targeted asset save. External owners supply their own explicit baseline capture; registration never captures defaults.

During Play, importing a changed definition refreshes compatible presentation/default metadata. A changed followed Default stages a proposal for explicit Apply. An explicit player override stays an override, including when it equals the old Default. Owner/type/version/group/timing changes require a provider restart or migration. Refresh never applies an effect or saves player data automatically.

The rule builder supports typed Requires, Incompatible With and dependent numeric bounds, plus up to sixteen additional ALL/ANY conditions. One validator is used for current/default data, presets, external edits and Apply. It reports every participant and never edits another choice to satisfy a rule.

## Explicit owners

- `SettingsSceneConnection`: explicit Camera and Terrain references, with `camera.*`/`terrain.*` keys.
- `SettingsUniversalConnection`: active URP asset or an explicit Volume and URP camera. It creates private runtime clones only on actual changes.
- `SettingsCameraConnection`: explicit URP camera AA and temporal settings. Unsupported rendering paths remain unavailable.
- `SettingsInputConnection`: explicit PlayerInput, action source and gameplay maps. Registration is inert; accepted application adopts a private clone. Keep UI/emergency maps out of rebindable gameplay maps. `UiSettingsEmergencyInput` optionally supplies F10 independently of those maps; gamepad Start is separately opt-in.
- `SettingsActivationConnection`: hook `SceneTransitionSucceeded` and `NewRunSucceeded` to the actual game lifecycle's successful completion. A generic scene-loaded event is not assumed to start a run.

Dispose registrations before their underlying provider. One failed owner cleanup must not prevent other owners releasing. Another owner's replacement camera, pipeline or input assignment must not be overwritten on shutdown.

Declare simultaneous input maps explicitly when they can overlap; conflicts remain enforced while gameplay maps are suspended. Modifier bindings compare whole chords rather than rejecting a shared modifier by itself. Unsupported dynamic processor/interaction changes require a code-owned typed adapter.

## Display fields

For independent display controls, author `display.mode` (Choice: `Windowed`, `FullScreenWindow`, `ExclusiveFullScreen`), either `display.resolution` or `display.windowSize` (DisplaySize text `width;height`), and `display.refreshRate` (RefreshRate text `numerator;denominator`). Optionally add `display.monitor` with unambiguous platform-reported display names as choices. All members need one owner, one linked group, risky After Apply timing and valid defaults. Nonexclusive modes require refresh `0;1` for desktop timing. The same size field represents the output client dimensions; do not create competing size aliases in one group.

Settings performs one coherent transition and reads every field before asking Keep/Revert. An unresponsive native operation quarantines the complete group until its late completion and restoration can be checked. HDR output uses separate `display.highDynamicRange` risky Boolean metadata and actual HDR availability/readback. Unsupported or ambiguous monitor identity is rejected rather than remapped by enumeration index.

## Recovery and operational commands

Use `--geurts-settings-safe-start` for temporary conservative display and authored input bindings. Saved desired values and preset bytes remain intact until explicit acceptance. This managed flag cannot repair failures before Unity creates its graphics device or initializes Settings.

Review File Changes is available even if notifications fail. External merges remain staged; overlapping values require explicit choices. Current-file recovery offers validated backup, reset and repaired-file retry. Preset recovery targets one selected preset and preserves its damaged bytes separately. Neither preset recovery nor import applies settings.

Quantum Console developer commands are `GeurtsSettings.Inspect`, `GeurtsSettings.Validate` and `GeurtsSettings.Health`. They are bounded/read-only and work without the optional Diagnostics brick. Validation and health failures use the registered Settings developer topic through God.

## Verification boundary

Desktop-driven visual, physical input, multi-monitor and HDR checks were explicitly waived for this implementation run. Their behavior is implemented but not certified by simulated tests. The independent Audio development source still needs verified mixer readback, restoration and single-writer integration; see SoundIntegration.md. No current game project, authored menu or real player preferences are adopted or migrated automatically.
