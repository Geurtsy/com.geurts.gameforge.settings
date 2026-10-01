# Settings UX 0.5.0 validation (Preview)

Unity **6000.6.3f1**, Windows x64. Settings 0.5.0, God 0.29.0 and optional UI Foundations 0.11.0 implement the revised Settings UX plan 1.1.0. Native visual, focus, display-scaling and physical-input acceptance (A14) remains **Unverified** under the user's explicit exclusion of desktop control. Automated panel checks do not establish observed beginner usability. The live consumer was not installed, saved, closed or reconfigured.

## Sources and repeatability

Packages were resolved from immutable Git commits in disposable projects. Odin Inspector 4.0.2.4 and Quantum Console 2.6.7 were supplied privately; the full fixture used Input System 1.20.0, uGUI 2.6.0, URP 17.6.0 and Test Framework 1.8.0. See the archived fixture manifest for precise resolved versions. God remains the only mandatory Geurts dependency. No runtime assembly references UnityEditor or the optional peer package.

- Windows player runtime: Settings `b3f18cd114653d18e81679126aab70dbdc6ade2c`, God `a0b6bc996b8f0228197dfca949db476aac1879e4`, UI `c8841f190f7a9d96071c8f281dfb552ed09eeb58`.
- Final Editor/PlayMode candidate: Settings `526efcb975019881f5a72f9af049ab2292003a23`, God `5ede4ef54c5f5d3d77fd0d2d233f4aa798ef53f2`, UI `3273db9bb3d1aff5d10d010b0e0b6ebed21a256f`.
- The later Settings changes affect Editor authoring/preview and test fixtures; the player runtime is unchanged. Later God/UI changes are documentation only. Publication commits additionally contain evidence and documentation.
- Optional matrix: God `5ede4ef`, Settings `dcab1ea`, UI `3273db9`; final Settings changes fix Editor preview-window creation and its tests. Settings-without-UI never creates that window.

Current evidence is in `Documentation~/Evidence/SettingsUX-0.5.0/`. Full local build/import logs remain in `C:/Users/david/Documents/GitHub/GeurtsGameForge/.local/SettingsUXImplementation/Validation/Evidence`. Reproduction helpers and instructions are in `Tools~/Validation`; no licensed assets are redistributed.

## Executed checks

| Check | Result | Evidence |
|---|---|---|
| Full fixture Edit Mode suites (Settings 112, UI 130) | 242/242 passed, no skips; process exit 0 | `EditMode.xml` |
| Relevant Settings + UI Play Mode suites | 42/42 passed, no skips; process exit 0 | `PlayMode.xml` |
| Windows Mono | Build succeeded, 0 errors / 0 warnings; 43 runtime assertions and 24 fresh-process assertions passed; both exits 0 | `Mono/` |
| Windows IL2CPP, Medium stripping | Build succeeded, 0 errors / 15 warnings; same 43 + 24 assertions passed; both exits 0 | `IL2CPP-Medium/` |
| Windows IL2CPP, High stripping | Build succeeded, 0 errors / 3 warnings; same 43 + 24 assertions passed; both exits 0 | `IL2CPP-High/` |
| God-only, Settings without UI, UI without Settings | All compiled and reported the correct absent-module eligibility | `Optional-*.txt` |

The Medium build warnings include existing licensed Quantum Console API deprecations. All three High build warnings are TextMeshPro IL2CPP code-generation size diagnostics; the retained UI Document path also logs its expected compatibility notice. No build error is waived. Players execute hidden batch processes with a graphics device so both real panel hosts run; they never inject OS input or change display configuration. The build helper assigns a fresh fixture product name, and the second process verifies only that fixture's saved data.

Earlier failed runs are retained locally and are not counted as passes. They exposed and corrected fixture serialization across domain reload, a missing dependency in the acceptance fixture, and a real preview-window VisualElement constructor error. The final complete Editor and Play Mode regression runs passed after these corrections.

## Requirement record

“Automated verified” below refers to in-process APIs, actual UI trees and real built players. A14 remains the separate human/physical acceptance boundary.

| ID | State | Implementation and verification |
|---|---|---|
| R01 | Automated verified | `SettingsWindow`, `SettingsPanelView`; `SettingsBeginnerWindowTests`, primary-menu ownership tests |
| R02 | Automated verified | Typed draft fields, enum metadata, wrapped text and collapsed Odin; beginner-window tests. Rendered readability is A14. |
| R03 | Automated verified | `SettingsAuthoring.Review/Commit`, inert drafts, one Undo group; setup, ownership and panel-control tests |
| R04 | Automated verified | `SettingsMemberDiscovery`, `SettingsFieldPath`, selected consumer references and existing-provider contracts; field/setup tests and players |
| R05 | Automated verified | `SettingsConnectionStatus`, structured God issues, independent authored/live state; setup and module tests |
| R06 | Automated verified | `SettingsTargetConnection`, `SettingsProviderHost`, God lifecycle; player consumption, teardown and all reload modes |
| R07 | Automated verified | UI-owned `UiSettingsScreen`, selected `IForgeSettingsCatalogue`, shared global validation; both player renderers |
| R08 | Automated verified | UI-owned reviewed menu authoring, exact persistent callbacks, Undo/stale/conflict/rollback; UI Editor and player checks |
| R09 | Automated verified | `SettingsPreviewSession/Controller`, memory store, inert adapters and actual UI renderer; shared-view and actual-window lifetime tests |
| R10 | Automated verified | God-owned optional authoring contract and eligibility; preference/version/absence tests and three optional fixtures |
| A01 | Automated verified | Actual panel controls create a numeric definition and connect a saved ScriptableObject plus consumer; no handwritten game code. No human beginner observation is claimed. |
| A02 | Automated verified | Boolean, integer, float, string, stable enum names, private serialized fields and nested structs in all three players |
| A03 | Automated verified | Inert cancellation, one Undo, repeat creates no duplicate host/source/catalogue reference |
| A04 | Automated verified | Missing/member/type/scope/provider diagnostics and runtime availability withdrawal |
| A05 | Automated verified | Stage/Apply/Cancel, owner readback disagreement, durable values loaded by a fresh process |
| A06 | Automated verified | Actual consumer receives the owned copy before Awake; authored source values/preview bytes remain unchanged |
| A07 | Automated verified | Exposed selected rows, categories, availability, Apply/Cancel/Back; hidden-definition validation remains global |
| A08 | Automated verified | Inline/pop-out share one memory session; independent views, no effect/file/capture capabilities; authored bytes checked |
| A09 | Automated verified | Installed, absent, disabled, incompatible and unknown preferences produce truthful eligibility in Edit Mode |
| A10 | Automated verified | Settings Demo stays separate; unrelated callbacks, assets, references and earlier unsaved edits preserved |
| A11 | Automated verified | Independent panel ownership, retained draft, pop-out close/reopen/owner disposal, module/reload cleanup |
| A12 | Automated verified | Actual Mono + IL2CPP Medium + High executable assertions and fresh-process persistence, all exit 0 |
| A13 | Automated verified | Public discovery/draft/review/commit/status/menu/preview APIs are shared with the Editor and independently exercised |
| A14 | Unverified | Native normal/narrow layout, wrapping/readability, focus, docking/scaling and physical keyboard/controller input. No desktop-control checks performed. |
| A15 | Automated verified | Injected mid-operation/post-save failure, owned rollback, stale inputs, duplicate writer/key and route conflicts |
| A16 | Automated verified | Real Panel Renderer and retained UI Document paths, exact selected route and unrelated callback count |
| A17 | Automated verified | No-op repeat, prefab overrides, Prefab Mode inclusion, reload and built prefab retain exact provider/menu references |
| A18 | Automated verified | God-only/Settings-only/UI-only compile, plus module preference/version/unknown-state tests |
| A19 | Automated verified | Two Play sessions in each domain/scene reload combination, scene unload/prefab reconnect, module stop/restart and replacement-owner preservation |

## Ownership and delivery

Settings owns definitions, target bindings, transactions, persistence and the central panel. UI owns rendering, appearance and menu wiring. God supplies neutral contracts, lifecycle and installed-module eligibility; the optional bridge has no concrete cross-package Editor reference. Runtime field preservation is generated narrowly from included scenes and provider prefabs; no runtime code emission or whole-assembly preservation is used for no-code fields.

New package versions are published from their owning `main` branches and catalogued by exact release commits. Consumers update manually. Publication is distinct from installation and does not waive A14. The supported field/consumer matrix and concise user steps are in [Authoring](Authoring.md).
