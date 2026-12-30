# LLM Monitor

A native Windows dashboard for local LLM resource use. **Milestones 0–1 run in DEMO mode only.** Explore simulated RAM, commit, GPU activity, model allocations, inference slots and process counters without a running model, GPU driver, API key or service.

## Open in Rider

Open the existing **`C:\dev\LLMonitor\LLMMonitor.slnx`** and select **LLMMonitor.App** as the startup project. The checkout is `C:\dev\LLMonitor` (one M in the folder name). Keep this checkout when connecting Codex.

## Run from PowerShell

Use x64 Windows with .NET SDK **10.0.401** and the Windows Desktop runtime. The desktop projects target Windows build 19041 or later. Restore needs access to NuGet.org or a populated package cache.

```powershell
Set-Location -LiteralPath C:\dev\LLMonitor
dotnet restore LLMMonitor.slnx --locked-mode
dotnet build LLMMonitor.slnx --no-restore
dotnet test LLMMonitor.slnx --no-build
dotnet run --project src/LLMMonitor.App --no-build
```

Start with **Busy**, then try **Stale GPU** to see a gap or **Idle** to see zero throughput. Changing scenarios starts a fresh simulated minute. Hover over values for provenance. Pause freezes display while samples continue. Minimise sends the window to the notification area. Double-click its icon or choose **Open dashboard** to return. Closing the window or choosing **Exit UI** ends this demo. Windows appearance and window bounds are saved per user in `%LocalAppData%\LLMMonitor\Preferences\ui.json`.

## Current checkpoint

Private [RazaToosy/LLMMonitor](https://github.com/RazaToosy/LLMMonitor) on `main`. The [verified source commit](https://github.com/RazaToosy/LLMMonitor/commit/079769df1da8585835a58331b97b6f0bf0e5dd51) built cleanly. All 22 tests passed. The WPF app launched and all five pages were inspected. Tray interaction, DPI, high contrast and live hardware checks remain pending.

The stream interface is ready for a future collector. No live providers, service, IPC, persistent history, alerts or benchmarks exist yet. Milestone 2 starts with read-only Windows memory counters behind a testable wrapper. Keep endpoint discovery disabled pending explicit approval and configuration.

See [Rider handover](docs/rider-handover.md), [project status](PROJECT_STATUS.md), [metric definitions](docs/metric-definitions.md) and the [canonical v1.3 specification](docs/LLM_Monitor_Technical_Specification.md).
