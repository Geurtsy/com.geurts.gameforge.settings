# Optional Sound integration - Settings 0.2.1 / Audio 0.7.1
Settings owns pending proposals and accepted player configuration. Audio owns the actual FMOD effects. Both current packages depend only on God 0.35.0 or newer as a Geurts brick; neither requires the other. The neutral integration contracts were introduced in God 0.20.0. Install the published Git packages through God. FMOD for Unity remains an independently supplied prerequisite of Audio.

## Supplied owner contract

Audio 0.3.0 exposes six float descriptors, with range 0 through 1 and After Apply timing: `geurts.audio.masterVolume`, `geurts.audio.musicVolume`, `geurts.audio.soundEffectsVolume`, `geurts.audio.ambienceVolume`, `geurts.audio.interfaceVolume` and `geurts.audio.dialogueVolume`. These use Audio's authored defaults, rather than the current player preferences. The final effects ID is `soundEffectsVolume`; the planning inventory's proposed `effectsVolume` was never a published Settings identifier.

The adapters read the actual FMOD VCA base gain. Apply and Restore check FMOD's native result and read that controllable value back. The base gain is distinct from the final output gain, which can also include snapshots and other FMOD modulation. Registration, UI hydration, preset selection and Stage do not write the VCA. Missing banks, VCAs or a stopped backend have explicit unavailable results.

While the Settings registry is available, Audio suspends its legacy preference mutation and persistence path so there is one authority for these six settings. Temporary focus muting uses an instance envelope and does not rewrite the Settings VCA value. Audio republishes its provider when the backend becomes ready so values skipped during startup can be reconciled. Withdrawal releases registration before the backend stops. Settings preserves saved and pending entries for an unavailable owner.

## Other audio and voice features

Output devices, speaker layouts, DSP buffers, sample rates, voice capture and voice processing still need real owner APIs. They are not supplied by the six volume adapters. A future adapter must declare its supported activation boundary, restore behavior, authored default and actual readback. Device choices must use stable identities; enumeration order must not reinterpret a saved index.

## Verification boundary

Generic coordinator tests use labelled fake providers for transaction faults and do not prove FMOD integration. The separate opt-in integration fixture exercises the actual Settings and UI services with FMOD's native VCA backend. Consult [Validation](Validation.md) and the Audio package's validation record for the executed versions and results. Headless backend readback does not establish audible playback, physical input, device loss, hardware routing or native rendered acceptance. Those remain unverified under the user's background-only testing constraint.

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.settings",
  "packageVersion": "0.7.1",
  "dependencies": {
    "com.geurts.gameforge.god": "0.35.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.inputsystem": "1.20.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
