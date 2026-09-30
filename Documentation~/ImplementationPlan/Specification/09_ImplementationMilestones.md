# Implementation Milestones

**Status:** All implementation milestones start NOT STARTED.  
**Principle:** Finish and verify coherent slices, while retaining the complete release scope. Do not label the first demonstration a finished framework.

## Dependency sequence

M00 -> M01 -> M02 -> M03 -> M04 -> M05 -> M06. Then complete M07-M11 with their listed dependencies before M12. Independent safe work may continue when a concrete optional-provider gate is blocked; record the block instead of silently reducing scope.

## M00: repository and compatibility preflight

**Deliverables:** actual workspace/source map; active Forge manifest selection; exact editor/dependency/pipeline/build profile record; existing Settings/UI source review; initial compile/test baseline; requirement/coverage ledger.

Read existing agent instructions and the current Geurts entry chain first. Inspect source-control status and protect user changes. Confirm standalone package roots, real APIs and starter versions. Inspect the user's in-progress UI additions rather than replacing them with an earlier published snapshot.

**Gate:** required sources and licensed dependencies are known; baseline issues are isolated; no unrelated mutation; feature decisions map to implementation owners. Missing Unity/license/source access is recorded precisely. Do not publish or install anything as a preflight side effect.

## M01: neutral contracts and Settings lifecycle

**Depends on:** M00.

**Deliverables:** minimal shared God-owned Settings/provider/presenter contracts where equivalents are absent; core lifecycle and registry; multi-provider registration/disposal; immutable values/status; versioned assembly boundaries; discovery preservation.

Keep God free of a Settings implementation dependency. Extend `SettingsBrick` and existing tests. Exercise both provider/service startup orders, duplicate rejection, partial start failure and repeated stop/start.

**Gate:** God alone compiles; Settings+God compiles without UI/Sound/Diagnostics; no provider executes an effect during registration; old optional consumers remain compatible; no leaked tokens. Tests A001-A010 and A063-A070.

## M02: real vertical slice and staging

**Depends on:** M01.

**Deliverables:** basic ScriptableObject definition/catalogue, Boolean/integer/float/choice support, stable IDs/defaults, Pending/Committed/Effective separation, a real frame-rate-limit adapter and one game-owned Enemy Aggression demonstration receiver.

Demonstrate Stage -> Validate -> Apply -> readback and Cancel -> no effect. Include a simple central editor route using the existing window and shared theme. The demo effect is clearly labelled and does not alter the user's real NPC design.

**Gate:** edits do not apply early; duplicate definitions fail clearly; defaults/overrides behave correctly; custom receiver requires no Settings-core modification. Tests A011-A020.

## M03: XML persistence and state truth

**Depends on:** M02.

**Deliverables:** XML schema 1 codec, scoped filesystem abstraction, current-settings store, no-overwrite creation, validated guarded replacement, persisted-state tracking, backups and explicit first-launch behaviour.

Round-trip accepted values through a separate process. Keep failed proposals/display candidates/source assets out of the save. Inject write/permission/space failures and confirm last valid data remains intact.

**Gate:** no PlayerPrefs; correct local root; no God/UI preference migration; valid XML; no destructive overwrite on known external drift; accurate Applied Not Saved status. Tests A034-A044 and A095-A100.

## M04: reusable UI bindings and dialogs

**Depends on:** M02, M03.

**Deliverables:** neutral service consumer in UI Foundations, shared bindings, generated/manual settings views, per-setting reset, Apply/Cancel actions, dirty-exit and error dialogs, correct model-to-view silent refresh.

Reuse ordered controls, typed values, creation drafts, popup/focus/navigation and input leases. Preserve old Settings demos and Appearance. Add missing generic controls only in the UI-owned surface. New screen creation remains an explicit create-only draft/adoption operation.

**Gate:** two views share one staged value; no direct early Sound/game callback; disposing/reopening leaks nothing; no source-asset mutation from player interaction; layout/input evidence begins. Tests A054-A062 and A071-A080.

## M05: full validation, partial success, groups and timing

**Depends on:** M04.

**Deliverables:** rule graph, structured editable conflicts, dependency-ordered operations, explicit linked groups, readback/restore outcomes, per-setting failure retention, partial-success persistence and deferred activation hooks.

Implement editor-defined common rules with a code extension path. Prevalidate all candidate values. Verify that failed prerequisites block dependants and that independent successes are saved. Keep next-scene/new-run/restart desired state distinct from active state.

**Gate:** failure/rollback tests pass without invalid mixed states; no silent conflict fixes; empty/no-op operations are idempotent; every deferred badge is truthful. Tests A021-A033, A081-A086.

## M06: display confirmation and safe start

**Depends on:** M05.

**Deliverables:** actual Windows display group, effective state capture, transition readback, 15-second real-time confirmation, configurable timing, conservative timeout/close/provider-loss behaviour and safe-start launch flag.

Run native player tests on real supported displays. Prove process termination never persists the unconfirmed candidate. Test focus loss, time scale zero, lost presenter, changed monitor support and recovery failure. The 5-second transition deadline is distinct from confirmation duration.

**Gate:** required real-player scenarios pass or exact hardware gaps are recorded; Editor-only mocks do not satisfy this gate. Tests A027-A033, A087-A094.

## M07: unlimited partial custom presets

**Depends on:** M03-M05.

**Deliverables:** protected Default, separate per-preset XML, named partial masks, category capture expansion, applied/pending source selection, search/paging and create/duplicate/rename/delete/import/export.

Selecting a preset stages changes only; unrelated pending values survive. Default-following markers and stable IDs survive edits/migration. No automatic built-in quality preset set.

**Gate:** preset operations obey safety/validation/conflict/display rules; large libraries remain bounded in live memory; deletion does not change current settings. Tests A045-A053 and A102.

## M08: recovery, migration and external editing

**Depends on:** M03, M04, M07.

**Deliverables:** preserved originals, player-choice load recovery, automatic supported migration, newer-schema refusal, stable external file detection, debounce/rescan, real three-way merge and single-writer handling.

Inject partial writes and watcher overflows. Test external edits during dirty menus and just before save promotion. Surface old/new/local choices accurately and preserve unknown nodes. A postponed external review must block overwriting those bytes.

**Gate:** no silent loss, downgrade or guessed cause; all recovery actions are scoped and explicit. Tests A034-A044, A095-A101, A106-A112.

## M09: complete central editor and build validation

**Depends on:** M05, M07, M08.

**Deliverables:** searchable authoring/catalogue UI, duplication/new identity, category organisation, rules/groups, provider coverage, missing binding/renderer warnings, Default preview, runtime inspection and build inclusion checks.

Use supported Unity serialization/Undo and the mandated shared Editor theme. Distinguish automatic registration, draft preparation, source creation and runtime application. Editor-open is read-only. Build validation prevents unresolved required adapters, contradictory defaults and falsely supported stripped features.

**Gate:** the complete painless new-setting workflow passes using an existing adapter; no unrequested menu/source changes; theme/visual/Undo checks pass. Tests A011-A020, A063-A080, A103-A105.

## M10: graphics, performance and controls catalogue

**Depends on:** M06, M09.

**Deliverables:** real adapters for supported core Windows/Unity features and installed-pipeline settings; expanded row-level coverage ledger; runtime-safe owner scopes; extensive control rebinding and validated device behaviour.

Audit the entire catalogue, including compound rows, against actual owner features. Implement all supported meaningful controls rather than a preset-only facade. Keep unsupported/build-time/vendor/absent-owner states truthful. Rebinding uses stable IDs and a pending clone; verify duplicates, composites, cancellation and emergency navigation. Gamepad UI work is not assumed to exist in the inspected preview.

**Gate:** requested active-owner features are implemented, with per-setting readback and tests. No core rewrite for additional provider settings. Native keyboard/mouse tests pass; every claimed additional device/pipeline has evidence. Tests A081-A105 and catalogue-specific cases.

## M11: Sound contract and real-integration handoff

**Depends on:** M01, M04, M05, M09.

**Deliverables:** optional Sound registration path, typed descriptors and conditional audio catalogue, binding example, fake-provider contract tests and exact owner-side integration specification.

Do not implement a Sound engine in Settings. If a real Sound implementation is available in the selected workspace, integrate its supported APIs with readback, timing, errors and disposal. If only the inspected starter exists, document that real audio application remains unverified/unimplemented in its owner; do not call fake audio a production feature.

**Gate:** God/Settings/UI dependency matrices pass; fake Sound tests are labelled; real Sound tests are separate. Sound-alone and Settings-alone configurations remain usable. Tests A006-A010, A083-A086 and A113-A116.

## M12: complete quality, documentation and release review

**Depends on:** M00-M11.

**Deliverables:** setup/authoring/API/file-format/commands/recovery documentation, compiling version-accurate examples, package samples, complete evidence ledger, final coverage matrix, compatibility/version updates and release candidate.

Run all relevant Edit Mode and Play Mode suites, a real Windows player, the intended scripting backend/stripping configuration, UI visual checks, actual display/input/Sound scenarios where supported, failure injection and lifecycle/performance tests. Run existing God/UI regression suites for touched contracts. Account for every direct requirement and interview choice.

**Gate:** no required active-owner feature remains a placeholder; supported matrices and residual optional-owner gaps are explicit; no mandatory peer dependencies; no vendor redistribution; versions consistent. Publication, catalogue pins and live-project installation are separate user-authorised operations.

## Suggested local release progression

From the inspected starter, the first compatible feature update may be 0.2.0, followed by versioned pre-1.0 milestones as appropriate. Select numbers from actual source history. Reserve a stable release claim for the fully evidenced declared scope. A version increment is not evidence of runtime readiness.

## Verification command guidance

Use the repository's existing Windows validation runners where available. Record exact commands and output locations. A typical isolated Test Framework invocation selects the real Unity executable, isolated project, test platform and namespace filter; verify supported switches in the installed runner before scripting them.

Never substitute `-nographics`/batchmode tests for a real native display/input test. Never run a fixture that removes/updates packages or damages settings files against the user's active game/data. Test injected disk-full conditions through a fake store or isolated quota/virtual-volume fixture, not by filling the user's system drive.

## Progress discipline

After each milestone, update [Progress and Evidence](11_ProgressAndEvidence.md) with changed files, tests actually run, actual results and remaining blockers. Keep authored but unexecuted tests separate. On resumption, read that ledger and inspect Git status before acting. Do not restart from M00's baseline source and overwrite later work.
