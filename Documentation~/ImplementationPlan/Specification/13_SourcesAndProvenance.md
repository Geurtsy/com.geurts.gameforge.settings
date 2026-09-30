# Sources and Provenance

**Plan version:** 1.0.0  
**Research date:** 29 September 2026  
**Primary feature source:** The user's Settings interview in this conversation, including the final request to choose recommended remaining details and create the Codex plan.

## What is source-derived versus newly designed

D01-D13 and Q01-Q18 in [Decisions and Scope](01_DecisionsAndScope.md) preserve the user's requirements and individual interview choices. R01-R31 are recommendations adopted under the user's final delegation. The architecture, proposed contracts, XML schema, example identifiers, catalogue, milestone sequence and acceptance scenarios are design work for this plan; they are not claims that those features exist already.

Repository information below was retrieved read-only through the GitHub connection. No repository was modified. Documentation was selected from one snapshot, package **0.24.1** at `877827e5099437264ba792ba827140cd50204324`. Package sources use the immutable catalogue pins below where inspected. Implementation must still inspect the actual selected local workspace, which can differ from this research snapshot.

The reviewed package README/integration documentation describes supported surfaces. Except for the specifically listed Settings lifecycle file, this was not a complete line-by-line audit of the package implementation. Exact signatures, assembly availability, installed APIs, runtime behaviour and local compilation remain M00 and implementation gates.

## Repository sources

### S01: documentation entry

[AI_READ_FIRST.md, 0.24.1](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/AI_READ_FIRST.md). Entry/manifest sequence, single-snapshot boundary, versioning and managed documentation separation. Read initially from main and resolved to the commit shown above.

### S02: manifest

[GeurtsTechniqueManifest.md, 0.24.1](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniqueManifest.md). Selects applicable current technical authorities, ForgeDevelopment reading scope and version registry. Current generic techniques supersede the uploaded historical paths for the subjects they own.

### S03: technical authority

[GeurtsTechnicalTechnique.md, 0.12.12](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsTechnicalTechnique.md). Unity 6000.3 target, Windows authoring/build workflow, CRLF text, licensed Odin and Quantum Console baseline, UI Toolkit/Odin rules, lifecycle cleanup, code documentation and honest verification. Follow this owner rather than a copied technical-priority list in the plan.

### S04: brick contract and actual catalogue

[GeurtsBrickContract.md, 1.7.0](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsBrickContract.md) and [GeurtsBrickCatalogue.json, package 0.24.1](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsBrickCatalogue.json). God-only required Geurts dependency, optional peer contracts, lifecycle, package identity, store/removal boundaries and verified immutable release sources. Catalogue release availability is not proof of runtime functionality.

### S05: Settings starter

[Settings README](https://github.com/Geurtsy/com.geurts.gameforge.settings/blob/49e2dd0b66abfab63d20ca2b2c74cf049b0b76d6/README.md) and [Runtime/SettingsBrick.cs](https://github.com/Geurtsy/com.geurts.gameforge.settings/blob/49e2dd0b66abfab63d20ca2b2c74cf049b0b76d6/Runtime/SettingsBrick.cs), version **0.1.0**. Confirms informational starter, standalone root package, actual `SettingsBrick` identity/lifecycle and no implemented gameplay settings service. The README describes `Editor/SettingsWindow.cs`, starter tests and `Runtime/link.xml`; those descriptions are not claims their complete source was audited here.

### S06: UI Foundations overview

[UI README, 0.7.0](https://github.com/Geurtsy/com.geurts.gameforge.userinterface/blob/8721309eb5c305ab55bc0ec8f9eebd504294fbe9/README.md). Ordered controls, editable drafts, local Settings demos, source-authoring persistence, initial mouse/keyboard scope and pending native/visual preview acceptance.

### S07: UI integration contract

[UI Documentation~/Integration.md, 0.7.0](https://github.com/Geurtsy/com.geurts.gameforge.userinterface/blob/8721309eb5c305ab55bc0ec8f9eebd504294fbe9/Documentation~/Integration.md). Typed channels, silent SetValue versus outward UserChanged, disposable controls, navigation/host ownership, local-demo reset and independent immediate-save Appearance preferences.

### S08: umbrella repository

[Main GeurtsGameForge README](https://github.com/Geurtsy/GeurtsGameForge/blob/main/README.md), read from the default branch on the research date. Describes the integration/historical-evidence repository and fixture `UNITY_TEST_GeurtsGameForge` on 6000.3.24f1. It contains older package descriptions than S04. This source is not an immutable package pin, a local-project inspection or evidence of the latest Unity patch.

### S09: agent setup boundary

[GeurtsAIAgentSetupTechnique.md, 2.0.2](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsAIAgentSetupTechnique.md). Routes to the actual entry/manifest; native route and Codex-guide installation are separately scoped actions. This bundle supplies an explicitly pasted task prompt, not a replacement native guide.

### S10: folder ownership

[GeurtsFolderStructureTechnique.md, 0.13.1](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsFolderStructureTechnique.md). Relevant sections cover Docs versus managed reference content, project-authored Settings/UI assets, supported Unity asset ownership and preservation. The plan folder is project documentation, not a new generic managed-folder creation tool.

### S11: shared Editor presentation

[GeurtsEditorUIThemeTechnique.md, 1.2.0](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsEditorUIThemeTechnique.md). Shared God theme/window/inspector APIs, green-accent dark Editor presentation, actual disabled reasons and visual checks. Runtime game UI is outside this Editor-only theme authority.

### S12: automation

[GeurtsGameForgeAutomationTechnique.md, 0.9.1](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsGameForgeAutomationTechnique.md). Source inspection, scoped reusable implementation, safe Unity-owned serialization, small validated changes and truthful outcomes.

### S13: diagnostics integration

[GeurtsDiagnosticsTechnique.md, 0.3.10](https://github.com/Geurtsy/GeurtsGameForge_Documentation/blob/877827e5099437264ba792ba827140cd50204324/GeurtsTechniques/GeurtsDiagnosticsTechnique.md). Relevant logging, classification, health/inspection, input-focus and absent-Diagnostics command-policy boundaries. Existing metric ownership remains with Diagnostics; Settings does not create a replacement metrics stack.

### S14: God package overview

[God README, 0.15.0](https://github.com/Geurtsy/com.geurts.gameforge.god/blob/427bec2159a171cf811fa12792b7275f44f04b79/README.md). Standalone package root, lifecycle/cooperation ownership and shared Editor API documentation. Concrete `BrickContext` source/signatures must be inspected during M00; no claim is made that a keyword search alone established them.

### S15: uploaded historical documents

`GeurtsTechnicalGuidelines.md` 0.3.0; `Brick001_GeurtsDiagnostics_BrickScope.md` 0.1.0; `Milestone001_GeurtsDiagnostics_ProjectSkeleton_FirstVerticalSlice_Plan.md` 0.1.0; `GeurtsAIResponseControlGuildlines_V1.0.md`.

These user-provided files supply historical context and planning style, not evidence that the contemporary Settings or UI package is implemented. They are not copied into this bundle as competing generic authorities. The current user's specific Settings choices remain the feature source.

## Primary technical references

These support narrow API facts and design safeguards, not a blanket compatibility guarantee. Examples and recommendations in this plan still require compilation and target testing.

| ID | Primary reference | Fact used and limitation |
|---|---|---|
| T01 | [Unity 6000.3 ScriptableObject](https://docs.unity3d.com/6000.3/Documentation/Manual/class-ScriptableObject.html) | Authored shared assets are suitable for definitions; deployed player preferences require a separate persistence mechanism. |
| T02 | [Unity 6000.3 Screen.SetResolution](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Screen.SetResolution.html) | Transition is frame-delayed; supported modes/readback matter; refresh behaviour and monitor scope are constrained. |
| T03 | [Unity 6000.3 Application.persistentDataPath](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/Application-persistentDataPath.html) | Resolve the actual game-local persistent directory instead of hard-coding a user's path. |
| T04 | [Microsoft XmlReaderSettings](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-xml-xmlreadersettings) and [DtdProcessing](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-xml-xmlreadersettings-dtdprocessing) | Explicit resolver/DTD restrictions and input limits for untrusted editable XML. |
| T05 | [Microsoft File.Replace API](https://learn.microsoft.com/pl-pl/dotnet/api/system.io.file.replace) | Replacement-plus-backup semantics; the retrieved official localisation was used. This is not evidence of atomic compare-and-swap, arbitrary-editor coordination or full power-loss durability. |
| T06 | [Microsoft FileSystemWatcher supplementary remarks](https://learn.microsoft.com/en-us/dotnet/fundamentals/runtime-libraries/system-io-filesystemwatcher) | Duplicate/lost events and overflow require coalescing and rescan. Modern .NET reference pages do not authorise .NET 10-only APIs in Unity. |
| T07 | [Unity 6000.3 QualitySettings.vSyncCount](https://docs.unity3d.com/6000.3/Documentation/ScriptReference/QualitySettings-vSyncCount.html) | Desktop vertical synchronisation can override the ordinary frame-rate target; the menu must explain the interaction rather than claim two independent active caps. |
| T08 | [OpenAI: running long-horizon tasks with Codex](https://developers.openai.com/blog/run-long-horizon-tasks-with-codex) | Optional supporting workflow reference for separate specification, execution plan and evidence tracking. No Codex installation or runtime dependency is required by this plan. |

Versioned Input System 1.20/1.19 documentation retrieval was unavailable during this research. S06/S07 describe the UI package's selected dependency and supported integration, but exact rebinding implementation must be checked against installed source/documentation in M00. No failed fetch is cited as API evidence.

## Citation convention

References such as `[S04, S07; T03]` point to the entries in this document. Repository facts, user decisions and new recommendations have distinct provenance. API names labelled proposed are not source-derived symbols. Source claims describe their recorded revision, not every future version.
