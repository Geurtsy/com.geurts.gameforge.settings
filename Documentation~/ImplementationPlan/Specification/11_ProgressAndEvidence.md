# Progress and Evidence

**Plan version:** 1.0.0  
**Last prepared:** 29 September 2026  
**Implementation status:** NOT STARTED BY THIS DELIVERY

## Baseline facts

This bundle was written from the interview and a read-only repository/documentation review. It adds no Unity code, no package installation and no GitHub change. The source snapshot is recorded in [Sources and Provenance](13_SourcesAndProvenance.md). The user's local workspace and installed versions were not inspected.

| Surface | Known at delivery | Required implementation evidence |
|---|---|---|
| Documentation source | 0.24.1 at the recorded commit | Active installed/source documentation commit used by Codex |
| Settings source | 0.1.0 informational starter inspected | Actual working source branch, revision, dirty state and package version |
| UI source | 0.7.0 preview documentation inspected | Actual installed version, concrete API review and native/visual tests |
| Sound | Audio 0.1.0 starter in catalogue | Actual implementation owner and supported backend; do not infer a service from registration |
| Unity | Canonical target is 6000.3 LTS | Exact local Editor patch and executable, Build Profile, architecture and backend |
| Licensed dependencies | Required by source contracts | Installed, compatible Odin and Quantum Console assembly/version evidence |
| Render pipeline/input | Local project not inspected | Manifest/lockfile, pipeline asset/type, Input System and device support |
| Test execution | None | Captured commands, result files, native checks and limitations |

## Milestone board

Only change a status based on actual work. Permitted statuses: NOT STARTED, IN PROGRESS, BLOCKED, IMPLEMENTED NOT VERIFIED, VERIFIED FOR STATED SCOPE. An optional-owner gap may be documented without pretending it passed.

| Milestone | Status | Required record |
|---|---|---|
| M00: workspace and baseline | NOT STARTED | Roots, commits, dirty-state preservation, prerequisites and evidence runner |
| M01: contracts and lifecycle | NOT STARTED | Existing API mapping, coordinated owner changes, dependency matrix |
| M02: complete minimal path | NOT STARTED | Definition through editor, Stage/Apply/Cancel and actual sample effect |
| M03: XML persistence | NOT STARTED | Safe write tests, process round trip and state truth |
| M04: UI integration | NOT STARTED | Generated/manual controls, dialogs and regression evidence |
| M05: rules, groups and timing | NOT STARTED | Complete candidate validation, failure closure and activation tests |
| M06: display and safe start | NOT STARTED | Real Windows display/input results and unconfirmed-save protection |
| M07: custom presets | NOT STARTED | Partial masks, protected Default, CRUD and library tests |
| M08: recovery/external edits | NOT STARTED | Preserved originals, migration, 3-way merge and race tests |
| M09: full authoring editor | NOT STARTED | Undo/drafts, theme, build validation and new-setting workflow |
| M10: settings catalogue | NOT STARTED | Row-level implementation, availability and verification ledger |
| M11: Sound integration | NOT STARTED | Fake contract results separated from real Sound owner results |
| M12: release review | NOT STARTED | Complete scope traceability, versions, documentation and build evidence |

## Per-session execution record

Copy this structure for each meaningful implementation session. Keep previous records rather than rewriting history.

- Session date and selected task/milestone:
- Active documentation commit and versions:
- Settings/God/UI/Sound source commits and working-tree state:
- Unity patch, Windows build target, scripting backend, graphics API and render pipeline:
- Exact paths intentionally changed:
- Relevant decisions implemented, with D/Q/R identifiers:
- Commands actually executed and their exit codes:
- Automated results: authored / executed / passed / failed / skipped:
- Native/manual scenarios actually exercised:
- Screenshots, logs and test-result paths:
- Known limitations, blocked prerequisites and unfinished work:
- Next smallest meaningful task:

Empty fields are unknown/unperformed, not success. Avoid storing usernames, secrets or licensing material in shareable evidence.

## Catalogue coverage record

Maintain one entry for every C-number in the [Settings Catalogue](08_SettingsCatalogue.md). Expand compound rows into individual child settings. Every row starts NOT IMPLEMENTED / NOT VERIFIED in this delivery, except that existing external owner implementation may later be established by inspection and tests.

| Catalogue ID and stable setting ID | Actual owner/API | Implementation disposition | Availability evidence | Default provenance | Apply timing/group | Test IDs | Native result/evidence |
|---|---|---|---|---|---|---|---|
| Copy each catalogue entry here during M00/M10 | Not inspected locally | NOT IMPLEMENTED | UNKNOWN | Authored or explicitly proposed | Inspect adapter | Not executed | NOT VERIFIED |

Use the catalogue's separate implementation and availability vocabularies. A feature omitted from code must not be labelled Hardware Unsupported. For absent optional-owner features, record EXTERNAL PROVIDER REQUIRED and name the owner-side task. Build-time-only entries need a reason and must not masquerade as runtime sliders.

## Acceptance execution record

Track A001-A116 individually or link their actual test-runner case names. Retain counts and source revisions with each run. A claimed milestone gate must link the required scenarios, including native checks that cannot run in batchmode.

| Test ID / method | Implementation commit | Environment | Result | Evidence | Remaining limitation |
|---|---|---|---|---|---|
| No test executions in this delivery | Not applicable | Plan authoring only | NOT RUN | [Delivery Validation](16_DeliveryValidation.md) checks documents only | Unity, hardware and package verification remain |

## Release decision record

Do not fill Approved or Verified until the evidence exists. Record intended supported graphics backends, render pipelines, input devices and audio providers. Describe excluded optional features accurately. Audit no mandatory peer dependencies and no unrequested store/appearance/documentation migration.

Publishing, pushing, tagging, updating the canonical catalogue or installing into the user's live project requires explicit authority for those operations. A complete local implementation report does not imply a release was published.
