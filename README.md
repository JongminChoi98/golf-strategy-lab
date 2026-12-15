# Golf Strategy Lab

Golf Strategy Lab is a mobile-first 3D learning platform for golfers. It combines golf technique, physics, probability, and strategy to help players decide which shot to play and understand the trade-offs.

**Short-game practice range.** The Editor and Android development player open in Player view with direct shot controls. We verified the updated range on a Galaxy SM-S931N running Android 17. The v0.3 and updated builds produced identical numerical reference files. See the [Android results, screens and limitations](docs/DEVELOPMENT_LOG.md#practice-android), [Editor rendering checks](docs/DEVELOPMENT_LOG.md#range-review), [model and inputs](docs/ARCHITECTURE.md#v03-implementation), and [v0.3 device baseline](docs/DEVELOPMENT_LOG.md#v03-baseline).

Open the repository root in Unity Hub with Editor `6000.6.11f1`. The Android development player starts in `Assets/GolfStrategyLab/Scenes/ShortGameTest.unity`. The original Universal 3D sample scene remains in `Assets/Scenes/`. The project uses URP 17.6.0. See the bundled [template license](docs/UNITY_TEMPLATE_LICENSE.md).

Unity and the standalone .NET Standard 2.1 library compile the same [shot simulator](Assets/GolfStrategyLab/Simulation/Core/ShotSimulator.cs). The .NET 10 NUnit runner and Unity EditMode run shared physics tests, including flight convergence, impacts, ground motion and putting.

Open ShortGameTest and enter Play Mode. Start with Fairway / Pitch, 75% power, straight ahead. Choose **Set up**, select one of three lies and four shots, then pick a power level and direction. The small diagrams identify the choices. Power has five steps from 0–100%, and aim has five headings from −30° to +30°. **Apply setup** resets the ball to the selected start. **Close** discards edits and resumes a shot that was playing when you opened the panel. **Reference shots** opens the three v0.2 uniform-plane presets.

Press **Play shot** to follow the ball. The progress bar tracks playback time. An amber ring marks first landing and an ivory diamond marks final rest. **Overview** shows the path relative to the pin. **Side** shows the flight and bounces in profile. **Replay** reuses the result, and **Reset** returns to the starting position. Carry, run and total are horizontal displacements. The header gives the current distance to the pin.

## Running the core checks

Run these PowerShell commands from the repository root. The [SDK configuration](global.json) selects .NET 10.0.404 or an allowed patch. The first standalone test run restores its NUnit runner packages from NuGet.

```powershell
dotnet --version
dotnet build dotnet/Simulation.Core/Simulation.Core.csproj -c Release
dotnet test dotnet/Simulation.Core.Tests/Simulation.Core.Tests.csproj -c Release
```

For the full Unity regression, select the shared and presentation test assemblies, or close the project and run this batch command with a graphics device. The result XML lists each test and its outcome.

```powershell
$editor = 'C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe'
$results = Join-Path $env:TEMP 'GolfStrategyLab-checks'
New-Item -ItemType Directory -Force -Path $results | Out-Null
$arguments = @('-batchmode', '-force-d3d11', '-projectPath', '.', '-buildTarget', 'Android',
    '-runTests', '-testPlatform', 'EditMode', '-assemblyNames', 'GolfStrategyLab.Simulation.Core.Tests;GolfStrategyLab.Presentation.Tests',
    '-testResults', ('"{0}\editmode.xml"' -f $results), '-logFile', ('"{0}\editmode.log"' -f $results))
(Start-Process -FilePath $editor -ArgumentList $arguments -Wait -PassThru).ExitCode
```

For the device check, use **File → Build Profiles → Android** with **Development Build** enabled, **Build App Bundle** disabled and `ShortGameTest` at build index 0. To build a development APK from the current checkout in PowerShell, set an absolute .apk output path in a direct external directory (without links or junctions) and invoke the same Unity build pipeline. Use the existing ARM64/IL2CPP settings and development signing key.

```powershell
$env:GSL_APK_OUT = Join-Path $results 'GolfStrategyLab-dev.apk'
$build = @('-batchmode', '-nographics', '-quit', '-projectPath', '.', '-buildTarget', 'Android',
    '-executeMethod', 'GolfStrategyLab.Editor.AndroidDevelopmentBuild.Run',
    '-logFile', ('"{0}\android-build.log"' -f $results))
if ((Start-Process $editor -ArgumentList $build -Wait -PassThru).ExitCode) { throw 'APK build failed' }
$adb = Join-Path (Split-Path $editor) 'Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
$androidUser = (& $adb -d shell am get-current-user).Trim()
& $adb -d install -r --user $androidUser "$results\GolfStrategyLab-dev.apk"
if ($LASTEXITCODE) { throw 'Update failed. Check the installed app signature and the build signature.' }
& $adb -d shell am start -S -W --user $androidUser -n com.golfstrategylab.dev/com.unity3d.player.UnityPlayerGameActivity

# Optional diagnostic cold start:
& $adb -d shell am start -S -W --user $androidUser -n com.golfstrategylab.dev/com.unity3d.player.UnityPlayerGameActivity --ez gslVerify true
```

The first start opens the normal player. For an instrumented cold start, use the last command with the boolean intent extra `gslVerify`. On a development build it enables a read-only playback observer, numerical checks and CPU/GPU timing. Wait for `GSL_NUMERIC complete` and the first `GSL_LAYOUT`. The private cache file contains two runs of each recording mode for 25 cases, followed by the 300-selection grid verdict. Each instrumented launch replaces this file. Save a copy before the next run. The original three uniform presets are included.

`GSL_LAYOUT` reports tap coordinates in display pixels from the root Canvas. `GSL_OBS` identifies the selected lie, shot, power, heading or legacy preset, playback state, phase, surface beneath the ball, result generation, elapsed time and Transform error. `GSL_PERF` aggregates 300 frames for a single input, camera, orientation and playback state. `GSL_BENCH` reports computation time per shot. A byte count of −1 means the runtime allocation counter could not be validated. Capture PID-filtered logs before Android rotates them. Keep raw logs, numerical references and APKs outside the repository.

For automated input, wait for a new layout after opening or closing a panel, rotating the display or changing playback state. Use the foreground controls in that layout. At rest the primary button becomes **Replay**. During a shot, use the separate **Replay** control. The device checks used ADB taps. Finger input, accessibility and comfort during extended use still need user testing.

```powershell
$appPid = (& $adb -d shell pidof -s com.golfstrategylab.dev).Trim()
& $adb -d logcat -d "--pid=$appPid" -s Unity AndroidRuntime libc > "$results\android.log"
dotnet test dotnet/Simulation.Core.Tests/Simulation.Core.Tests.csproj -c Release --results-directory $results --logger "trx;LogFileName=standalone.trx"
# PowerShell 7.4+ preserves native stdout bytes when redirecting the cache file.
& $adb -d exec-out run-as com.golfstrategylab.dev cat cache/gsl-verification.txt > "$results\android-numeric.txt"
if ($LASTEXITCODE) { throw 'Could not read the development app verification cache' }
./tools/Compare-ShotVerification.ps1 -Trx "$results\standalone.trx" -EditorXml "$results\editmode.xml" -DeviceLog "$results\android-numeric.txt"
```

## The first learning experience

Imagine your ball is just off the green on a tight, bare lie. Would you putt, play a bump-and-run, hit a pitch, or try a lob? In the planned **Challenge** mode, you choose a shot, trace its carry, bounce, and roll in 3D, and compare where repeated attempts finish. The comparison follows each outcome through subsequent putts or another approach until the ball is holed. That lets you weigh the chance of finishing in two strokes against the risk of needing four or more.

The MVP covers fairway, rough, and bare lies around the green. It pairs shot distributions and expected strokes with explanations of the technique and physics behind each choice. Early estimates will carry their evidence level so players can tell which assumptions have been checked against measurements.

## Learning modes

| Mode | Learning objective |
| --- | --- |
| Challenge | Choose a strategy for a specific situation and compare its consequences. The core mode. |
| Learn | Connect shot technique to the physical behavior of the ball. |
| Simulation Lab | Vary conditions and observe how the outcome distribution changes. |
| Virtual Round | Apply decisions across a round. Full-round play is a longer-term goal. |

All four planned learning modes will share the simulation core used by the current Unity URP client. Simple 3D scenes and readable, accessible controls are priorities, including for older golfers. Longer-term plans extend to beginners and advanced players, additional shot types, and the web.

## Project documents

The development documents are maintained in Korean.

| Document | What to find |
| --- | --- |
| [Project definition](docs/PROJECT_DEFINITION.md) | Audience, learning principles, and MVP boundaries |
| [Requirements](docs/REQUIREMENTS.md) | Requirement IDs, acceptance criteria, and open decisions |
| [Architecture](docs/ARCHITECTURE.md) | Engine responsibilities, data flow, and reproducibility |
| [Roadmap](docs/ROADMAP.md) | Milestones from environment setup to the short-game MVP |
| [Development log](docs/DEVELOPMENT_LOG.md) | Project history and review evidence |
| [AI working agreement](AGENTS.md) | Rules for AI-assisted work in this repository |
