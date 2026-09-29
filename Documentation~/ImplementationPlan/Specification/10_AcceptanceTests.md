# Acceptance Tests

**Plan version:** 1.0.0  
**Delivery state:** All scenarios below are specifications, not executed tests. No Unity test result is claimed.

## Execution rules

Use an isolated Windows Unity project and isolated settings root. Record exact Editor patch, package commits, scripting backend, render pipeline, display devices and input devices. Pure state/codec tests should be automated; actual display, input, audio and visual claims require the stated real environment.

Each scenario requires reproducible setup, action, assertions and an evidence path. Split a scenario into multiple test methods where appropriate. Failure injection is preferable to damaging the user's system: never fill their drive, corrupt their actual preferences or uninstall packages from their active project.

`Automated` means a proposed unit/Edit Mode/Play Mode test using an appropriate fixture. It is not evidence that a test is authored or passing. A scenario marked `Player` requires the built Windows player, not only an Editor simulation.


## Lifecycle and optional dependencies

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A001 | God-only dependency | Editor + player | Build Settings with God and licensed external tools, with UI, Sound, Diagnostics and Scene Loading absent. | Core loads without a peer assembly reference; missing presentation/owner features are explicit, not replaced with fallback systems. |
| A002 | Repeated start and stop | Automated | Start, stop, restart and stop before start; inject a partially failed start. | One service per context; acquired resources unwind; Stop is idempotent and does not erase saved data. |
| A003 | Domain reload disabled | Editor + Play Mode | Enter and exit Play repeatedly with domain reload disabled. | No stale static state, duplicate subscriptions, surviving watcher or second input lease. |
| A004 | Missing prerequisites | Editor | Use isolated fixtures missing/incompatible God, Odin or Quantum Console. | A concrete prerequisite failure is reported; no substitute inspector, console or invented package identifier. |
| A005 | Brick identity preservation | Automated + player | Inspect existing Settings identity, lifecycle metadata and stripping roots. | Existing package identity remains; duplicate brick identities fail; the brick survives the intended stripping configuration. |
| A006 | Late optional provider | Automated | Start Settings before a provider and then reverse the order. | Both orders register definitions once; one registry accepts multiple distinct providers without generic capability collisions. |
| A007 | Provider becomes unavailable | Automated | Stop/remove an optional provider with saved values, presets and pending edits. | Values remain inert and preserved; availability explains the loss; no absent provider code executes. |
| A008 | Registration has no effects | Automated | Register descriptors, open the central editor and prepare UI drafts. | No gameplay apply, save, package install, source-asset change or manually authored menu rearrangement occurs. |
| A009 | Duplicate setting identity | Automated | Publish colliding IDs or change an owner for an existing ID. | Registration rejects ambiguity with owner-specific diagnostics; it never adopts a last-writer-wins default. |
| A010 | Disposal failure isolation | Automated | Make one provider token throw during teardown. | Other owned resources still release; callbacks after stop are ignored; failure is logged once with context. |

## Definitions and basic state

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A011 | Pending, Apply and Cancel | Automated + UI | Stage a value, cancel it, then stage and apply it. | Staging has no effect; Cancel restores the displayed committed desired state; Apply invokes the appropriate adapter once. |
| A012 | Default-following provenance | Automated | Save an explicit value equal to Default, compare with Reset to Default, then change authored Default. | An explicit override remains an override; a reset follows the new Default. Equality alone never infers provenance. |
| A013 | Runtime/source isolation | Editor + player | Change player settings during Play, then exit Play and inspect assets. | Player edits never mutate ScriptableObject definitions, source defaults, scenes or UI authoring assets. |
| A014 | Invalid definition | Editor + automated | Author missing ID/description/default, incompatible type, invalid range or contradictory rule. | Validation identifies the exact definition/field and blocks required invalid build content. |
| A015 | Editor-only new setting workflow | Editor + player | Create a sample Enemy Aggression definition using an existing adapter; connect generated and manual controls. | The setting stages, applies, resets, saves and reloads without changing Settings core or writing another adapter. |
| A016 | New behaviour extension | Automated + player | Implement one game-owned behaviour adapter for a previously unsupported effect. | No core modification is needed; supported timing/readback/failure contracts are documented and tested. |
| A017 | Binding initialisation | Automated | Create a late receiver and open a second view after settings have been applied. | Each receives the current appropriate value/state immediately, not only subsequent changes. |
| A018 | Duplicate asset identity | Editor | Duplicate through the central editor and through Unity asset duplication. | The explicit tool generates a new stable ID; accidental copied IDs are detected without rewriting saved identities silently. |
| A019 | Typed validation | Automated | Try NaN, infinity, wrong enum/choice ID, overflow, culture-specific decimals and out-of-range input. | Known invalid values are rejected with useful messages; no implicit type coercion or hidden clamping is committed. |
| A020 | Reset every setting | UI + automated | Reset a numeric, boolean, choice, compound input and provider setting individually. | Each stages its default-following state; other pending settings remain; Cancel restores the previous desired state. |

## Apply, linked groups and timing

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A021 | Editable conflict dialog | UI + automated | Stage two mutually exclusive values and open the conflict request. | Both names, values and reason are visible and editable; revalidation occurs; no silent auto-correction. |
| A022 | Whole candidate prevalidation | Automated | Stage several valid values and one globally inconsistent candidate. | No adapter runs until the complete projected configuration is valid; unrelated drafts remain available. |
| A023 | Independent partial success | Automated | Apply two independent settings and fail one adapter. | The successful change stays active; the failed change remains pending with its exact failure. |
| A024 | Partial persistence | Automated + process restart | After partial success, save and restart the isolated player. | Only accepted desired changes are persisted; failed settings retain previous saved values; the pop-up distinguishes outcomes. |
| A025 | Failed prerequisite closure | Automated | Fail a prerequisite needed by two dependent changes while another independent setting succeeds. | Dependants do not apply into an invalid mixed state; the independent change persists; skipped edits stay pending. |
| A026 | Linked group restoration | Automated | Fail the second operation in a linked group after the first has changed state. | Restore the group snapshot and leave its edits pending; independent successful groups remain saved. |
| A027 | Incomplete group rollback | Automated + UI | Make the restore operation fail or return an unknown readback. | Do not claim full restoration or save guessed state; identify unknown actual values and advise restart/safe start. |
| A028 | Unconfirmed display exclusion | Automated | Apply a display candidate while a separate volume/control change succeeds. | The independent change can save without including any display candidate or candidate backup. |
| A029 | Confirmed display acceptance | Player + automated | Confirm Keep Changes after actual display transition/readback. | Only the confirmed, supported effective configuration becomes committed and eligible for normal persistence. |
| A030 | Display timeout rollback | Player + automated clock | Do not respond to the confirmation. | At expiry the previous working group is restored if possible; no candidate is persisted; failure is reported truthfully. |
| A031 | Termination during display trial | Separate process | Terminate the player before confirmation and relaunch. | The trial display values were never made the normal save and are not restored as an accepted configuration. |
| A032 | Operation serialisation | Automated + UI | Double-click Apply and request reload/another display change during an operation. | Operations do not interleave; controls show real busy status; queued/rejected requests have deterministic outcomes. |
| A033 | Desired versus effective | Automated + player | Apply immediate and deferred settings, then Cancel later pending edits. | Committed/persisted desired values and effective runtime values remain distinct; deferred values retain a truthful activation badge. |

## Storage and recovery

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A034 | First launch | Automated + player | Start with no current-settings file. | Validated defaults are used without corruption alerts or unnecessary initial writes; no PlayerPrefs access. |
| A035 | XML round trip | Automated + separate process | Round-trip all supported types, Unicode names, choice IDs and default-following states. | The user-editable UTF-8 schema preserves semantics and loads in a new process using invariant parsing. |
| A036 | Storage ownership | Automated | Save player options alongside existing God and UI Appearance preferences. | Only the selected GameSettings root changes; God JSON, UI preferences, package enabled state and source defaults remain untouched. |
| A037 | Confirmed full-volume error | Injected + isolated volume | Simulate the platform disk-full result and corroborated insufficient space at the actual target. | Pop-up names the saving failure, explains free-space/retry action and unsaved state; no automatic backup/preset deletion. |
| A038 | Permissions and locks | Injected + Windows | Deny access, mark read-only or hold a file lock. | The verified cause is reported rather than mislabelled as disk full; no automatic privilege elevation. |
| A039 | Unknown write failure | Injected | Throw an unmapped I/O failure and make the space query inconclusive. | Cause remains Unknown; useful details/retry/restart advice appear without fabricated diagnosis. |
| A040 | Failure before promotion | Injected | Fail serialisation, temporary write, validation or flush before replacement. | The previous current file is intact and still loadable; runtime Applied Not Saved state is accurate. |
| A041 | Backup and replacement | Automated + Windows | Save repeatedly, verify three retained valid versions, then fail required backup creation. | Successful writes preserve prior content; backup failure blocks destructive replacement; unresolved originals are not rotated away. |
| A042 | Player-choice corruption recovery | Player + automated | Break an existing XML file and start the game. | Temporary defaults, preserved original and Restore/Reset/Retry choices appear; no silent saved-file replacement. |
| A043 | Scoped recovery choice | Automated + UI | Retry after repair; separately reset current settings or recover one damaged preset. | Each operation affects only its selected document; current reset never deletes presets; Cancel leaves source bytes unchanged. |
| A044 | Automatic supported migration | Automated | Load an older supported schema with renamed IDs, new settings and one unconvertible value. | Original is backed up; deterministic conversions preserve choices; new settings follow Default; unsafe conversions are flagged, not discarded. |

## Presets

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A045 | One protected Default | Automated + UI | Enumerate presets and try rename, overwrite, import-over or delete of Default. | Exactly one developer Default is protected; there is no automatic built-in quality-preset collection. |
| A046 | No artificial preset count | Automated + stress | Create a large library beyond common fixed-list sizes. | Creation is storage-limited rather than count-limited; names and stable IDs remain valid. |
| A047 | Partial selection snapshot | Automated + UI | Save one setting, a category and Select Everything; later add a new setting to the category. | Explicit IDs captured at save determine contents; old partial presets do not acquire later category members silently. |
| A048 | Preset load stages only | Automated + UI | Load a partial preset while unrelated menu edits are pending. | Only selected entries stage; unrelated edits survive; no game effect or save occurs before Apply. |
| A049 | Applied versus pending source | Automated + UI | Save both sources with immediate, failed, deferred and display-trial states present. | Known effective values populate Applied; desired plus drafts populate Pending; pending is default; unknown/unconfirmed states are explained and excluded. |
| A050 | Preset names and identity | Automated + UI | Duplicate and rename a preset; attempt duplicate/case-variant names and reserved Default. | Duplicate gets a fresh ID; rename retains filename ID; ambiguous names require resolution, not silent replacement. |
| A051 | Import and export | Automated + Windows | Import a compatible partial preset, a foreign game file and an ID collision, then export. | Validation and explicit compatibility/rename handling protect existing content; imported files are copied, not watched at arbitrary paths. |
| A052 | Delete scope | Automated + UI | Cancel and then confirm deleting one custom preset. | Cancellation changes nothing; confirmation removes only that preset and never changes active/current settings. |
| A053 | Preset dependency checking | Automated + UI | Save a partial preset needing an outside prerequisite; load into compatible and incompatible configurations. | External requirements are reported; load revalidates the combined target and uses the normal editable conflict dialog. |

## Shared UI bindings

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A054 | Two views, one draft | UI + automated | Edit one setting through a generated control and a manual control in different views. | Both reflect the same pending state and error/reset information without duplicated saved values. |
| A055 | Silent hydration | Automated + UI | Use SetValue/ValueChanged for initial hydration and service updates. | No UserChanged callback or adapter invocation is produced by model-to-view refresh. |
| A056 | Early-apply listener detection | Editor + player | Connect a Settings value channel to a direct legacy gameplay/Sound listener. | Validation identifies the bypass; the supported binding routes player edits to Stage, never directly to effects. |
| A057 | All required control renderers | UI + player | Exercise bool, integer, float, choices, numeric text, input binding and custom compound renderers. | They use the same service and reset/validation contract; unsupported renderers show an actionable error. |
| A058 | Dirty exit choices | UI + automated | Leave through Back, Escape, close and quit with unapplied edits. | Apply/Discard/Keep Editing is offered; failed Apply keeps relevant edits visible; no silent loss or implicit application. |
| A059 | Modal editing and navigation | UI + player | Edit a conflict, dismiss an error and return from Settings opened above Pause/Main. | Input remains correctly scoped, focus returns, calling screen/pause state is preserved and no navigation reentrancy occurs. |
| A060 | Missing presenter | Automated | Remove the presenter before a confirmation/recovery operation and during a display trial. | Actions needing consent do not proceed; trial rolls back; structured error/request remains inspectable without an invented fallback menu. |
| A061 | Invalid choice presentation | UI + automated | Supply an unavailable choice or out-of-range value to an existing UI channel. | The wrapper shows unavailable/invalid state rather than presenting the first choice or clamped display as the accepted setting. |
| A062 | Existing UI preservation | Editor + regression | Adopt a new real Settings screen into a customised menu. | Old demos/UXML are not overwritten; Appearance immediate-save and source authoring persistence retain their existing contracts. |

## Editor, builds and controls

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A063 | Opening editor is read-only | Editor + file diff | Open/reopen Settings from the menu and God while enabled and disabled. | No files, folders, scene objects, package operations or gameplay changes are produced simply by opening. |
| A064 | Draft creation and cancellation | Editor | Prepare an editable setting/menu draft, cancel it, then explicitly create it. | Preparing/cancelling creates no source files; final creation validates paths and never overwrites unrelated content. |
| A065 | Undo and asset persistence | Editor | Create, edit, duplicate, organise and undo supported authoring changes. | Unity-supported Undo/dirty recording preserves asset identity and values; runtime player data is separate. |
| A066 | Shared Editor theme | Editor visual | Inspect the central window and owned inspectors in light/dark hosts and narrow docks. | Shared Forge theme and Odin workflows remain legible; errors are not green; no copied local palette or clipped important controls. |
| A067 | Build validation | Editor automated | Build with missing required adapters, duplicate IDs, contradictory defaults or an unresolved required renderer. | Build validation reports exact actionable failures; optional absent owners remain explicit rather than fake implementations. |
| A068 | Authored defaults export | Editor + player | Change source defaults and build, with unrelated God config present. | Only intended authored defaults enter the player; runtime save data and unresolved temporary drafts are not packaged. |
| A069 | Assembly separation | Static + compile | Inspect runtime references and build Settings with each optional peer absent. | No UnityEditor/theme or peer implementation leaks into Settings runtime; licensed external references remain real and required. |
| A070 | Workspace boundaries | File diff | Run authoring/validation against a fixture containing custom agent guides and managed docs. | Existing AGENTS, managed reference snapshots, unrelated files and live project scenes remain unchanged. |
| A071 | Navigation without changing simulation | Player | Open Settings from paused and unpaused callers, then close it. | The caller controls time scale; Settings does not unpause or resume gameplay implicitly. |
| A072 | Shared input suspension | Player + automated | Overlap Settings, another UI popup and Quantum Console input leases. | Closing one owner never releases another owner’s suspension; UI input stays usable and only owned gameplay maps restore. |
| A073 | View disposal | Automated + player | Close/reopen views and disable hosts repeatedly. | Bindings, refresh callbacks and input resources release; one user edit causes one staged change. |
| A074 | Keyboard and mouse navigation | Native Windows player | Use tab/shift-tab, text entry, pointer, dropdown, reset and modal controls. | Visible focus and native input reach all actions; text-entry keys do not trigger gameplay or rebind unexpectedly. |
| A075 | Gamepad support evidence | Native Windows player | Exercise the supported gamepad’s settings navigation and capture through the real Input System. | Every claimed route works in player; absent preview support is implemented or explicitly not claimed, never inferred from mouse tests. |
| A076 | Rebinding is pending | Automated + player | Capture a new action binding, inspect active controls, then Cancel/Apply. | The live action stays unchanged before Apply; Cancel drops the candidate; Apply validates and commits by stable identity. |
| A077 | Capture cancellation | Automated + player | Timeout, Escape/back, device disconnect or host release during capture. | Previous binding survives; capture resources release; no accidental next-event application. |
| A078 | Stable binding IDs | Automated + player | Reorder action maps/bindings and load the same saved overrides. | Stable action/binding identifiers, not array indices or labels, select overrides; missing IDs remain flagged/preserved. |
| A079 | Contexts, composites and chords | Automated + player | Rebind composite parts, modifiers and shared keys in overlapping/non-overlapping action contexts. | Only real concurrent conflicts are flagged; both affected actions are editable; unsupported composite shapes fail clearly. |
| A080 | Recovery menu controls | Native Windows player | Save unusable navigation overrides and relaunch with safe start. | Known recovery navigation reaches Apply/reset without permanently changing saved controls until explicit acceptance. |

## Adapters, timing and native display

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A081 | Actual adapter readback | Player + automated | Set each implemented catalogue value and read its real owner state. | Reported Effective matches the effect; an unimplemented property cannot report success. |
| A082 | Availability and defaults | Automated + UI | Remove a hardware/render feature, toggle prerequisite and change authored hide/disable policy. | Reason and UI state agree; saved entries survive; not implemented is distinct from unsupported. |
| A083 | Supported activation timing | Editor + automated | Assign unsupported timing or mixed timing within one linked group. | Authoring validation rejects it; the adapter’s supported lifecycle, not the label alone, determines behaviour. |
| A084 | Explicit scene/run events | Automated + player | Emit selected scene activation and new-run boundaries, including duplicate/failed transitions. | Only successful appropriate boundaries activate deferred values once; opening a menu or loading additively is not guessed to be a new run. |
| A085 | Timeout and late callback | Injected | Delay an adapter past timeout, stop it and deliver its callback later. | State stays serialised and truthful; late work cannot silently mutate the next transaction; unrestorable state is flagged. |
| A086 | Provider loss during apply | Injected | Withdraw a provider while it owns pending or deferred work. | Known successes and failures remain separate; no stale capability call or guessed saved outcome. |
| A087 | Display transition verification | Native Windows player | Request a supported resolution/mode/refresh change and observe frame-delayed completion. | Readback precedes confirmation; transition timeout is distinct from the 15-second confirmation timer. |
| A088 | Unscaled real-time clock | Native player + fake clock | Run display confirmation at time scale zero and under long frame delays. | Timer is independent of game time; elapsed deadlines are handled immediately when execution resumes without claiming execution during a frozen process. |
| A089 | Focus loss | Native Windows player | Alt-tab during the countdown and regain focus. | Time does not reset/pause; expired candidates are not accepted automatically. |
| A090 | Presenter loss during trial | Player + injected | Destroy the host, disable UI or close its presentation during a trial. | Conservative rollback is attempted and unsaved display state is not accepted. |
| A091 | Monitor/feature changes | Hardware + injected | Remove the previous monitor or make its mode/output capability unavailable. | Use a validated reachable conservative fallback when necessary and say the exact previous state could not be restored. |
| A092 | Safe-start preservation | Separate process | Launch with the documented flag, inspect current file/presets, then exit without applying. | Temporary conservative display/recovery controls are used; original files are byte-preserved. |
| A093 | Safe-start limitation | Documentation + fixture | Review a failure before Settings initialisation or graphics-device creation. | Documentation does not promise this managed option repairs pre-initialisation failures; no OS/driver mutation is attempted. |
| A094 | Display compound ownership | Native player + UI | Try linked mode, size, refresh, monitor and output choices. | Only supported platform operations are offered; no assertion that one Screen API controls arbitrary monitors; group readback/rollback stays coherent. |

## File hardening and external changes

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A095 | Secure XML | Automated | Supply DTD/entity/external-schema/type-loading payloads. | Parsing rejects them without network/file entity access or type execution; no partial data application. |
| A096 | Bounded untrusted input | Automated | Exceed configured bytes, depth, nodes and string lengths; submit duplicate IDs. | Explicit size/format failure without truncation, unbounded memory use or silent last-entry overwrite. |
| A097 | Path containment | Windows + automated | Try traversal, absolute names, reserved Windows names and reparse-point changes. | Preset display names never become paths; filesystem writes remain within the selected validated root. |
| A098 | Single writer | Separate processes | Start a second process targeting the same game options root. | Second process is clearly read-only and does not migrate or mutate presets; first process releases its lock on exit. |
| A099 | Known external drift before save | Automated race fixture | Change current-file bytes after the expected fingerprint is captured. | Known mismatch stops overwrite and enters review; existing external bytes are preserved. |
| A100 | Final replacement race | Windows race fixture | A non-cooperating editor changes the file after the final precheck. | Actually replaced bytes are retained and checked; unexpected content is preserved/reported; no false atomic compare-and-swap guarantee. |
| A101 | Unknown and future data | Automated | Round-trip unknown optional-owner entries; load a newer unsupported schema. | Unknown safe data remains inert and preserved; future schema is read-only and never downgraded automatically. |
| A102 | Large preset library | Stress + profiler | Index and search a large preset collection with a bounded visible page. | No arbitrary preset count cap; lazy loading and bounded live memory are measured, with evidence rather than invented timings. |
| A103 | Stripping and serialization | Windows player | Build the intended backend and stripping level with provider/codec registration. | Required types survive; no reflection-only dependency is lost; assets, binding references and custom codecs work in player. |
| A104 | Idle and mutation costs | Profiler | Measure Settings idle after warmup, then author/apply many options. | No unnecessary per-frame allocations; timers/watchers are scoped; batch work does not repeatedly scan scenes or rewrite every asset. |
| A105 | Visual evidence | Manual Windows Editor/player | Inspect narrow/wide layouts, scaling, long text, every dialog and disabled state. | Readable reachable controls, truthful labels and focus are documented with real captures; compile success is not presented as visual verification. |
| A106 | Watch coalescing and own writes | Automated + Windows | Generate repeated events for one external edit and perform a framework save. | One review request per stable external version; no self-write feedback prompt loop. |
| A107 | External partial write | Automated + Windows | Write XML in chunks and hold it briefly before completing. | Debounced bounded retries avoid importing partial bytes; persistent failure gives useful recovery information without silent replacement. |
| A108 | Watcher loss/rescan | Injected + Windows | Overflow the watcher or make it unavailable, then change files. | An explained rescan/degraded poll recovers detection; no arbitrary edits apply silently. |
| A109 | Non-overlapping three-way merge | Automated + UI | From one recorded ancestor, change mouse sensitivity in menu and shadows externally. | Both independent changes survive in the pending review; neither side replaces the whole configuration. |
| A110 | Overlapping merge choices | Automated + UI | Change the same ID differently on both sides; separately make both sides equal. | Different values show both sources and manual choice; equal changes do not generate a fake conflict. |
| A111 | Reset/deletion merge semantics | Automated | Externally remove an override while menu changes that ID; delete a selected preset while its draft is open. | Deletion/default-following is a real change with a recoverable conflict; no guessed replacement or accidental current-setting reset. |
| A112 | Postponed external review | Automated + UI | Postpone review, make additional runtime changes and attempt to save. | External bytes cannot be overwritten until resolved; active unsaved changes and restart risk remain explicit. |

## Sound and command policy

| Test | Name | Required surface | Setup and action | Required result |
|---|---|---|---|---|
| A113 | Sound optional contract | Compile + automated | Compile Sound and UI without concrete Settings references; run Settings without Sound. | Neutral contracts/optional hooks preserve independent operation; no duplicated player storage or audio engine. |
| A114 | Real audio effect | Windows player + actual Sound | Apply volume/output options through UI and Settings to a real supported audio backend. | Audio changes only after Apply; readback, reset, partial failures and persistence work through the owner. A fake provider cannot pass this test. |
| A115 | Audio coverage honesty | Static + player | Inspect Audio starter, provider status and unavailable catalogue entries. | A starter or simulated contract provider is never called a production Sound implementation; real owner work and gaps are visible. |
| A116 | Quantum Console policy | Player + automated | Exercise permitted read-only/mutation routes with Diagnostics present, absent and disabled. | Existing classification/cheat/fallback policy governs actual execution; Settings never adds an unchecked executor or bypass to make commands appear functional. |

## Decision traceability

| Source decision | Principal acceptance scenarios |
|---|---|
| D01-D03: Windows, comprehensive extension | A014-A019, A074-A082, A094, A103-A105; all catalogue rows receive a disposition |
| D04/D13 and Q01/Q18: owner boundaries and easy UI | A006-A010, A015-A017, A054-A062, A113-A115 |
| D05/D06 and Q04/Q14/Q16/Q17: apply, partial results, timing | A011-A013, A021-A033, A081, A083-A086 |
| D07 and Q15: display/recovery | A027-A031, A060, A080, A087-A094 |
| D08 and delegated Q19 recommendation: conflicts/rules | A014, A019, A021-A022, A025-A026, A053, A079 |
| D09/D12 and Q03/Q05/Q09/Q10/Q11 | A034-A044, A051-A052, A095-A101, A106-A112 |
| D10/D11 and Q02/Q13 | A012, A020, A045-A053, A102 |
| Q06: no multiplayer scope | A001, A069, A113; static dependency/scope review excludes authority/replication work |
| Q07/Q08: editor and unavailable values | A014-A020, A061, A063-A070, A082, A101 |
| Q12: dirty menu exit | A058-A060, A071-A073 |

## Per-catalogue test expansion

For every implemented setting, add tests for its default, accepted range/choices, reset provenance, invalid input, staged versus effective value, correct owner application/readback, saved reload, unavailable state, dependencies, activation timing and meaningful failure. Compound catalogue entries must expand to individually addressable child definitions where the player can edit them separately.

An aggregate row marked Verified requires evidence for all its claimed children. One working master volume does not verify output device selection, microphone gain or voice-chat controls. A graphics quality dropdown does not verify granular shadow controls.

## Additional release checks

Verify matching package manifest/runtime/changelog versions, unchanged stable asset identities, explicit licensed dependency prerequisites, no redistributable vendor assets, pinned source metadata and absence of unrequested changes to God package-management semantics. Run existing God and UI regressions for affected public contracts.

The release record must separate: tests authored, tests executed, passes, failures, skipped tests and unavailable environments. A static check, fake provider, catalogue entry or manually written success statement is not a substitute for its corresponding runtime evidence.
