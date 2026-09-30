# User Interface and Sound Integration

## Existing UI surfaces to reuse

UI Foundations 0.7.0 documents ordered heading/button/toggle/slider/dropdown rows, editable creation drafts, Screen/Menu/Theme assets, disposable `UiControls` bindings, `UiBoolValue`, `UiFloatValue`, `UiStringValue`, typed listeners, `UserInterfaceHost` navigation and `ScreenNavigator` factories. These are the integration baseline, not permission to rebuild them. [S06-S07](13_SourcesAndProvenance.md)

Its current Settings screen is a demonstration, not real persistent settings. Its local Reset Demo silently changes local controls and skips shared values. Replace that behaviour only on a deliberately adopted Settings-bound screen, preserving the old demo and custom screens. Do not turn every existing value listener into a Settings dependency.

## Binding protocol

For each Settings-bound control:

1. Resolve one stable setting ID through the neutral service. Subscribe once with explicit disposal ownership.
2. Hydrate label, description, units, range/options, availability, current/pending/default indicators and Reset to Default.
3. Use the UI's silent `SetValue`/value-refresh path for model-to-view changes. It must not fire a user-setting edit or a gameplay/Sound setter.
4. Route `SubmitValue`/`UserChanged` to Stage in Settings. Immediately refresh from the accepted staged state and show validation problems inline.
5. Apply and Cancel are explicit shared commands. Only a successful activation calls the owner adapter.
6. Dispose subscriptions on screen release, rebinding, host disable, provider withdrawal and domain reload. Multiple views of one setting share one state, not separate saved values.

Do not assign the same Settings-bound value asset to a legacy direct-to-game UnityEvent listener that applies on UserChanged. The editor validator must detect/explain this potential bypass. Existing unrelated listeners remain supported.

The existing UI docs say a string channel absent from dropdown choices can display the first option without changing the channel. Settings must not present that as the real value. Show an explicit unavailable/invalid selection row or placeholder, and require an intentional valid choice. Similarly, do not let a slider silently make an out-of-range loaded value appear accepted. [S07](13_SourcesAndProvenance.md)

## Automatic and manual layouts

Automatic generation enumerates exposed descriptors/categories and creates supported control views in memory using UI Foundations. A separate explicit editor action can create persistent Screen assets as editable drafts. Runtime registration/generation must not rewrite project assets.

Manual layouts assign the same definition/ID to individual reusable bindings. Respect author-chosen placement, UXML, theme, spacing, navigation and custom controls. A provider registering a new setting does not insert it into an existing hand-authored screen. The inspector can show available unplaced settings without mutating the layout.

Provide controls for Boolean, integer, float with precise numeric entry, stable-choice lists, strings, input rebinding and registered structured types. An unavailable renderer is a visible integration problem, not an excuse to omit a supported setting silently. Use full labels; internal abbreviated type names need not leak into player-facing text.

Control state includes source/default markers, Pending, Active, Deferred, Failed and Not Saved. Reset to Default stages a reset marker. A control may be shown disabled with its actual reason, or hidden if the definition's policy chooses that; both auto and manual layouts obey the policy.

## Dialogs

Use the existing modal/navigation/focus facilities. Reuse the setting controls inside conflict and merge dialogs rather than a second editor implementation.

| Dialog | Required contents and choices |
|---|---|
| Settings conflict | All involved settings, proposed values, explanation, editable controls, recheck and return to editing. Block Apply until resolved. |
| External merge | File and local values, common ancestor where useful, choose either/custom value, keep unrelated changes and validate. |
| Dirty menu exit | Apply Changes / Discard Changes / Keep Editing; conservative dismissal. |
| Display confirmation | Real-time countdown, Keep Changes / Revert, conservative close/timeout, persistent operation identity. |
| Load recovery | Temporary-defaults explanation, available backup details, Reset, Retry After Repair, original-preservation statement. |
| Apply/save error | Accurate partial outcome, cause, remedy, Retry when supported, restart guidance and unsaved-change warning. |
| Preset operations | Capture source, selected-setting mask, name validation, overwrite prevention and explicit delete/import decisions. |

The Settings core owns request semantics and validation. UI owns focus, accessibility of ordinary interactions, presentation and return navigation. Excluding a dedicated accessibility-settings module does not justify an unusable dialog. Retain the current caller screen and input-suspension lease when Settings closes; never resume a paused game simply because a popup was dismissed.

Error requests are queued and deduplicated by operation. A display confirmation has priority over ordinary informational notices. If no compatible presenter exists, risky operations requiring consent are rejected before side effects; structured requests remain queryable for a custom host. A settings backend without the optional UI package still starts and supports noninteractive safe operations.

## Input integration

Use the installed Unity Input System and the existing God gameplay-input suspension mechanism. Do not add a second EventSystem or replace the project's action asset. Suppress gameplay actions while capture/dialogs own input, without releasing another owner's suspension lease. Settings never chooses the game's pause/time-scale policy. [S03-S04, S06]

Control rebinding stages an override on a runtime clone/working representation, not the live authored asset. Apply changes the actual action binding only after validation. Persist stable action/binding IDs and supported override data in XML; do not use PlayerPrefs or raw binding indices. Dispose rebinding operations after success, cancellation, timeout and teardown.

The initial UI preview is mouse/keyboard scoped. Standard gamepad configuration is a recommended settings target, but player navigation/capture must be implemented and tested in UI before claiming gamepad support. Specialised devices remain capability-driven rather than promised universal coverage.

## Sound ownership and easy hooks

The user calls the owner Sound; the existing package identity is `com.geurts.gameforge.audio`. Retain that identity. Settings does not choose or implement its engine. FMOD, Unity audio or another backend must come from the actual Sound project decision/source, not an assumption in this plan.

Sound publishes owner-qualified descriptors, available output devices/buses/options, validation rules, supported activation timing, readable effective values, apply results and restoration support through God-owned neutral contracts. Settings registers these automatically and handles staging, presets, XML and operation coordination. UI binds exactly as for a graphics/gameplay setting.

A typical flow is Sound registers a Music Volume descriptor; Settings resolves its accepted value; UI hydrates without applying; player edits stage; Apply asks Sound to change its bus; Sound returns readback; Settings commits/saves; all bound views refresh. No duplicate slider-to-Sound event path and no separate Sound preference file for that same enrolled player value.

If Settings is absent, Sound may use its authored defaults and its own established non-Settings behaviour. Integration must not break Sound standalone. If Sound is absent, Settings preserves its inert stored values and displays availability according to policy. Neither absence installs a package or creates a dependency cycle.

The inspected Audio starter does not implement playback. Provide a clearly labelled fake Sound provider only inside tests to prove registration, timing, conflicts, error handling and cleanup. A passing fake-provider test does not prove real volume/output control. The release report must state the real Sound integration gap until the owning brick supplies and validates an implementation. [S04]

## Adoption into existing menus

Offer an explicit Connect Settings operation with a preview of selected menu/screen/control bindings and exact changes. Prefer create-only drafts or targeted additions. Never replace the user's full Screen/Menu/UXML files or reset shared themes. Preserve existing Settings popup ID/return flow when appropriate, and validate duplicates before any changes.

Existing UI Appearance remains immediate-save and God-backed unless the user later requests a separate versioned migration. Diagnostics preferences likewise remain owned there. This plan does not use XML to take over every already-persisted option in the framework.

## Integration acceptance

A central editor-created setting must appear automatically in a selected generated menu and also work on a manually placed control, with shared Pending state, individual reset, Apply/Cancel, conflicts, persistence and correct disposal. No Settings-core edit may be needed for another value using an existing adapter. That is the principal painless-integration demonstration.
