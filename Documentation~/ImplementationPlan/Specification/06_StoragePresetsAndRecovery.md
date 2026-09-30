# Storage, Presets and Recovery

## Storage layout

Recommended built-player root:

```text
Application.persistentDataPath/
  GeurtsGameForge/
    GameSettings/
      CurrentSettings.xml
      Presets/
        <stable-preset-id>.xml
      Backups/
      Recovery/
```

Resolve the actual path from Unity, not a hard-coded username, executable directory or working directory. It is device-local to this game's Windows account; no cloud or in-game user profiles are introduced. Keep this separate from God's per-brick JSON and UI's existing Appearance store. An explicit editor test root isolates development data. [S04, S07; T03](13_SourcesAndProvenance.md)

Current settings hold committed desired overrides and default-following provenance, not UI navigation, runtime effective state, failed proposals or an unconfirmed display candidate. Presets are separate files and may hold only a selected subset. Define the XML schema in [File Format Examples](14_FileFormatExamples.md).

## File format

UTF-8, readable indentation and CRLF for framework-authored XML. Read valid UTF-8 with or without a byte-order mark. Support a validated import path for other encodings rather than silently rewriting malformed text. Use invariant numeric parsing, stable choice IDs and explicit types. Reject duplicate setting IDs, non-finite values and mismatched known types.

Use a document envelope with schema version, game identity, stable document/preset ID, monotonically increasing framework revision and writer-session metadata. Hash actual bytes for concurrency checks; metadata supplied by a human editor is not authoritative. Game identity prevents accidental application of another game's file, with an explicit compatible preset-import path where intended.

Preserve unknown owner nodes and safe comments while editing known values. Preserve their semantic values and original recovery bytes; do not promise a byte-identical whole file after a legitimate save reformats known content. Unknown XML is inert, size-bounded data. It must not load types, set arbitrary members, resolve URLs or execute commands.

Use `XmlReader` with explicit prohibited document-type declarations, null resolver and bounded input. Microsoft documents both external-resource and excessive-input risks; do not enable them for an editable preference file. [T04](13_SourcesAndProvenance.md)

Recommended per-file input ceiling: 8 MiB, editor-configurable for a documented need, with bounded depth, node count and string length. Count limits are safety for one file, not a preset-count ceiling. Add explicit errors for rejected files, never silently truncate them.

## Safe writes

Capture the expected target fingerprint or expected absence. Serialize an immutable candidate into a unique adjacent temporary file. Validate the written bytes/schema, flush as supported by the selected runtime, and recheck target state and path containment immediately before promotion.

For an existing file, use a validated replacement operation that preserves the replaced bytes as a transaction backup. For first creation, use a no-overwrite promotion. Do not delete the current file first. `File.Replace` provides a replacement-plus-backup operation, but the implementation must test its actual Windows/runtime/filesystem guarantees rather than infer power-loss durability or atomic compare-and-swap. [T05](13_SourcesAndProvenance.md)

Only mark Persisted after promotion and appropriate readback succeed. Preserve the last valid version, any external competing bytes and the candidate on a meaningful failure. Delete only this operation's abandoned temporary files when their ownership is proven.

Acquire an application-level single-writer lock. A second game process opens read-only with an explanation and no save/migrate/preset mutations. This coordinates our own processes, not arbitrary external editors. Revalidate fingerprints before writes. A tiny race remains possible with a non-cooperating editor: retain the actually replaced bytes, verify their expected fingerprint and report/preserve an unexpected version rather than falsely claiming race-free merging. Never restore over another newer change blindly.

## Backups

Keep three validated rotating versions by default for each current/preset document; configure count in the Unity editor with a minimum of one. This count limits retained validated history per file, not preset count. A valid parse is not sufficient for a known-good display configuration: unconfirmed display candidates never enter its normal history.

Before migration, preserve the original with source schema/revision/hash metadata. Before replacing a damaged file after the player's recovery choice, preserve its exact bytes under Recovery. Unresolved corruption/concurrency originals are not normal rotating backups and are never automatically pruned. Warn about accumulated recovery data through explicit housekeeping rather than deleting it silently.

Backup failure prevents a destructive migration/recovery replacement. For ordinary saving, a required backup that cannot be produced leaves the previous file intact and reports the saving failure. Disk-space failure does not authorise deleting presets or backups automatically.

## Errors and pop-ups

Use one deduplicated operation pop-up with expandable per-setting/file details. Include cause when known, remedy, applied-versus-saved state, Retry where meaningful, and restart advice. Do not restart automatically. Do not suggest that restarting creates free disk space or restores missing permissions.

| Failure | Message/remedy |
|---|---|
| Confirmed insufficient space | Name the affected save drive safely, advise freeing space and retrying; preserve old save and warn about unsaved runtime changes. |
| Disk check inconclusive | State the write failed and space could not be verified. Do not label every IOException as disk full. |
| Permission/read-only/lock | Explain the verified condition; advise releasing the conflicting editor/process or fixing access, then retry. Do not elevate privileges automatically. |
| Parse or validation error | Identify line/column or setting where available, preserve source, offer recovery choices. |
| Adapter/apply failure | Identify failed effects and successful independent changes; retain failed Pending values. |
| Recovery failure | State actual/unknown effective state, preserve evidence and recommend a restart/safe start. |

Use verified platform error classification and a best-effort query of available space on the actual target volume. A preflight free-space check is not proof a later write will succeed, and quotas/permissions may still fail. Restart guidance must warn whenever persisted state differs from committed/effective values.

## Unreadable configuration recovery

First launch with no existing file uses validated defaults and is not an error. An unreadable, invalid or unsupported file is different: initialise safe temporary defaults, keep writes to that damaged/current document blocked, and show Restore Available Backup / Reset to Default / Retry After Repair. Closing the pop-up keeps temporary state and the original untouched.

Choosing a source validates it and stages a review. Explicit recovery Apply authorises preserving the damaged original and writing the accepted configuration. A reset of the current settings never deletes user presets. A damaged preset disables only that preset, not all current settings; its own recovery is scoped to its file.

If an old supported schema has a deterministic safe migration, perform it automatically after creating the migration backup. New settings follow Default. Flag any unconvertible values with their original representation; do not silently drop them. A migration failure enters the player-choice recovery flow. A newer unsupported schema is read-only/recovery-required and must not be downgraded.

## Presets

Exactly one Default preset comes from authored definitions and cannot be overwritten/deleted. Custom presets have stable IDs, display names, optional descriptions, selected-setting masks, origin/schema metadata and values/reset markers. Capture current category membership as explicit setting IDs so a future newly added option is not silently changed by an old partial preset.

Provide create, duplicate, rename, delete with confirmation, import, export, search and a lazily loaded/virtualised list. No artificial preset-count limit. Use a safe generated stable filename; user-visible names are not filesystem paths. Reserve Default and reject case-insensitive duplicate names in the current list or request an explicit rename. Never overwrite another preset silently on import.

Save Applied Settings captures known Effective values for the selected IDs; unknown or unconfirmed candidates are excluded with an explanation. Save Pending Configuration composes Committed desired plus Pending, including explicit default-following markers, and is selected by default. Show any deferred/effective differences. Saving validates the selected contents and dependencies but does not apply anything.

A partial preset may rely on values outside its selection. Save internal consistency, report external prerequisites and revalidate against the target configuration on load. Unavailable known provider values can be preserved, but no unsupported hardware/codec entry may execute. On load, stage only selected entries; unrelated Pending changes survive. Show conflicts and skipped/unavailable entries without silently discarding them.

Deleting a preset does not change current settings. Renaming does not change its identity. Imported files are copied into the managed preset directory after validation; the game does not keep watching arbitrary external paths.

## External edits and merge

Watch the current document and preset folder, coalesce events and compare content hashes. Framework writes must not prompt a second import. Microsoft documents that file events can repeat and notifications can be lost through buffer overflow; use events as a signal to recheck, not as the entire source of truth. [T06](13_SourcesAndProvenance.md)

Recommended defaults are 500 ms debounce, a bounded 2-second stable-read/retry window and 2-second degraded polling after watcher failure. Surface watcher failure once, retain manual Reload Settings from File and rescan after overflow. Do not spam a pop-up for each partial keystroke save or watcher event. Worker callbacks never touch Unity directly.

On a stable external change, offer Review / Later. Review performs a three-way merge using the last acknowledged document as common ancestor, local committed-desired-plus-pending state, and the external file. If only one side changed a setting, keep that change. If both changed identically, keep it once. If both changed differently, show both values and allow either or a new valid value.

Treat an explicitly missing formerly present override as Reset to Default, not as an invisible lost entry. Unknown nodes and external formatting changes are retained safely without becoming gameplay edits. A changed preset updates its library record after review; it never applies itself to the running game.

All merged values remain pending until Apply. If the user chooses Later, remember the unacknowledged disk hash and do not overwrite it in a later save. Known disk drift blocks that save for merge review while successful runtime changes remain visibly unsaved. Repeated external revisions supersede older review candidates without losing the local working set.

Validate merged combinations again: a mathematically clean three-way merge can still introduce a settings conflict. File deletion/rename is reviewed rather than interpreted as permission to reset and write a new file automatically.
