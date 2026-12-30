# Continue in Rider

## Owner steps

1. Open **`C:\dev\LLMonitor\LLMMonitor.slnx`** in Rider. This is the selected local checkout. Its directory has one M and the solution has two.
2. Set **LLMMonitor.App** (`src\LLMMonitor.App\LLMMonitor.App.csproj`) as the startup project. Run it to see **DEMO**.
3. Connect Codex to **`C:\dev\LLMonitor`**. Use the resume prompt in [Section 22.2](LLM_Monitor_Technical_Specification.md#222-resume-in-the-existing-rider-checkout). Rider accounts, plugins and settings were left to Raza.

## Git record

| Item | Verified value |
| --- | --- |
| Owner and origin | RazaToosy · https://github.com/RazaToosy/LLMMonitor.git · public |
| Branch | `main` tracking `origin/main` |
| Reviewed app, specification and tests | `079769df1da8585835a58331b97b6f0bf0e5dd51` |
| Initial handover | `020af7c2c8e9260397ef4370f3e3b466cd2cb1d7` |
| Push check | Local and remote main matched at both checkpoints. |

The owner subsequently requested public access. GitHub confirmed public visibility for this same repository. The private setup described in the original specification is historical. Keep using this checkout. Review future commits for public disclosure and use only synthetic examples in issues, screenshots and documentation.

For the current tip, compare `git rev-parse HEAD` and `git ls-remote origin refs/heads/main`. Run `git status --short --branch` before editing. Preserve any subsequent edits and use the existing solution, Git history and remote.

## Checks to repeat

From PowerShell in `C:\dev\LLMonitor` with .NET SDK 10.0.401, Windows x64 and NuGet packages available, run the following.

```powershell
dotnet restore LLMMonitor.slnx --locked-mode
dotnet build LLMMonitor.slnx --no-restore
dotnet test LLMMonitor.slnx --no-build
dotnet run --project src/LLMMonitor.App --no-build
```

These commands passed here. Debug build had zero warnings and errors. Core.Tests passed 14 cases covering contracts, calculations, scenarios and cancellation. UI.Tests passed 8 view-model cases including replay, navigation, pauses, gaps, zeroes, hidden charts and warnings. No tests were skipped. The app started and exited normally twice. The second run confirmed the accessible names and the unavailable GPU scenario.

`global.json` pins the SDK. `Directory.Packages.props` pins CommunityToolkit.Mvvm 8.4.2, ScottPlot.WPF 5.1.59, Microsoft.NET.Test.Sdk 18.13.0, xunit 2.9.3 and xunit.runner.visualstudio 3.1.5. Keep all six lock files. The Windows-specific target resolves a chart dependency compatibility warning. See [decision 0001](decisions/0001-separate-ui-and-collector.md).

## What exists

- **Implemented** — Contracts, Core, Simulator, App and two test projects. The WPF shell includes navigation, Light, Dark and Follow Windows, system high-contrast resources, per-user preferences, two bounded trend plots, resource cards, tables, display pause and a tray prototype.
- **Simulated** — One adapter, one model, four slots and two processes. A synthetic UTC clock advances by one second per tick. The five scenarios share the same [metric definitions](metric-definitions.md). No real device or server measurements. Theoretical bandwidth uses fixture parameters. Measured DRAM rates remain unavailable.
- **Scaffold only** — `ISnapshotSource` and telemetry contracts establish the boundary for a future collector client. The current demo projection expects a single GPU record even when its counters are unavailable.
- **Not started** — Native and runtime providers, separate collector process, service and per-user startup, protected IPC and credential provisioning, database, history, alerts, exports, benchmarks and packaging.

## Remaining checks and next task

Inspected all five pages, light via Follow Windows, Dark, keyboard theme selection, display pause/resume, chart updates and GPU gaps. The desktop tool did not expose the notification area. Check minimise/restore, menu and tooltip behaviour on the workstation. Also check automatic theme changes, high contrast, keyboard and screen-reader coverage, 1024×720, 100/150/200% DPI and RDP. Multi-monitor bounds outside the primary work area fall back to a centred window.

**Next in Milestone 2** — Add the Windows provider project with injectable wrappers for physical RAM and commit counters. Test valid, failed and missing samples before integrating with a user-mode collector. Extend the current single-adapter projection for zero or multiple GPUs before using live data. Keep WPF independent of acquisition.

No live API discovery, hardware validation or no-wake test was performed. Runtime schemas, allocation support and metrics status are unknown. No credentials are needed for this demo. Hermes, models, practice data, credentials, security settings, services and startup were untouched. Live endpoints require explicit owner approval and configuration.
