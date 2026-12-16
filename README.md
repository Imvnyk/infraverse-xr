# InfraVerseXR

**An immersive training simulator for IT infrastructure maintenance and cybersecurity incident response.**

![Unity](https://img.shields.io/badge/Unity-6-222222?logo=unity)
![C#](https://img.shields.io/badge/C%23-512BD4)
![.NET](https://img.shields.io/badge/.NET-11-512BD4?logo=dotnet)
![Tests](https://img.shields.io/badge/Testing-xUnit-blue)

## Overview

InfraVerseXR is an interactive 3D data center simulator designed to help engineering students develop practical skills in infrastructure monitoring, fault diagnosis, service recovery, and cybersecurity incident management.

Players take on the role of an IT engineer and investigate realistic simulated incidents in a virtual environment. Rather than following a fixed sequence of answers, they must interpret system states, understand service dependencies, identify the root cause of failures, and apply appropriate recovery actions.

The project combines a standalone C# simulation engine with a Unity-based immersive experience, separating infrastructure behavior from visualization and user interaction.

<!-- Add a gameplay screenshot or demo GIF here when available. -->

## Simulation scenarios

### 01 — Infrastructure maintenance

A data center experiences a service disruption affecting multiple servers. The player must determine the origin of the failure and restore normal operation.

- Inspect server health and service dependencies.
- Distinguish the root cause from cascading failures.
- Diagnose the affected infrastructure and perform recovery actions.
- Evaluate intervention time, incorrect attempts, and affected services.

### 02 — Cybersecurity incident response

A simulated ransomware incident compromises the infrastructure. The player must contain the incident and recover affected systems safely.

- Identify compromised systems and monitor their security states.
- Isolate affected nodes to contain the incident.
- Recover systems using backups and verify their state.
- Evaluate the response through incident reports and performance feedback.

Both scenarios are connected through a guided narrative, interactive server racks, visual alarms, supervision screens, and mission feedback.

## Technical architecture

```mermaid
flowchart TD
    A[Unity 3D environment] --> B[Scenario behaviours and gameplay]
    B --> C[C# simulation engine]
    C --> D[Infrastructure and dependency graph]
    C --> E[Cyber incident simulation]
    C --> F[Metrics and event logging]
    F --> G[Session and incident reports]
    H[Standalone console demos] --> C
    I[xUnit tests] --> C
```

| Component | Responsibility |
| --- | --- |
| Core | Server models, infrastructure management and system states |
| Infrastructure | Dependency graph, fault propagation, health checks and recovery |
| Cyber | Incident simulation, network isolation, backup recovery and evaluation |
| Missions | Scenario orchestration and mission state management |
| Analytics | Intervention metrics, event history and session reports |
| Unity integration | Interactive environment, server visualization, dialogue and mission flow |

The standalone engine can be exercised independently of Unity. A compatibility project checks the shared simulation code against .NET Standard 2.1 and C# 9 for Unity integration.

## Technology stack

- **Unity 6** (editor version `6000.6.10f1`) — 3D environment and interaction
- **C# / .NET 11** — standalone simulation and console applications
- **.NET Standard 2.1** — Unity compatibility target for the shared engine
- **xUnit** — automated testing of simulation behavior
- **JSON** — structured intervention and incident reports

## Repository structure

```text
infraverse-xr/
├── InfrastructureSimulation/
│   ├── Core/
│   ├── Infrastructure/
│   ├── Cyber/
│   ├── Missions/
│   ├── Analytics/
│   └── Program.cs
├── InfrastructureSimulation.Tests/
├── InfrastructureSimulation.UnityCheck/
├── CyberDemo/
├── UnityAdapter/
├── unity/
│   ├── Assets/
│   ├── Packages/
│   └── ProjectSettings/
└── docs/
```

## Getting started

### Run the Unity simulator

1. Install Unity Hub and Unity Editor `6000.6.10f1`.
2. Clone the repository:

   ```bash
   git clone https://github.com/Imvnyk/infraverse-xr.git
   ```

3. In Unity Hub, add the `infraverse-xr/unity` directory as an existing project.
4. Open `Assets/Scenes/InfraVerseDemo.unity` in the Unity Editor.
5. Enter Play mode to start the simulation.

The demo supports desktop keyboard and mouse controls; a VR headset is not required for this mode.

| Control | Action |
| --- | --- |
| WASD / ZQSD or arrow keys | Move |
| Right mouse button + mouse movement | Look around |
| E | Interact |
| F | Diagnose / flag a server |
| R | Restore |
| H | Request a hint |
| Tab | Switch camera mode |
| Enter | Continue dialogue |

### Run the standalone simulations

Install the .NET 11 SDK, then execute the following commands from the repository root.

Infrastructure maintenance:

```bash
dotnet run --project InfrastructureSimulation
```

Cybersecurity demonstration:

```bash
dotnet run --project CyberDemo
```

### Run automated tests

```bash
dotnet test InfrastructureSimulation.Tests
```

Check shared-engine Unity compatibility:

```bash
dotnet build InfrastructureSimulation.UnityCheck
```

## Performance analytics

InfraVerseXR records intervention metrics to provide feedback on the player's decisions and recovery process. The infrastructure console simulation exports structured JSON session reports containing diagnosis and resolution times, incorrect attempts, affected services, mission outcomes, and event history.

The cybersecurity scenario also produces a structured incident report. An example is available in [`docs/cyber-result.example.json`](docs/cyber-result.example.json).

## Documentation

- [Infrastructure integration](docs/integration-infra-M2.md)
- [Cybersecurity integration](docs/integration-cyber-M4.md)
- [Cybersecurity scenario](docs/scenario-cyber.md)
- [Example cybersecurity report](docs/cyber-result.example.json)

## Project context

Developed as a collaborative engineering project at ENSA Béni Mellal, as part of the Augmented and Virtual Reality module, 2026–2027.

InfraVerseXR explores how immersive simulation, software engineering, and infrastructure management can support practical, scenario-based technical education.

[Project contributors](https://github.com/Imvnyk/infraverse-xr/graphs/contributors)
