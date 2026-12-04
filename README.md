# Geurts Game Forge Settings System

Settings reuses snapshot ordering and checks provider availability once per row. See [snapshot Help](Documentation~/StorageAndApi.md#help-settings-snapshots) and [release evidence](Documentation~/AIUsabilityValidation.json).

**0.9.1:** Player-added alternate keys, complete collision-pair validation and typed menu catalogue selection. Twelve focused Settings checks pass, with zero default-policy compiler diagnostics across the 80-assembly fixture shared with UI Foundations 0.14.0. See [the 0.9.1 evidence and dependency-profile limits](Documentation~/History/AIUsabilityValidation-0.9.1.json). Consumer updates remain explicit.

See [release capabilities and supported AI usage](Documentation~/AIUsability.md) for operation inputs and [this release validation](Documentation~/AIUsabilityValidation.json) for tested scope. Older fixture counts below are historical evidence and do not certify this release.

An explicit existing-provider review scans the authored Settings definitions at most once and retains the first exact match for each identity during that review. Missing definitions remain visible. See the [0.9.3 evidence](Documentation~/History/AIUsabilityValidation-0.9.3.json) for the earlier runtime snapshot measurements.

This release requires **God 0.49.0**. Optional peer integrations retain their existing boundaries.

**Version:** 0.9.12 preview · **Package:** com.geurts.gameforge.settings · **Unity:** 6000.6.3f1

## Implemented scope

This implementation provides authored definitions, optional effect providers, shared pending/committed/effective/persisted state, explicit Apply/Cancel, rule validation, independent partial success, linked restoration, deferred activation, bounded XML storage, custom presets, recovery and external merge. UI Foundations 0.12.0 supplies optional Auto Settings Menu controls, reviewed menu wiring and isolated previews through neutral God contracts.

**This release provides the implemented Settings System.** The generic framework, authoring workflow, optional UI integration and conditional adapters are implemented. Consult [progress and evidence](Documentation~/ImplementationPlan/11_ProgressAndEvidence.md), [all 178 catalogue dispositions](Documentation~/ImplementationPlan/CatalogueCoverage.md) and [all 116 acceptance mappings](Documentation~/ImplementationPlan/AcceptanceEvidence.md) for the exact tested scope. All checks stay in the background. Native display, physical-input and audible acceptance remain unverified. Audio 0.3.0 supplies optional native mixer adapters; game-specific algorithms remain with their owners.

## Install and update

This release requires the accompanying **God 0.49.0** neutral contracts and **Unity Input System 1.20.0**. Import licensed **Odin Inspector** and **Quantum Console** separately through their supported distributions. No vendor assets are redistributed. God is the only required Geurts brick. UI, Audio and Diagnostics remain optional; the URP integration assembly is conditional on URP 17 or later.

Open **Tools > Geurts Game Forge > Game Forge God**, refresh the catalogue and install this brick. To update an installed copy, check for updates and use God's explicit Update action. A catalogue refresh alone does not update installed packages. Install only the verified immutable Git source. Source checkouts are authoring workspaces; push a candidate to Git and pin that commit in an isolated validation project while the consumer keeps its previous published version. Private repository access requires an authenticated Git client.

For bulk native settings, use **Your Settings > Automatic Unity settings setup > Find Unity targets > Review Automatic Setup > Create and Connect All**. It creates the supported definitions, Resources catalogue and Unity provider connections together. Save the affected scene, then hook your UI. Missing authored owners and hardware limitations are shown explicitly. See [automatic setup](Documentation~/Authoring.md#automatic-unity-setup).

Open **Tools > Geurts Game Forge > Settings System** or its entry in God's **Installed Brick Menus**. Use **Your Settings**, **Connections**, and **Auto Settings Menu**:

**Create Setting → choose type/default → Connect Target and consumers → Create and Connect → configure Auto Settings Menu → preview → Connect to My Menu → check in the game.**

The panel and public APIs share reviewed setup, Undo, duplicate prevention, conflict checks and explicit saving. Supported serialized fields need no adapter script. ScriptableObject changes use one owned runtime copy wired to selected consumers; authored source assets remain unchanged. Preview uses isolated values and the real renderer. Auto Settings Menu additionally requires optional UI Foundations 0.11.0; native layout/input acceptance remains unverified. Read the [short guide and support boundary](Documentation~/Authoring.md#quick-start).

Collapsed sections and inactive tabs show cached source findings and severity icons. Tab switches and tree rebuilds retain the actual draft controls and preview width. Setup review/save/cancel and menu save results stay outside the main scrolling form. Provider factories run only through explicit provider inspection or setup review; metadata checks cannot authorize Commit. New default assets use DATA_Settings names and new dedicated runtime/connection objects use CTRL_Settings names. Existing assets, explicit paths, GUIDs and saved keys are preserved.

## Source and extension points

- Runtime/SettingsBrick.cs publishes neutral service, provider registry, preset, recovery and capture capabilities. In Play, it owns the runtime host and isolated storage lifecycle. Resources catalogues select engine definitions; optional providers can connect before or after startup without a catalogue.
- Editor/SettingsWindow.cs is the primary UI Toolkit menu, registered with BrickEditorMenu and styled by God's shared ForgeEditorTheme.
- Tests/Editor verifies transactions, failure retention, recovery, guarded storage, merges, input runtime clones, cancellation and package/lifecycle boundaries.
- The supported build-time linker input was introduced in God 0.33.1 for discovered brick types; a package-local link.xml alone is not sufficient for stripped builds.

Read the consuming project's exact active Geurts documentation entry and manifest before extending this package. Developer policies remain in God's per-brick store. Player option XML lives under `Application.persistentDataPath/GeurtsGameForge/GameSettings`; Editor Play defaults to the project's `Library/GeurtsGameForge/SettingsPlayData`. Settings does not take over UI Appearance, Diagnostics preferences or game design documentation.

## Integration
Player controls support additional independent bindings with no preset slot count. UI Foundations 0.14.0 supplies Add Binding, Remove Binding and stacked editable conflict popups. Apply validates the complete draft before activating it. See [mapping setup, API and limits](Documentation~/StorageAndApi.md#help-player-control-mapping).


`SettingsProvider` pairs immutable `ForgeSettingDescriptor` values with real `IForgeSettingAdapter` implementations. Register through God-owned `IForgeSettingsProviderRegistry`; the returned token withdraws only that owner. `ForgeSettingsProviderConnection` handles either God capability startup order. Registration and UI hydration do not execute adapters. Invoke initialization and explicit scene/new-run boundaries from the owning lifecycle; do not infer a new run from an arbitrary scene event.

`SettingsValueAdapter` connects readable game-owned properties to Apply. The imported **Enemy Aggression demonstration** moves only its separate demonstration object. It neither selects nor changes the game's NPC rules. A new property using this adapter needs no Settings-core change.

With UI Foundations 0.11.0, use **Auto Settings Menu > Connect to My Menu** to review and author the real connection. The advanced `UiSettingsConnection` API remains available. The generated screen uses the host's existing Appearance service and navigation. For manual Inspector authoring, select a **Setting** control and assign its definition reference or stable ID; connect Apply/Cancel to `ApplyChanges`/`CancelChanges`. Wire `RequestQuit` when the game wants quitting to resolve pending Settings edits. Programmatic views can insert and own `UiSettingsBinding.Root`. Required custom structured renderers are explicit `UiSettingsRenderer` assets in Resources. Native visual and physical input acceptance remains unverified.

`SettingsInputConnection` and `SettingsProviderHost` provide Inspector wiring for an explicit PlayerInput, source action asset and gameplay maps. The underlying `SettingsInputProvider` creates a private clone, which the connection adopts only on accepted activation/application. Rebinding captures on another working clone, stages stable action/binding identities, validates complete modifier chords and declared simultaneous contexts, and uses God's shared input-suspension leases. It does not replace an existing EventSystem or select a pause policy. Real gamepad capture/navigation remains unverified.

`SettingsUniversalProvider` is an optional URP owner for explicitly selected definitions with supported `universal.*` adapter keys. It checks the active pipeline and renderer, creates its pipeline clone only on Apply, and restores only its own assignment on disposal. No authored pipeline or renderer data is edited. This is configuration readback, not proof of every rendered effect or camera override.

Current XML and custom presets use schema 1 with UTF-8, invariant scalar values, bounded parsing and no executable type names. Default is protected. Selecting a preset or recovery source stages a proposal; Apply performs effects and saves accepted results. External overlap choices are revision-bound. A writer lease prevents concurrent game writers, and known external byte changes block replacement. Original recovery bytes are retained outside normal backup rotation.

Adapters must finish cancellation before returning and provide truthful readback/restoration. A noncooperative operation is bounded and quarantined; the core never commits its late candidate. A late completion attempts restoration before unblocking. Provider shutdown or an unrecoverable owner can still require a restart, which remains visible in status.

## Validation

See the current [authoring and lifecycle acceptance record](Documentation~/AuthoringValidation.md), its [exact evidence](Documentation~/AuthoringValidationEvidence.json) and [historical validation](Documentation~/Validation.md) for tested sources and remaining rendered/physical limits. Independently publish each new version with matching package.json, runtime version and changelog, then pin its published immutable commit in the authoritative catalogue.

Use [Authoring](Documentation~/Authoring.md) for the Editor-only setup workflow and [Storage and API](Documentation~/StorageAndApi.md) for schema, state and recovery contracts. The copied input specification remains unchanged; implementation evidence lives beside it.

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

Use [practical game integration](Documentation~/GameIntegration.md) for setup, use, failure handling and cleanup.
