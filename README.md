# LLM Monitor

LLM Monitor is a Windows desktop dashboard for exploring how a local large language model (LLM) uses memory and processes requests. It brings system RAM, GPU activity, model allocations and token rates into one view.

**The current build is a working simulator.** Every reading comes from a repeatable scenario labelled **DEMO**. You can explore the dashboard without a model, inference server, NVIDIA card or API key. It cannot yet measure your own machine or benchmark a model.

![LLM Monitor in dark mode showing two active slots, memory use, CPU and GPU activity, and a 60-second generation chart](docs/screenshots/overview-demo.png)

In this **Busy** example, two requests are active. Slot **#0** is generating output at **41 tokens per second**. Slot **#1** is still processing its input at **768 tokens per second**, so it has generated **0** tokens. The other two slots are idle. That distinction explains why a server can be busy even when only one request is producing output.

## Run the demo

The app runs from source. There is no installer or pre-built release yet.

- Use **64-bit Windows** with Windows build 19041 or later and the Windows Desktop runtime.
- Install the **x64 .NET 10 SDK, version 10.0.401**, pinned in [global.json](global.json). Check with `dotnet --list-sdks`.
- The first restore needs access to NuGet.org unless the required packages are already cached. The running demo works offline.

For a new checkout, run these commands in PowerShell. If you already have the project, open PowerShell in the folder containing `LLMMonitor.slnx` and skip this block.

```powershell
git clone https://github.com/RazaToosy/LLMMonitor.git
Set-Location LLMMonitor
```

From the repository root, restore the pinned dependencies, build and launch the dashboard.

```powershell
dotnet restore LLMMonitor.slnx --locked-mode
dotnet build LLMMonitor.slnx --no-restore
dotnet run --project src/LLMMonitor.App --no-build
```

**Using Rider?** Open [LLMMonitor.slnx](LLMMonitor.slnx), select **LLMMonitor.App** as the startup project and run it. The first screen is **Overview** with the **Busy** scenario selected.

## Try the five scenarios

Use the menu next to **DEMO**. Switching scenarios resets the simulated clock, fills the charts with the first minute of samples and resumes the display. The clock advances one second per tick. The date in the status bar belongs to the simulation.

| Scenario | What to look for |
| --- | --- |
| **Busy** | One slot decodes output while another processes a prompt. Open **View all slots** to compare their token counts. |
| **Idle** | The model stays loaded and occupies memory. All four slots are idle and throughput falls to zero. |
| **Low memory** | Available RAM falls below 10% of capacity. The card flags the low value. This alone cannot establish that Windows is paging. |
| **GPU unavailable** | The GPU counters show dashes and an explanation. CPU activity and request counters keep updating. |
| **Stale GPU** | GPU sampling stops after 50 simulated seconds. The age increases and the GPU chart develops a gap. |

Choose **Pause display** to freeze the values while the simulator continues. **Resume display** catches up to the latest sample. Hover over a reading to see its source, time or reason for being unavailable.

Use **Appearance** to select **Light**, **Dark** or **Follow Windows**. Minimising hides the window in the notification area. Double-click the tray icon or select **Open dashboard** to return. Closing the window or selecting **Exit UI** stops the demo.

## What each page tells you

| Page | What it shows |
| --- | --- |
| **Overview** | Physical RAM, system commit, dedicated GPU memory (VRAM), GPU temperature and power, active slots, and 60-second charts of CPU/GPU activity and output rate. |
| **Models & memory** | The loaded model, its quantisation format and the memory allocated on the host and GPU for weights, context/state and compute buffers. |
| **Slots & tokens** | One row per request slot. Compare task IDs, prompt size, processed and cached tokens, generated output, context limits and sampled decode rates. |
| **Processes** | The simulated router and worker, their parent relationship, CPU use, working set, private commit and dedicated or shared GPU memory where available. |
| **Bandwidth** | Theoretical host memory bandwidth, the availability of actual host and GPU transfer rates, and GPU memory-controller activity. |

### Reading the numbers

- **Prefill** processes input tokens. **Decode** generates output tokens. Both rates use one-second counter changes and are expressed in `tok/s`. A new task needs two samples before the app can calculate a rate. A brief gap at a task change is expected.
- **Zero** means a counter has a value of zero. **—** means there is no current value or the field does not apply. A stale reading retains its original timestamp.
- **Physical RAM used** is total RAM minus available RAM. **Commit** tracks memory Windows has committed against a separate limit. A process's working set is its resident memory and can include pages shared with other processes.
- **Model allocations** describe the space the runtime assigns to the model. They can differ from the memory currently resident on a device. Adding slot limits together cannot tell you how much shared cache is occupied.
- **Capacity** uses binary GiB. **Bandwidth** uses decimal GB/s. The simulated 3,200 MT/s bus with 128 data bits has a theoretical peak of 51.2 GB/s. Actual transfer rates stay unavailable because the demo has no byte counters. Controller activity is a percentage of time, so it cannot supply the missing GB/s figure.

See [metric definitions](docs/metric-definitions.md) for the units and calculation rules.

## Data and privacy

The demo generates one fictional workstation, one GPU, one model, two processes and four slots in memory. It does not inspect running processes, read model files or conversations, discover servers, send prompts or contact an AI service. It makes no changes to installed runtimes, drivers, services or Windows startup.

Only the theme choice and window bounds are saved by the app, in `%LocalAppData%\LLMMonitor\Preferences\ui.json`. Chart history is held in memory and disappears when the application exits.

## Development and testing

The solution uses C#, .NET 10, WPF, CommunityToolkit.Mvvm and ScottPlot.WPF. [Contracts](src/LLMMonitor.Contracts) defines snapshots and metric availability. [Core](src/LLMMonitor.Core) contains the calculations and the snapshot interface. [Simulator](src/LLMMonitor.Simulator/Scenarios/DemoSource.cs) supplies the data. The [desktop app](src/LLMMonitor.App) consumes the stream through its view models.

After building, run the automated tests from the repository root.

```powershell
dotnet test LLMMonitor.slnx --no-build
```

All **22 tests** passed at the simulator milestone. The [14 core tests](tests/LLMMonitor.Core.Tests) cover contracts, calculations, task identity, reproducibility and cancellation. The [8 view-model tests](tests/LLMMonitor.UI.Tests) cover navigation, history, pause and resume, and missing or stale readings. All five pages were inspected on Windows. Tray interaction, high contrast, display scaling and Remote Desktop resizing still need manual checks.

## What comes next

The next milestone starts with read-only Windows RAM and commit measurements. Later work includes GPU and process sampling, explicitly configured llama.cpp monitoring, a separate background collector, persistent history, alerts, exports and opt-in synthetic benchmarks. These features are still planned. There is no live mode to enable in this build.

[Project status](PROJECT_STATUS.md) · [Architecture decision](docs/decisions/0001-separate-ui-and-collector.md) · [Technical specification](docs/LLM_Monitor_Technical_Specification.md) · [Rider handover](docs/rider-handover.md)
