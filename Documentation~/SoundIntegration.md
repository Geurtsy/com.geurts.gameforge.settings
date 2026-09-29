# Optional Sound integration

Settings does not implement an audio engine. A later read-only inspection found local Audio 0.2.0 FMOD development source, replacing the earlier 0.1.0 starter. Its public `AudioPreferences.SetVolume`/`SetMuted` update cached preferences and automatically schedule their own God-envelope persistence; `AudioService` applies private FMOD mixer handles during its tick. Those APIs do not expose verified effective bus readback, transactional restore, or a way to disable the competing preference writer. Binding them as Settings adapters would falsely equate cached desired preferences with applied FMOD state and create two persistence authorities. The Audio owner must provide the contract below before production integration. No Audio source or FMOD project was modified.

## Owner contract

An Audio brick depends on God and exposes `IForgeSettingsProvider`. Its `Owner` matches each descriptor's owner. One `ForgeSettingRegistration` joins each immutable descriptor to its `IForgeSettingAdapter`. Connect through `new ForgeSettingsProviderConnection(context, provider)` from the Audio brick's God lifecycle. Stop withdraws the connection before stopping the audio backend. Audio must operate normally when the optional Settings registry is absent; Settings must operate without Audio.

For each actual FMOD bus, author the game default and stable ID (for example, `geurts.audio.musicVolume`), float range 0 through 1 and units. The adapter's `Read` queries the real effective bus gain; `ApplyAsync` changes it only after explicit Apply and checks the backend result. `RestoreAsync` restores the captured gain and checks the result. Registration, UI hydration, preset selection and Stage perform no bus writes. Expose unavailable reasons for missing banks/buses, stopped backends and device loss.

Output-device, speaker-layout, DSP-buffer and sample-rate settings require their own verified owner APIs. Declare the actual supported activation boundary and linked group. Never claim an immediate engine reinitialization is safe without backend evidence. A restart-only desired value remains distinct from the currently active device/configuration. Store stable device identities and display readable names; changing device enumeration order must not reinterpret a saved index.

## Catalogue handoff

The proposed audio/voice inventory is C144-C170. Implement only the buses/features that the real Audio or voice owner provides. Expand independent processing parameters into individual descriptors. Voice capture, activation/noise processing and output routing require a voice owner; they are not supplied by this Settings package. Each adopted descriptor needs an authored default, readback, timing, cancellation/restoration behaviour, real device/backend evidence and a UI binding using the shared pending model.

## Required verification

Use a labelled fake provider for contract tests: no early writes, both startup orders, partial failure, withdrawal with pending/saved values, cancellation, real-time timeout and UI sharing. Run separate FMOD tests with actual audible playback and backend readback, including device loss and stop/restart. Existing generic adapter tests establish coordinator behaviour only; they do not certify a real Sound integration.

No Audio source or live FMOD project was changed by this Settings implementation.
