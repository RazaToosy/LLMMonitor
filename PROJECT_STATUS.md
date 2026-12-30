# LLM Monitor development status

**Handed over after Milestones 0–1.** Open `C:\dev\LLMonitor\LLMMonitor.slnx` in Rider and run `LLMMonitor.App`. [Rider handover](docs/rider-handover.md) covers prerequisites and remaining checks.

**Public repository** · [RazaToosy/LLMMonitor](https://github.com/RazaToosy/LLMMonitor) on `main`. The owner authorised public visibility after the initial private handover. GitHub confirmed the change. The remote URL and history are unchanged. The original [source checkpoint](https://github.com/RazaToosy/LLMMonitor/commit/079769df1da8585835a58331b97b6f0bf0e5dd51) and [Rider handover](https://github.com/RazaToosy/LLMMonitor/commit/020af7c2c8e9260397ef4370f3e3b466cd2cb1d7) were both verified against the remote.

The public [README](README.md) includes a render of the WPF Overview using the Busy fixture. Locked restore, build and all 22 tests passed again during the documentation update. No application behaviour changed.

## Milestone 0 · plan recorded before implementation

The selected standalone folder is `C:\dev\LLMonitor`. It contained only the canonical v1.3 brief. Neither parent was a Git repository. Initialised `main` with Git 2.56.1 for Windows. No previous history or remotes. SDK 10.0.401, MSBuild 18.9.11 and Windows Desktop 10 x64 available. GitHub CLI and connector both identify RazaToosy.

1. Pin the SDK and NuGet graph. Record source boundaries, units and repeatable synthetic scenarios.
2. Build Contracts, Core, Simulator, WPF App and tests in one LLMMonitor.slnx. Use the simulator only. Live schema, metrics support, allocation reporting and no-wake discovery are deferred by owner instruction.
3. Verify locked restore, build, tests and desktop behaviour. Review the staged changes, commit, verify the private push and hand over the existing solution to Raza for Rider. Stop before Milestone 2.

## Milestone 0 · local discovery complete

Created and verified private origin https://github.com/RazaToosy/LLMMonitor.git with no refs. `dotnet sln LLMMonitor.slnx list` found six projects. `dotnet restore LLMMonitor.slnx` succeeded after qualifying the Windows target. See [decision 0001](docs/decisions/0001-separate-ui-and-collector.md) and [source and units map](docs/metric-definitions.md). No live checks authorised or attempted.

## Milestone 1 · simulator implemented

- Contracts, Core and Simulator provide typed metrics, identity-aware rate calculations and deterministic scenarios. The App project implements the x64 WPF shell, MVVM bindings, theme and tray services, rolling charts and five pages. Every reading is simulated.
- The only collector preparation is the snapshot contract and stream interface. No running collector, provider, live discovery, service, IPC, database, alerts, export, benchmark or installer.
- `dotnet restore LLMMonitor.slnx --locked-mode` and `dotnet build LLMMonitor.slnx --no-restore` succeeded with zero build warnings or errors. `dotnet test LLMMonitor.slnx --no-build` passed all 14 Core and 8 UI view-model tests. None skipped.
- `dotnet run --project src/LLMMonitor.App --no-build` launched and exited cleanly twice. Inspected light via Follow Windows, Dark, the five pages, chart updates, pause/resume, stale and unsupported GPU scenarios and improved accessible names.
- Pending desktop checks include tray menu and restore, Windows high contrast and system theme changes, DPI, compact layout, RDP and full accessibility. Live hardware and runtime checks remain out of scope.
- Next engineering task is Milestone 2 host memory sampling behind an injectable Windows API wrapper, tested first with synthetic counters. Keep runtime discovery disabled until explicitly authorised and configured.
