# File Format Examples

**Plan version:** 1.0.0  
**Proposed player-options schema:** 1  
**Status:** Design examples, not existing Settings package files or a compiled serializer.

## Serialization contract

Use explicit, handwritten data-transfer types and a registered type-codec table, not unrestricted runtime type names. Schema 1 uses case-sensitive element/attribute names, invariant numbers, literal `true`/`false`, stable setting/choice/action/binding IDs and finite numeric values. String data is ordinary XML-escaped text.

Framework-authored output is UTF-8 without a byte-order mark, CRLF and two-space indentation. Valid user-editable input can have a UTF-8 byte-order mark and different whitespace. Comments and unknown safe extension nodes may be retained, but arbitrary external entities, DTDs, external schemas or executable/type-bearing payloads are rejected. All examples below contain invented game/sample identities, not the user's actual game data.

Required root metadata:

| Attribute | Meaning |
|---|---|
| `schemaVersion` | Integer schema discriminator. Unknown newer versions are read-only, never guessed or downgraded. |
| `gameId` | Stable game/application identity, not a player account. |
| `documentId` | Stable document identity. Presets use a separately generated identity as their filename basis. |
| `revision` | Monotonic framework revision after successful own promotion. External editors need not update it; raw-byte hashes still determine conflicts. |
| `writerSession` | Random local process/write-session identifier for diagnostics and own-event recognition, not security authority or a username. |

Known setting entries require stable `id`, expected `owner`, `type` and `definitionVersion`. The registered descriptor remains authoritative for allowed values, effect owner, timing, permissions and binding. A file cannot override those policies by adding attributes.

Do not serialize filesystem paths as effect targets, Unity instance IDs, scene object addresses, method names, assembly-qualified type names, live capability references, command strings, input-list indices or reflection instructions.

## CurrentSettings.xml

Current settings store **explicit committed desired overrides**. Omitted known entries follow the developer's current Default. An explicit override remains explicit even when numerically equal to Default. A Reset to Default commit removes that override. Unknown optional-owner entries remain inert and preserved.

```xml
<?xml version="1.0" encoding="utf-8"?>
<GeurtsSettings schemaVersion="1"
                gameId="example.localgame"
                documentId="d8c1ca9a-151d-4e67-8f26-5a280d24d24b"
                revision="12"
                writerSession="b25fa4b9-c6bb-4c9f-b1c8-1c174bebc593">
  <Overrides>
    <Setting id="geurts.performance.foregroundFrameRateLimit"
             owner="com.geurts.gameforge.settings"
             type="Integer" definitionVersion="1">
      <Value>120</Value>
    </Setting>
    <Setting id="geurts.graphics.shadowDistance"
             owner="example.rendering"
             type="Float" definitionVersion="1">
      <Value>100</Value>
    </Setting>
    <Setting id="geurts.audio.musicVolume"
             owner="com.geurts.gameforge.audio"
             type="Float" definitionVersion="1">
      <Value>0.6</Value>
    </Setting>
    <Setting id="game.enemy.aggression"
             owner="example.gameplay"
             type="Float" definitionVersion="1">
      <Value>1.25</Value>
    </Setting>
  </Overrides>
  <Extensions />
</GeurtsSettings>
```

The example's accepted values are examples, not shipped defaults. `example.rendering` and `example.gameplay` are hypothetical registered owners. The music value is preserved but not applied while Sound is absent. A definition may indicate next-run timing for aggression; that policy lives in its registered descriptor, not this editable envelope.

There is deliberately no Pending, Effective, display-trial, UI-focus or dirty-menu section. A deferred accepted value can be saved here while the current session still uses an earlier Effective value. The in-memory service reports that distinction.

## A partial custom preset

A preset stores its explicit membership and per-entry intent. `mode="Override"` captures a concrete value. `mode="Default"` stages reset-to-default without freezing an old default value. There is no permanent category wildcard: category selection expands to explicit IDs at capture.

```xml
<?xml version="1.0" encoding="utf-8"?>
<GeurtsSettingsPreset schemaVersion="1"
                      gameId="example.localgame"
                      documentId="99d8bf2b-4ca6-42d7-83bf-fbf533c24d9f"
                      revision="1"
                      writerSession="b25fa4b9-c6bb-4c9f-b1c8-1c174bebc593">
  <Name>Evening Graphics</Name>
  <Description>Only the selected performance and shadow settings.</Description>
  <Capture source="PendingConfiguration" />
  <Entries>
    <Entry id="geurts.performance.foregroundFrameRateLimit"
           owner="com.geurts.gameforge.settings"
           type="Integer" definitionVersion="1" mode="Override">
      <Value>90</Value>
    </Entry>
    <Entry id="geurts.graphics.shadowDistance"
           owner="example.rendering"
           type="Float" definitionVersion="1" mode="Default" />
  </Entries>
  <Extensions />
</GeurtsSettingsPreset>
```

The file would be named `99d8bf2b-4ca6-42d7-83bf-fbf533c24d9f.xml`, not derived from `Evening Graphics`. Name/description text is not a path. Renaming the preset changes Name, not its document identity. Duplicate/import-as-new creates a new identity. The one developer Default preset is computed from authored definitions and is not a writable custom preset file.

`Capture.source` is descriptive provenance: `AppliedSettings` or `PendingConfiguration`. It does not change the rule that loading always stages a proposal and passes through Apply/Cancel, current capability checks and display confirmation.

## A control-binding payload

A registered InputBindingOverride codec may encode structured data as below. The UUIDs are illustrative. The codec must verify real IDs and supported paths against the selected game's input asset; these values never name arbitrary methods or load device libraries.

```xml
<Setting id="game.controls.jump.primary"
         owner="example.input"
         type="InputBindingOverride" definitionVersion="1">
  <Binding actionId="1af819ed-0ef5-496f-9dcb-856f0ae801c4"
           bindingId="e17235fb-c63d-4762-92ed-5372d7c4fddd"
           controlScheme="KeyboardMouse">
    <OverridePath>&lt;Keyboard&gt;/space</OverridePath>
  </Binding>
</Setting>
```

The applied adapter uses stable IDs, not array ordering. Compound bindings require explicitly typed part identities and all-or-restore handling where appropriate. Processor/interaction editing must use an allowed structured vocabulary, not arbitrary executable expressions. Actual Input System serialization/API integration is a source-inspection task, not implied by this example.

## Additional value shapes

Schema 1 should provide supported codecs for Boolean, Integer, Float, String, Choice, Resolution/Dimensions, RationalRate, input overrides and registered game-owned compound values. Match descriptor semantics rather than a broad untyped object map.

Resolution uses named integer width/height fields; refresh rates use integer numerator/denominator with a positive denominator; choices store stable IDs, not localised labels. Colour or vector codecs are only added when an actual in-scope setting needs them, not as a new Appearance/accessibility scope.

Unknown extension nodes are retained within bounded inert data handling. A known setting with a wrong type, wrong registered owner, duplicate entry or unsupported codec cannot be applied. An unknown owner is not permission to deserialize arbitrary CLR types.

## Worked partial-apply example

Initial committed/persisted configuration: frame-rate limit 60, shadow distance 100. Pending: frame-rate limit 120 and shadow distance 200. The frame-rate adapter succeeds; the shadow adapter fails.

After Apply, the committed desired and saved frame-rate value is 120; the old shadow value 100 remains committed/saved; shadow proposal 200 remains Pending. The pop-up names the failed shadow operation and the successful saved frame-rate change. Cancel then clears only the shadow proposal.

If those two settings were explicitly one linked group, restoration of the first would instead be attempted and neither group proposal saved on group failure. Do not infer a group from their category membership.

## Worked display example

Initial known-working display is a supported 1920 x 1080 window. A proposed supported 2560 x 1440 fullscreen change is tested; an unrelated mouse-sensitivity change succeeds.

During the confirmation period, saving may include the new sensitivity but must retain the previous committed display values. Keep Changes accepts the verified display result for persistence. Revert/timeout restores the group if possible, leaves the proposal pending and does not undo the independently saved sensitivity. Process termination before confirmation cannot promote the trial into CurrentSettings.xml.

## Worked external merge

Ancestor recorded at review baseline: frame-rate limit 60, shadow distance 100. Local working configuration: frame-rate limit 90, shadow distance 100. External file: frame-rate limit 60, shadow distance 200. The merge stages frame-rate limit 90 and shadow distance 200.

If the external file instead changes frame-rate limit to 120, that setting has a conflict: local 90 versus external 120. Show both plus the ancestor for context and permit either or another valid value. Revalidate the entire combined configuration before Apply.

Removal of a formerly explicit shadow override is an external Reset to Default, not “no opinion”. Compare default-following versus override provenance as well as concrete values. Repeated external revisions invalidate an old disk fingerprint and trigger a new merge rather than authorising an overwrite.

## Migration and recovery records

Store migration/recovery metadata beside preserved original bytes under the scoped Backup/Recovery areas. It may include source/target schema, expected hash, operation identity and failure details, but never rewrites the preserved original itself. A failed backup prevents a destructive migration/recovery replacement.

Do not make migrations execute instructions supplied by the file. Use registered deterministic migrations between explicitly supported schema/definition versions, maintain stable alias mapping for intentional ID renames and reject ambiguous remaps. Unknown future schemas are preserved read-only.

## Required codec tests

Parse every example with the actual codec, then round-trip all supported values. Check non-finite/overflow numbers, owner/type mismatch, duplicate IDs, default provenance, unknown extensions, current versus preset root confusion, malicious DTDs, unsafe paths and capacity limits. The document-level syntax check in this bundle does not establish any of those Unity codec/runtime results.
