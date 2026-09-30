# Codex Start Here

**Plan version:** 1.0.0  
**Purpose:** The instruction below is intended to be explicitly supplied to Codex. It is not a replacement `AGENTS.md` and does not install native routes.

## Starting instruction

```text
Implement the Geurts Game Forge Settings System described by the complete
GeurtsSettingsCodexPlan folder in this workspace.

First locate the selected Unity project and the standalone Settings package
source. Preserve uncommitted changes. Read existing applicable agent instructions,
then GeurtsGameForgeDocumentation/AI_READ_FIRST.md and its manifest-selected
techniques from one active documentation snapshot in ForgeDevelopment mode.
For a source-only workspace, use one explicitly selected authoritative
GeurtsGameForge_Documentation checkout, not mixed files from different commits.
Do not update the documentation snapshot or replace agent routes automatically.

Read this folder's README, Decisions and Scope, Repository Alignment, and the
remaining specification documents before choosing the first implementation slice.
The user's direct choices are fixed. Recommended defaults in the decision
register were selected under the user's explicit delegation; implement them
without restarting the interview. Record genuinely incompatible technical facts.

Execute milestone M00 first. Verify exact package sources, editor patch, installed
licensed Odin Inspector and Quantum Console, build profile, input setup, rendering
pipeline and existing UI work. Reuse and extend the existing Settings starter and
UI Foundations surfaces. Never create another settings menu framework, sound
engine, logging system or package updater. God remains the only required Geurts
brick. Use neutral God-owned optional contracts and narrowly scoped adapters.
All names in the plan marked proposed are design targets, not existing APIs.

After M00 passes, implement milestones in order, validate each meaningful change,
repair failures and continue through the authorised scope. Small working slices
are intermediate milestones, not the complete product. Start with a real
frame-rate setting and an editor-authored gameplay setting, then add persistence,
UI, safety and the wider catalogue. Keep the package usable without optional
peer bricks. Do not install or enable optional packages silently.

Use supported Unity Editor APIs for scenes, prefabs and ScriptableObject assets.
Do not fabricate Unity YAML, GUIDs, APIs, validation results or hardware support.
Keep runtime state separate from authored assets. Use Windows-compatible
commands and CRLF for newly authored first-party text.

Record progress, decisions, exact validation commands and evidence in
11_ProgressAndEvidence.md. Record coverage of every entry in the settings
catalogue. Do not convert NOT IMPLEMENTED into UNAVAILABLE to hide missing work.
When Unity or a required licensed dependency is unavailable, identify the exact
blocked gate, complete independent safe work, and do not claim the gate passed.

Preserve existing UI creation drafts, menus, themes, listeners, appearance
persistence and source-authoring behaviour. Settings-bound controls stage values;
they must not call gameplay or Sound directly before Apply.

Increment every changed owning package's version and changelog consistently.
Do not push, merge, publish, tag releases, update catalogue release pins, replace
live project package sources, or alter unrelated assets without separate authority.
Do not claim a new release is published or installed because its source exists.

Finish with completed scope, changed files, test/build/visual evidence, outstanding
integration gaps, and the exact next runnable verification step.
```

## M00: mandatory preflight outputs

Populate the progress document with the actual Unity project path, Settings checkout path and commit, active documentation root/commit, God source/version, UI source/version, Sound availability, exact Unity editor patch, Input System version, render pipeline/version, scripting backend, build profile and initial compilation status. Unknown local values remain unknown until inspected.

Read `ProjectSettings/ProjectVersion.txt`, `Packages/manifest.json` and `Packages/packages-lock.json` from the chosen project. Inspect actual assembly definitions, relevant public APIs, applicable local planning documents and the user's in-progress UI edits. Locate any `Docs/GameDesign/GameDesignManifest.md` and its selected game facts before altering that game's player-facing behaviour. This reusable feature plan is not an invented game design document.

If another implementation already exists, map it to these requirements and extend it. Do not replace it with a second service. If documentation differs from this plan's research snapshot, use the active manifest-selected technical authority, preserve the user's product decisions, and document the precise adjustment.

## Work boundaries

The delivery itself authorises no repository mutation. The starting instruction, when the user supplies it to Codex in a selected workspace, requests implementation there. Package installation, publication, destructive operations, managed documentation replacement and native guide installation remain separate actions with their existing permissions.

Preferred source targets are the existing standalone Settings repository, God for genuinely shared neutral contracts, and UI Foundations for its generic settings controls. Use separate integration packages only where concrete optional APIs require them. Do not create new God-to-Settings, UI-to-Settings or Sound-to-Settings mandatory dependency cycles.

Keep this plan outside the managed documentation snapshot. Do not copy old uploaded technical guidelines into the project as a new competing authority. Do not overwrite the project's `AGENTS.md` or create a second one merely to make this prompt discoverable.

## Authoring and evidence

Use small coherent diffs and preserve `.meta` identities. Opening the Settings editor must be read-only until the user invokes an authoring operation. Automatic provider discovery must not create project files, change a live scene, apply game preferences or rewrite existing menus.

Every execution report must distinguish: source reviewed, source changed, static checks run, Unity compilation run, Edit Mode tests run, Play Mode tests run, Windows player built, Windows player exercised, and visual review performed. A Markdown test specification is not a passed test.

## Minimal user action

Place this folder where Codex can read it and supply the starting instruction. Existing licensed dependencies and an appropriate Windows Unity installation must be available for their gates. The plan does not require a new Codex plugin or a runtime AI service. [S01-S08](13_SourcesAndProvenance.md)
