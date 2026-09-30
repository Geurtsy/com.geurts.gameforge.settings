# Settings implementation progress and evidence

## Git release completion - 0.2.1, 30 September 2026

The earlier local-only workflow below is historical evidence, not the release procedure. Settings 0.2.1 and UI Foundations 0.8.1 require the already-published God 0.20.0 neutral contracts. Their owning GitHub repositories contain the preserved implementation and the completion changes. Candidate commits are pushed before isolated validation; publication requires the validated newer version on remote main and an immutable catalogue Git reference. Keep the consumer on its prior published version until that update is available through God. Never use a local commit, embedded package, `file:` reference or on-disk package as a completed delivery or Unity package source.

This release reads the required installed documentation 0.29.0 entry and manifest, then Technical 0.12.15, Brick Contract 1.9.0/Catalogue 0.29.0, Editor Theme 1.2.0, Diagnostics 0.3.10, Automation 0.10.0 and Folder Structure 0.13.4 from the same copy. The source and validation checkouts are isolated; the live consuming project is not edited or upgraded.

Completion changes cover synchronous runtime shutdown before service disposal, current provider categories in open Settings views, removal of owned Settings views beneath unrelated popups, explicit applied-versus-pending preset coverage, and genuine late-created EventSystem test isolation. Audio 0.3.0 supplies the optional native VCA adapters described in [SoundIntegration](../SoundIntegration.md). All checks remain in the background. See [current validation](../Validation.md) for results and the physical input, display, audible and rendered acceptance limits.

## Historical 0.2.0 implementation record

**Versions:** Settings 0.2.0, God 0.18.0, UI Foundations 0.8.0 — unpublished implementation candidate.
**User constraint:** finish the plan while excluding checks requiring control of the user's PC. No new native desktop/device tests were performed after that instruction.
**Release interpretation:** generic implementation and conditional catalogue dispositions are delivered; native certification and real Audio-owner integration are not claimed. [AcceptanceEvidence.md](AcceptanceEvidence.md) distinguishes executed tests, partial evidence, waived checks and external owner gates.

## Authoritative source and working copies

The exact required documentation copy is `C:/Users/david/Documents/GitHub/GeurtsGameForge/UNITY_TEST_GeurtsGameForge/GeurtsGameForgeDocumentation`, package 0.24.2. AI_READ_FIRST and its manifest were read first, followed by the selected Technical 0.12.13, Brick Contract 1.7.0, Catalogue 0.24.2, Editor Theme 1.2.0, Diagnostics 0.3.10, Automation 0.9.1 and Folder Structure 0.13.1 guidance from that same copy. The fetched documentation does not record its source commit locally. It was not replaced; project game-design documents were not inspected or changed.

Implementation sources are durable isolated Git checkouts under `C:/Users/david/Documents/GitHub/GeurtsSettingsImplementation/`:

| Package | Baseline | Working branch |
|---|---|---|
| `com.geurts.gameforge.settings` | `49e2dd0b66abfab63d20ca2b2c74cf049b0b76d6`, starter 0.1.0 | `codex/settings-system` |
| `com.geurts.gameforge.god` | `427bec2159a171cf811fa12792b7275f44f04b79`, 0.15.0 | `codex/settings-contracts` |
| `com.geurts.gameforge.userinterface` | `35fcef15cee9b91f3eee8ebb0d1ecdbcad5447eb0`, 0.7.0 including editable draft work | `codex/settings-bindings` |

An external package-update operation replaced earlier uncommitted implementation files in the original source locations. The implementation was recovered from recorded edits, retested, then isolated and checkpointed in these checkouts. The recovery snapshot under `.local/SettingsRecovery` is archival and is not the current source. Original dirty source locations were preserved. Final God history includes main through `316f628` (0.17.0); the neutral Settings contracts are therefore versioned as 0.18.0 rather than colliding with main 0.16/0.17. The isolated delivery branches are merged locally to main after validation; no external repository is updated. Git origins in the delivery checkouts point to local source repositories; they are not publication targets.

## Milestone disposition

| Milestone | Implemented delivery | Evidence / remaining boundary |
|---|---|---|
| M00 | Authoritative source/dependency inventory, baseline, source isolation and protected-file hashes | Exact environment below; baseline fixture issues recorded separately. |
| M01 | God-neutral immutable contracts, lifecycle, provider connections, registration/disposal | God-only, Settings-only and UI-only compile/test matrices; stripped core player. |
| M02 | Typed definitions, separate state facets, explicit effects and game receiver | Transaction tests; authored receiver/sample in Mono and IL2CPP players. |
| M03 | Schema-1 XML, bounded store, writer lease, guarded promotion, backups and unsaved state | Windows race, I/O injection, separate-process lock and fresh-process reload tests. |
| M04 | Generated/manual bindings, reset, Apply/Cancel, editable dialogs, category filter and dirty exit | UI binding/navigation regressions; native layout/focus checks waived. |
| M05 | Common conditional rules, dependency order, partial success, linked/coherent groups and activation hooks | Failure, restore, late completion, provider loss and deferred state tests. |
| M06 | Windows mode/monitor/size/refresh coordinator, HDR, consent deadlines, safe start and fallback | Consent/clock/group model tests; actual display/HDR/focus checks waived. |
| M07 | Protected Default and unlimited partial custom preset CRUD/import/export/recovery | 1001-file library test, explicit selection snapshots, fingerprints and deletion preservation. |
| M08 | Scoped recovery, trusted migration, watcher/polling, external three-way review and race preservation | Migration, corruption, merge, partial-write, drift, writer and replacement-race tests. |
| M09 | Central themed authoring, metadata refresh, baseline preview/adopt, categories/groups/rules, required-owner/renderer build gates | Required connected-source test and player assets; native Editor workflow checks waived. |
| M10 | Explicit engine, display, camera/terrain, conditional URP/Volume and input providers | All C001–C178 rows have a concrete disposition. Optional absent algorithms are not fake controls. Native effects/device checks waived. |
| M11 | Optional Sound contract, fake-provider test and exact owner-side integration handoff | Local Audio 0.2.0 FMOD source has cached auto-saving preference APIs but lacks transactional effective readback/restoration and single-writer adoption. Real integration remains an Audio-owner gate. |
| M12 | Setup/API/storage/commands/recovery docs, compiling sample, player probes, evidence and version updates | Implementation candidate only. Partial acceptance variants, native certification, publication/catalogue pins and live installation remain explicitly separate. |

## Final executed checks

Environment: Windows; Unity **6000.3.24f1**; Input System **1.20.0**; URP **17.3.0**, **Renderer2D** with no renderer features; licensed Odin **4.0.2.4**, Quantum Console **2.6.7**. Full players use Windows x64 shared platform build settings, Mono or IL2CPP, Medium stripping for IL2CPP. The core-only player is a non-development IL2CPP build without UI, Audio, Diagnostics, Scene Loading or URP.

All paths below are relative to the integration repository's `.local/SettingsValidation/Evidence/`:

- `God018/EditMode.xml`: **495 total, 489 passed, 0 failed, 6 skipped**. Includes all touched God/UI Editor regressions, Settings/URP tests, final replacement-race injection, separate-process writer exclusion, compatible migration, safe-start binding preservation, composite/context rebinding, required prefab provider validation and late coherent-group recovery.
- `God018/InputFinal.xml`: **8/8 passed**, including the final equivalent reordered-modifier chord conflict test added after the full suite. This final code also passed the 76-test core-only suite and full player builds.
- `God018/BoundaryGraphics.xml`: **76/76 passed** with Settings/God and licensed tools, without optional peers or URP. God-only and UI-only compile logs both end with exit **0**.
- `FinalPlay/PlayMode.xml`: **39 total, 37 passed, 2 failed**, on the prior God 0.16 candidate before the God 0.17 Editor changes and 0.18 version integration. The same existing native PanelEventHandler setup failures remain in `HostRefreshPlayModeTests`; they need the desktop/native environment excluded by the user. They are not converted to passes or removed from tests.
- `Windows-Mono2x/build.txt`, `Windows-IL2CPP/build.txt`, `BoundaryPlayer/build.txt`: **Succeeded; 0 errors, 0 warnings** each.
- Full players: `Player/Evidence/player-tests.txt` and `reload.txt` passed Stage/Apply/save/Cancel/preset export, real applied receiver/sample behavior and a fresh-process saved reload. The source probe and final build logs identify the assertions; the result text is intentionally compact.
- Core-only release player: `BoundaryPlayer/Player/Evidence/core.txt` and `reload.txt` passed Stage/Apply/save and a new-process reload with optional peer packages absent.
- The library test created **1001** custom files and requested a bounded page. Its final post-GC retained-heap delta was **-724992 bytes**, a noisy retained-memory observation, not peak memory. **1000** warmed idle watcher checks allocated **0** managed bytes on the test thread; no whole-game allocation claim is made.

The initial God 0.18 core-only `-nographics` run passed 75/76; the remaining Editor-window test required Unity graphics initialization. The subsequent hidden batch run with graphics passed 76/76 without desktop control.

The six inherited skips consist of two Windows symbolic-link privilege cases (error 1314), three tests requiring the dedicated untitled-scene fixture and one bootstrap test requiring its dedicated scene/console setup. Earlier failed iterations remain in Evidence; the final results above supersede them for their matching code/tests. Earlier native checks predate the final changes and do not certify this implementation candidate.

## Preservation and delivery boundaries

No desktop automation, live scene editing, package installation or live Build Profile change was performed in this completion pass. Tests/builds use isolated copied projects and headless players with display effects excluded.

Of **196** initially hashed live files, **190** still match. Six independent changes were preserved: manifest.json, packages-lock.json, Menu.asset, MainMenu.asset, SettingsDemoOrdered.asset and Diagnostics' project preference JSON. They were already changed independently; none was reverted to make the preservation check appear clean. AGENTS, the selected documentation and protected scenes remain unchanged. `ProtectedDriftFinal.json` records the exact paths.

No package release was published, catalogue pin changed, or live project switched to these sources. The default merge preference does not authorize overwriting unrelated dirty package checkouts. These isolated sources, their commits and validation probes form the reviewable delivery. Licensed assets, Library caches, player preferences and binaries are not package contents.

See [CatalogueCoverage.md](CatalogueCoverage.md) for every conditional feature and [AcceptanceEvidence.md](AcceptanceEvidence.md) for verification limits. The original 18-document plan remains unchanged under `Specification/`.