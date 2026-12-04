# Storage and API — 0.9.12
`SettingsService` owns one proposal, accepted desired state, effective owner readback and last known persisted state. `Snapshot()` returns immutable facets. `Stage` and `Reset` only edit the proposal; `ApplyAsync` validates the whole proposal, applies ordered independent units and saves accepted values. `Cancel` discards drafts. A successful runtime effect can remain Applied Not Saved after an I/O failure; `RetrySaveAsync` retries storage without replaying the effect.

## Help: Settings snapshots

The Settings state inspection reports the definition count, pending status and operation status. Read a full snapshot for per-setting availability.

Connect the configured providers to the running Settings service, then read `Snapshot()` for the current draft, accepted, effective and last persisted values. For example, use one snapshot to populate a Settings panel. A disconnected provider retains its values and shows a reason for current unavailability. Check the draft independently of Apply and use Retry Save for accepted changes that still need persistence.

Rows are ordered by category, display order and identity. The service rebuilds the order after declaration, registration or definition refresh and reads provider availability once per row on every call. Availability callbacks should report current readiness without applying effects. Previously returned rows keep their captured values. The [release evidence](AIUsabilityValidation.json) records the focused lifecycle tests and the snapshot measurement.

## Owner contract
## Help: player control mapping

Connect the game-owned PlayerInput, original Input Actions asset and gameplay maps using Automatic Unity settings setup, with **Include gameplay rebinding** enabled. Select simultaneous maps when the game may enable them together. Keep UI navigation separate. Existing per-binding settings and saved identities remain compatible.

Each action also registers **Action / Additional bindings**, an InputBindingList setting. With UI Foundations 0.14.0 or newer, **Add Binding** captures another independent control and **Remove Binding** removes an alternate from the shared draft. Inventory can use I, Tab, Q and 1 at once. There is no preset slot count; the existing 32,768-character structured-value and bounded XML limits still apply. Escape cancels capture; the Inspector-configurable deadline defaults to ten seconds. Apply validates and saves the complete draft; Cancel leaves accepted controls unchanged. Reset on the additional-bindings row restores an empty alternate list.

Alternates are simple controls for an existing action and inherit its action-level behavior. Original composite parts and modifier chords remain editable in their existing fields. This does not create actions or new composite/chord templates. Physical-device acceptance remains separate.

For extensions, SettingsInputProvider.EncodeAdditional(actionGuid, pairs) constructs a typed proposal from stable binding-GUID/control-path pairs. DecodeAdditional(value, actionGuid) validates it. Stage that value through the existing service; never write the runtime asset or XML directly. The InputBindingList payload is action-guid|binding-guid,base64-utf8-path;...; an empty list ends after the pipe. IDs serve cross-session persistence, not asset discovery. Do not reuse authored binding IDs. Capture appends to the current pending list, retaining earlier unapplied additions.

ISettingsConflictCollection.ValidateAll(projected) exposes every independent collision pair through the same validation used by Apply. Validation compares only bindings with the same control or complete chord and preserves the order of reported conflicts. Shared keys remain allowed in nonconcurrent contexts; declared simultaneous maps are checked while suspended. No automatic swap or unbind occurs. UI Foundations owns stacked conflict editors through neutral God contracts; no peer dependency is introduced. Older UI versions cannot render InputBindingList; update UI separately through its explicit package workflow.

Verify Stage/Cancel, Apply/save/reload and a conflicting alternate in isolation. Inspect effective and persisted values separately; Applied Not Saved still needs Retry Save. Provider cleanup restores its owned PlayerInput assignment and destroys only its private action clone. Original source assets and existing saved overrides stay intact.



`IForgeSettingsProviderRegistry`, `IForgeSettingsService`, `IForgeSettingsPresenter`, `IForgeSettingsPresets`, `IForgeSettingsFiles`, `IForgeSettingsCapture`, `IForgeSettingsActivation` and preset recovery contracts live in God 0.49.0. God and UI Foundations have no Settings implementation reference. An effect owner pairs a validated `ForgeSettingDescriptor` with `IForgeSettingAdapter` and registers an inert `SettingsProvider`. Dispose the registration token before its underlying owner.

An adapter declares supported activation timing, availability, pure preflight, actual readback and restoration. `SettingsValueAdapter` adapts an existing readable/writable property. `SettingsAppliedValue` supplies the reusable Inspector-wired receiver for ordinary game configuration. Next-scene and next-run values activate only when the game reports the matching successful boundary. `IForgeSettingsGroup` performs a coherent multi-field operation once; every member must share that coordinator and support restoration.

Apply rejects conflicting proposals without silently correcting choices. Independent successes can commit while failed drafts stay editable. Linked failures restore the captured group. A deadline does not imply a noncooperating operation stopped: its setting/group remains quarantined until late completion and verified restoration. Unavailable owners retain inert desired/saved values.

## Files and defaults

Player root: `Application.persistentDataPath/GeurtsGameForge/GameSettings`. Editor Play uses `Library/GeurtsGameForge/SettingsPlayData` by default. `SettingsOptions.GameId` identifies compatible game data independently of package versions. God developer policy and UI Appearance remain in their existing stores.

| Path | Meaning |
|---|---|
| `CurrentSettings.xml` | Accepted desired overrides only. Absence of an ID follows the current authored Default. |
| `Presets/<guid>.xml` | One custom partial preset. Names are content, never path fragments. |
| `Backups/` | Three validated prior versions per mutable document by default. |
| `Recovery/` | Preserved corruption, migration, replacement-race and deleted-preset bytes; excluded from ordinary rotation. |
| `Writer.lock` | Exclusive process lease. Another writer receives a read-only store. |

An explicit override equal to Default remains an override. Reset changes provenance. A partial preset stores the explicit selected identity set; selecting a category snapshots its current members. Future definitions are not silently added to that preset. The developer Default has an empty GUID, is generated from validated definitions and cannot be renamed, replaced or deleted.

Preset listing fingerprints the exact file bytes once and exposes that fingerprint for selection and recovery, including for readable files with invalid XML. XML validation still applies the file, depth, node, attribute and text limits.

## Current-settings schema

Schema 1 uses UTF-8 and invariant numbers. A minimal scalar override is:

```xml
<?xml version="1.0" encoding="utf-8"?>
<GeurtsSettings schemaVersion="1" gameId="geurts.game"
  documentId="b4af0eec-464e-4c4c-aa4d-d52a13b7a666" revision="1"
  writerSession="12674db8-31c9-43d8-b4dd-61b51dfb3272">
  <Overrides>
    <Setting id="game.enemy.aggression" owner="game.enemy" type="Float" definitionVersion="1">
      <Value>2</Value>
    </Setting>
  </Overrides>
</GeurtsSettings>
```

Known codecs are Boolean, Integer, Float, String and Choice, plus explicitly code-owned structured codecs. DisplaySize uses `width;height`; RefreshRate uses `numerator;denominator`. InputBinding encodes action GUID, binding GUID and Base64 UTF-8 path/processor/interaction fields separated by `|`. Only paths may change through the generic binding adapter; arbitrary processor/interaction expressions require an explicit owner codec. Input indices and labels never become saved identities.

A preset root is `GeurtsSettingsPreset`; it contains Name, Description, Capture (`source="PendingConfiguration"` or `AppliedSettings`) and Entries. Each Entry has the same identity/type/version fields plus `mode="Override"` and Value, or `mode="Default"` without Value. Import validates game identity, schema, content and name before creating a fresh preset identity. Export preserves existing destinations through the UI-owned Windows file workflow.

## External edits and recovery

The default per-document ceiling is 8 MiB. XML forbids DTDs and external resolvers and bounds depth (32), nodes (100,000), attributes (64 per node) and text (32,768 characters). Future schemas remain unreplaced. Safe unknown optional-owner values/comments are retained; file data never selects CLR types or executable migrations.

The watcher coalesces events and the service requires stable fingerprints across a quiet interval. Failure degrades to bounded polling; Review File Changes remains available. A three-way review compares the acknowledged ancestor, local desired/draft state and external bytes. Nonoverlapping changes combine; differing overlaps require explicit choices. A stale review cannot authorize overwriting a newer file.

Writes validate and flush a new file before promotion, check the expected byte fingerprint and retain actual replaced bytes. This protects data but is not atomic compare-and-swap against arbitrary external editors. A final race raises an error and retains the raced bytes in Recovery. Deleting a custom preset removes it from the library while retaining the actual removed bytes for recovery. Scoped preset restoration never applies game settings or resets current options.

Trusted `ISettingsMigration` implementations run on detached supported documents before owner validation, and preserve originals before successful promotion. No implicit rename, type coercion or future-schema downgrade is attempted. Recovery stages a chosen backup, reset or repaired file; only a later successful Apply replaces current settings.

`--geurts-settings-safe-start` requests a conservative managed display window and authored gameplay bindings while preserving saved desired choices. It cannot repair a failure before graphics-device or Settings initialization. F10 emergency access is an explicit UI connection independent of rebindable gameplay maps.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.settings",
  "packageVersion": "0.9.12",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.inputsystem": "1.20.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
