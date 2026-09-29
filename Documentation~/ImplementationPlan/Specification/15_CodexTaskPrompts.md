# Codex Task Prompts

Use these after the [starting instruction](00_CodexStartHere.md). They are task messages, not replacement AGENTS files. Every session begins with applicable existing agent guidance and the actual Forge entry/manifest, then the plan and current progress evidence. Do not repeat the interview.

## Resume the next milestone

```text
Continue the GeurtsSettingsCodexPlan implementation from its actual working state.
Read the active Forge documentation entry/manifest and this plan's decision register,
then inspect 11_ProgressAndEvidence.md and Git status in every affected checkout.
Verify the previous milestone's evidence rather than assuming its label means done.
Choose the next dependency-ready milestone from 09_ImplementationMilestones.md.
Preserve existing changes and the user's current UI work. Implement and validate the
next coherent increment, repair failures within scope, and update the progress record.
Use the existing Settings package, God-owned neutral contracts and UI Foundations.
Do not install optional packages, publish releases or replace live package sources.
Report actual work and evidence, separating unexecuted tests and blocked environments.
```

## Reconcile an existing implementation with the plan

```text
Inspect the existing Settings implementation before changing it. Map D01-D13,
Q01-Q18 and the delegated recommendations to concrete source, configuration and tests.
Identify implemented, partially implemented, missing and conflicting behaviour.
Preserve working compatible code and stable identities. Do not create a second
settings service or infer implementation from a menu label/lifecycle registration.
Fix the next missing requirement through the milestone sequence, documenting real
technical conflicts and the smallest compatible owner-specific adjustment.
```

## Inspect and extend the user's latest UI work

```text
Read the selected UI Foundations source and the user's uncommitted UI changes.
Map ordered controls, typed channels, creation drafts, navigation, popup dismissal,
focus leases, Appearance persistence and authoring persistence to this plan.
Reuse SetValue/ValueChanged for silent refresh and route user submissions to Stage.
Find and flag direct-to-game listeners that bypass Apply/Cancel on Settings channels.
Extend only missing generic presentation capabilities in the UI owner; preserve
custom UXML, menus, theme assets, source GUIDs and independent Appearance behaviour.
Prove generated and manually placed controls share one setting and one draft state.
Do not claim gamepad/native/visual support without the corresponding player evidence.
```

## Add a real catalogue adapter

```text
Select the next unimplemented applicable C-number from 08_SettingsCatalogue.md.
Verify the real owner, installed pipeline/backend and supported runtime APIs.
Implement its definition, typed adapter, availability/readback, default/reset,
constraints, timing and failure handling without changing Settings core.
For compound entries, expose independently editable child definitions where needed.
Write tests for staging, Apply, Cancel, persistence, invalid/unavailable values and
relevant linked/deferred/display behaviour. Run actual target tests where possible.
Record implementation and availability separately. Do not use “unsupported hardware”
to conceal missing code. Do not change pipelines or add vendor packages silently.
```

## Validate the Sound contract without inventing Sound

```text
Inspect the actual com.geurts.gameforge.audio source and available audio backend.
Implement/validate the neutral automatic registration and Settings/UI connection
specified in 07_UserInterfaceAndSoundIntegration.md, with no mandatory peer links.
If real Sound is present, use its public APIs and verify actual audio effects.
If only the starter is present, keep its gap explicit, provide owner-side integration
requirements and label all fake-provider tests as contract tests, not audio evidence.
Do not create a sound engine, fake device list or second preference store in Settings.
```

## Repair a failed Apply or file-save scenario

```text
Reproduce the reported Settings failure in an isolated fixture using its actual
pending, committed desired, effective and persisted states plus provider availability.
Add the failing case to 10_AcceptanceTests.md's implementation mapping before repair.
Preserve successful independent changes, failed pending edits and last valid files.
Respect linked-group restoration and display confirmation as distinct boundaries.
For a save error, report verified cause and unsaved state rather than assuming disk full.
Fix only the identified defect and necessary nearby integration, then rerun its test
and related regression cases. Never suppress exceptions to make the gate look passed.
```

## Final coverage and release review

```text
Audit the implemented Settings system against every direct/interview requirement,
all delegated recommendations, A001-A116 and every catalogue row/child definition.
Inspect actual source, test results and Windows player evidence. Verify optional peer
absence, lifecycle cleanup, XML safety, external merge, partial-save correctness,
15-second configurable display rollback, safe start, editor authoring and UI reuse.
Verify package versions, runtime version strings, changelogs, identities and examples.
Separate code-complete, tests-authored, tests-run, native-verified and not-available.
Do not call a fake provider or informational starter a production feature.
Produce an honest local release-readiness report and unresolved owner-specific gaps.
Do not publish, tag, push, update the canonical catalogue or mutate the live project
unless the user has separately authorised those operations.
```

## Evidence format

Each report should state the completed requirement/milestone, exact changed ownership surfaces, tests and native scenarios actually run, passed/failed/skipped evidence and the next dependency-ready action. Keep the report concise; put detailed reproducible data in the progress/evidence files.

A missing Editor or licensed package blocks its genuine compile/runtime gate. Continue independent document, pure-logic or source-review work where it is safe and useful, but never replace the missing prerequisite with a dummy system and claim compatibility.
