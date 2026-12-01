# Golf Strategy Lab

Golf Strategy Lab is a mobile-first 3D learning platform for golfers. It combines golf technique, physics, probability, and strategy to help players decide which shot to play and understand the trade-offs.

**Project status** — Development environment setup. The first planned release is the **Short Game Simulator** for amateur golfers on Android and iOS.

Open the repository root in Unity Hub with Editor `6000.6.11f1`. The project uses the Universal 3D template with URP 17.6.0. Open `Assets/Scenes/SampleScene.unity` to inspect the default scene. The template's [license notice](docs/UNITY_TEMPLATE_LICENSE.md) covers the bundled template content.

The planned simulation core targets .NET Standard 2.1, with independent tests targeting .NET 10. From the repository root, `dotnet --version` reports the SDK selected by [global.json](global.json). See the [development log](docs/DEVELOPMENT_LOG.md) for verified setup steps.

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
