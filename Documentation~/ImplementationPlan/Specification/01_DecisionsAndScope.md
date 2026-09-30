# Decisions and Scope

**Version:** 1.0.0  
**Authority for feature intent:** This conversation through 29 September 2026. The final user request delegates remaining choices to recommended defaults.

## Goal

A cross-game settings framework that exposes every meaningful, supported setting of the systems actually present, including highly granular graphics, performance, sound and controls, plus easily added game-specific settings. A finite starter catalogue must not become a hard-coded ceiling.

## Direct requirements

| Identifier | Requirement |
|---|---|
| D01 | Windows is the only supported development/player platform for this plan. |
| D02 | Extensive graphics, performance, audio and control coverage; no dedicated accessibility-settings feature/category in scope. |
| D03 | Custom settings, including non-player-character behaviour, must be easy to author in the Unity editor without modifying Settings core. |
| D04 | Settings owns definitions/value management, validation, persistence and change coordination. UI owns presentation. Sound owns real audio behaviour and offers easy hooks into Settings and UI. |
| D05 | Apply commits proposed edits; Cancel discards unapplied edits. No routine immediate application from menu changes. |
| D06 | Minimise restarts; clearly identify settings saved but waiting for restart. Never restart automatically. |
| D07 | Risky display changes require Keep Changes/Revert and a real-time rollback countdown. Default 15 seconds, adjustable in the Unity editor. |
| D08 | A conflict dialog shows both conflicting settings, values and reason and permits editing either/both. Never silently change one to fix another. |
| D09 | Save locally to the device in human-readable, user-editable files. Do not use Unity PlayerPrefs. No cloud or in-game player profiles. |
| D10 | Unlimited named user-created presets, no artificial count limit, plus exactly one protected developer-defined Default preset. |
| D11 | Every editable setting has Reset to Default, which stages its default through the same Apply/Cancel workflow. |
| D12 | Errors use a pop-up, state known causes, check for insufficient disk space when saving fails, explain remedies, and advise restart without hiding possible loss of unsaved changes. |
| D13 | Reuse the user's existing and in-progress UI extensions; painless binding is a release requirement, not a later convenience. |

## Confirmed interview choices

| Question | Choice | Binding decision |
|---|---|---|
| Q01 | C | Automatic settings-menu generation and manually authored layouts use the same bindings. |
| Q02 | B | Presets include player-selected categories/individual settings, with Select Everything. Unselected settings are unchanged. |
| Q03 | B | For an unreadable file, use temporary safe defaults and let the player choose restore backup, reset, or retry after repair. Preserve the damaged original; no unapproved replacement. |
| Q04 | B | Keep independent changes that apply successfully; failed edits remain pending. |
| Q05 | A | Automatically migrate compatible files after backing up originals, preserve choices, default new settings and flag unconvertible values. |
| Q06 | A | Local settings only. Defer multiplayer authority hooks and synchronisation. |
| Q07 | B | Central Settings editor plus directly editable ScriptableObject assets. |
| Q08 | C | Unavailable-state presentation is configurable per definition; default disabled with explanation. Preserve saved/preset values. |
| Q09 | C | Detect external edits, prompt for review and also offer manual reload. Never apply external edits silently during a session. |
| Q10 | B | Merge non-overlapping file/menu edits; resolve differing edits to one setting individually. |
| Q11 | B | One current-settings file and one separate file per custom preset in a Presets folder. |
| Q12 | B | Leaving dirty settings asks Apply Changes / Discard Changes / Keep Editing. |
| Q13 | C | Saving a preset offers Applied Settings or Pending Configuration; pending is selected by default. Saving a preset does not apply it. |
| Q14 | A | Save successful changes after a partial Apply; keep previous saved values for failures. Unconfirmed display changes are not saved. |
| Q15 | B | A safe-start launch option uses temporary conservative display and default menu controls without deleting saved settings or presets. |
| Q16 | B | Editor-configurable activation timing: after Apply, next scene, next run/new game, or game restart, subject to adapter support. |
| Q17 | B | Explicit linked groups are the narrow all-or-restore exception. Failure restores that group if possible; independent successes remain and are saved. |
| Q18 | B | Optional peer hooks automatically register settings; the central editor controls menu exposure. Registration itself does not apply values or rearrange manual menus. |

## Recommended decisions selected under delegation

These are selected design decisions for this plan, not claims that the user individually voted on each one.

| Identifier | Recommended selection and reason |
|---|---|
| R01 | Q19 B: editor-authored Requires, Incompatible With and Dependent Range rules, plus custom validators for specialised cases. Reuse one validation engine everywhere. |
| R02 | UTF-8 XML schema 1 for current values and presets; a replaceable codec interface leaves later formats possible without implementing several formats now. |
| R03 | Device-local means one configuration for this game's local Windows account, not a machine-wide administrator-owned file and not in-game user profiles. |
| R04 | Reuse God's JSON only for brick/developer configuration. Store player options separately under `Application.persistentDataPath/GeurtsGameForge/GameSettings/`. No replacement of God's existing settings store. |
| R05 | Stable owner-qualified setting identifiers, stable choice/action/binding identifiers and explicit migrations. Renaming visible labels never renames saved keys. |
| R06 | Keep Default, Committed desired, Effective runtime, Pending edits and Persisted state separate. Deferred values and failed saves must never be mislabelled active/saved. |
| R07 | Three rotating validated backups per mutable current/preset file, configurable in the editor. Preserve migration originals and unresolved conflict/corruption copies separately; never auto-prune those unresolved copies. |
| R08 | Same-directory temporary writes, validation, appropriate flush and guarded replacement. Recover explicitly; no delete-then-write fallback. Test real Windows filesystem behaviour. |
| R09 | File watching enabled; 500 ms debounce, bounded stable-read retries and a 2-second degraded polling interval. These are configurable internal policies, not player presets. |
| R10 | Use a common ancestor for a real three-way merge. Compare file hashes as well as revisions; external editors need not update metadata. Treat absence as an explicit reset-to-default request during review. |
| R11 | No changes take effect before Apply, including audio. An optional explicit sound test after Apply may be supplied by Sound; no hidden preview exception. |
| R12 | Native keyboard/mouse coverage first and standard gamepad bindings through the installed Input System. Specialised Windows devices use optional providers. Actual UI gamepad support requires a separately evidenced UI extension; never assume the mouse/keyboard preview already supports it. |
| R13 | Support multiple bindings, composites, supported modifier combinations, per-context duplicate checks, per-action reset and an independent emergency menu path. Never save binding array indices as identity. |
| R14 | Implement common Windows/Unity settings plus adapters for the actual installed rendering pipeline. Maintain explicit capability dispositions for Universal, High Definition and project-specific rendering. Never switch pipelines or install a vendor feature to satisfy a checkbox. |
| R15 | Use the game's authored, validated baseline for the single Default preset, not guessed universal quality/volume values. A separate conservative temporary safe-start policy is not a second preset. |
| R16 | Group display mode, resolution, display selection and refresh rate where supported; include high-dynamic-range output when its adapter requires it. Block mixed-timing groups. |
| R17 | Prevalidate a whole requested batch. During execution, apply dependency-ordered groups and revalidate the actual projected state after failures; never keep an invalid dependency combination. |
| R18 | Only a successful scene transition or explicit game-owned new-run signal triggers deferred values. Never infer a new run from any scene load or subscribe to invented multiplayer authority. |
| R19 | Preset create/rename/duplicate/delete/import/export, descriptions, search, paging and stable file identifiers. Rename does not rename a file identifier; delete requires confirmation. |
| R20 | Reject invalid known values and preserve their original bytes. Unknown or unavailable owner entries remain inert and round-trip without executing anything. Newer unsupported schema files are never downgraded. |
| R21 | Shared optional contracts belong in God; behaviour implementations remain in Settings, UI or Sound. Add only a small compatible contract surface, with version bumps and reverse-dependency tests. |
| R22 | UI closes, host disable, provider disappearance or application exit during display confirmation cause conservative rollback, not implicit acceptance. Suppress concurrent display transactions. |
| R23 | Require a compatible presenter before actions needing a choice/confirmation. Without UI, expose structured status and queued requests through the core API/diagnostics; never silently assume consent or build a second menu. |
| R24 | Neutral provider descriptors allow Sound to publish settings without referencing the concrete Settings assembly. Missing Sound is an honest unavailable integration, not a reason to implement an audio engine here. |
| R25 | XML parsing forbids external entities and external schema resolution; all paths are contained; parsing and write sizes are bounded. An unlimited preset count does not imply unlimited memory per untrusted file. |
| R26 | Serialize Apply/save/reload operations. A second running process is read-only by default, visibly explained, rather than competing for the same files. |
| R27 | A default rebind capture timeout of 10 seconds, adapter-operation timeout of 10 seconds unless specifically overridden, and display transition timeout of 5 seconds. Countdown confirmation still uses the separate user-approved 15 seconds. |
| R28 | Safe start is requested with proposed launch flag `--geurts-settings-safe-start`. Use a safe available windowed size at or below 1280 x 720, high-dynamic-range output off and default recovery navigation, without promising recovery from failures before Settings can initialise. |
| R29 | Keep existing UI Appearance and Diagnostics preference behaviour unchanged. They retain their own stores/contracts; no automatic migration into XML and no new accessibility feature set. |
| R30 | Expose read-only status, validation and appropriately gated Settings commands through existing God/Quantum Console policy; no alternate executor and no policy bypass when Diagnostics is absent. |
| R31 | Complete the framework through gated milestones, with truthful platform/provider-specific coverage. Tests must cover real Windows display/input behaviour, not only fake providers. |

## Scope exclusions

No Linux/macOS/console/mobile targets; no in-game account profiles, cloud settings, Steam Cloud setup, world-save ownership, multiplayer authority or replication. No bespoke accessibility-settings module. This exclusion does not remove ordinary UI readability, keyboard navigation, focus, or the mandated Editor theme standards.

No new Sound engine, networking system, save-game service, profiler/overlay replacement, driver control panel, operating-system optimisation tool, automatic overclocking, process-priority tuning, arbitrary script execution from XML, automatic documentation updater, or built-in Low/Medium/High preset collection.

## Interpretation of comprehensive coverage

Every supported meaningful option of the active owner/pipeline should be exposable. The catalogue is a substantial starting inventory and an audit obligation, not a claim that Unity universally exposes every listed feature. Record actual implementation and verification separately from hardware availability. New games can add descriptors and adapters without changing core.

A player-facing functional requirement may not be silently demoted to future work merely because it is awkward. Record concrete blockers and complete independent work. A genuinely absent optional provider is a supported configuration; pretending that its controls work is not.
