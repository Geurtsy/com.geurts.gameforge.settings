# Current validation — 0.6.0 (Preview)

Native Settings/UI Editor249/249 and Play42/42, separate UI-absent114/0/2 and Play1/1, active URP3D2/0/1 and2D3/3, scoped God-embedded28/28 and final real Editor/WindowsMonoLow/IL2CPPHigh84/84 passed. Exact sources, hashes, failed attempts, scoped reuse and remaining native/physical limits are in the [authoring acceptance record](AuthoringValidation.md) and [evidence](AuthoringValidationEvidence.json). Users install updates manually; the live consumer was untouched.

# Historical validation — 0.5.0 (Preview)

See [Settings UX 0.5.0 validation](SettingsUXValidation.md) for the current sources, automated evidence and native acceptance boundary. The records below are historical and are not claims about 0.5.0.

# Validation - 0.2.1

All checks ran in isolated background Unity 6000.3.24f1 processes. God 0.20.0 is the only mandatory Geurts dependency. Every installed Geurts package was resolved from Git; the main Settings/UI fixture excludes Audio, while the separate combined fixture supplies Audio 0.3.0 and FMOD Unity 2.03.14. Licensed Odin 4.0.2.4 and Quantum Console 2.6.7 remain private fixture prerequisites.

| Current check | Result | Retained evidence |
|---|---|---|
| Settings Editor and conditional URP suites | 81/81 passed, no skips | `.local/SettingsReleaseValidation/Evidence/EditMode.xml` |
| UI Editor and persistence suites | 112/112 passed, no skips | Same full Editor XML |
| Full mixed Editor run | 505 passed, one Unity internal AssetStoreCache import exception, six explicit God skips | Same full Editor XML; the failure is retained |
| Exact failed God reload case, fresh run | 1/1 passed | `EditMode-TransitionRetry.xml` |
| Complete UI runtime-panel and Settings safety suites | 39/39 passed: UI 38 + Settings 1, no skips | `PlayMode.xml` |
| Actual Settings + UI + native FMOD integration | 5/5 passed, no skips | `.local/BricksReleaseValidation/Evidence/combined-integration-2.xml` |

The six God skips are two Windows symbolic-link cases requiring permission 1314, three dedicated untitled-scene fixture cases and one dedicated generated-bootstrap fixture case. No failed or skipped test is counted as a pass. The mixed-run engine exception originates in Unity PackageManager.UI's `AssetStoreCache.UpdateImportedAssets`; the exact God case passed on its isolated retry without a source change.

Settings runtime candidate `534917cfc2572101d6bef9fb9fa3eae57e91a941` and UI candidate `1065ece0f8b80e582c8fc145f52a725ca7b2e674` were used for the Editor, PlayMode and combined checks. God was `ac5136fcf617fc69e43972a64132a537452ace9a`; combined Audio was `f6fcb80381ce7ca0053d4e0aea79273c05d4e0ee`. Later Settings commits add validation helpers, evidence and documentation only; the tested production source is unchanged.

The earlier two native-panel failures were reproduced before repair. Existing fixture EventSystems had already claimed the panel. The corrected tests suspend and restore those systems and let Unity create its genuine late handler. They now pass without constructing a fake handler or controlling the desktop. The current package tests also verify synchronous shutdown, hidden-view withdrawal/reconnection, category refresh and separate applied/pending preset values.

The combined checks use real slider events, actual Settings persistence and FMOD VCA base-gain readback for both startup orders, including Audio becoming ready after initial Settings loading while retaining a pending draft. The opt-in source and reproduction instructions are published with Settings under `Tests~/Integration/SettingsAudioUi`; the folder adds no package dependency.

Native rendered layouts, physical keyboard/controller input, real display/HDR/multi-monitor changes, OS dialogs, audible quality and physical audio-device loss remain unverified. The user requires background-only checks. These limits are acceptance boundaries, not reported passes. The live consuming project was not edited or upgraded by these package checks.

## Built Windows players

The final published probe source, Settings `9b8c86de5f972192dbcb5d214f14bcbbc45b2d05` and UI `1065ece0f8b80e582c8fc145f52a725ca7b2e674`, built Windows Standalone64 development players with Mono and IL2CPP. Both builds reported zero errors and zero warnings. IL2CPP used High managed stripping with shared platform settings. Both self-tests and both fresh-process reloads exited 0.

These actual built players exercise two UI Toolkit bindings sharing a pending edit, no effect before Apply, accepted-value persistence, Cancel, validated preset export and an authored receiver consumed by the imported demonstration object. A second Windows process verifies the stored value is restored. Runs use `-batchmode -nographics`; display effects are explicitly unavailable in this probe. The result does not establish visual layout or physical input.

Evidence is under `.local/SettingsReleaseValidation/Evidence/Windows-Mono2x/` and `Windows-IL2CPP/`, including `build.txt`, `configuration.txt`, both process exit JSON files, player logs, `Player/Evidence/player-tests.txt` and `reload.txt`. Initial attempts are retained separately. The completion runtime diffs also received independent code review, with no actionable finding; that review is distinct from the executed tests.

## Optional dependencies absent

A fresh isolated project resolved only God 0.20.0 and Settings 0.2.1 from Git, without UI, Audio, Diagnostics or URP. Its complete Settings Editor suite passed **78/78**, with no failures or skips (`SettingsOnly.xml`, exit 0). The fixture then replaced Settings with UI 0.8.1 from Git; God + UI compiled successfully with Settings absent (`UiOnly.log`, exit 0). No embedded package source was used. Initial import recorded an unrelated long-path stylesheet error in Unity's optional 2D tooling; it did not affect the package compilation or executed tests.

## Reproduce with Git sources

Create a disposable Windows Unity project with independent settings storage and install exact pushed commit URLs for God, Settings and UI. Add the intended packages to `testables`. Supply licensed prerequisites separately. Never embed, copy or use `file:` package sources. Keep the consumer on its previous published Git version until the validated newer version is on remote main and pinned in the catalogue.

Run background Unity with `-runTests -testPlatform EditMode` or `PlayMode`, an explicit isolated `-projectPath`, XML result and log destinations; omit `-quit` for test runs. Use one Unity process per project. Record actual exits and XML counts. Current test evidence hashes and source revisions are listed in `ReleaseValidation.json`.

Settings publishes opt-in player probe sources under `Tools~/Validation`: copy only the selected helper scripts into an isolated project's Assets and Editor folders. Keep every package installed from Git. The full probe uses optional UI and the imported Enemy Aggression sample; the separate core probe requires only God and Settings. The build helpers require `.geurts-settings-validation-fixture`. Run a fresh `--session=<unique-name>` with `--self-test`, then a separate process with `--verify-load` and the same session, both using `-batchmode -nographics`.

## Historical 0.2.0 implementation evidence

The final isolated environment uses Unity 6000.3.24f1, God 0.18.0, UI Foundations 0.8.0, Input System 1.20.0, URP 17.3.0 / Renderer2D, Odin 4.0.2.4 and Quantum Console 2.6.7. Licensed tools are private fixture dependencies and are not redistributed.

## Executed results

| Check | Result | Evidence under `.local/SettingsValidation/Evidence/` |
|---|---|---|
| Full Editor regression suite | 495 total; 489 passed, 0 failed, 6 skipped; final input subset 8/8 passed | `God018/EditMode.xml` |
| Final input suite, including equivalent reordered modifier chords | 8 passed, 0 failed | `God018/InputFinal.xml` |
| Settings without UI, Audio, Diagnostics or URP | 76 passed, 0 failed | `God018/BoundaryGraphics.xml` |
| God alone | Batch compile exit 0 | `God018/GodOnlyCompile.log` |
| UI without Settings | Batch compile exit 0 | `God018/UIOnlyCompile.log` |
| Play Mode (prior God 0.16 candidate; see version note below) | 37 passed; 2 native-panel failures | `FinalPlay/PlayMode.xml` |
| Windows x64 Mono development player | Build succeeded, 0 errors/warnings; authored receiver/sample, Stage/Apply/save/Cancel/export and fresh-process reload passed | `Windows-Mono2x/` and `God018/Build-Mono.log` |
| Windows x64 IL2CPP development player, Medium stripping | Build succeeded, 0 errors/warnings; same headless player scenarios and fresh-process reload passed | `Windows-IL2CPP/` and `God018/Build-IL2CPP.log` |
| God + Settings only, release IL2CPP / Medium stripping | Build succeeded, 0 errors/warnings; Stage/Apply/save and fresh-process reload | `BoundaryPlayer/` and `BoundaryPlayer-God018.log` |

Player runs used `-batchmode -nographics`; their display adapter was unavailable and no output mode was changed. They establish executable/runtime and persistence behavior, not visual or hardware certification. The authored demo really consumes `SettingsAppliedValue` and moves only its isolated demonstration object.

The God 0.18 refresh incorporates God main through `316f628` (0.17.0), preserving its new document-import Editor work. The Play Mode record precedes that merge; it is not relabelled as a new 0.18 execution. Full current-version Editor and build/player checks are listed above. The initial core-only run with `-nographics` passed 75/76 but its Editor-window test required a graphics device; hidden batch mode with graphics then passed 76/76 without desktop interaction.

The six Editor skips are two existing symbolic-link tests (Windows error 1314) and four existing God tests requiring their dedicated Build Forge setup. The two Play Mode failures are `HostRefreshPlayModeTests.InitialFocusConnectsWhenNativePanelHandlerAppearsLater` and `DeferredPanelHookupDoesNotTakeExistingSelectionOrSurviveRelease`; the batch fixture does not acquire the expected native PanelEventHandler. They are not reported as passes. The user waived checks requiring desktop/device control, including the native follow-up for these failures.

Fault coverage includes actual Windows final-replacement races, injected disk-full/access/unknown failures, separate-process writer exclusion, recovery/migration preservation, late noncooperating group completion and provider loss. A 1001-preset library test exercises a bounded visible page and records a noisy post-GC retained-heap delta (-724992 bytes in the final run), not a peak-memory measurement. One thousand warmed idle watcher checks allocated 0 managed bytes on the test thread; this is not a whole-game allocation profile.

Existing UI Editor deprecation and occasional graphics teardown diagnostics are separate from build-summary warning counts. Native layouts, physical input, HDR/multiple monitors, focus switching, OS file dialogs and audible FMOD effects remain unverified. See [all acceptance scenarios](ImplementationPlan/AcceptanceEvidence.md) for partial evidence and owner gates.

## Reproduce safely

The earlier fixture method is historical. Use the current Git-only reproduction procedure above for every new check; do not reproduce the local package installation workflow.

The implementation workspace includes repeatable player probe sources under `Tools~/Validation`. Copy a selected probe into an isolated project's Assets and its build helper into Assets/Editor. The full probe needs optional UI and the imported Enemy Aggression sample; the core-only probe needs only God and Settings. Build helpers change only the disposable fixture. Use a fresh `--session=<unique-name>` for each full probe self-test, then `--verify-load` with the same name; run both with `-batchmode -nographics`. The core probe uses its own Evidence/CorePlayerData directory beside the executable.

No publication, catalogue pin or live installation is implied. Native-certified release gates remain separate. Six independently changed live files were retained; all 190 other originally hashed files still match. No test targets real player preference files.
## Release checks - 0.1.0 (2026-09-29)

- Compiled in an isolated Unity 6000.3.24f1 project with God 0.14.2 pinned to 9c25456d31f64c8f04972da2690d7dad8a2754b7, Odin Inspector 4.0.2.4 and Quantum Console 2.6.7.
- All 12 starter Edit Mode tests passed (three per package), with zero failures or skips. The checks cover installed identity/version, dependency waiting/restart, preservation declarations, themed primary menus and unchanged scene/object/settings state.
- God's actual installed-brick menu router successfully opened all four primary windows. Normal-size layout observations were recorded for all four at 1000 by 760 Editor points.
- The Object Pooling window was visually inspected in the native dark-skin Editor at 100% display scaling. Its text and both buttons were readable. Desktop interaction was then stopped by the user; the remaining visual matrix, docked/narrow behavior, light skin and high display scaling were not verified. This is not a claim of full theme conformance.
- Player builds and IL2CPP were not validated. These starter packages provide no gameplay service.
- No packages were installed in the user's existing integration project. Publication and catalogue availability are separate from consumer installation.
