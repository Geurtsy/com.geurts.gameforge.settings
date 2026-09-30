# Beginner interface validation — 0.4.0

Verified 1 October 2026 in a separate Windows Unity 6000.6.3f1 project. Settings was resolved from Git candidate `bf2818516ba8ceb822c3639b7b92b010869a6a17`; God used published Git commit `7bef99108878edf60699698c5d86e5249af0ef93`. The candidate's C# and asset metadata are the code delivered by this release; this record is added afterward without changing them.

## Results

- **84/84 Settings Editor tests passed**, with zero failures or skips. This includes the existing service, storage, input, authoring and URP regressions, plus the three new beginner-window tests.
- The new path prepares an inert draft, saves a new setting, creates its runtime list, observes both completion ticks, and removes the second tick when the list is removed. A repeated stale include action creates no duplicate asset.
- Both starters retain God's required owner-qualified saved-key format. Selecting the background starter creates no file or application-policy change. Basic Boolean defaults use a toggle; full Odin configuration remains available.
- A missing enabled build scene produces a visible failure and retry instruction. Starting another action clears the old error severity.
- The existing primary-menu preservation test passed: scene/object inventory and the Settings project preference file remain unchanged on opening.

The fixture used URP 17.6.0 with an explicitly authored Renderer2D asset, Input System 1.20.0, Unity Test Framework 1.8.0, and privately imported Odin Inspector 4.0.2.4 and Quantum Console 2.6.7. Only published/candidate Git sources were used for Geurts packages. The first fixture run exposed missing build-scene/rendering inputs and the starter key incompatibility; the completed run above supersedes it. Existing Quantum Console source has Unity 6.6 deprecation warnings; no new or changed first-party source produced compiler warnings. No vendor files are distributed by this package.

## Limits and reproduction

Run the `Geurts.GameForge.Settings.Tests` Edit Mode filter using Unity's CLI in a disposable project with its actual build scenes and rendering setup. Use graphics support for Editor-window and URP checks; do not pass `-nographics`. Test results and logs from this delivery are under `C:/Users/david/Documents/GitHub/GeurtsGameForge/.local/SettingsBeginnerValidation/Evidence/Final.xml` and `Final.log`.

These checks use Unity APIs in a hidden batch process, without desktop activation, mouse/keyboard injection or interaction with the live project. They establish UI structure, authoring behavior and regressions. They do not establish rendered normal/narrow layouts, light/dark skin readability, high display scaling, keyboard focus, native dialogs or physical input. Those PC-control checks remain unverified under the user's waiver. This is a preview release, not native visual certification.

The change is Editor-only apart from the package version constant. It preserves runtime API, schema, serialization, God minimum and optional-peer boundaries. No runtime behavior change requires a new player build. The live consumer retains its existing Git release until an explicit update through Game Forge God/Unity Package Manager.
