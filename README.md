# Golf Strategy Lab

Golf Strategy Lab is a mobile-first 3D learning platform for golfers. It combines golf technique, physics, probability, and strategy to help players decide which shot to play and understand the trade-offs.

**Project status** — v0.1 development baseline complete. The static short-game scene, three camera presets, and core-to-view integration passed 46 standalone NUnit tests and 80 Unity tests. The Android development player was verified on one Galaxy SM-S931N with ADB touch input. Shot dynamics start with v0.2. iOS, Web, 60 FPS and user-operated touch are unverified. See the [baseline review and known issues](docs/DEVELOPMENT_LOG.md#v01-baseline).

Open the repository root in Unity Hub with Editor `6000.6.11f1`. The Android development player starts in `Assets/GolfStrategyLab/Scenes/ShortGameTest.unity`. The original Universal 3D sample scene remains in `Assets/Scenes/`. The project uses URP 17.6.0. See the bundled [template license](docs/UNITY_TEMPLATE_LICENSE.md).

Unity and the standalone .NET Standard 2.1 library compile the same [core source](Assets/GolfStrategyLab/Simulation/Core/CoreProbe.cs). A .NET 10 NUnit runner and Unity EditMode compile the same [test fixture](Assets/GolfStrategyLab/Tests/EditMode/CoreProbeTests.cs). The initial calculation checks the toolchains. Golf simulation models are planned for later milestones.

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

For the device check, use **File → Build Profiles → Android** with **Development Build** enabled, **Build App Bundle** disabled and `ShortGameTest` at build index 0. To reproduce the APK from PowerShell, set an absolute .apk output path in a direct external directory (without links or junctions) and invoke the same Unity build pipeline. Use the existing ARM64/IL2CPP settings and development signing key.

```powershell
$env:GSL_APK_OUT = Join-Path $results 'GolfStrategyLab-dev.apk'
$build = @('-batchmode', '-nographics', '-quit', '-projectPath', '.', '-buildTarget', 'Android',
    '-executeMethod', 'GolfStrategyLab.Editor.AndroidDevelopmentBuild.Run',
    '-logFile', ('"{0}\android-build.log"' -f $results))
if ((Start-Process $editor -ArgumentList $build -Wait -PassThru).ExitCode) { throw 'APK build failed' }
$adb = Join-Path (Split-Path $editor) 'Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe'
$androidUser = (& $adb -d shell am get-current-user).Trim()
& $adb -d install -r --user $androidUser "$results\GolfStrategyLab-dev.apk"
& $adb -d shell am start -S -W --user $androidUser -n com.golfstrategylab.dev/com.unity3d.player.UnityPlayerGameActivity --ez gslVerify true
```

After the overhead terrain and view buttons appear, inspect the app's log for `GSL_CORE_PROBE PASS`. The optional `gslVerify` intent flag enables a scene integration check and one 300-frame timing window after each stable camera or orientation change. The same APK can launch normally without the flag. Device measurements and the Android startup exception are recorded in the [development log](docs/DEVELOPMENT_LOG.md).

```powershell
$appPid = (& $adb -d shell pidof -s com.golfstrategylab.dev).Trim()
& $adb -d logcat -d "--pid=$appPid" -s Unity AndroidRuntime libc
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

All four modes are designed to use the same simulation core. The planned Unity URP client presents results from a standalone C# model. Simple 3D scenes and readable, accessible controls are priorities, including for older golfers. Longer-term plans extend to beginners and advanced players, additional shot types, and the web.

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
