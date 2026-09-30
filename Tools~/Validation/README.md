# Isolated automated player probes

These sources are excluded from normal Unity package compilation. They create validation scenes and build players; use a disposable Windows project. Licensed Odin Inspector and Quantum Console remain separately supplied prerequisites. Do not copy vendor assets into this package.

Create an empty file named `.geurts-settings-validation-fixture` at the disposable project root. The shipped helpers require this explicit marker before changing scenes or player settings.

For the full probe, install God 0.18.0, Settings 0.2.0 and UI Foundations 0.8.0. Copy `SettingsPlayerProbe.cs` to `Assets/SettingsValidation/`, its build helper to `Assets/SettingsValidation/Editor/`, and import the Enemy Aggression package sample. Invoke `SettingsValidationBuild.BuildMono` or `SettingsValidationBuild.BuildIl2Cpp` with Unity's `-batchmode -projectPath <fixture> -executeMethod <method> -logFile <log>`. The helper creates only fixture content and exits with the build result. Evidence is placed in the sibling `Evidence/Windows-<backend>` directory.

Run the resulting executable with `-batchmode -nographics --self-test --session=<fresh-name>`, then `-batchmode -nographics --verify-load --session=<same-name>`. A fresh name avoids intentionally colliding with a previous test preset. Read `Player/Evidence/player-tests.txt`, `reload.txt` and any `failure.txt`. The probe performs no display transition; the real sample moves an isolated game object, never desktop input.

For the optional-dependency matrix, use a second fixture with only God and Settings among Geurts packages, no UI/Audio/Diagnostics/Scene Loading and no URP. Copy `SettingsCoreProbe.cs` into Assets and `SettingsCoreBuild.cs` into Assets/Editor, then invoke `SettingsCoreBuild.Build`. Run its release IL2CPP executable with `-batchmode -nographics`, followed by `-batchmode -nographics --verify-load`. Use a fresh output directory for each full pair. Its results live in `Evidence/BoundaryPlayer/Player/Evidence`.

Native visual, physical input, monitor, HDR and audio checks are excluded from these probes. They are not substitutes for those checks.
