# Geurts Game Forge Settings System: Codex Plan

**Plan version:** 1.0.0  
**Prepared:** 29 September 2026, Australia/Perth  
**Status:** Implementation-ready specification; implementation and Unity validation have not been performed.  
**Package:** `com.geurts.gameforge.settings`  
**Namespace:** `Geurts.GameForge.Settings`

## Outcome

Build a reusable, Windows-only settings framework with extensive real graphics, performance and control options, optional Sound-owned audio settings, editor-authored custom gameplay settings, and painless integration with the existing User Interface Foundations brick. This is not a replacement UI framework, sound engine, save-game framework, or package updater.

The user ended the interview and delegated the remaining decisions to recommended defaults. The decision register distinguishes direct requirements, confirmed interview choices and newly selected recommendations. Do not reopen those choices during ordinary implementation.

## Start here

1. Extract this complete folder into the selected development workspace, preferably `<UnityProjectRoot>/Docs/Bricks/GeurtsSettingsCodexPlan/`. If a plan folder already exists, compare and preserve it instead of overwriting it blindly.
2. Open the real Windows workspace in Codex. Make the Settings source checkout, consuming Unity project and any separately scoped God/UI source checkouts available.
3. Paste the **Starting instruction** from [Codex Start Here](00_CodexStartHere.md). It directs Codex to read the active Forge entry and manifest before implementing this plan.

Do **not** place this folder inside `GeurtsGameForgeDocumentation/`, which is a managed reference snapshot. Do not replace `Assets`, `Packages`, project settings, existing native agent guides or a live game's scenes. These are Markdown planning files, not an installable Unity package or patch.

## Reading map

| Document | Purpose |
|---|---|
| [00: Codex Start Here](00_CodexStartHere.md) | Paste-ready instruction, workspace preflight and execution boundaries. |
| [01: Decisions and Scope](01_DecisionsAndScope.md) | Traceable confirmed choices, remaining recommendations and exclusions. |
| [02: Repository Alignment](02_RepositoryAlignment.md) | Verified package baseline, current contracts and preservation rules. |
| [03: Architecture and Contracts](03_ArchitectureAndContracts.md) | Ownership, capabilities, value states and lifecycle. |
| [04: Definitions and Editor](04_SettingDefinitionsAndEditor.md) | ScriptableObjects, authoring window, rules, providers and custom gameplay bindings. |
| [05: Apply, Cancel and Display Safety](05_ApplyCancelAndDisplaySafety.md) | Partial success, linked groups, deferred activation and confirmation. |
| [06: Storage, Presets and Recovery](06_StoragePresetsAndRecovery.md) | XML, separate presets, backups, migration, external edits and pop-ups. |
| [07: UI and Sound Integration](07_UserInterfaceAndSoundIntegration.md) | Existing UI reuse, two-way bindings, dialogs and Sound ownership. |
| [08: Settings Catalogue](08_SettingsCatalogue.md) | Extensive candidate inventory, capability gates and default policies. |
| [09: Implementation Milestones](09_ImplementationMilestones.md) | Ordered deliverables, dependency map and per-milestone gates. |
| [10: Acceptance Tests](10_AcceptanceTests.md) | Behavioural, failure, lifecycle, performance and release tests. |
| [11: Progress and Evidence](11_ProgressAndEvidence.md) | Honest, initially unimplemented execution tracker. |
| [12: Risks and Compatibility](12_RisksAndCompatibility.md) | Known implementation hazards and compatibility obligations. |
| [13: Sources and Provenance](13_SourcesAndProvenance.md) | Immutable repository references and primary technical references. |
| [14: File Format Examples](14_FileFormatExamples.md) | Proposed XML schema and worked merge/commit examples. |
| [15: Codex Task Prompts](15_CodexTaskPrompts.md) | Resume, repair, integration and release-review prompts. |
| [16: Delivery Validation](16_DeliveryValidation.md) | Checks actually performed on this planning bundle. |

## Readiness and limits

The catalogue snapshot includes Settings 0.1.0 as an informational starter, not an implemented settings service. UI Foundations 0.7.0 has reusable controls and ordered Settings demos, but its native input and visual acceptance are still reported as pending. Sound is currently catalogued as Audio 0.1.0, also an informational starter. Build upon these facts; do not claim those capabilities already exist. See [repository evidence](02_RepositoryAlignment.md).

This plan covers the complete requested framework. Early milestones are checkpoints, not permission to call a prototype complete. Every catalogue entry must receive an honest implementation/capability disposition. A missing implementation is not a hardware limitation. An absent optional Sound implementation must remain an explicit real-integration gap, even after a test double proves the contract.

No repository, Unity project or source asset was modified to prepare this bundle. No Unity compilation, player build or runtime test was executed. Plan-file checks are reported separately in [Delivery Validation](16_DeliveryValidation.md).
