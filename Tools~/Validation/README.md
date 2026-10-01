# Isolated automated player probes

## Settings UX 0.5.0

Use Unity **6000.6.3f1** on Windows with Windows Mono and IL2CPP support. Create a disposable project with its own data identity; resolve God 0.30.0, Settings 0.5.0 and UI Foundations 0.11.0 from their exact published Git commits. Supply licensed Odin Inspector 4.0.2.4 and Quantum Console 2.6.7 privately. Use the dependency versions recorded in `Documentation~/Evidence/SettingsUX-0.5.0/manifest.json`; never install from copied, embedded or local-folder package sources.

1. Create `.geurts-settings-validation-fixture` at the fixture root. Copy the `SettingsUx` runtime files into `Assets/_Project/Scripts/Testing/SettingsUX/`; put `SettingsUxBuild.cs` and any Editor helper in its `Editor/` subdirectory. Keep all consumer/configuration MonoBehaviour and ScriptableObject sources outside Editor folders.
2. Provide the project's render pipeline, licensed dependencies and `Assets/_Project/UI` directory. Add Settings and UI to `testables`. Run Unity `-batchmode -projectPath <fixture> -runTests -testPlatform EditMode -testResults <xml> -logFile <log>`, then the same with `PlayMode`. Do not add `-quit` to test runs. Use one Unity process per fixture and omit `-nographics` because these tests use real Editor and runtime panels.
3. Build separately using `-batchmode -projectPath <fixture> -executeMethod SettingsUxBuild.Mono -logFile <log>`, then `SettingsUxBuild.Medium` and `SettingsUxBuild.High`. The helper saves only its disposable scenes/assets, uses a fresh product name for isolated player storage, and writes its build result under the sibling `Evidence/Acceptance-<backend>-<stripping>/` directory. Preserve outputs separately before repeating a variant.
4. Run `Player/SettingsUX.exe -batchmode -logFile <log> --evidence=<assertions-file>`, without `-nographics`. Run that same executable again with `--verify-persisted` and a separate evidence/log path. Record each actual process exit code. A successful build alone is insufficient.
5. For each optional combination, use a separate disposable fixture containing God only, God + Settings, or God + UI. Put `SettingsOptionalMatrix.cs` in its Editor folder and create `.settings-optional-fixture` containing exactly `GodOnly`, `SettingsOnly`, or `UiOnly` without a trailing newline. Run `-batchmode -nographics -executeMethod SettingsOptionalMatrix.Check`; inspect both the process result and sibling `Evidence/Optional-<name>.txt`.

Launch hidden/background processes. These checks use in-process APIs and self-running assertions, never desktop control. They do not certify native visual layout, focus, scaling or physical input. See [current acceptance record](../../Documentation~/SettingsUXValidation.md).

## Earlier probes

These sources are excluded from normal Unity package compilation. They create validation scenes and build players; use a disposable Windows project. Licensed Odin Inspector and Quantum Console remain separately supplied prerequisites. Do not copy vendor assets into this package.

Create an empty file named `.geurts-settings-validation-fixture` at the disposable project root. The shipped helpers require this explicit marker before changing scenes or player settings.

For the full probe, install God 0.18.0, Settings 0.2.0 and UI Foundations 0.8.0. Copy `SettingsPlayerProbe.cs` to `Assets/SettingsValidation/`, its build helper to `Assets/SettingsValidation/Editor/`, and import the Enemy Aggression package sample. Invoke `SettingsValidationBuild.BuildMono` or `SettingsValidationBuild.BuildIl2Cpp` with Unity's `-batchmode -projectPath <fixture> -executeMethod <method> -logFile <log>`. The helper creates only fixture content and exits with the build result. Evidence is placed in the sibling `Evidence/Windows-<backend>` directory.

Run the resulting executable with `-batchmode -nographics --self-test --session=<fresh-name>`, then `-batchmode -nographics --verify-load --session=<same-name>`. A fresh name avoids intentionally colliding with a previous test preset. Read `Player/Evidence/player-tests.txt`, `reload.txt` and any `failure.txt`. The probe performs no display transition; the real sample moves an isolated game object, never desktop input.

For the optional-dependency matrix, use a second fixture with only God and Settings among Geurts packages, no UI/Audio/Diagnostics/Scene Loading and no URP. Copy `SettingsCoreProbe.cs` into Assets and `SettingsCoreBuild.cs` into Assets/Editor, then invoke `SettingsCoreBuild.Build`. Run its release IL2CPP executable with `-batchmode -nographics`, followed by `-batchmode -nographics --verify-load`. Use a fresh output directory for each full pair. Its results live in `Evidence/BoundaryPlayer/Player/Evidence`.

Native visual, physical input, monitor, HDR and audio checks are excluded from these probes. They are not substitutes for those checks.
