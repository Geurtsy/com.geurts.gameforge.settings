# Settings, Audio and UI acceptance

This opt-in suite exercises three real packages together without creating a mandatory package dependency. The `Tests~` folder is ignored by normal Unity package imports. Copy its `Editor` folder into `Assets/ReleaseIntegration/` in a disposable isolated validation project. Never copy it into the consuming game project merely to update a brick.

Install every Geurts dependency from an immutable Git URL. The suite expects the nine primary catalogue packages to be installed and verifies their Git source identities; the separate optional Pooling FMOD adapter is not installed in this fixture. Use God 0.20.0 or newer, Settings 0.2.1, UI Foundations 0.8.1, Audio 0.3.0, Object Pooling 0.2.1 and Scene Loading 0.2.1, plus the compatible Documentation, Diagnostics and Save and Load packages. Import the licensed Odin Inspector, Quantum Console and FMOD Unity 2.03.14 prerequisites separately.

Set `GEURTS_AUDIO_TEST_BANKS` to owned FMOD 2.03.14 synthetic banks containing the six category VCAs `vca:/GeurtsMaster`, `vca:/GeurtsMusic`, `vca:/GeurtsSoundEffects`, `vca:/GeurtsAmbience`, `vca:/GeurtsInterface` and `vca:/GeurtsDialogue`. The Audio authoring/native validation fixture supplies these banks. Do not redistribute licensed vendor assets or substitute a user's unrelated sound banks.

Run Unity 6000.3.24f1 in the background with `-batchmode -runTests -testPlatform EditMode -testFilter Geurts.ReleaseIntegration`, the isolated `-projectPath`, and explicit `-testResults` and `-logFile` destinations. Do not add `-quit` to the test run. Use the graphics-capable background Editor for actual UI Toolkit panels; no desktop control or physical input is needed. Collect the process exit status, XML and log. A launch, successful compilation or missing result file is not a pass.

The five cases verify:

- UI hydration, two shared slider views, Stage, Cancel, Apply and accepted-value reload against the real Settings service and real native FMOD VCA gains, in both brick startup orders.
- Exactly one active persistence owner while Settings is connected; legacy Audio preference calls cannot overwrite the accepted settings or their files.
- Audio becoming ready after Settings initialization, automatic accepted-value activation, retained pending edits and Audio withdrawal, in both startup orders.
- Immutable Git source identities for every installed Geurts package.

The native FMOD system uses `NOSOUND_NRT`. Reflection connects its owned VCA handles to the production Audio adapter, so this suite does not claim to validate Audio's bank-preparation path. Separate Audio Windows player tests cover real bank preparation and playback lifecycle. These tests also do not establish audible quality, physical device loss, physical keyboard/controller input or the native visual acceptance matrix.

The release integration run on 2026-09-30 passed all five cases with no skips in Unity 6000.3.24f1. Its production candidates were Settings `534917cfc2572101d6bef9fb9fa3eae57e91a941`, UI `1065ece0f8b80e582c8fc145f52a725ca7b2e674`, Audio `f6fcb80381ce7ca0053d4e0aea79273c05d4e0ee` and God `ac5136fcf617fc69e43972a64132a537452ace9a`. Final release publication and the separate old-to-new Git installation check are recorded in the owning release validation notes.
