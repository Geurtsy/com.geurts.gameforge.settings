# Apply, Cancel and Display Safety

## Non-negotiable semantics

An edit changes Pending only. Apply operates on an immutable snapshot of that pending revision. Cancel discards unapplied proposals and refreshes controls from Committed desired, not necessarily Effective, because a saved next-run value may already be committed.

After partial success, Cancel does not undo successes already committed. Save failures do not pretend that application failed; they leave a visible committed-but-not-persisted state and Retry Save action. A display candidate is never considered committed before Keep Changes.

## Apply sequence

1. Reject overlapping mutation operations. Capture operation/revision, proposed changes and the current capability/definition revisions.
2. Validate types, ranges, current availability, all cross-setting rules and the complete proposed final configuration. Open editable conflict dialogs before any side effects. Revalidate their answers against the current revision.
3. Build dependency-ordered independent units. A unit is one ordinary setting or an explicitly linked group. Capture effective restoration state from each owner. Verify capabilities, timing and rollback support before executing risky units.
4. Apply an eligible unit at its activation boundary. For an immediate unit, invoke the adapter and verify actual readback. For a deferred unit, accept the desired value only after a supported scheduling/preflight result.
5. On failure, preserve failed proposals. Skip dependent units whose prerequisites did not succeed. Re-evaluate the projected configuration before continuing; unrelated successful units may continue.
6. For a linked unit, failure attempts restoration of every changed member. Confirm restoration with readback. An incomplete restoration is a distinct error with unknown/actual effective state, not a successful rollback badge.
7. Commit successful non-display units and persist their accepted desired values. Previously persisted failed values remain unchanged. Keep any outstanding display candidate out of this write.
8. Resolve display confirmation independently. Keep commits and saves that group; Revert/timeout restores only that group, retaining unrelated successes.
9. Publish one coherent operation result: applied, deferred, failed, skipped, reverted, awaiting confirmation and save outcome, with per-setting detail. The UI retains unsuccessful proposals for correction.

All prevalidation is repeated where capabilities or external state change during an asynchronous operation. Reject stale dialogs and offer refreshed review instead of applying an old snapshot to a new environment.

## Partial success and dependencies

The user selected partial success, not permission for an invalid mixed configuration. A prerequisite failure makes its dependants ineligible even if those setters would individually succeed. Do not persist a logically impossible combination.

If an already changed unit becomes invalid because of an unexpected external/provider change, attempt restoration of the affected dependency closure and report that specific recovery. Do not indiscriminately undo unrelated units. An adapter incapable of safe partial application must declare that fact before mutation and participate in an appropriate linked unit or remain unavailable for that operation.

Ordinary edits that equal the existing committed value are no-ops except when they intentionally alter override/default provenance. Retrying only failed edits must not reapply or replay side effects for unrelated successes.

## Timing

| Policy | Acceptance and activation |
|---|---|
| After Apply | Verify effective change before reporting active. |
| Next Scene | Save accepted desired state, show waiting badge, activate only on a successful game-owned relevant scene transition. Cancelled/failed transitions do not activate it. |
| Next Run / New Game | Save accepted desired state and wait for an explicit game-owned start-of-new-run signal. Loading a saved world is not automatically a new run. |
| Restart Required | Save desired state, show a clear restart message and activate at the next compatible startup. Never terminate/relaunch automatically. |

On a fresh process, load durable desired values, query actual owner state and apply only when the declared boundary permits it. Immediate and previously restart-deferred values can activate during controlled startup; next-scene/next-run values still require the relevant boundary. Do not serialise a false claim that a value is currently effective across processes.

Cancelling a still-pending edit does not remove an earlier committed deferred change. A player changes or resets that desired value and presses Apply to replace it. A preset saved from Applied Settings captures effective values; saving Pending Configuration composes committed desired values plus pending edits. Deferred-but-not-effective differences must be shown in the preset source preview.

## Linked groups

A group explicitly declares its members, coordinator, execution/restoration order, dependency edges and common supported timing. Build-time validation rejects overlapping ownership, unsupported cycles and mixed timing. This first-release contract uses disjoint groups with one common supported timing; a specialised mixed-timing coordinator would be a separately versioned extension.

Group restoration is best effort against real engine APIs. It is not a database transaction guarantee. Keep the previous saved configuration when a group fails. If restoration fails, show requested/observed state and the restart recommendation; do not save uncertain readback as a new known-good default.

## Display transaction

Risky presentation changes include supported display/window mode, monitor selection, resolution, refresh rate and output changes that may make the menu unreadable. Group related values so they are confirmed/restored together. Mere rendering quality normally remains an independent unit unless its adapter declares a real display risk.

Capture the last working **effective** display state, including all supported group members. Require a ready compatible presenter before changing it. Reserve the display transaction exclusively; disable overlapping controls/actions.

Request the mode change, wait for the supported transition/readback and ensure the confirmation view is present. Use the separate 5-second transition timeout recommendation. Then show Keep Changes and Revert with a visible **15-second** deadline from an unscaled monotonic real-time clock. Keep Changes is never automatically focused/accepted as consent. Escape, closing the dialog, loss of the presenter or expiry reverts. Losing focus does not pause or reset the deadline.

Unity documents that resolution changes occur at the end of the frame, and that refresh-rate changes through this API are specific to exclusive fullscreen. Verify the resulting Windows player state rather than treating `SetResolution` returning as immediate success. [T02](13_SourcesAndProvenance.md)

On Keep Changes, read back once more, validate current support, commit the accepted display state and persist it. If saving then fails, keep the confirmed effective display but state it is not saved and show Retry Save. On Revert/expiry, restore/read back the previous group, leave the player's attempted changes pending and retain other saved successes.

If the monitor disappears, the exact old state may no longer be possible. Restore a conservative available windowed fallback and show the actual result; do not claim that the original monitor/mode was restored. Preserve the previous save unless the player explicitly accepts and applies the fallback.

If the process hangs or the operating system suspends it, Settings cannot guarantee execution precisely at 15 seconds. Check deadline immediately when execution resumes; a fresh process ignores any unconfirmed candidate because it was never persisted. Test focus loss, low frame rate, time scale zero, sleep/resume, UI disable and process termination.

## Leaving the menu

Back, Escape and close requests with pending changes show Apply Changes / Discard Changes / Keep Editing. Keep Editing is the conservative dismissal/default. Apply exits only after the operation resolves with no remaining pending changes or unconfirmed display transaction. On partial failure, stay in the menu with details. Discard removes only Pending and leaves committed deferred settings intact.

An application-quit request may use the same flow through the existing UI quit route. Forced termination cannot be intercepted reliably; do not promise saving on crash. Never make writes on quitting the only persistence mechanism.

## Safe start

Proposed launch flag: `--geurts-settings-safe-start`. Parse it early in Settings initialisation without changing the project's normal startup owner. Apply an available conservative windowed display at or below 1280 x 720, output high-dynamic-range off when supported, and independent default menu navigation. Keep existing game options/presets untouched and display a persistent recovery banner.

Disable automatic activation of risky saved values until the user reviews and Applies them. Safe start is a temporary policy, not an additional Default preset. An early graphics-device failure before Settings initialises is outside its recovery guarantee; document a manual supported launch/file-repair path rather than promising a universal rescue.

## Operation outcomes and messages

Use explicit outcomes such as APPLIED_AND_SAVED, SAVED_WAITING_FOR_SCENE, APPLIED_NOT_SAVED, FAILED_PENDING, SKIPPED_DEPENDENCY, DISPLAY_AWAITING_CONFIRMATION, REVERTED and RECOVERY_INCOMPLETE. These are proposed semantic labels; implement using state facets so combinations remain truthful.

Messages name the setting/group, what failed, what did succeed, whether anything was saved, available remedies and any restart requirement. Never display a generic success toast after an operation with unresolved failures.
