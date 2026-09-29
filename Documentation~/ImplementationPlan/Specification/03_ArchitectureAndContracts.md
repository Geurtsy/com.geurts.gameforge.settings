# Architecture and Contracts

## Ownership

| Component | Owns | Must not own |
|---|---|---|
| God | Shared neutral contracts, brick lifecycle, optional capability plumbing, logging and Editor theme | Settings implementation, Sound playback or player menu layout |
| Settings | Definition registry, staging, validation, presets, XML, migration/recovery, transaction coordination | Audio engine, another UI system, networking authority |
| UI Foundations | Controls, generated/manual layouts, focus, navigation, dialogs and presentation | Independent preference store for Settings-bound values or applying effects directly |
| Sound / Audio | Audio capability inventory, valid options, applying and reading back sound effects | Settings menus or duplicate storage for the same enrolled player value |
| Render/input/game adapters | Actual domain effects, supported ranges, readback, restoration and activation signals | Bypassing central validation, silently fixing conflicts or mutating authoring assets |

The dependency boundary follows the current Brick Contract, not a requirement to install every peer. [S04](13_SourcesAndProvenance.md)

## Proposed package organisation

Keep the existing standalone Settings root, adding focused subfolders only as needed:

```text
com.geurts.gameforge.settings/
  package.json
  README.md
  CHANGELOG.md
  Runtime/
    SettingsBrick.cs
    Definitions/
    Registry/
    State/
    Validation/
    Application/
    Persistence/
    Presets/
    Recovery/
    Diagnostics/
    Adapters/
    link.xml
  Editor/
    SettingsWindow.cs
    Authoring/
    Validation/
    Build/
  Tests/
    Editor/
    PlayMode/
  Samples~/
    SettingsIntegration/
  Documentation~/
```

Assembly names and existing placement are verified in M00. Preserve current asmdefs; split only when a real platform/optional dependency boundary requires it. No runtime assembly references `UnityEditor`, God's Editor theme, or an optional peer's concrete assembly.

## Proposed neutral contracts

Names below are **new design targets**, not verified existing God APIs. First search for equivalent current contracts. Add only missing members/types and document their lifetime and compatibility.

| Proposed surface | Required semantics |
|---|---|
| `IForgeSettingsService` | Read immutable state; stage/reset edits; validate; apply/cancel; manage presets; request reload/recovery; publish operation outcomes. |
| `IForgeSettingsProvider` | Owner identity, immutable descriptors, capability revisions and owned adapters; no work in its constructor. |
| `IForgeSettingsProviderRegistry` | Register multiple providers by owner token, reject duplicate setting IDs, dispose only that provider's registrations. |
| `ForgeSettingDescriptor` | Stable identity, type, authored default, constraints, category, metadata, activation policy, group/rule references. No Settings-specific CLR type. |
| `ForgeSettingValue` | Closed tagged value representation for built-in types; stable codec IDs for approved extensions. No arbitrary type names from files. |
| `IForgeSettingAdapter` | Report capabilities, validate/preflight, capture actual state, apply, read back and restore. Declare supported activation timings and restoration limits. |
| `ForgeSettingState` | Default, committed desired, effective, pending and persisted facets, availability and exact result/error metadata. |
| `IForgeSettingsPresenter` | Present typed requests and return explicit choices; lifecycle cancellation defaults conservatively. |
| `ForgeSettingsRequest` | Conflict, merge, dirty exit, display confirmation, load recovery or operation error; immutable request ID and revision. |
| `ForgeSettingsOperationResult` | Per-setting/group outcomes and actual/persisted status, not one misleading Boolean. |
| `IForgeSettingsActivationSource` | Local, explicit successful scene/new-run signals from the game; no multiplayer authority framework. |

Use asynchronous result/cancellation forms supported by the active Unity and God baseline. Do not freeze unverifiable C# signatures in this plan. Document implemented signatures with compiling examples before release.

## Capability discovery and automatic registration

Settings publishes one service/registry capability; that registry supports many independently owned providers. Do not have multiple Sound/render providers overwrite one singleton capability of the same type.

Use existing God lifecycle/availability notifications if present. Otherwise add a small neutral discovery/withdrawal event contract: late providers can find Settings; late Settings can request current providers; duplicate announcements are idempotent. All callback tokens belong to the owning `BrickContext`. Prove both startup orders and repeated disable/enable.

Registration adds descriptors and handlers but does not apply preferences, play sound, create files or reorder a hand-authored screen. Explicit initialisation later resolves values, capabilities and activation. A replacement provider with the same owner requires disposal/version validation, not last-writer-wins registration.

A provider disappearing marks its settings unavailable and releases its behaviour resources. Preserve inert XML and preset entries. A future build does not export removed-brick authoring definitions. Previously distributed runtime configuration is not silently wiped. Unknown values never trigger reflection or provider installation.

## Definition and state separation

Definitions/defaults are authored data. Runtime state is separate, with these independent facets:

| Facet | Meaning |
|---|---|
| Default | This version's resolved developer-defined default for the setting. |
| Committed desired | Last value accepted by a successful Apply or accepted startup load, including deferred activation. |
| Effective | Last confirmed value actually in use by the owning system, or explicitly unknown. |
| Pending | Proposed edit, if any, not yet committed. Failed edits remain here. |
| Persisted | Last value known to be stored successfully in current XML. |
| Display candidate | Temporary effective value awaiting confirmation; not committed/persisted yet. |

Represent these as facets plus operation status, not a single enum incapable of expressing "saved, waiting for new run" or "active, not saved". Changes/events include setting ID, source, operation ID and monotonically increasing runtime revision. Typed equality uses each codec's semantics; reject non-finite numbers.

Defaults should remain live across game updates for settings the player reset to default. Store explicit override/reset provenance rather than inferring it only from numeric equality. A reset that currently matches the effective value can still remove an override on Apply. Pending-presets preserve explicit Reset to Default markers where requested.

## Core operation behaviour

Only one mutation operation runs at once. Serialize Apply, confirmation, migration commit, recovery commit, external merge adoption and saving. Read-only inspection may continue. The UI can keep editing a separate next revision only if that distinction is explicit; recommended first implementation temporarily locks the affected controls during application and unlocks on result.

All Unity object access and adapter calls occur on the main thread unless a particular adapter explicitly provides a safe alternative. Disk parsing/writes may run in background workers with immutable inputs; marshal notifications to the owning context. Never use a file-watcher callback to touch Unity assets or UI.

Capture actual rollback state from the owner, not merely its stored preference. An adapter result includes requested and observed values. If the engine substitutes another value, report it and require the relevant user review; do not record the requested value as effective when it is not.

## Lifecycle

`SettingsBrick.Start` acquires core services, reads brick configuration, publishes neutral capabilities and arranges controlled initialisation. It must unwind resources after partial failure. Runtime initialisation never creates authoring assets. Editor authoring can exist while the brick is disabled, but runtime actions must state the service is stopped.

`Stop` prevents new operations, cancels file reads/watchers, resolves any unconfirmed risky display transaction conservatively, releases subscriptions/providers and clears owned transient state. Successful confirmed game settings are not globally reset just because Settings stops. Do not retain callbacks on Unity objects after destruction.

When domain reload is disabled, reset owned static state and guarantee one subscription per live consumer. Do not apply defaults twice or generate repeated file watchers across Play sessions.

## Persistence interfaces

Keep internal `ISettingsFileStore`, `ISettingsCodec`, `ISettingsMigration`, `ISettingsClock`, `ISettingsFileChangeSource` and `ISettingsEnvironment` injectable for tests. These are Settings implementation abstractions, not automatically added to God. A fake filesystem/clock/provider supports deterministic tests; real Windows tests remain required.

Current settings are not world-save data. Deferred new-run choices inform the game when a new run starts but do not make Settings own world serialization or migration.

## Performance contract

Idle Settings does not poll all definitions or allocate a fresh catalogue every frame. Use indexed IDs, cached capability snapshots, changed-setting invalidation, dependency graph traversal and bounded event queues. Virtualise long menus and preset lists. No fixed preset-count limit; load preset details on demand.

The display countdown and active operations may have frame work. Measure it and stop it when idle. Set an initial validation target of zero Settings-attributed steady-state per-frame managed allocation after warm-up, excluding explicit I/O, edits, UI creation and diagnostics output. Report measurements rather than inventing a universal millisecond promise.
