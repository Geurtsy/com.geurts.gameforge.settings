# Settings catalogue implementation coverage

Initial source audit, 29 September 2026. All 178 entries are tracked; absence of code is not a hardware limitation.

| Catalogue entry | Implementation | Availability | Evidence |
|---|---|---|---|
| C001: `geurts.display.mode` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsDisplayAdapter; combined DisplayConfiguration view. Independent child descriptor export and complete native matrix remain open. |
| C002: `geurts.display.monitor` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C003: `geurts.display.resolution` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsDisplayAdapter; combined DisplayConfiguration view. Independent child descriptor export and complete native matrix remain open. |
| C004: `geurts.display.refreshRate` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsDisplayAdapter; combined DisplayConfiguration view. Independent child descriptor export and complete native matrix remain open. |
| C005: `geurts.display.highDynamicRange` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C006: `geurts.display.paperWhite` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C007: `geurts.display.peakLuminance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C008: `geurts.display.brightness` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C009: `geurts.display.gamma` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C010: `geurts.display.aspectPolicy` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C011: `geurts.display.windowSize` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsDisplayAdapter; combined DisplayConfiguration view. Independent child descriptor export and complete native matrix remain open. |
| C012: `geurts.performance.verticalSync` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C013: `geurts.performance.foregroundFrameRateLimit` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C014: `geurts.performance.menuFrameRateLimit` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C015: `geurts.performance.backgroundFrameRateLimit` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C016: `geurts.performance.runInBackground` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C017: `geurts.performance.renderScale` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsUniversalProvider; source compiles in URP 17.3. 2D renderer rejects 3D controls; authored baseline and rendered-effect evidence remain open. |
| C018: `geurts.performance.dynamicResolution` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C019: `geurts.performance.minimumRenderScale` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C020: `geurts.performance.maximumRenderScale` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C021: `geurts.performance.dynamicResolutionTarget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C022: `geurts.performance.upscaler` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C023: `geurts.performance.upscalerQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C024: `geurts.performance.upscalerSharpness` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsUniversalProvider; source compiles in URP 17.3. 2D renderer rejects 3D controls; authored baseline and rendered-effect evidence remain open. |
| C025: `geurts.performance.frameGeneration` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C026: `geurts.performance.latencyMode` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C027: `geurts.performance.renderQueueDepth` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C028: `geurts.performance.textureStreaming` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C029: `geurts.performance.textureMemoryBudget` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C030: `geurts.performance.textureStreamingConcurrency` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C031: `geurts.performance.asynchronousUploadBudget` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C032: `geurts.performance.asynchronousUploadBuffer` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C033: `geurts.performance.particleBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C034: `geurts.performance.decalBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C035: `geurts.performance.animationBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C036: `geurts.performance.simulationQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C037: `geurts.graphics.viewDistance` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C038: `geurts.graphics.levelOfDetailBias` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C039: `geurts.graphics.maximumLevelOfDetail` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C040: `geurts.graphics.levelOfDetailFade` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C041: `geurts.graphics.objectDensity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C042: `geurts.graphics.objectDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C043: `geurts.graphics.terrainDetail` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C044: `geurts.graphics.terrainBasemapDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C045: `geurts.graphics.terrainDetailDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C046: `geurts.graphics.terrainDetailDensity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C047: `geurts.graphics.treeDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C048: `geurts.graphics.treeBillboardDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C049: `geurts.graphics.treeMeshBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C050: `geurts.graphics.grassDensity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C051: `geurts.graphics.grassDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C052: `geurts.graphics.vegetationInteraction` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C053: `geurts.graphics.occlusionCulling` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C054: `geurts.graphics.impostorQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C055: `geurts.graphics.geometryQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C056: `geurts.graphics.textureQuality` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C057: `geurts.graphics.textureGroupQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C058: `geurts.graphics.anisotropicFiltering` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsAdapters real Unity property mapping. No target-specific authored descriptor shipped yet; owner readback/native evidence remains open. |
| C059: `geurts.graphics.textureFiltering` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C060: `geurts.graphics.antiAliasing` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C061: `geurts.graphics.multisampleCount` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsUniversalProvider; source compiles in URP 17.3. 2D renderer rejects 3D controls; authored baseline and rendered-effect evidence remain open. |
| C062: `geurts.graphics.temporalQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C063: `geurts.graphics.temporalSharpness` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C064: `geurts.graphics.textureMipBias` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C065: `geurts.graphics.shadowMode` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C066: `geurts.graphics.shadowDistance` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsUniversalProvider; source compiles in URP 17.3. 2D renderer rejects 3D controls; authored baseline and rendered-effect evidence remain open. |
| C067: `geurts.graphics.shadowResolution` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsUniversalProvider; source compiles in URP 17.3. 2D renderer rejects 3D controls; authored baseline and rendered-effect evidence remain open. |
| C068: `geurts.graphics.additionalShadowResolution` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsUniversalProvider; source compiles in URP 17.3. 2D renderer rejects 3D controls; authored baseline and rendered-effect evidence remain open. |
| C069: `geurts.graphics.shadowCascades` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsUniversalProvider; source compiles in URP 17.3. 2D renderer rejects 3D controls; authored baseline and rendered-effect evidence remain open. |
| C070: `geurts.graphics.softShadows` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C071: `geurts.graphics.contactShadows` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C072: `geurts.graphics.contactShadowDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C073: `geurts.graphics.shadowCacheBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C074: `geurts.graphics.additionalLights` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C075: `geurts.graphics.ambientOcclusion` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C076: `geurts.graphics.ambientOcclusionRadius` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C077: `geurts.graphics.globalIllumination` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C078: `geurts.graphics.globalIlluminationBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C079: `geurts.graphics.probeQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C080: `geurts.graphics.volumetricLighting` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C081: `geurts.graphics.volumetricBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C082: `geurts.graphics.reflectionQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C083: `geurts.graphics.reflectionResolution` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C084: `geurts.graphics.reflectionDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C085: `geurts.graphics.reflectionUpdateRate` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C086: `geurts.graphics.screenSpaceReflections` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C087: `geurts.graphics.planarReflections` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C088: `geurts.graphics.waterQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C089: `geurts.graphics.waterSimulation` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C090: `geurts.graphics.waterRefraction` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C091: `geurts.graphics.rayTracing` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C092: `geurts.graphics.rayTracedReflections` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C093: `geurts.graphics.rayTracedLighting` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C094: `geurts.graphics.rayTracedShadows` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C095: `geurts.graphics.rayTracingBudget` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C096: `geurts.graphics.denoising` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C097: `geurts.graphics.bloom` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C098: `geurts.graphics.motionBlur` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C099: `geurts.graphics.depthOfField` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C100: `geurts.graphics.filmGrain` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C101: `geurts.graphics.vignette` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C102: `geurts.graphics.chromaticAberration` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C103: `geurts.graphics.lensDistortion` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C104: `geurts.graphics.lensFlare` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C105: `geurts.graphics.sharpening` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C106: `geurts.graphics.exposure` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C107: `geurts.graphics.toneMapping` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C108: `geurts.graphics.colourGrading` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C109: `geurts.graphics.fog` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C110: `geurts.graphics.clouds` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C111: `geurts.graphics.weatherEffects` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C112: `geurts.graphics.particleQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C113: `geurts.graphics.effectDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C114: `geurts.graphics.decalQuality` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C115: `game.controls.actionBindings` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsInputProvider; runtime clone, stable binding IDs, staged capture, contextual duplicates. Four Input tests pass; hardware capture and all composite/context cases remain open. |
| C116: `game.controls.compositeBindings` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsInputProvider; runtime clone, stable binding IDs, staged capture, contextual duplicates. Four Input tests pass; hardware capture and all composite/context cases remain open. |
| C117: `game.controls.modifierBindings` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C118: `game.controls.contextBindings` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | SettingsInputProvider; runtime clone, stable binding IDs, staged capture, contextual duplicates. Four Input tests pass; hardware capture and all composite/context cases remain open. |
| C119: `game.controls.mouseSensitivity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C120: `game.controls.mouseHorizontalSensitivity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C121: `game.controls.mouseVerticalSensitivity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C122: `game.controls.aimSensitivity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C123: `game.controls.invertHorizontal` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C124: `game.controls.invertVertical` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C125: `game.controls.mouseSmoothing` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C126: `game.controls.mouseAcceleration` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C127: `game.controls.scrollSensitivity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C128: `game.controls.holdToggleActions` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C129: `game.controls.doublePressTiming` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C130: `game.controls.holdDuration` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C131: `game.controls.cameraFieldOfView` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C132: `game.controls.cameraDistance` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C133: `game.controls.cameraMotion` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C134: `game.controls.gamepadBindings` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C135: `game.controls.gamepadSensitivity` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C136: `game.controls.stickDeadzones` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C137: `game.controls.stickResponse` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C138: `game.controls.triggerThresholds` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C139: `game.controls.gamepadInversion` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C140: `game.controls.vibration` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C141: `game.controls.inputDevice` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C142: `game.controls.deviceSwitching` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C143: `game.controls.specialisedAxes` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C144: `geurts.audio.masterVolume` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C145: `geurts.audio.musicVolume` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C146: `geurts.audio.effectsVolume` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C147: `geurts.audio.dialogueVolume` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C148: `geurts.audio.ambienceVolume` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C149: `geurts.audio.interfaceVolume` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C150: `geurts.audio.mute` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C151: `geurts.audio.backgroundAudio` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C152: `geurts.audio.outputDevice` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C153: `geurts.audio.speakerLayout` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C154: `geurts.audio.spatialAudio` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C155: `geurts.audio.dynamicRange` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C156: `geurts.audio.reverb` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C157: `geurts.audio.occlusion` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C158: `geurts.audio.doppler` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C159: `geurts.audio.sampleRate` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C160: `geurts.audio.bufferSize` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C161: `geurts.audio.voiceBudget` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C162: `geurts.audio.resamplingQuality` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C163: `geurts.audio.distanceQuality` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C164: `game.voice.enabled` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C165: `game.voice.inputDevice` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C166: `game.voice.inputGain` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C167: `game.voice.outputVolume` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C168: `game.voice.activation` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C169: `game.voice.activationThreshold` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C170: `game.voice.noiseProcessing` | EXTERNAL PROVIDER REQUIRED | Audio 0.1.0 has no playback; no voice owner | Neutral provider contract exists; no actual Sound or voice effect has been demonstrated. |
| C171: `game.enemy.aggression` | IMPLEMENTED, UNVERIFIED | Explicit owner/baseline required | Opt-in EnemyAggressionDemo sample. Separate demonstration object only; sample scene and visible gameplay proof remain open. |
| C172: `game.enemy.perception` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C173: `game.enemy.population` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C174: `game.enemy.behaviour` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C175: `game.world.size` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C176: `game.world.dayLength` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C177: `game.gameplay.difficulty` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
| C178: `game.gameplay.resourceRate` | NOT IMPLEMENTED | NOT CHECKED | No implementation tests yet |
