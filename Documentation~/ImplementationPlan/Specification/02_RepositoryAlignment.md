# Repository Alignment and Preflight

## Research snapshot

The following are source-research facts, not a claim about the user's currently open Unity project. The documentation snapshot is one coherent commit: `877827e5099437264ba792ba827140cd50204324`, package version **0.24.1**. Read the actual active local snapshot again at implementation time. [S01-S04](13_SourcesAndProvenance.md)

| Surface | Observed baseline | Consequence |
|---|---|---|
| Authoritative documentation | `Geurtsy/GeurtsGameForge_Documentation`, 0.24.1 | Entry is `AI_READ_FIRST.md`, then manifest-selected techniques. |
| God | 0.15.0, commit `427bec2159a171cf811fa12792b7275f44f04b79` | Only required Geurts brick; owns shared lifecycle, capabilities, JSON configuration, logging contracts and Editor theme. |
| Settings | 0.1.0, commit `49e2dd0b66abfab63d20ca2b2c74cf049b0b76d6` | Existing standalone starter, menu and lifecycle. Extend it; runtime settings functionality is not yet implemented. |
| UI Foundations | 0.7.0, commit `8721309eb5c305ab55bc0ec8f9eebd504294fbe9` | Existing ordered controls, drafts, values, listeners, navigation and dialogs. Native input/visual acceptance remains pending. |
| Sound / Audio | Catalogue ID `com.geurts.gameforge.audio`, 0.1.0, commit `ed18bdcab73d37bf30d2e64ead56bf3679bc4c69` | Informational starter, not a verified audio engine. Use the existing identity; do not invent `com.geurts.gameforge.sound`. |
| Diagnostics | 0.6.1, commit `833e19c009da54632cf64157ba3469f6488b1635` | Optional diagnostics provider. Do not require it merely for Settings to run. |
| Scene Loading | 0.1.4, commit `5da198a2202c0138b2af9d202adbd57468ce7981` | Optional readiness/transition cooperation; no mandatory scene-brick dependency. |
| Main Forge repository | Integration project and historical evidence | Do not recreate standalone packages inside this repository by assuming an old monorepo layout. |

The umbrella README contains older package descriptions, whereas the observed catalogue lists released starters. The catalogue and package sources distinguish release availability from implemented functionality. Do not derive feature readiness from `released: true` or a Running lifecycle badge alone. [S04-S08](13_SourcesAndProvenance.md)

## Existing Settings files to preserve and extend

`Runtime/SettingsBrick.cs` already defines `SettingsBrick : IBrick`, package identity, version, `Start(BrickContext)` and `Stop()`. `Editor/SettingsWindow.cs` is the primary UI Toolkit menu. Existing starter tests cover metadata, lifecycle/discovery and read-only opening. `Runtime/link.xml` preserves the discovered brick. Keep their identities and compatible behaviour unless a deliberate versioned change is necessary. [S05](13_SourcesAndProvenance.md)

The standalone package lives at its repository root, even though Unity exposes it as `Packages/com.geurts.gameforge.settings/`. Keep one source of truth. Do not edit the generated `Library/PackageCache` or create a second embedded implementation.

## Current guidance, not legacy assumptions

The uploaded `GeurtsTechnicalGuidelines.md` 0.3.0 and Brick001 documents provide historical context. They are not the current generic authority when the manifest selects the newer technique set. The active sources use `GeurtsTechnicalTechnique.md` 0.12.12 and `GeurtsAIAgentSetupTechnique.md` 2.0.2. In particular, do not copy the old technical priority ordering, old logging facade or old agent-path conventions into new code. Use the manifest-selected subject owner rather than restating a competing priority list. [S02-S03, S09](13_SourcesAndProvenance.md)

Target Unity **6000.3** and the selected Windows project/editor patch. The umbrella README mentions an integration fixture on **6000.3.24f1**, but this is not proof of the user's local editor version or the latest patch. Do not upgrade the editor, input package or rendering pipeline silently. Record actual resolved versions. [S03, S08](13_SourcesAndProvenance.md)

## Required dependency and lifecycle boundaries

God remains the only required **Geurts brick**. Licensed Odin Inspector and Quantum Console are mandatory external prerequisites, not bundled assets or invented registry packages. Normal Unity modules and verified compatible Unity package dependencies may be required where used. Peer bricks remain optional. Shared neutral cooperation contracts belong to God; concrete two-package adapters belong in separate integration packages where necessary. [S03-S04](13_SourcesAndProvenance.md)

Use the actual God lifecycle and capability APIs, including the documented `Provide<T>`, `TryGet<T>`, `Subscribe<T>`, `Publish<T>` and `Own(IDisposable)` surfaces. Inspect their precise signatures and notification semantics before writing implementation. Do not assume that `Subscribe<T>` automatically means a service-availability callback. [S04](13_SourcesAndProvenance.md)

## Three data boundaries

| Data | Owner/location | Rule |
|---|---|---|
| Brick/developer configuration | God JSON, `ProjectSettings/GeurtsGameForge/<package-id>.json` | Keep existing enable/disable/build export/removal semantics. |
| Authored definitions/defaults | Project-owned Settings ScriptableObjects | Edit through Unity/Odin; no runtime preference writes into source assets. |
| Player game options and presets | Settings XML below `Application.persistentDataPath/GeurtsGameForge/GameSettings/` | Device-local feature-specific data required by this user; not generic package lifecycle data. |

The generic Brick Contract excludes migration/backup/recovery frameworks from package operations. This plan's explicitly requested migration and recovery are limited to player-option XML. They do not retrofit backups into God package removal, source update, or Documentation Companion replacement. Likewise, preserve God removal rules for its exact per-brick JSON; do not use removal to erase every player's external game options. [S04](13_SourcesAndProvenance.md)

## Preserve current UI behaviour

UI 0.7.0 provides `UiBoolValue`, `UiFloatValue`, `UiStringValue`, silent `SetValue`, outward `SubmitValue`/`UserChanged`, `UiControls` disposable bindings, `UserInterfaceHost` and `ScreenNavigator`. A Settings adapter must route outward edits to **staging**, not the existing direct-to-game example handlers. Its local demo reset is not the real settings reset. [S06-S07](13_SourcesAndProvenance.md)

Existing Appearance applies and saves through UI's God-backed preferences immediately. Existing developer asset authoring has its own persistence behaviour. Neither is automatically converted to this new Apply/Cancel XML system. Keep both intact, including custom menus, UXML, themes, creation drafts, asset GUIDs and the user's unfinished UI changes.

## Version and publication strategy

The next Settings feature release from the inspected 0.1.0 baseline would normally be **0.2.0**, but first inspect the actual source history. A new compatible God contract and UI integration require their own owning-package version increases. Never publish changed bytes under an existing version. Do not preassign catalogue commits for work not yet published. [S01]

Update package manifest, runtime-reported version, changelog, relevant documentation and compatible minimum dependencies together. A concrete adapter's package identity and minimum versions must be verified at implementation time; proposed identifiers are not installation URLs.

The final release report must distinguish: source completed, fixture installed, tests passed, release published, catalogue pinned, and live project updated. Each is a separate fact and permission boundary.
