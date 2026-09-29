# Validation

## Current development evidence - 0.2.0

The isolated fixture uses Unity 6000.3.24f1, God 0.16.0 development source, UI Foundations 0.8.0 development source, Input System 1.20.0, URP 17.3.0 with the 2D Renderer, Odin 4.0.2.4 and Quantum Console 2.6.7. Licensed assets remain in private ignored validation directories.

- Full Edit Mode regression run `RenderingRetry`: 442 total, 436 passed, zero failed, six skipped. This includes God/UI regressions, Settings transactions, recovery, hostile XML, input clone ownership, display consent models, scene camera ownership and deep-cloned volume tests.
- Earlier real Windows x64 development build: Mono2x, shared platform Build Profile, zero build errors and warnings. It passed Apply/save/Cancel/export and a second-process restore. This build predates the final source changes; rebuild evidence must be recorded separately.
- Native Windows checks: readable generated screen and preset library; correct dirty-exit behaviour; real display-size trial, 15-second timeout restoration, explicit Keep and persistence exclusion before consent. Native file picker opens without the original marshalling crash. The successful Keep exposed a stale prior-error notice, now fixed and covered by an automated regression.
- Current Play Mode, optional-dependency matrices, rebuilt Windows native checks and release gates are tracked in the linked ledger. Do not infer their completion from the Edit Mode total.
- The earlier player reports graphics resource warnings at teardown. The pre-existing UI Editor `InstanceIDToObject` deprecation warning also remains. Zero build warnings does not mean every runtime or import log is warning-free.

Evidence is under the integration repository's ignored `.local/SettingsValidation/Evidence`, with the full result XML and player logs. See [progress and evidence](ImplementationPlan/11_ProgressAndEvidence.md) and [catalogue coverage](ImplementationPlan/CatalogueCoverage.md). This is development evidence, not a published release certification.

## Repeatable checks

Use a disposable project and independent settings directory. Install these exact development packages together or their eventual immutable releases. Include Settings, God and optionally UI in `testables`; import licensed tools locally. Use the integration repository's `Tools/RunUnityValidation.ps1` for EditMode and PlayMode. The Settings test namespaces are `Geurts.GameForge.Settings.Tests`; the UI contract fixture is `Geurts.GameForge.UserInterface.Tests.UiSettingsBindingTests`.

Run the full touched God/UI regressions after changing contracts. Test God alone and God+Settings without UI/Audio/Diagnostics/URP in an independent project. Build the actual selected Windows backend, then test native dialogs and real display transitions without `-nographics`. An Editor simulated display is not monitor evidence. IL2CPP, multi-monitor/HDR, real gamepad and actual Audio integration require separate recorded runs.

Before publication, complete the supplied milestone and acceptance gates, validate all required authored definitions and owner bindings, import the sample, verify actual rendered effects and native Editor layout, account for every catalogue row, and recheck protected live assets. Do not publish unresolved active-owner controls as unsupported hardware. Never use the user's real settings files for corruption or deletion tests.

## Release checks - 0.1.0 (2026-09-29)

- Compiled in an isolated Unity 6000.3.24f1 project with God 0.14.2 pinned to 9c25456d31f64c8f04972da2690d7dad8a2754b7, Odin Inspector 4.0.2.4 and Quantum Console 2.6.7.
- All 12 starter Edit Mode tests passed (three per package), with zero failures or skips. The checks cover installed identity/version, dependency waiting/restart, preservation declarations, themed primary menus and unchanged scene/object/settings state.
- God's actual installed-brick menu router successfully opened all four primary windows. Normal-size layout observations were recorded for all four at 1000 by 760 Editor points.
- The Object Pooling window was visually inspected in the native dark-skin Editor at 100% display scaling. Its text and both buttons were readable. Desktop interaction was then stopped by the user; the remaining visual matrix, docked/narrow behavior, light skin and high display scaling were not verified. This is not a claim of full theme conformance.
- Player builds and IL2CPP were not validated. These starter packages provide no gameplay service.
- No packages were installed in the user's existing integration project. Publication and catalogue availability are separate from consumer installation.
