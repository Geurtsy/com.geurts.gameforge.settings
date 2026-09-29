# Settings Catalogue and Recommended Defaults

## Contract, not fictional feature support

This is a candidate coverage inventory, not a statement that every pipeline or game already implements each effect. Each row must be resolved against actual source, build configuration and hardware. Compound rows must be expanded into independently identified child settings wherever a user could reasonably adjust the parameters separately; do not ship one opaque blob when individual controls are meaningful.

The owner's supported options determine real choices and valid ranges. No placeholder control may report success without an effect. Do not add a renderer, water system, voice service or Sound engine just because a catalogue row mentions one. Preserve extensibility so later providers can register further settings without changing core.

## Coverage record required for every row

Record stable ID(s), owner, descriptor asset, real adapter, Unity/package version, supported pipeline/build/hardware, available options/range/units, authored Default value, effective readback, activation timing, linked group/rules, UI renderer and test evidence.

Track **implementation status** separately from **runtime availability**:

| Implementation status | Meaning |
|---|---|
| NOT IMPLEMENTED | Requested work remains; not an acceptable disguised hardware limitation. |
| IMPLEMENTED, UNVERIFIED | Real code exists; required evidence is missing. |
| VERIFIED | Named tests passed on recorded configurations. |
| EXTERNAL PROVIDER REQUIRED | The owning optional game/Sound/render/vendor system is genuinely absent; record contract tests and the real integration gap separately. |
| BUILD-TIME ONLY | Not meaningfully switchable in this running build; report in editor coverage, not as a working player option. |
| OUT OF SCOPE | Explicitly excluded by this plan; state the rule. |

Runtime availability includes available, prerequisite unmet, device unsupported, provider stopped, feature absent from build and temporary failure. Do not advertise universal support from a catalogue entry.

## Defaults policy

Use the game's authored, verified baseline for its single Default preset. This plan deliberately does not prescribe one universal shadow resolution, texture budget or volume for every game/hardware configuration. Editor setup must resolve concrete values before shipping. No unresolved "Auto" value may be presented as a concrete runtime result unless an actual tested automatic resolver exists.

Use finite validated numbers, stable enum/choice identifiers and real supported device modes. Show units. Separate output resolution from rendering scale. Optional features default to the game-author's explicit configuration; missing features remain unavailable. Safe start is a different temporary recovery policy, not a quality preset.

A dedicated accessibility-settings category is excluded. Normal graphics and control features remain in their natural categories, and existing UI readability/focus requirements remain intact.

## Important verified engine boundary

On desktop, Unity's `QualitySettings.vSyncCount > 0` overrides `Application.targetFrameRate`. The initial pacing adapter must expose this relationship clearly, with appropriate unavailable/conflict handling, rather than claiming two independent effective caps. Additional proprietary pacing modes require their own provider evidence. [T07](13_SourcesAndProvenance.md)

Resolution/refresh changes require actual Windows-player verification; the Editor Game view alone does not prove monitor output behaviour. [T02](13_SourcesAndProvenance.md)

## Display and output

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C001: `geurts.display.mode` | Windowed, borderless or supported exclusive fullscreen | Choice | Windows display adapter | Authored supported mode | Confirmed display group |
| C002: `geurts.display.monitor` | Target display | Choice | Windows display-selection adapter | Authored/current supported display | Confirmed display group |
| C003: `geurts.display.resolution` | Output width and height | Resolution | Windows display adapter | Authored supported dimensions | Confirmed display group |
| C004: `geurts.display.refreshRate` | Output refresh rate | Rational rate | Exclusive-mode capability where supported | Authored supported refresh ratio | Confirmed display group |
| C005: `geurts.display.highDynamicRange` | High-dynamic-range output | Boolean | Output device, operating system, build and pipeline support | Authored baseline | Confirmed display group |
| C006: `geurts.display.paperWhite` | High-dynamic-range paper white | Float | Calibrated output adapter | Authored calibrated value | Adapter declares display risk |
| C007: `geurts.display.peakLuminance` | High-dynamic-range peak luminance | Float | Calibrated output adapter | Authored/display-validated value | Adapter declares display risk |
| C008: `geurts.display.brightness` | Brightness calibration | Float | Game/pipeline calibration pass | Authored neutral value | After Apply |
| C009: `geurts.display.gamma` | Gamma calibration | Float | Actual colour-space-aware game implementation | Authored neutral value | After Apply |
| C010: `geurts.display.aspectPolicy` | Aspect-ratio and letterbox policy | Choice | Game camera/presentation owner | Authored policy | After Apply |
| C011: `geurts.display.windowSize` | Windowed client dimensions | Dimensions | Window adapter; unify with resolution where identical | Authored supported dimensions | Confirmed display group |

## Frame pacing and rendering performance

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C012: `geurts.performance.verticalSync` | Vertical synchronisation / interval | Choice | Unity Windows adapter | Authored interval | After Apply; conflicts with unsupported cap combinations |
| C013: `geurts.performance.foregroundFrameRateLimit` | Foreground frame-rate limit | Integer or Unlimited | Unity Windows pacing adapter | Authored cap | After Apply |
| C014: `geurts.performance.menuFrameRateLimit` | Menu frame-rate limit | Integer or Unlimited | Game reports menu state to pacing owner | Authored cap | After Apply |
| C015: `geurts.performance.backgroundFrameRateLimit` | Background frame-rate limit | Integer or Unlimited | Focus-aware pacing owner | Authored cap | After Apply |
| C016: `geurts.performance.runInBackground` | Continue running while unfocused | Boolean | Unity/app lifecycle adapter | Authored setting | After Apply; safety deadlines must remain valid |
| C017: `geurts.performance.renderScale` | Internal rendering scale | Float | Installed rendering pipeline adapter | Authored scale | After Apply |
| C018: `geurts.performance.dynamicResolution` | Dynamic resolution enabled | Boolean | Working dynamic-resolution controller | Authored state | After Apply |
| C019: `geurts.performance.minimumRenderScale` | Dynamic-resolution minimum scale | Float | Dynamic-resolution controller | Authored minimum | After Apply; linked range validation |
| C020: `geurts.performance.maximumRenderScale` | Dynamic-resolution maximum scale | Float | Dynamic-resolution controller | Authored maximum | After Apply; linked range validation |
| C021: `geurts.performance.dynamicResolutionTarget` | Dynamic-resolution target frame budget | Float | Actual supported controller | Authored target | After Apply |
| C022: `geurts.performance.upscaler` | Upscaling/reconstruction method | Choice | Installed supported pipeline/vendor implementation | Authored compatible method | Adapter-supported timing |
| C023: `geurts.performance.upscalerQuality` | Upscaler quality mode | Choice | Selected upscaler reports modes | Authored compatible mode | After Apply where supported |
| C024: `geurts.performance.upscalerSharpness` | Upscaler sharpening | Float | Selected upscaler exposes parameter | Authored neutral value | After Apply |
| C025: `geurts.performance.frameGeneration` | Frame generation | Choice | Real installed vendor/pipeline provider | Authored state | Provider-supported timing; no fake toggle |
| C026: `geurts.performance.latencyMode` | Render latency mode | Choice | Real installed latency-control provider | Authored mode | Provider-supported timing |
| C027: `geurts.performance.renderQueueDepth` | Queued-frame/render latency budget | Integer | Verified renderer capability, not a driver edit | Authored value | Provider-supported timing |
| C028: `geurts.performance.textureStreaming` | Texture streaming enabled | Boolean | Built streaming data and runtime capability | Authored state | Adapter-supported timing |
| C029: `geurts.performance.textureMemoryBudget` | Texture streaming memory budget | Integer, mebibytes | Verified streaming owner | Authored bounded budget | After Apply where supported |
| C030: `geurts.performance.textureStreamingConcurrency` | Streaming request concurrency | Integer | Verified streaming owner | Authored safe limit | Adapter-supported timing |
| C031: `geurts.performance.asynchronousUploadBudget` | Asynchronous upload time budget | Float, milliseconds | Verified Unity/pipeline upload API | Authored budget | Adapter-supported timing |
| C032: `geurts.performance.asynchronousUploadBuffer` | Asynchronous upload buffer size | Integer, mebibytes | Verified upload API | Authored safe buffer | Adapter-supported timing |
| C033: `geurts.performance.particleBudget` | Particle/effect simulation budget | Integer | Game effects owner | Authored budget | After Apply or next scene |
| C034: `geurts.performance.decalBudget` | Active decal budget | Integer | Game/pipeline decal owner | Authored budget | After Apply or next scene |
| C035: `geurts.performance.animationBudget` | Animation update budget/distance | Structured | Game animation owner | Authored policy | After Apply or next scene |
| C036: `geurts.performance.simulationQuality` | Exposed simulation-quality policy | Choice | Game explicitly owns safe quality modes | Authored policy | Owner-declared boundary; not automatic fixed-timestep editing |

## Geometry, terrain and visibility

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C037: `geurts.graphics.viewDistance` | View distance | Float | Game camera/visibility owner | Authored distance | After Apply |
| C038: `geurts.graphics.levelOfDetailBias` | Level-of-detail bias | Float | Verified Unity/pipeline adapter | Authored bias | After Apply |
| C039: `geurts.graphics.maximumLevelOfDetail` | Maximum mesh detail level | Integer/choice | Verified level-of-detail adapter | Authored limit | After Apply |
| C040: `geurts.graphics.levelOfDetailFade` | Level-of-detail transition/fade | Choice/float | Built compatible shaders and owner | Authored transition | Adapter-supported timing |
| C041: `geurts.graphics.objectDensity` | Decorative object density | Float | Game population/decoration owner | Authored density | After Apply or next scene |
| C042: `geurts.graphics.objectDistance` | Decorative object distance | Float | Game decoration owner | Authored distance | After Apply |
| C043: `geurts.graphics.terrainDetail` | Terrain geometric detail | Float/choice | Actual terrain implementation | Authored detail | Adapter-supported timing |
| C044: `geurts.graphics.terrainBasemapDistance` | Terrain basemap transition distance | Float | Terrain adapter | Authored distance | After Apply |
| C045: `geurts.graphics.terrainDetailDistance` | Terrain detail draw distance | Float | Terrain adapter | Authored distance | After Apply |
| C046: `geurts.graphics.terrainDetailDensity` | Terrain detail density | Float | Terrain adapter | Authored density | After Apply |
| C047: `geurts.graphics.treeDistance` | Tree draw distance | Float | Terrain/vegetation owner | Authored distance | After Apply |
| C048: `geurts.graphics.treeBillboardDistance` | Tree billboard transition | Float | Vegetation system supports billboards | Authored transition | After Apply |
| C049: `geurts.graphics.treeMeshBudget` | Full-detail tree count/budget | Integer | Vegetation owner | Authored budget | After Apply |
| C050: `geurts.graphics.grassDensity` | Grass density | Float | Vegetation owner | Authored density | After Apply |
| C051: `geurts.graphics.grassDistance` | Grass draw distance | Float | Vegetation owner | Authored distance | After Apply |
| C052: `geurts.graphics.vegetationInteraction` | Vegetation displacement/interaction | Boolean/choice | Actual vegetation interaction feature | Authored state | After Apply |
| C053: `geurts.graphics.occlusionCulling` | Exposed occlusion-culling mode | Choice | Game/pipeline supports safe switching | Authored policy | Adapter-supported timing |
| C054: `geurts.graphics.impostorQuality` | Impostor/billboard quality | Choice | Actual impostor implementation | Authored mode | Adapter-supported timing |
| C055: `geurts.graphics.geometryQuality` | Mesh/tessellation/displacement policy | Choice | Actual game/pipeline support | Authored mode | Adapter-supported timing |

## Textures, filtering and anti-aliasing

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C056: `geurts.graphics.textureQuality` | Texture resolution / mip quality | Choice | Verified Unity texture policy | Authored quality | Adapter-supported timing |
| C057: `geurts.graphics.textureGroupQuality` | Per-texture-group quality overrides | Structured | Named supported texture groups | Authored group values | Adapter-supported timing |
| C058: `geurts.graphics.anisotropicFiltering` | Anisotropic filtering mode/level | Choice | Verified renderer/texture adapter | Authored filtering | After Apply |
| C059: `geurts.graphics.textureFiltering` | Texture filtering override policy | Choice | Game explicitly supports policy | Authored filtering | Adapter-supported timing |
| C060: `geurts.graphics.antiAliasing` | Anti-aliasing method | Choice | Actual camera/pipeline renderer | Authored method | Adapter-supported timing |
| C061: `geurts.graphics.multisampleCount` | Multisample anti-aliasing sample count | Choice | Supported forward/rendering path | Authored sample count | Adapter-supported timing |
| C062: `geurts.graphics.temporalQuality` | Temporal anti-aliasing quality | Choice | Actual temporal implementation | Authored quality | After Apply |
| C063: `geurts.graphics.temporalSharpness` | Temporal anti-aliasing sharpening | Float | Actual temporal implementation | Authored sharpness | After Apply |
| C064: `geurts.graphics.textureMipBias` | Texture mip bias | Float | Verified supported texture/pipeline scope | Authored bias | Adapter-supported timing |

## Lighting and shadows

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C065: `geurts.graphics.shadowMode` | Shadow mode | Choice | Installed rendering pipeline | Authored mode | Adapter-supported timing |
| C066: `geurts.graphics.shadowDistance` | Shadow distance | Float | Installed rendering pipeline | Authored distance | After Apply |
| C067: `geurts.graphics.shadowResolution` | Main-light shadow resolution | Choice | Installed rendering pipeline | Authored resolution | Adapter-supported timing |
| C068: `geurts.graphics.additionalShadowResolution` | Additional-light shadow resolution | Choice | Actual additional shadows | Authored resolution | Adapter-supported timing |
| C069: `geurts.graphics.shadowCascades` | Shadow cascade count/splits | Structured | Pipeline-supported cascade modes | Authored cascades | Adapter-supported timing |
| C070: `geurts.graphics.softShadows` | Soft-shadow mode/quality | Choice | Built compatible shadow feature | Authored mode | After Apply where supported |
| C071: `geurts.graphics.contactShadows` | Contact shadows | Choice | Actual contact-shadow feature | Authored mode | After Apply |
| C072: `geurts.graphics.contactShadowDistance` | Contact-shadow distance/budget | Float | Actual contact-shadow feature | Authored budget | After Apply |
| C073: `geurts.graphics.shadowCacheBudget` | Shadow cache/update budget | Structured | Actual cached-shadow system | Authored budget | Adapter-supported timing |
| C074: `geurts.graphics.additionalLights` | Additional-light quality/count | Choice/integer | Actual renderer capability | Authored limit | Adapter-supported timing |
| C075: `geurts.graphics.ambientOcclusion` | Ambient occlusion enabled/quality | Choice | Actual ambient-occlusion feature | Authored quality | After Apply |
| C076: `geurts.graphics.ambientOcclusionRadius` | Ambient-occlusion radius/intensity | Structured | Ambient-occlusion owner | Authored values | After Apply |
| C077: `geurts.graphics.globalIllumination` | Runtime global-illumination mode | Choice | Actual realtime/screen-space implementation | Authored mode | Adapter-supported timing |
| C078: `geurts.graphics.globalIlluminationBudget` | Global-illumination quality/budget | Structured | Active implementation | Authored budget | After Apply where supported |
| C079: `geurts.graphics.probeQuality` | Light/reflection probe evaluation quality | Choice | Actual probe system | Authored quality | Adapter-supported timing |
| C080: `geurts.graphics.volumetricLighting` | Volumetric-lighting quality | Choice | Actual volumetric feature | Authored quality | After Apply |
| C081: `geurts.graphics.volumetricBudget` | Volumetric resolution/sample budget | Structured | Actual volumetric feature | Authored budget | Adapter-supported timing |

## Reflections, water and ray tracing

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C082: `geurts.graphics.reflectionQuality` | Reflection quality | Choice | Active reflection implementation | Authored quality | After Apply |
| C083: `geurts.graphics.reflectionResolution` | Reflection render resolution | Choice/float | Active reflection implementation | Authored resolution | Adapter-supported timing |
| C084: `geurts.graphics.reflectionDistance` | Reflection distance | Float | Active reflection implementation | Authored distance | After Apply |
| C085: `geurts.graphics.reflectionUpdateRate` | Reflection update budget | Float/integer | Actual realtime reflection owner | Authored budget | After Apply |
| C086: `geurts.graphics.screenSpaceReflections` | Screen-space reflections | Choice | Actual pipeline feature | Authored quality | After Apply |
| C087: `geurts.graphics.planarReflections` | Planar reflections | Choice | Actual planar-reflection owner | Authored mode | After Apply |
| C088: `geurts.graphics.waterQuality` | Water quality | Choice | Actual water implementation | Authored quality | Adapter-supported timing |
| C089: `geurts.graphics.waterSimulation` | Water simulation detail | Choice | Actual water simulation | Authored detail | Adapter-supported timing |
| C090: `geurts.graphics.waterRefraction` | Water refraction/underwater effects | Choice | Actual water feature | Authored mode | After Apply |
| C091: `geurts.graphics.rayTracing` | Ray tracing enabled/mode | Choice | Verified build, graphics API, hardware and pipeline | Authored compatible state | Adapter-supported timing |
| C092: `geurts.graphics.rayTracedReflections` | Ray-traced reflection quality | Choice | Actual ray-traced reflection implementation | Authored quality | Adapter-supported timing |
| C093: `geurts.graphics.rayTracedLighting` | Ray-traced lighting quality | Choice | Actual ray-traced lighting implementation | Authored quality | Adapter-supported timing |
| C094: `geurts.graphics.rayTracedShadows` | Ray-traced shadow quality | Choice | Actual ray-traced shadow implementation | Authored quality | Adapter-supported timing |
| C095: `geurts.graphics.rayTracingBudget` | Ray sample, distance and bounce budgets | Structured | Active ray-tracing provider | Authored budgets | Adapter-supported timing |
| C096: `geurts.graphics.denoising` | Denoising mode/quality | Choice | Actual denoiser provider | Authored mode | After Apply where supported |

## Post-processing and effects

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C097: `geurts.graphics.bloom` | Bloom enabled/intensity | Structured | Active post-processing feature | Authored values | After Apply |
| C098: `geurts.graphics.motionBlur` | Motion blur enabled/intensity | Structured | Active post-processing feature | Authored values | After Apply |
| C099: `geurts.graphics.depthOfField` | Depth-of-field mode/quality | Choice | Active post-processing feature | Authored mode | After Apply |
| C100: `geurts.graphics.filmGrain` | Film grain enabled/intensity | Structured | Active post-processing feature | Authored values | After Apply |
| C101: `geurts.graphics.vignette` | Vignette enabled/intensity | Structured | Active post-processing feature | Authored values | After Apply |
| C102: `geurts.graphics.chromaticAberration` | Chromatic aberration | Float/Boolean | Active post-processing feature | Authored values | After Apply |
| C103: `geurts.graphics.lensDistortion` | Lens distortion | Float/Boolean | Active post-processing feature | Authored values | After Apply |
| C104: `geurts.graphics.lensFlare` | Lens flares / lens dirt | Structured | Actual lens effects | Authored values | After Apply |
| C105: `geurts.graphics.sharpening` | Final-image sharpening | Float | Actual sharpening pass | Authored value | After Apply |
| C106: `geurts.graphics.exposure` | Exposure policy/compensation | Structured | Game-supported exposure owner | Authored values | After Apply |
| C107: `geurts.graphics.toneMapping` | Tone-mapping method | Choice | Game-approved working methods | Authored method | After Apply |
| C108: `geurts.graphics.colourGrading` | Exposed colour-grading parameters | Structured | Game-approved grading owner | Authored neutral values | After Apply |
| C109: `geurts.graphics.fog` | Fog quality/distance | Structured | Actual fog owner | Authored values | After Apply |
| C110: `geurts.graphics.clouds` | Cloud quality/distance | Structured | Actual cloud owner | Authored values | After Apply |
| C111: `geurts.graphics.weatherEffects` | Weather visual density/quality | Structured | Game weather owner | Authored values | After Apply |
| C112: `geurts.graphics.particleQuality` | Particle visual quality | Choice | Game effect owner | Authored quality | After Apply |
| C113: `geurts.graphics.effectDistance` | Visual-effect draw distance | Float | Game effect owner | Authored distance | After Apply |
| C114: `geurts.graphics.decalQuality` | Decal quality/distance/lifetime | Structured | Game/pipeline decal owner | Authored values | Adapter-supported timing |

## Keyboard, mouse and action controls

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C115: `game.controls.actionBindings` | Per-action primary/additional bindings | Binding set | Game action catalogue and Input System | Authored binding IDs/paths | After Apply |
| C116: `game.controls.compositeBindings` | Movement and other composite parts | Binding set | Authored supported composites | Authored composite | After Apply |
| C117: `game.controls.modifierBindings` | Supported modifier/chord bindings | Binding set | Declared supported action interactions | Authored combinations | After Apply |
| C118: `game.controls.contextBindings` | Context/action-map bindings | Binding set | Game action-map owner | Authored contexts | After Apply |
| C119: `game.controls.mouseSensitivity` | Mouse sensitivity | Float | Game camera/input receiver | Authored value | After Apply |
| C120: `game.controls.mouseHorizontalSensitivity` | Horizontal mouse sensitivity | Float | Game input receiver | Authored value | After Apply |
| C121: `game.controls.mouseVerticalSensitivity` | Vertical mouse sensitivity | Float | Game input receiver | Authored value | After Apply |
| C122: `game.controls.aimSensitivity` | Aim/zoom sensitivity multipliers | Structured | Game aiming receiver | Authored multipliers | After Apply |
| C123: `game.controls.invertHorizontal` | Invert horizontal look | Boolean | Game input receiver | Authored state | After Apply |
| C124: `game.controls.invertVertical` | Invert vertical look | Boolean | Game input receiver | Authored state | After Apply |
| C125: `game.controls.mouseSmoothing` | Mouse smoothing | Float/choice | Actual game smoothing implementation | Authored policy | After Apply |
| C126: `game.controls.mouseAcceleration` | Mouse acceleration policy | Choice/float | Actual game acceleration implementation | Authored policy | After Apply |
| C127: `game.controls.scrollSensitivity` | Mouse-wheel sensitivity | Float | Game/UI input owner | Authored value | After Apply |
| C128: `game.controls.holdToggleActions` | Per-action hold/toggle policy | Choice per action | Game explicitly supports both behaviours | Authored action policy | After Apply |
| C129: `game.controls.doublePressTiming` | Double-press/tap timing | Float | Supported action interaction | Authored timing | After Apply |
| C130: `game.controls.holdDuration` | Hold-interaction duration | Float | Supported action interaction | Authored timing | After Apply |
| C131: `game.controls.cameraFieldOfView` | Camera field of view | Float | Game camera receiver; validate intended axis | Authored view | After Apply |
| C132: `game.controls.cameraDistance` | Camera distance | Float | Game camera supports distance | Authored distance | After Apply |
| C133: `game.controls.cameraMotion` | Camera motion/bob policy | Choice/float | Actual game camera feature | Authored policy | After Apply |

## Gamepad and supported extra devices

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C134: `game.controls.gamepadBindings` | Per-action gamepad bindings | Binding set | Supported Input System layout and UI integration | Authored bindings | After Apply |
| C135: `game.controls.gamepadSensitivity` | Gamepad look/aim sensitivity | Structured | Game input receiver | Authored values | After Apply |
| C136: `game.controls.stickDeadzones` | Inner/outer stick deadzones | Structured | Supported processors | Authored zones | After Apply; inner less than outer |
| C137: `game.controls.stickResponse` | Stick response curves | Choice/parameters | Game-approved processors | Authored curve | After Apply |
| C138: `game.controls.triggerThresholds` | Trigger deadzones/thresholds | Structured | Supported trigger processors | Authored thresholds | After Apply |
| C139: `game.controls.gamepadInversion` | Per-stick/per-axis inversion | Structured | Game input receiver | Authored values | After Apply |
| C140: `game.controls.vibration` | Vibration enabled/strength | Structured | Actual device and haptics owner | Authored values | After Apply |
| C141: `game.controls.inputDevice` | Preferred supported input device | Choice | Real device enumeration and binding policy | Authored/automatic policy | After Apply |
| C142: `game.controls.deviceSwitching` | Supported device-switch behaviour | Choice | Game input/UI owner | Authored policy | After Apply |
| C143: `game.controls.specialisedAxes` | Wheel/joystick axes and calibration | Structured | Optional real device adapter | Authored calibration | Provider-supported timing |

## Sound-owned audio and voice hooks

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C144: `geurts.audio.masterVolume` | Master volume | Float | Sound master bus | Authored safe value | After Apply |
| C145: `geurts.audio.musicVolume` | Music volume | Float | Sound music bus | Authored value | After Apply |
| C146: `geurts.audio.effectsVolume` | Sound effects volume | Float | Sound effects bus | Authored value | After Apply |
| C147: `geurts.audio.dialogueVolume` | Dialogue volume | Float | Sound dialogue bus | Authored value | After Apply |
| C148: `geurts.audio.ambienceVolume` | Ambience volume | Float | Sound ambience bus | Authored value | After Apply |
| C149: `geurts.audio.interfaceVolume` | Interface sound volume | Float | Sound interface bus | Authored value | After Apply |
| C150: `geurts.audio.mute` | Master/category mute | Boolean/structured | Sound bus owner | Authored state | After Apply |
| C151: `geurts.audio.backgroundAudio` | Unfocused audio policy | Choice | Sound focus owner | Authored policy | After Apply |
| C152: `geurts.audio.outputDevice` | Audio output device | Choice | Sound backend enumeration | System/default authored policy | Provider-supported timing |
| C153: `geurts.audio.speakerLayout` | Speaker/channel layout | Choice | Actual backend/device support | Authored supported layout | Provider-supported timing |
| C154: `geurts.audio.spatialAudio` | Spatial audio method | Choice | Actual installed Sound implementation | Authored method | Provider-supported timing |
| C155: `geurts.audio.dynamicRange` | Dynamic-range mode | Choice | Actual Sound mix presets | Authored mode | After Apply |
| C156: `geurts.audio.reverb` | Reverb enabled/quality | Choice | Actual Sound effect | Authored mode | After Apply |
| C157: `geurts.audio.occlusion` | Sound occlusion quality | Choice | Actual Sound occlusion | Authored mode | After Apply |
| C158: `geurts.audio.doppler` | Exposed Doppler policy | Choice/float | Sound permits game-level adjustment | Authored policy | After Apply |
| C159: `geurts.audio.sampleRate` | Output sample rate | Choice | Actual backend/device reports supported values | Authored rate | Provider may require restart |
| C160: `geurts.audio.bufferSize` | Audio buffer/latency mode | Choice | Actual backend supports safe reconfiguration | Authored stable mode | Provider may require restart |
| C161: `geurts.audio.voiceBudget` | Real/virtual voice budget | Structured | Sound engine exposes safe budgets | Authored budgets | Provider-supported timing |
| C162: `geurts.audio.resamplingQuality` | Audio resampling quality | Choice | Actual backend support | Authored quality | Provider-supported timing |
| C163: `geurts.audio.distanceQuality` | Distance/spatial calculation quality | Choice | Actual Sound implementation | Authored quality | After Apply |
| C164: `game.voice.enabled` | Voice communication enabled | Boolean | Separate real voice owner via Sound/provider | Authored state | After Apply; no chat engine created |
| C165: `game.voice.inputDevice` | Microphone/input device | Choice | Actual voice capture owner | Authored/default device | Provider-supported timing |
| C166: `game.voice.inputGain` | Microphone input gain | Float | Actual voice capture owner | Authored value | After Apply |
| C167: `game.voice.outputVolume` | Voice communication volume | Float | Actual voice mixer | Authored value | After Apply |
| C168: `game.voice.activation` | Push-to-talk/voice-activation policy | Choice | Actual voice feature | Authored policy | After Apply |
| C169: `game.voice.activationThreshold` | Voice-activation threshold | Float | Actual activation feature | Authored threshold | After Apply |
| C170: `game.voice.noiseProcessing` | Noise suppression/echo processing | Structured | Actual supported voice processing | Authored policy | Provider-supported timing |

## Game-specific extensibility demonstrations

| Reference / proposed setting ID | Player option | Type | Required real owner/capability | Default | Timing / constraints |
|---|---|---|---|---|---|
| C171: `game.enemy.aggression` | Enemy aggression | Float | Game-owned example receiver | Demonstration 1.0, not a game balance mandate | After Apply |
| C172: `game.enemy.perception` | Enemy perception distance | Float | Game-owned receiver | Game-authored value | After Apply |
| C173: `game.enemy.population` | Enemy population policy | Choice/integer | Game-owned spawning receiver | Game-authored policy | Next run by default |
| C174: `game.enemy.behaviour` | Enemy behaviour profile | Stable choice | Actual game behaviour profiles | Game-authored profile | Owner-supported boundary |
| C175: `game.world.size` | New-world size | Stable choice | Actual new-world generator | Game-authored choice | Next new game |
| C176: `game.world.dayLength` | Day/night duration | Float | Actual world-clock owner | Game-authored duration | Owner-supported boundary |
| C177: `game.gameplay.difficulty` | Game difficulty | Stable choice | Actual game difficulty owner | Game-authored choice | Owner-supported boundary |
| C178: `game.gameplay.resourceRate` | Resource/spawn multiplier | Float | Actual game economy/spawn owner | Demonstration 1.0, not a balance mandate | Next run or after Apply as owner supports |

## Control-specific requirements

Provide full per-action rebinding for supported devices, including multiple slots, composites and explicitly supported modifiers. Validate conflicts only within simultaneously active contexts unless the game declares global overlap. The conflict dialog shows both actions/bindings and permits editing either; no silent swap/unbind.

Keep an independent recovery navigation route. A proposed binding cannot remove the only reachable Apply/Cancel/Back path. The user can deliberately rebind ordinary menu actions once a verified fallback exists. Capture has an editor-configurable 10-second default timeout and a documented cancel control that is not inadvertently captured.

Use actual game-owned action maps; do not generate a game's action list merely from the example names. Raw-input/device capabilities are reported honestly. No operating-system mouse acceleration, driver settings or arbitrary device registry modifications are part of this brick.

## Render-pipeline adapter requirements

Universal and High Definition rendering require their own verified API mappings, where those pipelines are actually present. The initial development fixture uses the inspected project's pipeline, not an automatically installed replacement. For each supported adapter, record which changes require rebuilding resources, which are runtime-safe, and which are impossible after shader/feature stripping.

Keep runtime clones/overrides for mutable pipeline/volume/camera configuration rather than editing package/project source assets during Play. Handle multiple cameras and scene transitions through owner scope; do not blindly assign the same world setting to UI or preview cameras.

Vendor upscaling, frame generation, ray tracing and latency modes require real installed implementations and compatible build/hardware. Do not use driver registry hacks, fabricated DLLs or fake toggles. A missing implementation must be differentiated from unsupported hardware.

## Explicit non-settings

Compilation backend, render-pipeline installation, graphics API build list, shader stripping, baked lighting authoring, graphics-driver control panel options, operating-system power plans, overclocking, processor affinity, process priority and network authority are not universal runtime player settings. An editor capability report may explain them; a restart message must not pretend a build-time change can be activated without a new build.

Presets do not add a second layer of hidden quality settings. Applying a preset expands to visible staged IDs and uses the same rules as manual edits. Keep exactly one protected Default preset and unlimited user-defined presets.

## Completion rule

Complete every directly implementable setting required by the active supported owners, document verified optional-provider coverage, and identify actual absent-owner gaps. The final coverage ledger must never be a list of controls with unimplemented setters. The framework and adapter contracts are complete only when new owner settings flow through the same editor, validation, UI, Apply, preset and XML paths without core changes.
