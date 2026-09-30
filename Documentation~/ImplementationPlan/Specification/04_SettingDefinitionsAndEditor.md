# Setting Definitions and Editor Workflow

## Authoring model

Use project-owned ScriptableObjects for reusable definitions, categories, rule sets, linked groups, provider catalogues and authoring configuration. Runtime changes never overwrite those source assets. Unity's ScriptableObject guidance distinguishes authored assets from save data in deployed games. [T01](13_SourcesAndProvenance.md)

Recommended authored destinations are `Assets/_Project/Settings/SettingsSystem/` for the catalogue and definitions, `Assets/_Project/UI/` for the existing UI asset workflow, and the applicable gameplay-data domain under `Assets/_Project/Data/` for game-owned tuning. Select exact existing folders during M00; create only missing feature-owned parents as part of an explicit authoring action. Package source remains in its standalone repository. [S10](13_SourcesAndProvenance.md)

## Required definition fields

| Field | Rule |
|---|---|
| Stable identifier | Owner-qualified, unique, immutable after release except via an explicit migration; for example `game.enemy.aggression`. |
| Owner identifier | Exact package/game provider identity; not a display label. |
| Definition version | Allows compatible constraint/type migration independent of the XML envelope version. |
| Display label and description | Human-readable full words; optional localisation keys do not require a new localisation system. |
| Value type and codec ID | Boolean, integer, finite floating point, string, stable choice, supported vector/range or structured input binding. |
| Default | Valid value or deterministic developer-approved capability resolver. |
| Constraints | Allowed values/range/step/length, semantic validation, per-device restrictions and units. |
| Category/order/search terms | Stable category identity separate from its display name and menu position. |
| Exposure | Default menu visibility and per-menu inclusion; does not change whether code can read the setting. |
| Unavailable policy | Hidden or disabled with explanation; default disabled. Distinguish unsupported, missing provider, not implemented and temporarily unavailable. |
| Application timing | After Apply, next successful scene transition, next explicit run/new game, or restart. Must be supported by the adapter. |
| Linked group | Optional group identity; mixed timings are invalid unless an explicitly implemented group coordinator supports them. |
| Rule references | Dependencies, mutually exclusive values and dependent ranges. |
| Behaviour adapter | Stable reference to a supported owner binding, not arbitrary member names parsed from XML. |
| UI hint | Toggle, slider with numeric entry, dropdown, binding picker, structured control or custom registered renderer. |
| Flags | Resettable, user-preset eligible, display-risky, developer-only, and optional privacy/redaction metadata. Defaults preserve the user's broad customisability. |

Every player-editable setting is resettable. For a structured setting such as a movement binding, reset operates on the setting as defined and the UI may also expose per-part reset. Read-only hardware/status rows are information, not settings, and must be labelled accordingly.

## The single Default preset

Resolve one protected Default preset from the current validated definitions and project defaults. It is not an editable XML file supplied by a player. It cannot be overwritten or deleted through preset operations. A custom preset cannot impersonate its reserved identity/name.

The initial setup may capture the game's authored render/input/Sound baseline through an explicit editor command with preview and Undo. Merely opening the editor or registering a provider must not capture and save new defaults. Capability-dependent defaults must be deterministic, explainable and validated on the target hardware.

Do not add bundled Low, Medium, High or Ultra presets. Unity quality assets may still exist as project implementation data, but do not turn their indices into a hidden second preset system that silently rewrites granular choices. Preset selection remains explicit and stages a visible change set.

## Central Settings editor

Extend the existing `SettingsWindow` rather than create a competing window. Use the shared God window opener/theme, UI Toolkit for custom window interaction, and Odin for useful asset configuration and validation. The reason for this window beyond individual inspectors is bulk authoring, dependency inspection, provider coverage and cross-asset validation. [S05, S09, S11](13_SourcesAndProvenance.md)

Required areas: catalogue browser/search, categories, definition editor, provider coverage, rule/group editor, Default preset preview, UI binding inspection, runtime state in Play, validation results and operation diagnostics. Runtime inspection is read-only unless an explicit Stage/Apply action is selected.

Actions include Create, Duplicate, Rename Label, Move Category, Validate Selection/All, Find Usages, Preview Generated Menu, and explicitly confirmed Remove. Duplication makes a new stable ID and new Unity asset identity; a label rename preserves both. Removal shows inbound rules, adapters and UI references and never silently deletes them.

Use multi-edit and Undo only for operations with defined semantics. Do not regenerate released setting IDs through bulk operations. Saving source assets uses scoped Unity APIs, not global save-all or hand-edited YAML. Keep existing asset `.meta` identity and prefab overrides intact. The Forge Editor theme applies from the first new screen, without recolouring player-authored runtime UI.

## No-code common rules

Provide an editor rule builder for:

- Requires: a setting/value is usable only when another setting matches a condition.
- Incompatible With: two values may not coexist.
- Dependent Range: one numeric value is bounded by another value or a declared expression from a small safe built-in rule vocabulary.
- Conditional availability: provider/hardware/pipeline support, separate from a user's pending selection.

Rules refer to stable IDs and typed values. Permit bounded conjunction/disjunction where required, but do not introduce a general scripting language. Custom validation remains a code extension with a stable registered ID. No evaluation of code, reflection expressions or downloaded scripts from XML.

Compile and validate the dependency graph during authoring/initialisation. Reject missing references, incompatible types, contradictory defaults and cycles that cannot be satisfied. A legitimate tightly linked set must use an explicit group and coordinator, not a hidden cyclic application order.

One rule engine drives editor warnings, menu availability, conflict dialogs, file loading, presets and Apply. A conflict report contains every participating setting ID, current and proposed values, readable reason and revision. For more than two settings, show the complete group rather than arbitrarily selecting a pair.

Rules detect and explain; they never silently enable, disable, clamp or replace another player choice. Re-evaluate pending-state dependencies so a player can change a prerequisite and its dependent control in one batch. Hardware-unavailable remains different from pending-prerequisite-unmet.

## Behaviour wiring: what an asset does not do

A definition describes a value. An adapter makes it affect the game. Authoring a new Enemy Aggression asset does not generate enemy AI.

Provide reusable applied-value bindings for existing integer, float, Boolean, choice and supported structured receiver patterns. The adapter subscribes to **effective/activated** values, not pending UI edits, receives the current effective value on initialisation, and releases subscriptions when its owner stops. The game owns its actual aggression formula and baseline.

Example workflow: Create `game.enemy.aggression`; choose float, range and default; assign it to an existing typed gameplay adapter with a valid receiver; place the same setting reference on a UI slider or add it to an automatically generated category; validate; enter Play; stage a value; Apply; observe the game-owned receiver; save/relaunch; observe the same accepted value.

Existing adapters should make this editor-only work. A genuinely new domain effect requires a small adapter in that game/domain, not changes to Settings core. A UnityEvent-only setter with no reliable error/readback/restore contract is not magically transactional: label its limitations and reject its use in a linked/display-risky group until an appropriate coordinator exists.

## Authoring/runtime boundary

Changing defaults in the editor is different from changing player values in the game. A live authoring edit must not silently mutate accepted player preferences. Refresh descriptor metadata and revalidate affected pending edits; retain valid user overrides. Apply a changed default at a documented activation boundary only for values still following Default.

Provide a separate test-data directory in Editor Play so routine development does not overwrite a distributed player's real XML. Configure that editor isolation through God-owned brick configuration, and expose the actual path in the editor. Do not redirect a built player's save path to a package/source folder.

## Authoring validation gate

A definition is shippable only when identity/type/default/constraints are valid, its adapter exists or its optional-provider state is explicit, its UI representation is available, rules are consistent, timing/group promises are supported, build inclusion is correct and every public/serialized surface meets current documentation requirements. Diagnostics report exact asset paths locally without indiscriminately exporting machine-specific paths to shared logs.
