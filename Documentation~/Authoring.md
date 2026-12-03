# Settings Panel and Auto Settings Menu

Version 0.9.11 preview. Requires God 0.49.0. Auto Settings Menu authoring and preview additionally require UI Foundations 0.11.0. Native layout, scaling, focus and physical-input acceptance remain unverified.

With the shared Settings eligibility API introduced in God 0.48.22, a periodic authoring refresh reads the foundation and Settings state once. Menu findings use the same observation as the menu controls. Saving a reviewed operation still checks current eligibility. Settings 0.9.6 retained a legacy authoring path for earlier God versions.

## Automatic Unity setup
For player key mapping, select PlayerInput and gameplay maps and enable **Include gameplay rebinding**. Review/create the connections, save the scene and connect the catalogue to Auto Settings Menu. UI Foundations 0.14.0 adds Add Binding, per-control removal and stacked conflict editors. See [mapping setup, API and limits](StorageAndApi.md#help-player-control-mapping).


Use **Your Settings > Automatic Unity settings setup > Find Unity targets**. This prepares a draft only. Select the loaded provider scope (normally the retained bootstrap root), camera, optional terrain, PlayerInput and comma-separated gameplay maps. Automatic discovery accepts only unambiguous targets. UI navigation maps are excluded; existing composites, modifier combinations and authored gamepad bindings are retained.

Select **Review Automatic Setup**, inspect the complete setting list and findings, then **Create and Connect All**. The action creates missing definition assets, a Resources catalogue, an owned scene root and real provider references with Undo. Save the affected scene. Connect the returned catalogue and the shared Apply/Cancel actions to the game's UI; no UI package is required for setup.

- Display: one linked mode, resolution/window-size and refresh group, monitor when enumeration is available, plus HDR. Keep/Revert and Windows/hardware availability remain required.
- Performance/graphics: VSync, frame cap, background execution, queued frames, texture streaming/budgets/uploads, mip limits, anisotropic filtering and LOD. Queued frames remain Direct3D 11 only.
- Scene: explicit camera field of view, view distance and occlusion; terrain controls when a terrain is assigned. Scene targets must belong to the selected loaded scene.
- Input: the existing provider registers the selected authored bindings dynamically; it does not manufacture gameplay actions or duplicate their definitions.
- URP: conditional integration creates pipeline controls and available authored post-processing controls. It preserves the active pipeline/profile. Post-processing requires one global Volume with a profile and URP camera data in the selected scene. Missing/ambiguous effects and inactive overrides receive explicit findings, without silently changing the game's look.

An exact repeat reuses the same assets and providers. Existing defaults and identities are retained; incompatible owners, changed provider targets, collisions and stale reviews block mutation. Setup never applies effects, changes project rendering/input backends, installs peers, saves unrelated scene edits or replaces authored profiles. The owner scene must remain loaded while its providers are needed. Missing authored targets need explicit selection before their controls can work; hardware controls remain conditional in players.

**Code/automation:** `SettingsAutomaticSetup.Suggest()` proposes targets. Own/dispose the plan from `SettingsAutomaticSetup.Review(request)`, inspect `Errors`, `Findings`, `Definitions` and `CanCommit`, then explicitly invoke `SettingsAutomaticSetup.Commit(plan)`. `commit_automatic_setup` accepts that exact plan as its typed payload; operation inspection supplies no new review authority. The Editor controls and public API use the same transaction and stale-review guard. Custom package integrations implement `ISettingsAutomaticSetupExtension` and contribute definitions plus serialized provider configuration through the plan.

## Quick start

Open **Tools > Geurts Game Forge > Settings System**, or choose Settings in God's Installed Brick Menus. Both surfaces contain the same three areas: **Your Settings**, **Connections**, and **Auto Settings Menu**. Back to God remains available in the embedded view.

1. **Create Setting.** Choose a built-in starter or Custom Setting. Enter a name, type and Authored Default; set limits and menu visibility.
2. **Connect Target.** Choose ScriptableObject, Component, or Existing Provider. Select the actual scene object or open provider-prefab scope, then its field. For a configuration asset, select every consumer and its serialized reference field.
3. **Review setup.** Read the exact assets, fields, consumer references, provider host and catalogue changes. Select **Create and Connect**. Save the edited scene or prefab when ready.
4. **Auto Settings Menu.** Choose the runtime catalogue, existing UI host, Settings button and appearance. Configure categories/order in the definitions.
5. **Refresh Preview.** Try normal and narrow widths. Pop Out Preview shares the same preview values. Neither view changes game effects, source assets, player files or appearance preferences.
6. **Connect to My Menu.** Review its route and persistent callbacks. Explicitly select Replace Selected Route only for a reviewed conflict. Save the scene/prefab and check the menu and effects in the game.

Cancel setup creates nothing. Moving between areas preserves the draft. Existing definitions use **Save Changes and Connect**; the source is unchanged until that action. Undo groups the authored changes. An exact repeat creates no duplicate definitions, providers, catalogue entries or callbacks. A changed selection, source/reference, asset, callback or unavailable module invalidates a prior review.

A new custom name proposes a lowercase saved key and a DATA_Settings PascalCase filename. Explicit custom destinations and existing authored identities remain unchanged. Advanced configuration retains the original key of an existing definition. A collision is an error with an explicit correction; setup never appends an arbitrary suffix or overwrites another owner's asset.

## Supported targets

| Target or member | Support |
|---|---|
| Serialized instance fields | Boolean, Int32, finite binary32 float, bounded text and ordinary Int32 enum without flags or aliases. Public serialized fields and private `[SerializeField]` fields are supported. |
| Nested classes and structs | Validated, non-polymorphic paths. Struct changes are copied back. Null parents remain unavailable; browsing never creates them. Discovery explains paths deeper than eight containers. |
| Enum | Declared member names are stable identities. Numeric backing values are retained; unknown values, flags, aliases and other backing types are rejected. |
| Component | Explicit actual scene instance or the component inside the instantiated dedicated provider prefab. Selecting a prefab asset alone is insufficient; open it in Prefab Mode to author its instance wiring. |
| ScriptableObject | Saved source asset plus explicit consumer reference fields. One connection owns one copy per selected source/scope and shares it across the selected consumers. |
| Existing Provider | Actual provider metadata and ownership, including its default, constraints, dependencies and application timing. Select Review provider settings explicitly, then select its saved definition; an owner without an authored definition must expose one through its existing extension API. |
| Properties/custom behavior | Require an existing owner adapter with validation, readback, restoration and AOT support. Arbitrary getters/setters are never called during discovery or preview. A supported serialized auto-property backing field is treated as a field. |
| Unsupported | Static/constant/read-only fields, collections/elements, managed-reference or polymorphic paths, cycles, nested Unity object writes, lossy type changes and implicit display-risky/linked transactions. The panel gives a reason and the Existing Provider route. |

**Review target value as Authored Default** is a separate explicit read, followed by **Use reviewed value**. Connecting or discovering a member never adopts its current value automatically. Existing type, key, owner, version or enum-contract changes require an explicit owner migration or a new setting.

The consumer acknowledgment means the game reads that reference live. Consumers that cache a different source, load assets independently, or initialize before the connection cannot be connected by making an unused clone. Script execution order at or before -32000 is rejected during authoring. Supported consumers initialize later and read the redirected reference on use.

## Ownership and status

**Check Connection** reports definition references, provider registration, provider ownership, value type, and runtime target separately. Edit Mode leaves runtime activation **Not checked**. In the game, the report names the authored source, resolved live copy, consumers, Pending Value and Applied Value. Missing or replaced targets remain unavailable while accepted desired values are retained.

Registration and discovery are inert. During Play, the connection redirects supported consumers before their initialization. Apply uses the existing Settings validation and activation boundaries. Cancel discards pending edits. Source assets are never used as writable runtime targets. Cleanup restores only values/references still owned by the connection, preserves another owner's replacement, releases registrations, and destroys the owned copy. Scope ownership uses the actual scene/prefab references, without object-name lookup, Editor IDs or DontDestroyOnLoad.

Use one host to aggregate sources for the same settings owner. Duplicate field writers, consumer-reference writers, owner registrations and incompatible contracts are rejected. Changing a shared consumer list requires an explicit review naming every affected setting; all fields continue to share one copy.

Use an existing catalogue for related settings. The runtime loader includes catalogues under Resources. A dedicated provider authored in Prefab Mode is included through the catalogue's provider reference; save that prefab before building. A scene host uses explicit scene references and must be in an included scene. Build validation checks required providers and the complete shared definition/rule set. A selected menu catalogue filters rows; it never removes hidden definitions from shared validation.

Apply and Cancel operate on the **one shared Settings draft**, including edits made in other views. Numeric/dependency rules must also define the intended application order where intermediate independent changes matter. Generic field connections do not promise coherent linked restoration for arbitrary gameplay behavior.

## Menu routing and preview

Auto Settings Menu uses the existing UI Foundations runtime renderer and controls. It supports both Panel Renderer and retained UI Document hosts. Setup never upgrades a renderer, replaces a theme asset, changes an unrelated menu, or converts Settings Demo into real settings.

Review includes existing navigation and persistent action callbacks. An identical real callback is reused. An explicit replacement removes only the reviewed navigation callbacks; unrelated behavior is preserved. Navigation owned by another host, or a conflicting action shared by another menu entry, requires a dedicated Settings action first. Unknown custom callbacks are listed, preserved, and remain the game owner's responsibility.

Empty catalogues explain how to add visible settings. Exposed is labeled **Show in Auto Settings Menu** without changing its serialized field. Hidden and developer-only definitions keep their validation contracts. Preview labels, Apply/Cancel/Back, availability and supported structured controls use the production presentation path.

Inline and pop-out trees share one panel-owned memory session. They share pending/applied values, validation and cancellation. Width changes preserve values. Definition/catalogue/rule/appearance changes explicitly reset the session and explain that reset. Closing one view preserves the other; closing its panel, a script reload or a Play transition releases the owned views/session. Reopening creates clean values. Another Settings panel or window is never closed.

Preview adapters are inert. The facade exposes no file, preset-import/export or input-capture capability. It has no file watcher or native dialogs; quit and real effect actions are unavailable. Appearance reads the selected authored theme without loading or saving player preferences.

God supplies one eligibility decision based on installed package identity/version, saved enabled state and the compatible UI-owned Editor API. Missing, disabled, incompatible and unknown evidence remain distinct. Actions recheck eligibility immediately before mutation. Edit Mode availability never relies on a running BrickHost alone.

## Public backend for automation

The panel uses these same supported operations. Tools can prepare a draft, inspect structured issues and commit a fresh review without interacting with Editor controls:

```csharp
using (var draft = new SettingsSetupDraft())
{
    draft.Definition.Configure("game.settings.ball_speed", "game.settings",
        "Ball speed", "Movement speed after Apply", ForgeSettingValue.Float(5),
        SettingsTargetConnection.AdapterKey, 0, 30);
    draft.DefinitionPath = "Assets/_Project/Settings/Settings/DATA_Settings_BallSpeed.asset";
    draft.Catalogue = selectedCatalogue;
    draft.Scope = selectedSceneScope;
    draft.Target = selectedConfigurationAsset;
    draft.MemberPath = "_movement._speed";
    draft.Consumers = new[] { new SettingsConsumerBinding(selectedConsumer, "_configuration") };
    draft.ConsumersReadLive = true; // Confirm the documented consumer contract first.
    var review = SettingsAuthoring.Review(draft);
    if (review.CanCommit)
    {
        var result = SettingsAuthoring.Commit(draft, review);
        // Inspect result.Succeeded, Issues, Created, Reused and Changed.
    }
}
```

- `SettingsMemberDiscovery.Discover` returns metadata and unsupported-member reasons; `ReviewValue` is the explicit value-adoption read.
- `SettingsConnectionStatus.Inspect` separates authored checks from runtime evidence.
- `SettingsTargetConnection.Configure`, `SettingsProviderHost.Configure`, `SettingsCatalogue.Configure` and `ConfigureProvider` are the owning configuration surfaces. Editor callers own Undo and targeted saving; configure runtime components before enabling them.
- `ForgeSettingsAuthoring.MenuEligibility` discovers `IForgeSettingsMenuAuthoring`. Its `Inspect` and `Commit` take `ForgeSettingsMenuRequest` with the explicit host, menu, screen/button or action, catalogue and appearance. Neither Settings nor God references the optional UI assembly.
- `SettingsPreviewSession.CreateAsync` owns isolated values and pure rules; `SettingsPreviewController` owns the inline/pop-out lifetime. Preview views are disposable.
- `SettingsBindingLinker` preserves only selected field chains and enum names from included scenes/provider prefabs for stripped IL2CPP builds. Runtime access uses cached field metadata, not Editor serialization or generated code.

Authoring errors have stable codes, human messages, suggested actions and object context. Commit revalidates immediately. On failure it reverts this Undo group, removes only its new assets/objects, and restores only its known writes to existing assets. It preserves earlier unsaved edits. An external write or failed cleanup is reported; there is no broad backup, migration or recovery framework.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.settings",
  "packageVersion": "0.9.11",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.inputsystem": "1.20.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
