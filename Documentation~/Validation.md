# Validation — 0.2.0 implementation candidate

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

Use a disposable Windows Unity project with independent settings storage. Embed copies of the three implementation packages and import the licensed tools separately. Use the Unity Test Framework in batch mode with `-runTests -testPlatform EditMode` or `PlayMode`; write XML and logs to an explicit evidence directory. The focused filter is `Geurts.GameForge.Settings.Tests;Geurts.GameForge.UserInterface.Tests.UiSettingsBindingTests`. Run existing God/UI suites for shared-contract changes. Do not run two Unity processes against the same project.

The implementation workspace includes repeatable player probe sources under `Tools~/Validation`. Copy a selected probe into an isolated project's Assets and its build helper into Assets/Editor. The full probe needs optional UI and the imported Enemy Aggression sample; the core-only probe needs only God and Settings. Build helpers change only the disposable fixture. Use a fresh `--session=<unique-name>` for each full probe self-test, then `--verify-load` with the same name; run both with `-batchmode -nographics`. The core probe uses its own Evidence/CorePlayerData directory beside the executable.

No publication, catalogue pin or live installation is implied. Native-certified release gates remain separate. Six independently changed live files were retained; all 190 other originally hashed files still match. No test targets real player preference files.
## Release checks - 0.1.0 (2026-09-29)

- Compiled in an isolated Unity 6000.3.24f1 project with God 0.14.2 pinned to 9c25456d31f64c8f04972da2690d7dad8a2754b7, Odin Inspector 4.0.2.4 and Quantum Console 2.6.7.
- All 12 starter Edit Mode tests passed (three per package), with zero failures or skips. The checks cover installed identity/version, dependency waiting/restart, preservation declarations, themed primary menus and unchanged scene/object/settings state.
- God's actual installed-brick menu router successfully opened all four primary windows. Normal-size layout observations were recorded for all four at 1000 by 760 Editor points.
- The Object Pooling window was visually inspected in the native dark-skin Editor at 100% display scaling. Its text and both buttons were readable. Desktop interaction was then stopped by the user; the remaining visual matrix, docked/narrow behavior, light skin and high display scaling were not verified. This is not a claim of full theme conformance.
- Player builds and IL2CPP were not validated. These starter packages provide no gameplay service.
- No packages were installed in the user's existing integration project. Publication and catalogue availability are separate from consumer installation.
