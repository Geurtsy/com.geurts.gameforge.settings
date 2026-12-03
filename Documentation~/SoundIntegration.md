# Settings sound integration

## Built-in Unity audio by default

Install Settings and Audio from the current Commandments catalogue. FMOD is completely optional. In the retained bootstrap, author AudioProjectConfiguration, SoundLibrary and AudioSoundDefinition assets with Unity AudioClips; assign AudioBootstrapBinding and its compatible AudioListener. See Audio's current Getting Started and runtime API guides for readiness checks. Do not create another Audio service or use DontDestroyOnLoad.

When both running providers are available, Audio registers its six category settings through God's optional IForgeSettingsProviderRegistry. No Audio assembly dependency is added to Settings. Author Settings presentation for these descriptors, Stage a reviewed value, then explicitly Apply or Cancel. Stage alone changes no mix gain. Reacquire withdrawn providers; disabling Audio removes its live adapters while Settings preserves stored values.

The fixed existing IDs are `geurts.audio.masterVolume`, `geurts.audio.musicVolume`, `geurts.audio.soundEffectsVolume`, `geurts.audio.ambienceVolume`, `geurts.audio.interfaceVolume` and `geurts.audio.dialogueVolume`. Preserve their spelling for saved-data compatibility. New game IDs use lower_snake_case segments within the required owner-qualified Settings identity.

AudioSettingsProvider uses AudioService.ReadCategoryVolume and ApplySettingVolume, independent of the chosen backend. Built-in audio combines master and category gains on owned Unity voices. It does not silently author AudioMixer assets, exposed parameters or alter global AudioListener.volume. Verify descriptor availability, Apply result, effective readback and persistence. Check speaker output separately in an interactive session; a successful setting transaction is not listening acceptance.

## Optional FMOD backend

Only projects that deliberately select FMOD need the separately licensed compatible FMOD Unity integration and Audio-owned optional integration sources. Configure the FMOD project, banks, listener and authored category/VCA routing through that backend's current guide. The same Settings IDs and explicit transaction flow remain in use. Missing backend assets or unavailable adapters require correction; never install FMOD automatically or translate a Unity clip into an FMOD event.

Removing or stopping either brick retains user-authored assets and saved settings. Diagnose through the current operation result and available Diagnostics checks; do not hide failure behind unavailable optional logging. The checked game-setting extension is in [practical integration](GameIntegration.md).

<!-- GEURTS-RELEASE-CONTEXT:BEGIN -->
```json
{
  "packageId": "com.geurts.gameforge.settings",
  "packageVersion": "0.9.10",
  "dependencies": {
    "com.geurts.gameforge.god": "0.49.0",
    "com.unity.modules.uielements": "1.0.0",
    "com.unity.modules.terrain": "1.0.0",
    "com.unity.inputsystem": "1.20.0"
  }
}
```
<!-- GEURTS-RELEASE-CONTEXT:END -->
