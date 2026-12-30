# LLM Monitor
## Windows desktop product specification and implementation handover

**Version:** 1.3  
**Prepared:** 30 December 2026  
**Updated:** 30 December 2026 — clarified initial boilerplate, Git push and owner-managed local Rider/Codex handover  
**Product owner:** Dr Raza Toosy  
**Primary implementation:** C# / .NET 10 LTS / WPF / Windows x64  
**Development workflow:** Initial Codex boilerplate and reviewed Git push; Raza then opens/links the same local repository in Rider and connects Codex there to continue  
**Status:** Build specification, not an already implemented or tested application

> **Product promise:** A clear, always-on view of local LLM resource usage: what is running, where memory is allocated, how requests consume context, and how quickly tokens are processed. Show measured facts, explicit estimates and unavailable data distinctly. Never invent a metric to fill a dashboard.

---

## Contents

- [0. Instructions for the next development chat](#0-instructions-for-the-next-development-chat)
- [1. Product purpose and boundaries](#1-product-purpose-and-boundaries)
- [2. Initial environment and historical observations](#2-initial-environment-and-historical-observations)
- [3. Existing tools: investigate before duplicating work](#3-existing-tools-investigate-before-duplicating-work)
- [4. Measurement and feasibility contract](#4-measurement-and-feasibility-contract)
- [5. Architecture: desktop UI plus independent collector](#5-architecture-desktop-ui-plus-independent-collector)
- [6. Repository and dependency structure](#6-repository-and-dependency-structure)
  - [6.1 Source folder to select in Codex and Rider](#61-source-folder-to-select-in-codex-and-rider)
  - [6.2 Target repository layout](#62-target-repository-layout)
  - [6.3 Component responsibilities and dependencies](#63-component-responsibilities-and-dependencies)
  - [6.4 Repository files versus installed/runtime files](#64-repository-files-versus-installedruntime-files)
  - [6.5 Initial folder setup and coding-assistant handover](#65-initial-folder-setup-and-coding-assistant-handover)
  - [6.6 Source-control exclusions](#66-source-control-exclusions)
  - [6.7 Scaffold in stages, not all at once](#67-scaffold-in-stages-not-all-at-once)
  - [6.8 Git creation and initial push](#68-git-creation-and-initial-push)
  - [6.9 Owner-managed Rider handover](#69-owner-managed-rider-handover)
- [7. Telemetry data model and identities](#7-telemetry-data-model-and-identities)
- [8. Windows and NVIDIA collectors](#8-windows-and-nvidia-collectors)
- [9. llama.cpp adapter: safe discovery and compatibility](#9-llamacpp-adapter-safe-discovery-and-compatibility)
- [10. Model-memory breakdown and bandwidth](#10-model-memory-breakdown-and-bandwidth)
- [11. Desktop UX and light/dark design system](#11-desktop-ux-and-lightdark-design-system)
- [12. Sampling, persistence and reliability](#12-sampling-persistence-and-reliability)
- [13. Always-on Windows behaviour](#13-always-on-windows-behaviour)
- [14. IPC, credentials and privacy](#14-ipc-credentials-and-privacy)
- [15. Alerts and explanatory diagnostics](#15-alerts-and-explanatory-diagnostics)
- [16. Repeatable LLM benchmarking](#16-repeatable-llm-benchmarking)
- [17. Example configuration](#17-example-configuration)
- [18. Practical build and packaging plan](#18-practical-build-and-packaging-plan)
- [19. Milestones and deliverables](#19-milestones-and-deliverables)
- [20. Test plan and acceptance criteria](#20-test-plan-and-acceptance-criteria)
- [21. Decisions already made and questions deferred](#21-decisions-already-made-and-questions-deferred)
- [22. Ready-to-paste starting instruction for Rider / coding assistant](#22-ready-to-paste-starting-instruction-for-rider--coding-assistant)
- [23. Source register and maintenance notes](#23-source-register-and-maintenance-notes)

---

## 0. Instructions for the next development chat

Treat this file as the project brief and acceptance specification. It is self-contained; the original conversation is not needed.

**Repository root:** `C:\Dev\LLMMonitor` on the development rig. **Canonical specification:** `docs/LLM_Monitor_Technical_Specification.md`. Select the repository root as the Codex source folder and open the same solution in Rider. See Section 6 for the full file tree, development instructions and separate service/runtime paths.

**Owner clarification:** the first coding session should create the initial boilerplate with this specification and a clear handover. Raza will personally open/link the existing local repository in Rider and connect Codex there. The receiving assistant must continue from the existing files, not recreate, re-clone or reinitialise the project. The previously requested reviewed Git commit/push remains part of the initial workflow where the intended remote and authentication are available, but remote setup must not block delivery of the local boilerplate. See Sections 6.8–6.9.

**Current implementation status:** this is a specification update only. No WPF boilerplate, repository, commit, push or successful application build is established by this document. The implementation agent must replace pending handover fields with evidence from its actual work.

Build a **native WPF desktop application called LLM Monitor**, backed by an independently running collector. Use a Windows Service for monitoring that survives logout and starts after a reboot. The desktop interface opens in the user's session and can minimise to the notification area. A simpler per-user startup mode is also required.

**First implementation target:** a functioning vertical slice with simulated telemetry, light/dark themes, real Windows RAM measurements, NVIDIA telemetry where supported, and authenticated read-only llama.cpp monitoring. Then add service installation, history, alerts and opt-in synthetic benchmarks in stages.

Non-negotiable instructions for the coding agent:

1. Read this specification and record a short plan in `PROJECT_STATUS.md` before coding.
2. Keep the existing Hermes installation, model files, inference server, security settings and credentials intact. This is an independent observer, not a replacement inference manager.
3. Use the installed SDK and resolve supported package versions deliberately. Pin the actual versions chosen, including the SDK, instead of inventing version numbers.
4. Never request a real API key in chat. Implement secure local credential entry/provisioning.
5. Do not modify live settings, install a service, change ACLs or start a benchmark without the operator approving that operation.
6. No model downloads, cloud AI calls, production prompts, patient records or external telemetry.
7. Use versioned capability detection. Missing endpoints or fields are normal, not grounds to fabricate data.
8. Deliver working milestones with tests; do not create a large untested scaffold and call it complete.
9. Update `PROJECT_STATUS.md` after each milestone so work can resume in a fresh chat.
10. Build exactly WPF for Windows. Do not silently substitute Electron, a browser dashboard, Avalonia or a web app.
11. Deliver the initial Git/boilerplate handover in Sections 6.8–6.9. Raza handles opening/linking the local repository in Rider and connecting Codex; do not change his IDE setup or generate a second project.

### Scope included from the previous proposal

- Existing monitoring tools and what they can contribute.
- A detailed feasibility and telemetry-source matrix.
- A resource dashboard with light and dark themes.
- Per-process, per-model and per-slot views.
- Model weights, context/KV allocations and computation buffers where exposed.
- RAM, dedicated/shared GPU memory, utilisation, thermals, power and PCIe traffic.
- Bandwidth distinctions: theoretical, measured, sampled and unavailable.
- History, alerts, local export and repeatable synthetic LLM benchmarking.
- Windows Service, login startup, tray operation, recovery and installation.
- Privacy, security, tests, packaging, repository structure and implementation sequence.

---

## 1. Product purpose and boundaries

### 1.1 Why this application exists

The owner's workstation runs a local language model through Hermes and llama.cpp. Earlier troubleshooting used PowerShell and `nvidia-smi` to inspect memory, active slots and context settings. It was difficult to distinguish physical memory pressure, GPU placement, shared cache contention, long prompts and unsuccessful conversation compression.

LLM Monitor should answer:

- How much usable system RAM is available now? Is commit pressure increasing?
- Which inference processes are using physical RAM, committed memory and GPU memory?
- How much GPU memory is used, and how busy is the GPU?
- Which model is loaded, which slots are active, and how much context is reported for each?
- What are prompt-processing and generation throughput, and how do they vary with context?
- How much model, context and computation memory does the runtime report on each device?
- Are simultaneous requests correlated with slowdowns or context errors?
- Does a RAM, platform or configuration change improve the owner's actual workload?
- Does the monitor itself remain running without an open desktop window?

### 1.2 Meaning of “each bit” or “each module”

Expose separate levels instead of mixing unrelated quantities:

| Level | Examples | Meaningful measurements |
|---|---|---|
| Physical hardware | CPU, GPU, memory subsystem, DIMMs | Capacity, activity, temperatures, supported bandwidth counters, static DIMM details |
| Operating-system process | Inference router, worker, Hermes, benchmark runner | Working set, private commit, CPU, process GPU counters |
| Loaded model | Selected GGUF model, optional projector or draft model | Identity, load state, runtime-reported allocations, context settings |
| Allocation category | Weights, context/KV, compute buffers | Bytes allocated by runtime and backend, when reported |
| Inference slot/request | Slot 0, slot 1, active task | Token counts, context limit, state, timings, sampled throughput |
| Tensor/layer/expert | Specific GGUF tensor or MoE layer | Static metadata; live placement only with explicit instrumentation |

A RAM stick does not have a meaningful “token count”. Neither do model weights themselves: parameter counts and storage bytes are different from the tokens in a request. Ordinary Windows telemetry does not provide live used-memory figures for each individual DIMM. State these limits in the UI.

### 1.3 Non-goals

Version 1 must not change model settings, unload models, erase slots, control fans, overclock hardware, kill inference processes, modify Hermes, edit its SOUL/AGENTS files, or serve as an agent/chat interface. It must not promise precise bandwidth per layer, perfect request attribution or clinical-data isolation merely because it is read-only.

The default monitoring path generates **no inference requests**. Benchmarks are an explicit, separate activity that consumes resources and is off by default.

---

## 2. Initial environment and historical observations

These are **user-reported observations from 30 December 2026**, not measurements made by this document. Rediscover everything at runtime; hardware upgrades and process IDs will change.

| Item | Reported value |
|---|---|
| Operating system | Windows 11 Pro, x64 |
| CPU / board | Ryzen 7 3700X / MSI X570-A PRO |
| System memory | 32GB installed; Windows reported approximately 31.92 GiB usable |
| Memory configuration | Four 8GB DDR4 modules from mixed kits; reported configured rate 2133 |
| Planned upgrade | Potential 128GB DDR4; not confirmed installed |
| GPU | NVIDIA RTX 3090, 24 GiB dedicated VRAM, WDDM driver mode |
| Agent software | Hermes, reported version 1.1.2 |
| Inference runtime | llama.cpp, reported build `b12969-74e7f4465` |
| Exact reported model ID | `Qwen4-35B-A3B-UD-IQ4_XS` |
| Stable router | `http://127.0.0.1:18434` on the monitored workstation |
| Model context reported by API | 147,456 tokens per reported slot |
| Slots | Four in the observed configuration |
| Cache types / attention | `q8_0` for K and V; Flash Attention on |
| Existing remote access | Tailscale and Windows Remote Desktop; do not reconfigure them |

Example observations for labelled fixtures:

- One GPU snapshot: 9,056 MiB used out of 24,576 MiB, 90% GPU activity, 56°C and 212W.
- A separate RAM snapshot: 31.92 GiB total, 4.55 GiB available; approximately 27.37 GiB not available.
- An earlier slot snapshot: two active slots reporting 106,812 and 39,984 prompt tokens respectively.
- Earlier compression inspection reported enabled compression and a 0.5 configured threshold, but the actual effective trigger and failure cause were not established.

**Do not turn these figures into a diagnosis.** They were sampled at different times. Low available RAM does not prove sustained paging. Unused dedicated VRAM does not prove poor placement. Adding prompt counts does not measure shared KV-cache occupancy. A 147,456-token per-slot limit does not mean four independently reserved caches of that size.

The model ID is an opaque, user-reported identifier. Parse available metadata; do not hard-code architecture, parameter count or supported context from its name.

---

## 3. Existing tools: investigate before duplicating work

The following are real reference projects/tools checked for this handover. They are **inspiration and potential interoperability sources**, not a mandate to copy code. Check licences and current platform support before reuse. Repository feature claims are not a Windows compatibility guarantee.

| Tool | What it offers / relevance | Decision for this project |
|---|---|---|
| **InferenceInquire** | Host-agent and web monitoring for llama.cpp, hardware and request telemetry. | Study separation of collector and dashboard; verify Windows coverage rather than assuming its Linux deployment works unchanged. [S01] |
| **llama.cpp Monitor Dashboard** | Lightweight web view of slots and throughput, with an optional hardware sidecar. | Useful UI/metric inspiration; not the requested native desktop/service product. [S02] |
| **llmtop** | Terminal monitoring of local LLMs, including slots and live rates; primarily Linux-oriented. | Study graceful degradation and sampled-rate semantics. [S03] |
| **Llama Monitor — arte-fact** | Web management and monitoring around llama.cpp. | Do not import its server-management behaviour: Hermes already owns that lifecycle. [S04] |
| **NVIDIA Nsight Systems** | Deeper GPU/timeline profiling; available metrics depend on hardware, permissions and tool version. | Optional advanced diagnostic/export integration, not an always-on prerequisite. [S05] |
| **AMD uProf** | CPU/system profiling, including supported performance-counter measurements. | Optional bandwidth-profiling adapter after checking the exact CPU and Windows support. [S06] |

Do not install Docker, WSL, a monitoring web stack or another inference runtime to satisfy the base application. A user must be able to run the completed Windows package without any of these.

---

## 4. Measurement and feasibility contract

### 4.1 Status and provenance

Every displayed value has a timestamp, scope, source and quality. Separate **availability** from **measurement kind**:

- Availability: `Available`, `NotSupported`, `PermissionDenied`, `Disabled`, `Offline`, `NotLoaded`, `Stale`, `Error`, `NotConfigured`.
- Kind: `Observed`, `RuntimeReported`, `Derived`, `Estimated`, `Specification`, `Simulated`.

Unknown values are nullable. Render them as `—` with a reason, never as zero. Real zero is a valid available measurement. A stale reading stays visibly stale, with age, and must not masquerade as a current value.

### 4.2 Feasibility matrix

| Measurement | Initial source | Commitment / qualification |
|---|---|---|
| Usable physical RAM / available RAM | Windows memory APIs | Base release. [S13] |
| System commit / commit limit | Windows performance information | Base release; not the same as physical RAM use. [S13] |
| Process working set / private commit | Process and Windows APIs | Base release; access-denied processes remain unavailable. [S13] |
| Private working set | Supported Windows counters | Add where available; do not substitute private commit. |
| DIMM size, part number, reported speed | CIM/SMBIOS inventory | Static/slow-changing, not per-stick live allocation. [S14] |
| GPU total/used/free memory | NVML | Capability-probed, per GPU; read-only. [S11] |
| GPU execution activity, power, temperature, clocks | NVML | Unsupported calls degrade independently. [S11] |
| GPU memory-controller activity | NVML | Activity percentage, **not bandwidth percentage**. [S09] |
| Per-process NVIDIA memory under WDDM | Windows GPU counters | NVML commonly reports this unavailable; never convert its sentinel to a huge byte count. [S10, S12] |
| Shared GPU memory | Windows GPU counters | System RAM accessible to the GPU; not extra VRAM and not additional RAM to add to totals. [S12] |
| PCIe receive/transmit throughput | NVML if supported | PCIe traffic only; preserve native units and sample-window provenance. [S11] |
| Actual GPU DRAM bandwidth | Supported profiler counters | Advanced capability; unavailable in base release unless a validated provider exists. [S05] |
| Actual system DRAM bandwidth | Supported AMD/other hardware counters | Advanced, hardware-dependent; not inferred from CPU utilisation. [S06] |
| Theoretical memory bandwidth | Verified rate × bus width | Specification/estimate only; topology must be known. |
| Loaded models and lifecycle | llama.cpp discovery adapter | Base for supported servers; model IDs configurable. [S07] |
| Model/context/compute bytes by backend | Runtime allocation reporting | Conditional capability, not assumed to exist. [S07, S08] |
| Slot state and token counters | llama.cpp adapter | Base when exposed; handle versioned schemas. [S07, S08] |
| Prompt/decode throughput | Counters, timings or sampled deltas | Show which definition was used; missing samples are not completed-request truth. |
| Global KV occupancy / free cache cells | Explicit runtime instrumentation | Show only if directly exposed and semantics verified; otherwise unknown. |
| Tokens or bytes per agent | Explicit request tags/instrumentation | Not inferred from slot number or shared process identity. |
| Live memory per layer/expert | Instrumented runtime | Future, opt-in extension; not promised by a standard API. |
| Compression start/end/failure | Sanitised explicit Hermes events | Optional; never deduced merely from falling context counts. |
| TTFT and energy for a controlled request | Benchmark client + hardware sampling | Supported for opted-in synthetic benchmarks; attribution limitations displayed. |

### 4.3 Accounting rules

1. **Bytes, allocations and residency are distinct.** Runtime allocations need not equal Windows-resident memory at that instant.
2. Process working sets can include shared/file-backed pages. Do not sum them and label the result total system RAM usage.
3. Process GPU accounting can include shared allocations. Keep authoritative adapter totals separate from sums of process rows.
4. Runtime weights/context/compute categories explain one runtime, not all VRAM used by Windows, drivers and other apps.
5. Do not label an allocation as “KV only” when the runtime reports a broader context/state allocation.
6. Do not infer global cache fullness by summing per-slot token counts or by multiplying per-slot limits by slot count.
7. Preserve per-device, per-process, per-model and per-request scopes. Cross-scope comparisons need an explicit explanation.
8. Use integer bytes internally; display GiB/MiB by default. Transfer bandwidth uses labelled GB/s or MB/s; never silently mix SI and binary units.

---

## 5. Architecture: desktop UI plus independent collector

Windows services and interactive desktop interfaces belong in separate processes. Do not try to display a WPF window from Session 0. Microsoft's service guidance supports a background worker with a separate UI communicating over IPC. [S15, S16]

```text
       Windows user session (standard user)
    +-----------------------------------------+
    | LLMMonitor.App.exe                      |
    | WPF, MVVM, themes, charts, tray, exports |
    +--------------------+--------------------+
                         | local authenticated IPC
                         | bounded, versioned messages
    +--------------------v--------------------+
    | LLMMonitor.Collector.exe                |
    | Windows Service OR per-user background  |
    | scheduling / aggregation / alerts       |
    +----------+------------+------------+----+
               |            |            |
           Windows API     NVML      llama.cpp GET API
               |            |            |
          OS/processes   GPU driver   existing Hermes runtime
               \____________|____________/
                            |
             allowlisted numerical telemetry
                            |
                local SQLite + ring buffers

    Optional, explicit user action only:
    LLMMonitor.Benchmarks.exe -> synthetic inference requests
    Separate from the passive collector; no arbitrary prompts.
```

### 5.1 Deployment modes

| Mode | Startup / lifetime | Intended use |
|---|---|---|
| **Service mode — default installed edition** | Collector starts automatically at boot and survives logout. | Permanent workstation monitoring. |
| **Per-user mode — portable alternative** | Collector starts at the selected user's login; exits at logout. | No-admin installation and early development. |
| **Demo mode** | WPF displays a deterministic simulator, with a conspicuous DEMO banner. | Development, screenshots, tests and systems without NVIDIA hardware. |

The desktop UI can start at login independently of the service. Closing/minimising the UI must not stop the installed service. In per-user mode, closing the UI normally leaves its user collector running; a separate **Quit collector** action is explicit.

**Always-on means the computer is powered on, awake and able to boot successfully.** The collector cannot record while the PC is off or asleep, and it does not bypass a BitLocker recovery prompt. Such periods appear as gaps.

Only one collector owns a given host profile. Detect an existing service before starting a user collector, and prevent duplicate history writers and duplicate alerts.

### 5.2 Technology decisions

| Concern | Choice |
|---|---|
| Language/runtime | C#, latest serviced .NET 10 LTS; pin actual SDK in `global.json`. [S17] |
| Desktop framework | WPF, target `net10.0-windows`, x64. |
| UI structure | MVVM using `CommunityToolkit.Mvvm`. [S18] |
| Background hosting | .NET Generic Host / `BackgroundService` / Windows Services integration. [S15] |
| Charts | `ScottPlot.WPF`, version pinned after a compatibility spike. [S19] |
| JSON / HTTP | `System.Text.Json`, managed `HttpClient`, bounded streaming parsers. |
| Hardware inventory | `System.Management` for occasional CIM/WMI queries, not the hot sampling loop. |
| OS sampling | Native Windows APIs and performance counters/PDH as appropriate. |
| NVIDIA sampling | Small, isolated, read-only NVML interop provider using the installed driver. |
| Storage | `Microsoft.Data.Sqlite`, single writer, WAL, bounded retention. [S20] |
| IPC | Local named pipes, explicit Windows ACL, versioned protocol. [S21] |
| Tray | Windows notification-area icon; a WinForms `NotifyIcon` is acceptable inside the WPF app. |
| Tests | xUnit or NUnit, one chosen consistently; fake clock, HTTP fixtures, demo data. |
| Packaging | Self-contained Windows x64 binaries plus installer/scripts; optional single-file UI. [S22] |

Rider is a suitable primary IDE and has WPF/XAML tooling. Visual Studio Professional is not a build requirement. VS Code can edit and invoke the .NET CLI, but use Rider for the intended workflow. Do not promise a drag-and-drop WPF designer where the selected IDE provides XAML editing/preview instead. [S23]

---

## 6. Repository and dependency structure

### 6.1 Source folder to select in Codex and Rider

**Recommended development location on the rig:**

```text
C:\Dev\LLMMonitor
```

Use **Daddy - LLM Monitor (Dev)** as the optional project display name. The on-disk repository and solution are called **LLMMonitor**. These names serve different purposes and need not match exactly.

Select **`C:\Dev\LLMMonitor` as the source folder** in Codex, and open the solution inside that folder in Rider. Do not select only `docs`, a single `.csproj`, `M:\Hermes`, or a practice-data folder as the Codex project root.

Save this specification at the following canonical location:

```text
C:\Dev\LLMMonitor\docs\LLM_Monitor_Technical_Specification.md
```

If the download has a version suffix, such as `LLM_Monitor_Technical_Specification_v1_3.md`, rename it to the canonical filename when placing it in `docs`. Keep one authoritative copy in the repository, with changes tracked by Git. Do not maintain conflicting copies at both the repository root and in `docs`.

The repository-root **`AGENTS.md` is for the development assistant**, not the operational MiniMe agent. Create it for this application; do not copy the practice agent's `AGENTS.md`, `SOUL.md`, memories, credentials or Google tokens. Keep `PROJECT_STATUS.md` at the repository root so a new development session can resume from verified progress.

Develop against the simulator on the rig first. Testing MiniMe's live telemetry and installing the collector there are later, explicitly approved steps. This folder layout does not grant remote access or configure a Codex host.

### 6.2 Target repository layout

This is the **intended end-state layout**, not a claim that these files already exist or an instruction to generate every placeholder immediately. Create concrete files as each milestone needs them. View names and provider classes can be refined with an architecture decision, while retaining the separation of responsibilities below.

```text
LLMMonitor/                                   # C:\Dev\LLMMonitor
|-- AGENTS.md                                 # Development instructions, commands, boundaries
|-- PROJECT_STATUS.md                         # Verified progress, blockers and next action
|-- README.md                                 # Purpose, quick start and current limitations
|-- CHANGELOG.md                              # Implemented release changes, not a wish list
|-- LLMMonitor.sln                            # Or .slnx; choose one supported solution format
|-- global.json                               # Pin the actual installed .NET SDK
|-- Directory.Build.props                     # Shared compiler/analysis settings
|-- Directory.Packages.props                  # Centrally pinned NuGet package versions
|-- .editorconfig
|-- .gitignore
|
|-- docs/
|   |-- LLM_Monitor_Technical_Specification.md  # This file: authoritative product brief
|   |-- architecture.md                       # Processes, data flow and dependency rules
|   |-- rider-handover.md                      # Actual boilerplate state, Git status and next task
|   |-- metric-definitions.md                 # Units, provenance, counters and caveats
|   |-- supported-capabilities.md             # Tested support by OS/runtime/hardware
|   |-- threat-model.md                       # Trust boundaries and data minimisation
|   |-- installation.md                       # Service/user modes, permissions, rollback
|   |-- troubleshooting.md                    # Safe, read-only diagnostic procedures
|   |-- benchmark-methodology.md              # Reproducible synthetic comparisons
|   |-- decisions/                            # Short architecture decision records
|   |   `-- 0001-separate-ui-and-collector.md
|   `-- screenshots/                          # Reviewed simulator-only UI captures
|
|-- config/
|   |-- collector.example.json                # Non-secret example from Section 17
|   |-- collector.schema.json                 # Versioned configuration validation
|   `-- ui.example.json                       # Theme, window and chart preferences
|
|-- src/
|   |-- LLMMonitor.Contracts/
|   |   |-- LLMMonitor.Contracts.csproj
|   |   |-- Snapshots/                        # Host, GPU, process, model, slot snapshots
|   |   |-- Metrics/                          # Availability, kind, units, timestamps
|   |   `-- Ipc/                              # Versioned requests, replies and subscriptions
|   |
|   |-- LLMMonitor.Core/
|   |   |-- LLMMonitor.Core.csproj
|   |   |-- Abstractions/                     # Providers, clocks and repository interfaces
|   |   |-- Calculations/                     # Rates, units, aggregation, counter resets
|   |   |-- Identity/                         # PID/start-time, GPU, runtime and task identities
|   |   |-- Diagnostics/                      # Evidence-based diagnostic rules
|   |   |-- Alerts/                           # Thresholds, duration and alert lifecycle
|   |   `-- Configuration/                    # Typed options and validation rules
|   |
|   |-- LLMMonitor.Providers.Windows/
|   |   |-- LLMMonitor.Providers.Windows.csproj
|   |   |-- Interop/                          # Isolated native Windows/PDH bindings
|   |   |-- Memory/                           # Physical RAM, commit and paging counters
|   |   |-- Processes/                        # Working set, private commit, CPU, identity
|   |   |-- Gpu/                              # WDDM dedicated/shared memory accounting
|   |   `-- Inventory/                        # Slow-changing CPU, DIMM and adapter details
|   |
|   |-- LLMMonitor.Providers.Nvidia/
|   |   |-- LLMMonitor.Providers.Nvidia.csproj
|   |   |-- Interop/                          # NVML loading, functions and safe handles
|   |   |-- Capabilities/                     # Per-function support/permission detection
|   |   `-- Sampling/                         # Memory, activity, power, thermals and PCIe
|   |
|   |-- LLMMonitor.Providers.LlamaCpp/
|   |   |-- LLMMonitor.Providers.LlamaCpp.csproj
|   |   |-- Client/                           # Authenticated, bounded HTTP requests
|   |   |-- Discovery/                        # Router/model discovery without autoload
|   |   |-- Schemas/                          # Versioned source DTOs; not raw-body storage
|   |   |-- Parsers/                          # Numeric allowlists and secret/content stripping
|   |   `-- Adapters/                         # Slots, props, metrics and optional allocations
|   |
|   |-- LLMMonitor.Storage/
|   |   |-- LLMMonitor.Storage.csproj
|   |   |-- Migrations/                       # Versioned SQLite schema changes
|   |   |-- Repositories/                     # Bounded queries and batched writes
|   |   |-- Retention/                        # Roll-ups, quotas and cleanup
|   |   `-- Export/                           # Sanitised numerical exports only
|   |
|   |-- LLMMonitor.Collector/
|   |   |-- LLMMonitor.Collector.csproj
|   |   |-- Program.cs                        # Composition root; service or user mode
|   |   |-- CollectorWorker.cs                # Independent background lifetime
|   |   |-- Hosting/                          # Service integration, startup, recovery hooks
|   |   |-- Scheduling/                       # Poll loops, cancellation and bounded queues
|   |   |-- Aggregation/                      # Coherent snapshots and health tracking
|   |   |-- Ipc/                              # ACL-protected named-pipe server
|   |   `-- Security/                         # Credential provisioning and protected storage
|   |
|   |-- LLMMonitor.App/
|   |   |-- LLMMonitor.App.csproj              # WPF desktop executable
|   |   |-- App.xaml
|   |   |-- App.xaml.cs                       # UI composition/lifetime, not polling logic
|   |   |-- MainWindow.xaml
|   |   |-- MainWindow.xaml.cs
|   |   |-- Views/
|   |   |   |-- OverviewView.xaml
|   |   |   |-- ModelsMemoryView.xaml
|   |   |   |-- SlotsTokensView.xaml
|   |   |   |-- ProcessesView.xaml
|   |   |   |-- BandwidthView.xaml
|   |   |   |-- HistoryView.xaml
|   |   |   |-- BenchmarksView.xaml
|   |   |   |-- AlertsView.xaml
|   |   |   `-- SettingsView.xaml
|   |   |-- ViewModels/                       # Matching view models and shell navigation
|   |   |-- Controls/                         # Metric cards, status badges, chart wrappers
|   |   |-- Converters/                       # Presentation only; tested unit formatting
|   |   |-- Services/
|   |   |   |-- CollectorConnection.cs        # Named-pipe client; no privileged providers
|   |   |   |-- ThemeService.cs               # Light/dark/system/high-contrast selection
|   |   |   |-- TrayService.cs                # User-session notification-area behaviour
|   |   |   |-- NavigationService.cs
|   |   |   `-- UserPreferencesService.cs
|   |   |-- Resources/
|   |   |   |-- Themes/
|   |   |   |   |-- Light.xaml                # Section 11 light semantic colour tokens
|   |   |   |   |-- Dark.xaml                 # Section 11 dark semantic colour tokens
|   |   |   |   `-- HighContrast.xaml         # Accessible system-colour treatment
|   |   |   |-- Styles/                       # Typography, inputs, tables and panels
|   |   |   `-- Icons/                        # Project-owned vector/icon assets
|   |   `-- DesignTime/                       # Synthetic designer/sample data only
|   |
|   |-- LLMMonitor.Benchmarks/
|   |   |-- LLMMonitor.Benchmarks.csproj       # Separate opt-in synthetic runner
|   |   |-- Program.cs
|   |   |-- Scenarios/                        # Versioned synthetic workloads, token budgets
|   |   |-- Execution/                        # Requests, timing, cancellation and safeguards
|   |   `-- Results/                          # Comparisons and numerical result export
|   |
|   `-- LLMMonitor.Simulator/
|       |-- LLMMonitor.Simulator.csproj       # Deterministic reusable simulator library
|       |-- Providers/                        # Fake hardware/model providers
|       |-- Scenarios/                        # Idle, busy, stale, unsupported, low-memory
|       |-- Http/                             # In-process fake HTTP responses for tests
|       `-- Time/                             # Fake clock and repeatable sample sequences
|
|-- tests/
|   |-- LLMMonitor.Core.Tests/                # Rates, units, identities, alerts, validation
|   |-- LLMMonitor.Provider.Tests/            # Native wrappers and runtime-schema adapters
|   |-- LLMMonitor.Integration.Tests/         # IPC, SQLite, lifecycle, security and redaction
|   |-- LLMMonitor.UI.Tests/                  # View models, themes and supported UI automation
|   `-- Fixtures/
|       |-- llama-cpp/                        # Synthetic/versioned numerical API responses
|       |-- hardware/                         # Labelled fixture snapshots
|       |-- privacy-canaries/                 # Artificial secret/text exclusion tests
|       `-- benchmarks/                       # Synthetic expected results; no live requests
|
|-- packaging/
|   |-- Install-LLMMonitor.ps1                # Explicitly approved machine installation
|   |-- Uninstall-LLMMonitor.ps1              # Preserve user data unless deletion approved
|   |-- Update-LLMMonitor.ps1                 # Preserve configuration, ACLs and history
|   |-- Register-UserStartup.ps1              # Optional sign-in startup; no auto-login
|   `-- installer/                           # Later installer definition and assets
|
|-- scripts/
|   |-- Build.ps1
|   |-- Test.ps1
|   |-- Publish.ps1
|   `-- Collect-SanitisedDiagnostics.ps1      # Approved numerical metadata only
|
`-- artifacts/                               # Generated output; ignored by Git
    |-- app/                                 # Published desktop executable + dependencies
    |-- collector/                           # Published background executable + dependencies
    |-- test-results/
    `-- packages/
```

Each .NET project also gets its own `packages.lock.json` when locked restore is enabled. Commit those dependency lock files; exclude generated `bin` and `obj` directories. Create `LICENSE` and `THIRD-PARTY-NOTICES.md` before distributing a release, after the owner approves the licence and dependency obligations have been checked.

### 6.3 Component responsibilities and dependencies

| Project | Responsibility | Allowed project references |
|---|---|---|
| Contracts | Transport-safe DTOs and protocol | No dependency on UI, providers, storage or collector |
| Core | Calculations, identities, rules and abstractions | Contracts |
| Windows / NVIDIA / llama.cpp providers | Read-only acquisition and capability detection | Core, Contracts |
| Storage | Local persistence, retention and numerical export | Core, Contracts |
| Simulator | Deterministic fake providers and scenarios | Core, Contracts |
| Collector | Host providers, schedule work, write history, serve IPC | Core, Contracts, providers, Storage; Simulator for explicit demo mode |
| App | WPF, charts, user preferences and collector client | Core, Contracts; Simulator only for explicit demo mode |
| Benchmarks | Explicit, separate synthetic inference workload | Core, Contracts; narrow reusable runtime-client code where justified |

The WPF app must not take references to hardware-provider implementations, the collector executable or writable storage. UI code consumes snapshots through the collector connection. The benchmark runner is not exposed as an arbitrary execution method on the passive collector's IPC interface.

Keep UI behaviours in the user session: tray icons, charts, prompts and theme changes. Keep boot-time monitoring, persistence and reconnect logic in the collector. Closing `LLMMonitor.App.exe` must not terminate the installed `LLMMonitor.Collector.exe` service.

Use nullable reference types, analysers and cancellation tokens. Avoid introducing a web framework, mediator framework or ORM without a concrete need. Use exact package versions, locked restores and recorded licences. Do not relicense copied third-party code.

### 6.4 Repository files versus installed/runtime files

The source tree is **not** the live data directory. The following is the proposed installed layout; it is created only by the approved installer, not by opening the repository or building the solution:

```text
%ProgramFiles%\LLM Monitor\
|-- App\                                     # Desktop executable and dependencies
`-- Collector\                               # Service executable and dependencies

%ProgramData%\LLMMonitor\                     # Service-owned, access-controlled
|-- Config\collector.json                    # Endpoint metadata and credential references
|-- Data\telemetry.db                        # Collector's SQLite database
|-- Logs\                                    # Bounded, sanitised operational logs
`-- Secrets\                                 # Protected credentials; never copied to Git

%LocalAppData%\LLMMonitor\                    # Per-user, access-controlled
|-- Preferences\ui.json                      # Theme, geometry and chart settings
|-- Logs\                                    # Sanitised UI/user-mode logs
`-- UserCollector\                           # Only used in optional per-user mode
    |-- Config\
    |-- Data\
    `-- Secrets\
```

These paths implement Sections 12–14. Credential files must use the selected protection mechanism and appropriate Windows ACLs; a folder called `Secrets` does not itself provide security. Only the collector identity should need service credential access. The UI must not retrieve or display stored key values.

Keep the installer and service data on the OS volume by default so monitoring can start even when `M:` is unavailable. A model residing on `M:` does not require this monitor's source, executable or history to live there. Do not place the live database in NHS OneDrive or Google Drive. Operator-approved exports may be saved to a chosen folder after review.

### 6.5 Initial folder setup and coding-assistant handover

On the development rig, the user can create the initial directories with these **individual PowerShell lines**. They do not install software, register a service or change Hermes:

```powershell
New-Item -ItemType Directory -Path "C:\Dev\LLMMonitor" -Force -ErrorAction Stop
New-Item -ItemType Directory -Path "C:\Dev\LLMMonitor\docs" -Force -ErrorAction Stop
Set-Location -LiteralPath "C:\Dev\LLMMonitor"
```

Next, copy the downloaded specification into `docs` using the canonical filename in Section 6.1. Add the whole `C:\Dev\LLMMonitor` folder to Codex and open the same repository in Rider.

Ask the coding assistant to create a short root `AGENTS.md` with these requirements:

```text
Project: LLM Monitor. Use UK English.

Read docs/LLM_Monitor_Technical_Specification.md before implementation.
Use PROJECT_STATUS.md for verified progress, blockers and the next task.

Build native Windows WPF in C# with a separate background collector.
Keep the dependency directions and folder boundaries in Section 6.
Start with the environment check, WPF shell, themes and simulator.
Create only the files and projects needed for the current milestone.

Record build/test commands only after checking the installed SDK and
solution format. Run applicable tests and record what actually ran.

Do not read practice folders, prompts, tokens or raw conversation logs.
Do not change Hermes, model settings, startup configuration, ACLs or
services without explicit approval. Use synthetic fixtures by default.
The owner authorises a private LLMMonitor Git remote and initial reviewed
source push under Section 6.8. Verify the intended account and remote;
do not upload secrets, practice files or runtime data. Record unavailable
authentication as a blocker and still deliver the local boilerplate.
Do not publish a release or make the repository public without approval.
Raza handles the local repository link and Codex connection in Rider.
Continue the existing checkout there; do not recreate the project.

Do not commit credentials, local configurations, databases or logs.
Unknown metrics remain unavailable; label estimates and simulations.
Record important changes in docs/decisions and update PROJECT_STATUS.md
at the end of each milestone.
```

This template is intentionally short. The specification remains the source for detailed requirements; do not duplicate the entire brief in `AGENTS.md`.

At each milestone, `PROJECT_STATUS.md` should contain the current milestone, actual completed features, files/projects changed, commands executed, tests passed or not run, remaining limitations and the next action. Do not include keys, patient content or unredacted API responses.

### 6.6 Source-control exclusions

Start with appropriate .NET/IDE exclusions, then include the following project-specific rules. Review before committing; `.gitignore` is not a substitute for checking the staged diff, and it does not remove files already tracked.

```gitignore
**/bin/
**/obj/
.vs/
.idea/
artifacts/
TestResults/
*.user
*.suo

# Private configuration and credentials, not the safe config/*.example.json.
.env
.env.*
!.env.example
**/appsettings.Local.json
**/collector.local.json
**/credentials.local.json
**/google_token.json
**/google_client_secret.json
**/client_secret_*.json
**/.api_key
**/Secrets/
**/secrets/

# Runtime data, diagnostics and profiler captures.
*.db
*.db-*
*.sqlite
*.sqlite-*
*.sqlite3
*.sqlite3-*
*.log
*.etl
*.nsys-rep
*.dmp
```

Commit source, project files, safe configuration examples, schemas, synthetic fixtures and approved documentation. Do not ignore all JSON files: configuration schemas, lock files and synthetic response fixtures are part of the reproducible build/test record. Never commit a private key merely because its filename does not match the patterns above.

### 6.7 Scaffold in stages, not all at once

- **Milestones 0–1:** establish `docs`, root handover/instructions, solution, Contracts, Core, App, Simulator and the initial tests. Make the Overview screen and both themes work with deterministic data. Do not create nine empty screens and report the dashboard complete.
- **Milestone 2:** add the provider projects and a user-mode Collector as needed. Keep acquisition out of WPF view models.
- **Milestone 3:** complete the service host, named-pipe transport, protected provisioning and `packaging` scripts. Service registration requires approval.
- **Milestones 4–5:** add Storage and the separate Benchmarks runner with their tests.
- **Milestone 6:** add advanced adapters only after their data source and permissions have been demonstrated.

The initial `dotnet` scaffold in Section 18 is a starting subset, not every future file. Update the layout and architecture notes together if an implementation change is justified.

### 6.8 Git creation and initial push

The initial implementation task includes source control, but the deliverable is first a usable **local boilerplate plus specification and handover**, not merely an empty remote repository.

| Item | Requested arrangement |
|---|---|
| Local folder | `C:\Dev\LLMMonitor`, or the existing folder explicitly selected by Raza |
| Suggested repository | `LLMMonitor` |
| Remote host | GitHub unless Raza specifies a different Git host |
| Visibility | Private initially |
| Initial branch | `main` for a new repository; preserve existing history and branches |
| Initial code checkpoint | Milestones 0–1: supported scaffold, WPF shell/themes, simulator and initial tests |
| Handover | `PROJECT_STATUS.md` plus `docs/rider-handover.md` |
| Rider setup | Raza opens/links the local repository and connects Codex himself |

**Creation and review:** inspect the current folder, Git status, parent repository and remotes before making changes. Initialise Git only if this is a new standalone project. Do not create a nested repository, reset existing work or change global Git identity. Establish `.gitignore` before staging. Commit the specification, instructions, safe source/project files, tests and dependency/version information. Exclude secrets, real prompt content, practice files, model weights, live databases, raw logs and generated binaries. Review explicit staged paths and the staged diff; a private remote does not make sensitive uploads acceptable.

**Remote and push:** the owner has authorised creating the dedicated private remote and pushing the initial reviewed source. Verify the intended account, repository and visibility first. Use existing authenticated tooling; request user interaction only when authentication or destination ownership is genuinely unresolved. Never put credentials in chat or remote URLs. Preserve an existing remote and history rather than replacing them. Do not force-push, publish a release, add collaborators or make the project public under this initial authority.

For a newly initialised repository, the intended workflow uses `git init -b main`, descriptive commits and, after verifying `origin`, `git push -u origin main`. Do not run initialisation again in an existing repository. Verify a push with `git rev-parse HEAD` and `git ls-remote origin refs/heads/main` for that branch, and check `git status --short --branch`. Report the actual remote URL, branch and final SHA. A local commit is not proof of a successful remote push.

**No authentication available:** deliver the local source, reviewed commit where possible and handover anyway. Record “remote not configured” or “push pending” accurately. Do not repeatedly block local development or require Raza to clone a repository he already has. A remote is useful for backup and collaboration, not a prerequisite for reopening the local solution in Rider.

### 6.9 Owner-managed Rider handover

**Message to the receiving Codex/Rider assistant:**

> This project was planned and its initial boilerplate prepared in an earlier coding session. Raza is opening/linking the existing local repository in Rider and connecting Codex to continue development. Do not start a new solution, clone over the checkout, rerun Git initialisation or replace the architecture. Inspect the actual files and handover, establish what has been implemented and tested, and resume the next unfinished milestone.

Rider itself does not acquire the earlier chat history just by opening a folder. Keep the receiving assistant's context in the repository:

| File | What it must convey |
|---|---|
| `AGENTS.md` | Development instructions, safety boundaries and verified commands |
| `docs/LLM_Monitor_Technical_Specification.md` | Full requirements, architecture, file structure and acceptance criteria |
| `PROJECT_STATUS.md` | Implemented, tested, pending and blocked work; next action |
| `docs/rider-handover.md` | Specific checkout/solution, initial boilerplate state, Git status and resumption steps |
| `README.md` | Concise purpose, prerequisites and simulator quick start |

At the end of the initial coding session, record these **observed facts**, not aspirational capabilities:

- Actual repository folder and solution filename (`.sln` or `.slnx`), branch and remote if configured; whether a push succeeded or is pending.
- Projects/files actually created, especially the WPF application, themes, simulator, contracts and tests.
- Which features are real, which use simulated telemetry, which are only scaffolded and which are not implemented. A planned Windows Service is not an installed or tested service.
- Exact SDK/package versions selected; commands run; build/test results; UI, GPU, service and live-server checks not performed.
- Exact startup project and validated simulator launch instructions, with no real API key required.
- Uncommitted changes or outstanding approvals, known defects and the next specific task.
- Confirmation that existing Hermes, patient folders and production credentials were not altered.

**Owner steps:** open the existing solution in Rider, connect the chosen Codex integration to that same repository root and use the resume prompt in Section 22.2. The coding agent must not configure Rider accounts, plugins or remote access on the owner's behalf. A clone is needed only for a genuinely new checkout on another computer, not for this planned local continuation.

**Receiving assistant steps:** read the five files above, inspect Git status and source, preserve uncommitted work, run the documented checks that are available and continue from the next incomplete milestone. Do not assume that a commit or a success claim in the handover means tests ran. Record any contradictions and fix the status rather than blindly repeating setup.

**Initial-session stopping point:** hand over after the initial boilerplate/simulator milestone and reviewed push where available. Do not implement every future feature or install the production service before Raza resumes in Rider. Finish or pause the first editing session before another Codex session writes to the same checkout.

---

## 7. Telemetry data model and identities

These are contract sketches, not claims of an already compiled SDK. Implement and test concrete types during Milestone 1.

```csharp
public enum Availability
{
    Available, NotSupported, PermissionDenied, Disabled,
    Offline, NotLoaded, Stale, Error, NotConfigured
}

public enum MeasurementKind
{
    Observed, RuntimeReported, Derived, Estimated, Specification, Simulated
}

public sealed record MetricValue(
    double? Value,
    string Unit,
    Availability Availability,
    MeasurementKind Kind,
    string Source,
    DateTimeOffset ObservedAtUtc,
    double? SourceWindowMilliseconds,
    string? SafeReasonCode);

public sealed record ProcessIdentity(
    int ProcessId,
    DateTimeOffset StartTimeUtc);

public sealed record RequestIdentity(
    Guid EndpointId,
    string RuntimeEpoch,
    string ModelAlias,
    int SlotId,
    string? RuntimeTaskId,
    long ObservedSequence);
```

Use `long`/`ulong` for raw byte and token counters in dedicated DTOs; convert to floating point only for rates and presentation. The generic `MetricValue` sketch is for UI-ready values, not a reason to lose integer precision in ingestion.

Required snapshot domains:

- `HostSnapshot`: physical RAM, commit, CPU, paging-related counters, monitored disk I/O.
- `GpuSnapshot[]`: UUID/LUID correlation, adapter name, memory, activity, power, temperature, clocks, PCIe.
- `ProcessSnapshot[]`: process identity, safe display name, role, working set, private commit, CPU, GPU-memory attribution quality.
- `ModelSnapshot[]`: endpoint, model alias, loaded/sleeping state, backend allocation categories and timestamps.
- `SlotSnapshot[]`: slot/task identity, activity, reported token counters and context limit, sampled rates.
- `CapabilitySnapshot[]`: supported/disabled/permission-denied state and last detection.
- `CollectorHealth`: version, uptime, latency, missed samples, queue pressure, DB status and resource use.

### Identity rules

- PID alone is insufficient; combine it with process start time to avoid PID-reuse errors.
- GPU enumeration order is not identity. Use stable GPU UUID and/or verified Windows adapter correlation.
- Restarting a worker, reloading a model or detecting counter resets starts a new runtime epoch.
- A slot is reused. Never join consecutive tasks solely because they used the same slot number.
- Without an explicit task ID, label request grouping as inferred and incomplete.
- Without explicit request tags, label caller/agent `Unknown`. Do not assume slot 0 is the user and slot 3 is compression.

---

## 8. Windows and NVIDIA collectors

### 8.1 System and process memory

Use `GlobalMemoryStatusEx`, `GetPerformanceInfo`, `GetProcessMemoryInfo` or equivalent supported APIs. Keep **available physical RAM**, **commit**, **working set** and **private bytes** separate. Private bytes are committed private virtual memory, not automatically resident RAM. [S13]

Display:

- Usable physical RAM, available RAM, and derived `total - available`, explicitly labelled.
- Commit used/limit and percentage, without calling commit “pagefile use”.
- Page-read/page-write activity and disk activity where supported.
- Process working set, private working set where obtainable, private commit, CPU and I/O.
- Collector and UI overhead as first-class rows.

Do not call all page faults “disk paging”. A hard fault may load a memory-mapped model file rather than the pagefile. Diagnose paging only using sufficient supporting counters and label uncertainty.

Use process enumeration at a slower cadence than GPU sampling. Start with inference processes and selected applications, not an expensive detailed probe of every process every second. Access denials are ordinary capability results; no automatic elevation.

### 8.2 GPU provider

Use NVML dynamically and expose individual capability states. Do not ship NVIDIA driver binaries. Resolve the installed library from trusted locations; avoid arbitrary DLL search paths from writable folders. Never use NVML control methods.

Preferred values: total/used/free memory, execution utilisation, memory-controller activity, power, temperature, clocks, fan speed and PCIe traffic when supported. Validate units and return codes. Handle GPU disappearance, driver reset and unsupported counters without crashing the collector. [S11]

A small `nvidia-smi` fallback is acceptable if NVML cannot initialise: request explicit numerical fields, use a timeout, do not spawn at subsecond frequency, and validate missing/`N/A` outputs. Do not repeatedly launch full console listings as the production implementation.

### 8.3 WDDM process GPU memory

The owner's earlier `nvidia-smi` process table returned `N/A` per-process memory. This is compatible with the documented WDDM limitation in NVML. Use Windows GPU process-memory counters when available, and keep their attribution labelled separately. [S10, S12]

Correlate performance-counter instances with process identity and adapter, not display-name string guesses. Counter names can be localised; use suitable English-counter/PDH support or discover local equivalents. Record dedicated versus shared bytes independently. Do not double-count duplicate instances, engines or shared resources.

### 8.4 Inventory

Query DIMMs, motherboard and CPU on startup and infrequently thereafter. Preserve raw firmware-reported memory speed and identify it as reported information; firmware naming is imperfect. Do not double a DDR transfer-rate value merely because a Windows property is labelled “clock speed”. Do not infer channel count from the number of installed sticks. [S14]

A hardware panel may show each DIMM's capacity, locator, part number, reported rate and type. Per-DIMM used bytes and per-DIMM tokens must be explicitly unsupported.

---

## 9. llama.cpp adapter: safe discovery and compatibility

### 9.1 Endpoints and credentials

Default initial endpoint: `http://127.0.0.1:18434`, **not** its changing worker port and not `/v1` as the entire management base. Keep the API root and optional OpenAI-compatible base distinct.

The user's existing setup keeps a local inference key at `M:\Hermes\runtimes\llamacpp\.api_key`. Treat this as an optional operator-confirmed import location, not a file to scan automatically or print. A full inference key may authorise much more than monitoring, so the app must enforce its own restricted request surface.

No endpoint auto-discovery across the LAN, no port scans, no unauthenticated worker bypass. Endpoint changes are operator-controlled. HTTP is allowed by default only on loopback. Any future remote mode needs an explicit private-network configuration and authentication; do not expose a monitoring server publicly.

### 9.2 Capability discovery

Implement a capability adapter for the observed `74e7f4465` build, with fallbacks for other versions. Current and exact-build sources are references, not permission to assume every runtime has the same fields. [S07, S08]

Passive requests allowed, subject to capability detection:

| Request | Use | Rules |
|---|---|---|
| `GET /health` | Liveness | Distinguish router alive from model ready. |
| `GET /v1/models` | Model identity | Do not equate “listed” with “loaded”. |
| `GET /models` | Router states/allocation reports | No `reload` parameter; do not persist paths or raw arguments. |
| `GET /props?model=<encoded-id>&autoload=false` | Context/settings | Loaded model only; ignore unrelated sensitive fields. |
| `GET /slots?model=<encoded-id>&autoload=false` | Slot counters | Numeric allowlist; never slot debug text. |
| `GET /metrics?model=<encoded-id>&autoload=false` | Aggregate metrics | Optional capability; do not enable it automatically. |
| `GET /models/sse` | Lifecycle events | Optional bounded stream; allowlist event metadata. |

`/metrics` requires runtime support/configuration. Router GETs can select a model with a query parameter; requests must prevent accidental model autoload where the installed version supports it. Model allocation information is conditional, with effective loaded allocations distinct from planning estimates. [S07]

For a version where no-wake behaviour cannot be established, disable routed probes while the model is unloaded. Prefer safe discovery alone rather than silently waking a 30GB model. Test that monitoring does not prevent the configured idle unload, as well as testing that it does not load a sleeping model. [S08]

Explicitly forbidden in the passive adapter: model load/unload/download/delete, preset reload, slot save/restore/erase, changing properties, chat/completions and any request submitted to “see whether the model works”.

### 9.3 HTTP robustness and privacy

- Reuse managed HTTP connections, with redirects disabled and system proxy bypassed for loopback.
- Apply bounded response sizes, e.g. an initial 2 MiB JSON limit and 4 MiB metrics limit; configurable only by an administrator.
- Default request timeout 2 seconds with cancellation; limited backoff, no overlapping calls to a slow endpoint.
- Inspect status codes before parsing. `401` is authentication failure, not server offline; `404` may mean unsupported; `503` may mean loading/busy.
- Parse numeric allowlisted fields at ingestion and discard everything else immediately.
- Do not log raw JSON, HTML, Prometheus labels, response bodies, headers or error messages that might echo a prompt/key/path.
- Use safe error codes plus endpoint alias; an optional operator-visible diagnostic can show sanitised field names and status codes.
- Never persist `params`, chat templates, generated text, prompt tokens as actual token IDs, request bodies or conversation IDs.

### 9.4 Token schema adapters

The observed server exposes `id`, `id_task`, `is_processing`, `n_ctx` and prompt/decode-related counters. Field meanings and layouts must be checked against the build. For example, `next_token` can be an object in some versions and an array in others. Counters can update during execution or only at particular stages. [S08]

Preserve distinct fields for **reported prompt-token counter**, **processed prefill tokens**, **cache-hit/reused tokens**, **generated tokens** and **context limit**. Do not rename one to another to make a chart work. Where the semantics are unresolved, show the original counter name with a help tooltip.

Recommended aggregate metric discovery includes prompt and generated token totals, their timing totals, processing/deferred request counts and any available cache/speculative counters. Parse arbitrary valid metric names and accept only an explicit numerical allowlist. Do not require a particular Prometheus metric to exist on every version.

### 9.5 Rates and request history

Maintain separate measures:

```text
Sampled generation rate = delta(accepted/generated output tokens) / delta(wall time)
Engine decode rate      = reported generated tokens / reported decode duration
Endpoint throughput     = output tokens across tasks / wall-clock observation interval
End-to-end rate         = output tokens / full request duration
```

Calculate sampled rates only within the same runtime epoch and task. Counter resets, negative deltas, task changes, long gaps and idle transitions reset the rate baseline. Use a short moving window, and label smoothing duration.

Do not average per-slot rates to claim total throughput. Aggregate carefully over a common time interval. Preserve raw measurements alongside derived display values.

At 1Hz, short requests may start and finish between polls. History must label missed/incomplete observations and must not pretend to capture every request. Completed-event adapters can improve coverage later without inspecting content.

TTFT is available accurately for requests initiated by the benchmark client. Passive slot polling can only approximate it when suitable timestamps exist; otherwise display unavailable.

---

## 10. Model-memory breakdown and bandwidth

### 10.1 Required model-memory screen

Show a table by model, backend and category:

| Model | Backend | Weights | Context/state | Compute buffers | Source | Observed age |
|---|---|---:|---:|---:|---|---|
| Selected model | Host RAM | Reported bytes or — | Reported bytes or — | Reported bytes or — | Runtime allocation | Timestamp |
| Selected model | CUDA device | Reported bytes or — | Reported bytes or — | Reported bytes or — | Runtime allocation | Timestamp |

Use runtime `effective` allocation reports only for the **current allocation** column. Show minimum/maximum fitting results in a different panel clearly marked estimates/planning figures. If a projector or draft model is omitted from the API, mark the breakdown incomplete rather than attributing its memory to the wrong component. The router's source describes conditional per-backend reporting; discovery must confirm that it is present. [S07, S08]

Never quietly enable a runtime measurement flag that also affects model eviction or memory fitting. If allocation reporting is unavailable, keep total GPU memory, process memory and tokens usable and show the missing capability.

A separate comparison panel may display OS totals and runtime allocation totals with the warning **“Different accounting scopes; values need not reconcile.”** Avoid displaying a negative “other memory” value or forcing the categories to sum exactly.

### 10.2 Optional GGUF inspector

An explicitly selected local GGUF file may be inspected for metadata, tensor names, dimensions, data types, layer count and on-disk sizes. Support shards and report incomplete sets. Read metadata without loading the whole file into memory or touching tensor payloads unnecessarily.

Static tensor sizes are not live residency. Exact layer/expert residency, per-layer bandwidth and per-agent memory require an optional instrumented runtime emitting **numerical, content-free events**. Do not modify the user's runtime as part of version 1.

### 10.3 Bandwidth has three different meanings

**A. Theoretical peak** — calculated from verified transfer rate and aggregate data width:

```text
Theoretical GB/s = transfer rate in MT/s × aggregate data-bus width in bits / 8 / 1000
```

For illustration only, dual-channel DDR4 with 128 aggregate data bits gives 34.128 GB/s at 2133 MT/s and 51.2 GB/s at 3200 MT/s. Two 32-bit subchannels per DDR5 DIMM must not be mistaken for a free doubling of aggregate bus width. If topology is unknown, request an operator-supplied value or show unavailable.

**B. Actual transferred bytes per second** — requires a validated byte counter/profiler. GPU DRAM, host DRAM and PCIe are separate links. Do not substitute PCIe traffic for GPU VRAM bandwidth or disk throughput for RAM bandwidth.

**C. Memory-controller activity percentage** — NVML's memory utilisation describes time during which device memory is accessed, not the fraction of peak GB/s achieved. It cannot be multiplied by a specification bandwidth to produce a genuine measurement. [S09]

### 10.4 Advanced profiler adapters

Provide extension interfaces for imported Nsight or uProf metrics, with source version, device support, sample period and collection overhead recorded. No guarantee that the Ryzen 3700X exposes the desired continuous bandwidth counters under the installed Windows toolchain. Probe support first. [S05, S06]

These integrations are opt-in and must not silently install kernel drivers, require a permanent administrator UI or start a high-overhead trace. A manually imported profiler report is an acceptable first implementation. Use only approved numerical exports; profiler traces can contain sensitive command lines and paths.

---

## 11. Desktop UX and light/dark design system

### 11.1 Visual direction

Use the existing MiniMe-inspired **navy, teal and mint** family, with a quiet cream light background and a high-contrast dark alternative. This is a monitoring tool, not a reproduction of the practice website: product name and window title are **LLM Monitor**.

Design for information density without a wall of gauges. Prefer clear numerical cards, compact tables, honest legends and focused line charts. No decorative imagery is needed. A simple vector pulse/memory-bars application icon can be created as part of implementation; it must not imply an NHS endorsement.

### 11.2 Theme tokens

These are proposed product tokens; validate contrast in the implemented UI and adjust accessible semantic colours if needed.

| Token | Light | Dark |
|---|---|---|
| Window background | `#F7F8F4` | `#0D1523` |
| Navigation surface | `#EEF2ED` | `#111E30` |
| Card/panel | `#FFFFFF` | `#17263B` |
| Raised/hover surface | `#E7F2ED` | `#20354A` |
| Primary text | `#0B2D57` | `#EEF4FA` |
| Secondary text | `#526775` | `#B0C1D2` |
| Borders | `#CBD8D3` | `#3B5068` |
| Primary accent | `#007D76` | `#65D6B3` |
| Primary button fill | `#0B2D57` | `#65D6B3` |
| Primary button text | `#FFFFFF` | `#0B2D57` |
| Mint decoration | `#58D3A3` | `#58D3A3` |
| Success text | `#176B48` | `#88E1B4` |
| Warning text | `#865000` | `#F7CC79` |
| Error text | `#AE2639` | `#FFA5B1` |
| Focus indicator | `#007D76` | `#8BE7CF` |

Mint decoration is not default text on white. Use text/icon/shape as well as colour for status. Add **Light**, **Dark** and **Follow Windows** settings; honour Windows high-contrast mode separately.

Use `DynamicResource` brushes and merged theme dictionaries. Theme switching must update charts, menus, tooltips, disabled states and the notification-area menu without restarting the service. Persist preference per Windows user.

Typography: Segoe UI/Segoe UI Variable if present; monospace for counters and IDs. Typical body 13–14px, card labels 12px, principal metrics 28–32px. Use tabular numerals where practical. Maintain 4.5:1 normal-text contrast and usable keyboard focus. Test 100%, 150% and 200% scaling and Remote Desktop resizing.

### 11.3 Main window

Suggested initial size 1440×960, with a usable compact layout at 1024×720. Persist bounds safely across monitor changes. Left navigation, top connection/host selector, scrollable central panels and a bottom status strip.

```text
+-----------------------------------------------------------------------+
| LLM Monitor  [MiniMe local]  LIVE  [1s]  [Pause display]  [Theme]  [Gear] |
+----------------+------------------------------------------------------+
| Overview       | RAM             VRAM             Active requests     |
| Models & Memory| 27.4/31.9 GiB   8.8/24 GiB       2 / 4               |
| Slots & Tokens | [history]       [history]        [context panel]       |
| Processes      | CPU / GPU activity       Prefill / generation         |
| Bandwidth      | [separate charts with clear units and provenance]      |
| History        | Loaded models     model | state | reported allocation |
| Benchmarks     | Slots             slot | task | tokens | rate | state |
| Alerts         | Recent events / unsupported capabilities               |
| Settings       |                                                      |
+----------------+------------------------------------------------------+
| Collector running • Last sample 0.8s • API authenticated • No exports   |
+-----------------------------------------------------------------------+
```

The numbers above are historical/example content, never to be shown as live defaults. Demo mode must display an obvious banner and simulated badge on exports.

### 11.4 Screen requirements

**Overview:** RAM and commit, GPU memory/activity/temperature/power, selected model, active slots, generation and prefill rates, time-series panels, latest alerts. Separate physical memory from context-token gauges.

**Models & Memory:** model identity/state, quantisation metadata, device-allocation table, weights/context/compute split, OS/runtime accounting differences, allocation freshness and optional static tensor inspector.

**Slots & Tokens:** task-aware rows; state, reported prompt counter, processed/cached/generated tokens, context limit, sampled decode rate, age and available timing. Cached/idle values must look different from active request usage. No prompt text or thought trace.

**Processes:** router/worker/other process grouping, parent links where accessible, CPU, working set, private commit, dedicated/shared GPU bytes and attribution source. Hide unrelated system processes by default. Never hard-code PIDs.

**Bandwidth:** theoretical host peak, optional actual host/GPU transfer rate, measured PCIe traffic and memory-controller activity in separate charts. Unsupported actual bandwidth remains visible as a capability explanation.

**History:** 15-minute, 1-hour, 24-hour and 7-day views; zoom/pan; synchronised cursor; visible gaps; model-load and request events. No interpolation across process/runtime restarts.

**Benchmarks:** explicit synthetic test selection, run plan, context/output budgets, preview of resource impact, cancel, provenance, comparison and export.

**Alerts:** active/acknowledged/resolved state, thresholds, duration, reason, measurement source and safe suggested checks. No automatic corrective actions.

**Settings:** endpoints, capability report, sampling/retention, startup/service mode, themes, local permissions status, credential status (never value), version and diagnostics export.

### 11.5 Tray and compact widget

- Tray tooltip: collector state, RAM available, VRAM used and latest valid token rate.
- Menu: Open dashboard, Compact view, Pause **display**, Start/stop user collector, Settings, Exit UI.
- Service stop/start commands require authorised elevation; keep them separate from UI exit.
- Compact optional always-on-top widget shows RAM, VRAM, activity and generation rate; no focus stealing.
- Notifications originate in the logged-in UI, not the Windows Service. With no user session, alerts are saved and shown later.
- Default to local visual notifications; no Gmail, Telegram, webhooks or outbound alert connectors.

---

## 12. Sampling, persistence and reliability

### 12.1 Default sampling schedule

| Collector | Default interval | Notes |
|---|---:|---|
| Host RAM / CPU | 1 second | Native sampling, not WMI every tick |
| NVML GPU stats | 1 second | Independent supported counters |
| Selected process statistics | 2 seconds | Rediscover identities on change |
| Active-model slots | 1 second | Bounded; no model wake-up |
| Optional aggregate metrics | 2 seconds | Back off when disabled |
| Model discovery / allocations | 5–10 seconds | Preserve allocation timestamps |
| Runtime properties | On change / 60 seconds | Cache build/context settings |
| Hardware inventory | Startup / 15 minutes | Also refresh after detected hardware change |
| UI chart refresh | 1 second | Do not redraw on every individual property change |

Use `PeriodicTimer`, cancellation, bounded channels and one outstanding request per endpoint. A slow provider must not block the others. Define retry/backoff with jitter and a circuit breaker per provider. Unrecoverable native calls may require a separate helper process, not unbounded abandoned threads.

A UI pause stops rendering, not collection. Minimise charts when hidden. No loading entire history tables into memory.

### 12.2 Local data paths

Installed binaries: `%ProgramFiles%\LLM Monitor`  
Service data/configuration: `%ProgramData%\LLMMonitor`  
Per-user preferences and portable-mode data: `%LocalAppData%\LLMMonitor`

Keep the service, database and startup configuration on the OS volume by default, not on `M:` or a synchronised folder. If the model drive is locked, missing or slow to unlock after reboot, the collector still starts and reports unavailable inference.

Do not put a live SQLite database in OneDrive/Google Drive. Manual exports may be saved to an operator-selected location after a privacy preview.

### 12.3 Persistence design

SQLite tables should include:

- `schema_migrations`
- `host_sessions` and `hardware_snapshots`
- `endpoint_epochs` and `capabilities`
- `host_samples`, `gpu_samples`, `process_samples`
- `model_allocations`, `slot_samples`, `request_observations`
- `alerts`, `benchmark_runs`, `benchmark_results`

Use explicit columns for common metrics and bounded extension data only where necessary. Avoid a huge unconstrained EAV design for every 1Hz value. Index by entity and timestamp. Keep the UI out of the writable DB path; query through the collector.

Proposed retention: 1-second samples for 24 hours, 10-second aggregates for 7 days, 1-minute aggregates for 30 days, benchmarks retained until deleted. Default database budget 1 GiB; compact/purge predictably with reserved disk headroom. Report storage full without stopping live telemetry.

The collector is the single writer, batching transactions. Use WAL and bounded reader commands; do not share a `SqliteConnection` concurrently across threads. [S20]

Store UTC plus monotonic elapsed time for rate calculations. Display local dates in UK format. Counter gaps and clock jumps must not generate huge spikes.

### 12.4 Performance targets, to be measured

These are engineering budgets, not claims of current performance:

- Collector normally below 1% total-system CPU averaged over 60 seconds on the reference workstation.
- Collector target below 150 MiB resident memory at steady state; investigate sustained growth above 250 MiB.
- UI target below 300 MiB resident memory with typical graphs; charts must use bounded buffers/downsampling.
- No meaningful GPU compute load from monitoring; never allocate model-like GPU buffers.
- Compare five repeat runs with monitoring off/on; aim for under 2% median decode-throughput overhead or within measured noise, and publish actual results.
- UI remains responsive when endpoints hang, authentication fails or the database is unavailable.
- 24-hour soak test shows bounded memory/handles and no runaway retry loops.

---

## 13. Always-on Windows behaviour

### 13.1 Recommended installed service

Service name: `LLMMonitorCollector`  
Display name: `LLM Monitor Collector`

Implement one worker executable supporting service and foreground/user modes using .NET hosting. In installed mode, use automatic startup, optionally delayed automatic startup to reduce boot contention. It must be useful before any interactive login. [S15]

Prefer a **dedicated non-administrative service identity** such as a Windows virtual service account, with a service SID and only the necessary local permissions. Do not run as the owner's interactive account, store that user's password, or default to LocalSystem to avoid designing permissions. Capability-test any counter access; grant a narrow counter permission/group membership only if needed and approved.

The service monitors hardware before Hermes starts. It does not launch Hermes, log into Windows, mount cloud drives or start Qwen. An unavailable runtime is a normal state, not a service failure.

### 13.2 Startup, recovery and shutdown

- Start collector at Windows boot independently of UI login.
- Optional user-level startup launches UI minimised to tray after sign-in.
- Configurable recovery: restart failed collector after 15, 60 and 300 seconds, with a sensible failure reset period. No endless rapid crash loop.
- Ensure fatal failures produce the correct service failure outcome, while normal shutdowns do not trigger recovery.
- Flush bounded pending data at shutdown, with a strict timeout.
- A sleep/reboot gap becomes a gap in history, not fabricated samples.
- On resume, reinitialise affected GPU/counter handles, refresh endpoints and reset rate baselines.
- All service operations are idempotent; upgrading must preserve data, secrets, ACLs and startup preferences.

### 13.3 User startup alternative

Offer **Start at sign-in** using a documented user startup mechanism or scheduled task that does not require storing a password. The user collector runs without an open dashboard but cannot survive logout. Make that limitation explicit.

Do not confuse an RDP disconnect with Windows sign-out. Multi-session testing must ensure that a second login does not start duplicate collectors. A second UI should attach to the same installed service.

### 13.4 Installation script requirements

Create `Install-LLMMonitor.ps1`, `Uninstall-LLMMonitor.ps1`, `Update-LLMMonitor.ps1` and `Register-UserStartup.ps1` with documented parameters, `-WhatIf` where practical, signature-ready packaging and clear logging.

The installer must:

1. Check Windows architecture, permissions, binary integrity and destination.
2. Show the service identity, file paths and proposed ACL changes before applying them.
3. Copy binaries to a non-user-writable installation directory and create protected data folders.
4. Provision collector-only credential storage without echoing secrets.
5. Register automatic startup and recovery; configure pipe access for named local users/groups.
6. Start the collector and perform a health check; show pending capabilities rather than failing on a stopped model.
7. Optionally register UI startup for the current user.
8. Provide rollback if installation fails, without deleting a pre-existing database or credentials.

No broad firewall exception, router change, Tailscale policy change, Windows auto-login or Defender exclusion is permitted. A later signed installer may wrap these operations; an unpackaged ZIP plus scripts is acceptable for early releases.

Uninstall stops and removes the service/startup entry. Preserve history by default and ask explicitly before deleting data or credentials.

---

## 14. IPC, credentials and privacy

### 14.1 Local IPC

Use a versioned local named pipe, e.g. `LLMMonitor.Telemetry.v1`, with an explicit ACL for the service, administrators and approved local viewers. Do not grant `Everyone` or generic authenticated users access. Reject remote pipe clients and use a local-only implementation; do not rely on the pipe name alone as protection.

The named-pipe security API supports explicit ACLs. `CurrentUserOnly` is not a substitute when the service and UI run as different identities; it can override the supplied security configuration. [S21]

Support bounded, length-prefixed messages with a maximum size and schema version. Authenticate the caller using Windows identity and enforce permissions server-side. Do not deserialize arbitrary CLR types or allow a client to supply arbitrary filesystem paths or URLs for privileged operations.

Base IPC methods: `GetCapabilities`, `GetSnapshot`, `SubscribeSnapshots`, `QueryHistory`, `GetAlerts`, `AcknowledgeAlert`, `GetCollectorHealth`. Viewer actions are read-oriented; acknowledgement affects only monitor metadata. Machine-level settings use a separately authorised control path.

### 14.2 Secrets

- Do not put keys in Git, command-line arguments, environment dumps, UI text, telemetry, diagnostic ZIPs or SQLite.
- Per-user mode may use user-bound Windows credential storage/DPAPI.
- Service mode requires separately provisioned service-accessible storage. A protected file or credential mechanism with explicit service/SYSTEM/administrator ACLs is acceptable after validation.
- DPAPI machine scope is **not** a standalone access boundary: any process able to obtain the blob on that machine may be able to decrypt it. File ACLs and process permissions remain essential. [S24]
- Prefer the service to own and read its protected credential copy rather than granting it access across the entire Hermes home directory.
- Explain key duplication and rotation. Detect `401`, suspend noisy retries and prompt the operator to re-provision; never disable authentication.
- Normal viewers must not be able to retrieve the key through IPC.

Use installer/elevated provisioning for secrets and machine configuration. If a dedicated read-only inference credential becomes available, prefer it. Until then, the application must constrain its own use of the broader key.

### 14.3 Content minimisation

Store only allowlisted numerical and technical metadata. Never persist prompts, completions, chain-of-thought text, emails, documents, patient information, raw slot debug dumps or model conversation histories.

This does not mean the monitor is technically incapable of receiving sensitive fields: some API responses may include them. Parsers must discard these fields immediately and no HTTP body logging is allowed. Disable unattended crash-dump collection by default because process memory can contain credentials or transient payloads.

Default exports replace machine names with aliases, remove local paths and exclude arbitrary labels. Let the operator preview export content. CSV output must neutralise spreadsheet-formula injection in strings beginning with `=`, `+`, `-` or `@`.

Diagnostics ZIP allowlist: app/build versions, capability states, sanitised settings with credential references removed, numerical sample summaries and safe event codes. No registry dumps, raw command lines, complete Hermes configuration or inference logs.

### 14.4 Optional remote viewing

Not required for v1: existing Remote Desktop can show the local WPF application. A future remote client may access a separate read-only collector API over an approved Tailscale connection, with explicit authentication and a dedicated port. No public listener, no automatic firewall changes and no reuse of the inference server's broad API key as the viewer credential.

Remote LLM API access by itself does not supply remote host RAM/GPU counters; a collector must run on that host. Do not label local-client hardware readings as server telemetry.

---

## 15. Alerts and explanatory diagnostics

Proposed defaults are configurable product choices, not universal hardware safety limits.

| Alert | Starting rule | Behaviour |
|---|---|---|
| RAM pressure | Available physical RAM below 10% for 30s | Show RAM and commit trend; do not declare paging without evidence |
| Commit pressure | Above 90% of commit limit for 30s | Explain separately from RAM capacity |
| GPU memory pressure | Dedicated used memory above 95% for 30s | Show current memory accounting; no automatic unload |
| GPU temperature | User/vendor-appropriate threshold; initial example 85°C | Clearly configurable, not a claim of a card's thermal maximum |
| Runtime unavailable | Repeated connection failure for 30s | Differentiate stopped, loading and authentication failure |
| Slot/context pressure | Reported active-context ratio above chosen threshold | Only when numerator/denominator semantics match |
| Queue growth | Sustained deferred requests where exposed | Correlate, do not assume a specific cause |
| Stale telemetry | More than three expected sample intervals | Mark stale and preserve last observation time |
| Storage issue | DB unavailable or quota/disk headroom reached | Continue live collection with bounded buffering |
| Slow generation | Comparable baseline exceeded for sustained time | Needs matched model/context/workload, not a universal tok/s target |

Use hysteresis, debounce, cooldown and clear/resolved events. Idle/model unload should not become an outage alarm. No self-healing changes to external systems.

### Compression diagnostics: explicit evidence only

Add an optional content-free event schema:

```text
ContextEstimated { requestTag, estimatedTokens, configuredLimit, timestamp }
CompressionStarted { requestTag, timestamp }
CompressionCompleted { requestTag, tokensBefore, tokensAfter, durationMs }
CompressionFailed { requestTag, safeErrorCode, timestamp }
InferenceRejected { requestTag, safeErrorCode, reportedInputTokens, reportedLimit }
```

Integration requires supported Hermes telemetry or a reviewed adapter, not scraping private conversations. The presence of `compression.enabled` is a configuration observation, not proof it ran. Falling token counts alone are not evidence of compression. Absence of events is `Not instrumented`.

---

## 16. Repeatable LLM benchmarking

### 16.1 Purpose

Measure the owner's real trade-offs before/after a RAM upgrade and, later, between AM4/DDR4 and AM5/DDR5. Do not import unverified internet token-speed claims into the app. Results are only comparable when the workload and settings are recorded.

The passive collector stays read-only. A **separate benchmark executable/workflow** can issue inference requests only after a user previews and confirms the test. It is not started by the service at boot and is never scheduled silently.

### 16.2 Test plan

Start with a short synthetic baseline. Add longer contexts only after stability is demonstrated:

- Warm-up then at least three, preferably five, measured repetitions.
- Prompt sizes approximately 1K, 8K and 32K tokens initially; optional 64K/128K if the reported context and memory budget permit.
- Fixed output targets such as 128 or 256 tokens; record actual token count and stop reason if EOS occurs earlier.
- Concurrency 1 first, then explicit tests at 2 and 4 only when supported.
- Deterministic synthetic corpus and versioned seed; no real clinical or administrative records.
- Separate prompt-prefill, warm-cache/reused-prompt and decode-heavy tests.
- “Cold” model/cache tests must be operator-controlled; never unload a working Hermes model without separate explicit approval.

Validate prompt size using a supported tokenizer or known fixture. Record chat-template overhead, requested response budget and server limits. Do not assume characters/4 is an exact tokenizer. Do not attempt an over-limit test on the production runtime unless deliberately isolated.

### 16.3 Record with every result

Hardware snapshot, actual memory configuration, OS/driver version, backend/build, model ID and file identity where available, quantisation, context, cache types, attention/offload settings, concurrency, request parameters, corpus hash, cache state, inference timing source and collector version.

Measure wall-clock TTFT, prefill rate, generation rate, end-to-end latency, actual prompt/generated tokens, peak/average host and GPU memory, power samples and errors. Distinguish HTTP/SSE chunk arrival from an actual first output token; status events or empty chunks are not tokens.

Exclude incomplete/cancelled runs from headline medians while retaining them as failed observations. Report median and spread, not a single best sample.

### 16.4 Energy

Integrate sampled GPU board power using elapsed time:

```text
GPU energy in joules ≈ sum(average power over each interval × interval seconds)
GPU energy per 1,000 generated tokens = joules × 1,000 / actual generated tokens
```

Label it **GPU board energy**, not total PC electricity or exclusive LLM energy. Concurrent graphics/inference contaminates attribution. Missing power samples, zero output and large gaps produce unavailable energy results. Optional idle-baseline subtraction is an explicitly labelled estimate.

### 16.5 Safeguards

Check available telemetry and ask the user to pause unrelated jobs. Refuse or request confirmation when the server is busy. Respect memory/temperature abort thresholds, timeout and cancellation. A cancelled client does not guarantee all backend work stopped; verify completion where possible and report uncertainty.

Never rewrite runtime settings to match a comparison silently. Save **configuration snapshots**, not credentials or production request payloads.

---

## 17. Example configuration

This is an application design schema, not an existing Hermes setting file. Validate against a JSON schema in the repository. The references below contain no secret value.

```json
{
  "schemaVersion": 1,
  "mode": "Service",
  "sampling": {
    "hardwareMilliseconds": 1000,
    "processMilliseconds": 2000,
    "slotsMilliseconds": 1000,
    "modelsMilliseconds": 10000,
    "requestTimeoutMilliseconds": 2000,
    "staleAfterIntervals": 3
  },
  "storage": {
    "directory": "%ProgramData%\\LLMMonitor\\Data",
    "rawHours": 24,
    "tenSecondDays": 7,
    "minuteDays": 30,
    "maximumDatabaseBytes": 1073741824
  },
  "endpoints": [
    {
      "id": "17ac3b93-76f1-4d51-a6e8-6e31dc83ef51",
      "alias": "MiniMe local runtime",
      "baseUri": "http://127.0.0.1:18434",
      "credentialReference": "protected:llamacpp-main",
      "preferredModelId": "Qwen4-35B-A3B-UD-IQ4_XS",
      "allowModelAutoload": false,
      "allowConfigurationChanges": false
    }
  ],
  "privacy": {
    "capturePromptText": false,
    "captureCompletionText": false,
    "captureRawHttpBodies": false,
    "externalTelemetry": false
  },
  "benchmarks": {
    "enabled": false,
    "requireInteractiveConfirmation": true,
    "syntheticDataOnly": true
  }
}
```

The application must deliberately expand approved environment variables and validate resolved paths. Unknown configuration keys should warn, not silently disable safeguards. Machine-level configuration is administrator-controlled. Theme/window preferences belong in a separate per-user file.

---

## 18. Practical build and packaging plan

### 18.1 Prerequisites

A Windows development computer, supported .NET 10 SDK, Rider with WPF support, Git and access to approved NuGet packages. No CUDA Toolkit is required merely to call the installed NVIDIA management library. Profiler integrations have separate optional prerequisites.

Use the actual installed SDK version when creating `global.json`; do not confuse a runtime patch version with an SDK version. Record the selected packages/SDK in the handover and pin compatible stable releases. Recheck support and licences at implementation time. [S17]

### 18.2 Initial CLI scaffold

These are development commands for the repository from Section 6, **not an instruction to alter the live MiniMe system immediately**. Create `C:\Dev\LLMMonitor` first, place this specification in `docs`, then work from that root. Do not create a second nested `LLMMonitor` folder. Inspect an existing repository before scaffolding; do not overwrite an existing solution or project. Run commands individually, check their output, and stop if one fails.

```powershell
Set-Location -LiteralPath "C:\Dev\LLMMonitor"
dotnet --list-sdks
dotnet new sln -n LLMMonitor
dotnet new wpf -n LLMMonitor.App -o src/LLMMonitor.App -f net10.0
dotnet new worker -n LLMMonitor.Collector -o src/LLMMonitor.Collector -f net10.0
dotnet new classlib -n LLMMonitor.Core -o src/LLMMonitor.Core -f net10.0
dotnet new classlib -n LLMMonitor.Contracts -o src/LLMMonitor.Contracts -f net10.0
dotnet new classlib -n LLMMonitor.Simulator -o src/LLMMonitor.Simulator -f net10.0
dotnet new xunit -n LLMMonitor.Core.Tests -o tests/LLMMonitor.Core.Tests -f net10.0
dotnet sln add src/LLMMonitor.App/LLMMonitor.App.csproj
dotnet sln add src/LLMMonitor.Collector/LLMMonitor.Collector.csproj
dotnet sln add src/LLMMonitor.Core/LLMMonitor.Core.csproj
dotnet sln add src/LLMMonitor.Contracts/LLMMonitor.Contracts.csproj
dotnet sln add src/LLMMonitor.Simulator/LLMMonitor.Simulator.csproj
dotnet sln add tests/LLMMonitor.Core.Tests/LLMMonitor.Core.Tests.csproj
dotnet add src/LLMMonitor.Core/LLMMonitor.Core.csproj reference src/LLMMonitor.Contracts/LLMMonitor.Contracts.csproj
dotnet add src/LLMMonitor.Simulator/LLMMonitor.Simulator.csproj reference src/LLMMonitor.Core/LLMMonitor.Core.csproj src/LLMMonitor.Contracts/LLMMonitor.Contracts.csproj
dotnet add src/LLMMonitor.App/LLMMonitor.App.csproj reference src/LLMMonitor.Core/LLMMonitor.Core.csproj src/LLMMonitor.Contracts/LLMMonitor.Contracts.csproj src/LLMMonitor.Simulator/LLMMonitor.Simulator.csproj
dotnet add src/LLMMonitor.Collector/LLMMonitor.Collector.csproj reference src/LLMMonitor.Core/LLMMonitor.Core.csproj src/LLMMonitor.Contracts/LLMMonitor.Contracts.csproj
dotnet add tests/LLMMonitor.Core.Tests/LLMMonitor.Core.Tests.csproj reference src/LLMMonitor.Core/LLMMonitor.Core.csproj
dotnet build
dotnet test
```

.NET SDK/template versions can differ. Check `dotnet new <template> --help` if a framework argument is rejected; do not switch the UI technology. Modern SDKs may create `.slnx`; Rider and the build scripts must agree on the chosen solution format.

Set Windows-specific provider/host targets to `net10.0-windows`; pure contracts/calculations can remain `net10.0`. Add project references deliberately. Install and pin only the packages needed for the current milestone.

### 18.3 WPF project properties

Example project properties; package references belong in the selected dependency-management arrangement:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <UseWindowsForms>true</UseWindowsForms>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <PlatformTarget>x64</PlatformTarget>
    <PublishTrimmed>false</PublishTrimmed>
    <AssemblyName>LLMMonitor.App</AssemblyName>
  </PropertyGroup>
</Project>
```

`UseWindowsForms` is only for a tray implementation if used; qualify ambiguous WPF/WinForms types. Do not enable Native AOT or trimming for the WPF application without a separate compatibility investigation.

### 18.4 Publishing

First produce reliable **self-contained folder deployments** for UI and collector. This is easier to diagnose than insisting every dependency fit in one physical file. The user still launches a normal Windows `.exe`.

```powershell
dotnet publish src/LLMMonitor.App/LLMMonitor.App.csproj -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -o artifacts/app
dotnet publish src/LLMMonitor.Collector/LLMMonitor.Collector.csproj -c Release -r win-x64 --self-contained true -p:PublishTrimmed=false -o artifacts/collector
```

An optional single-file UI distribution can then be tested:

```powershell
dotnet publish src/LLMMonitor.App/LLMMonitor.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false -o artifacts/app-singlefile
```

Single-file packaging can extract native dependencies at runtime; it does not remove the need for configuration, history and a distinct collector process. The application must work on a clean target without the SDK. A self-contained runtime needs republishing to receive runtime fixes. [S22]

Prefer predictable, admin-protected folder deployment for the service initially. Sign released binaries/installers when a signing identity is available; never claim an unsigned build is signed. Publish checksums, licence notices and a dependency inventory.

---

## 19. Milestones and deliverables

### Milestone 0 — discovery spike

Verify available SDK/tooling and inspect safe, authenticated numerical responses from the actual runtime with operator approval. Record supported schema, whether `/models` allocation reporting exists, whether metrics are enabled, and no-wake behaviour. Do not modify Hermes or infer missing fields.

**Deliver:** architecture decision notes, sanitised fixture set, source/units map and implementation plan. Establish or reuse the local Git repository under Section 6.8; commit reviewed instructions/specification and record the verified remote or any pending authentication.

### Milestone 1 — WPF shell and simulator

Implement navigation, themes, metric quality/status, chart cards, slot/process tables and deterministic demo scenarios. Add snapshot contracts, calculation tests, tray prototype and a clear DEMO indicator.

**Deliver:** runnable desktop app with both themes and no network/driver requirement. Commit the initial code, tests and handover; push and verify the intended private remote where authentication is available. Clearly mark any unavailable execution tests or pending push. Then stop for Raza to open/link the same local repository in Rider and connect Codex there. This initial handover does not mean the full service/telemetry application is complete.

### Milestone 2 — real read-only telemetry

Implement Windows RAM/commit/process sampling, NVML with graceful fallback, authenticated router discovery/slots and optional metrics/allocation adapters. Display provenance and unknowns correctly. Test against the observed build and older/different synthetic schemas.

**Deliver:** useful live monitor running in user mode, no service installation yet.

### Milestone 3 — background service and local IPC

Implement service identity, ACL-protected IPC, credential provisioning, user-startup alternative, startup/recovery scripts and a reboot/login/logout validation checklist. Ensure UI lifetime is independent.

**Deliver:** always-on collector on the test workstation, with explicit installation approval.

### Milestone 4 — history, alerts and exports

Add bounded SQLite storage, aggregation/retention, alert lifecycle, history charts, numerical exports and sanitised diagnostics. Implement disk-full and API-offline resilience.

**Deliver:** 24-hour soak report and privacy/export tests.

### Milestone 5 — synthetic benchmarking

Add separate explicit benchmark workflow, timings, token accounting, memory/power integration and before/after comparison. No automatic background benchmark schedule.

**Deliver:** repeatable baseline run, methodology, cancellation and safety tests.

### Milestone 6 — advanced capabilities

Windows GPU per-process refinement, optional profiler-import bandwidth, GGUF metadata inspector, reviewed Hermes compression events and optional private remote viewing. Each feature can remain unavailable without breaking the base product.

**Deliver:** capability documentation, packaging and release readiness review.

After each milestone, record commands run, actual test results, known limitations and the next action. Do not claim later milestones are complete because their menu items exist.

---

## 20. Test plan and acceptance criteria

### 20.1 Data correctness

- `null`, missing fields and unsupported NVIDIA values render unavailable, not zero.
- MiB/GiB and MB/GB conversion tests; token counts preserve integer values.
- PID reuse, runtime restart, task changes and counter resets do not create false rate spikes.
- Real zero remains distinguishable from offline/stale.
- Process working sets are not added to claim authoritative system usage.
- Shared GPU bytes are not added again to total host RAM use.
- Runtime model allocations are not mislabelled as physical residency.
- Minimum/maximum model-fit estimates cannot appear as current effective allocation.
- Example prompt counts 106,812 + 39,984 do not produce a claimed shared-cache utilisation of 99.55%.
- Four 147,456-token slot limits are not labelled 589,824 tokens of independently reserved cache.
- Bandwidth activity percentages never become measured GB/s through multiplication.

### 20.2 Runtime compatibility

- Router with authentication; direct single-model server; changed worker PIDs/ports.
- API key absent/incorrect/rotated without credential leakage.
- Metrics disabled, allocations absent, slots unavailable, model unloaded/loading/failed.
- Slot `next_token` object and array fixtures, unknown fields, malformed JSON, oversized responses and timeouts.
- Model unload remains possible while the monitor runs; monitoring does not autoload it.
- Polling misses a short request: UI reports incomplete observation, not fabricated complete history.
- Remote server selection never displays the client computer's hardware as server metrics.

### 20.3 Service and desktop lifetime

- Collector starts after reboot before login with no automatic Windows sign-in.
- UI closed, RDP disconnected, user signed out: installed collector continues recording.
- Hermes not running: hardware continues and runtime is marked unavailable.
- BitLocker data volume unavailable: collector on C: remains healthy.
- Resume from sleep and driver reset do not require restarting the UI.
- One service collector with multiple authorised UI sessions, no duplicate writers.
- Simulated fatal collector exit triggers configured recovery; ordinary shutdown does not.
- Portable/user mode clearly stops at logout and does not install machine-wide settings.

### 20.4 Security and privacy

- Canary strings placed in synthetic `prompt`, `content`, `generation_prompt`, headers and error bodies never appear in DB, logs, UI, exports or fixtures.
- A non-authorised local user cannot read the pipe, secrets or protected database.
- A normal viewer cannot change endpoints, retrieve keys or invoke arbitrary service commands.
- No external network calls except explicitly configured endpoints; no update check without consent.
- No model-management or inference POST from passive mode.
- No raw command-line collection by default. If explicit argument inspection is added, match complete option tokens and discard secret-bearing arguments before storage; do not use the earlier loose `-c` regex that matched unrelated flags.
- Diagnostic export passes a secret/content scan and preview.

### 20.5 UI and performance

- All screens work in Light, Dark, Follow Windows and Windows high-contrast settings.
- Keyboard navigation, accessible labels and 100/150/200% DPI pass.
- No clipping at supported minimum window size or after RDP resize.
- Chart redraw is bounded and does not run while a hidden view is unnecessary.
- Live and simulated modes cannot be confused.
- Stale data and missing samples have visible gaps/labels.
- Overhead budgets and 24-hour soak results are measured, not asserted.

### 20.6 Benchmark acceptance

- Known synthetic token budget, actual output count and stop reason retained.
- Warm/cold cache distinction explicit; at least three measured repetitions for comparisons.
- Cancelling does not kill unrelated inference jobs.
- No real documents or clinical data are used.
- Energy is labelled GPU board estimate, with sample coverage and no claim of whole-PC attribution.
- A comparison with different model/quantisation/context/concurrency warns that it is not like-for-like.

### 20.7 Local repository and Rider handover acceptance

- The source, canonical specification, instructions and initial handover are present in the same local repository.
- Git owner, branch, remote visibility and push state are verified or explicitly marked pending. No force-push or history replacement occurred.
- Committed files exclude secrets, patient information, model weights and runtime data.
- Implemented versus simulated versus scaffold-only features and tests not run are clearly distinguished.
- The owner can open the existing solution in Rider without regenerating it; the receiving assistant has enough repository context to resume without earlier chat history.
- No claim of a completed build, remote push, installed service or tested GPU is made without evidence.

**Version 1 is acceptable when the WPF app, independent collector, boot persistence, base hardware/slot monitoring, honest unavailable states, numerical history and privacy tests work. Advanced bandwidth and tensor-residency features are conditional, not release-blocking promises. The initial local boilerplate and Rider handover precede full version 1 acceptance.**

---

## 21. Decisions already made and questions deferred

Do not ask the owner to repeat decisions already present here:

- Name: **LLM Monitor**.
- Platform: native **Windows WPF**, C#.
- IDE preference: **Rider**, with ordinary .NET CLI buildability.
- Handover: initial Codex boilerplate/specifications and reviewed Git push where available; **Raza handles opening/linking the same local repository in Rider and connecting Codex**. Do not create a second project. Remote authentication must not prevent local handover.
- Themes: existing navy/teal/mint direction, light and dark, plus follow-Windows.
- Availability: independent boot-start collector plus optional login-start UI/tray.
- Runtime ownership: Hermes remains in control; monitor is passive by default.
- Privacy: technical numerical metadata only, no patient content or cloud analytics.
- Benchmarking: synthetic, separate, explicit opt-in.

Only ask when an actual implementation choice needs consent: live credential provisioning, installation/ACL changes, profiler drivers, external network exposure, runtime configuration changes or starting a benchmark on a busy machine. Ordinary design choices can follow this brief and be recorded in decisions.

---

## 22. Ready-to-paste starting instruction for Rider / coding assistant

### 22.1 Initial boilerplate session

```text
Work in the repository root C:\Dev\LLMMonitor.
Read docs/LLM_Monitor_Technical_Specification.md.
Build the Windows application described there. The product is LLM Monitor.
Do not assume access to my previous ChatGPT conversations.

Follow Section 6 for the file structure and component dependencies.
Inspect existing files before changing anything. Create or preserve a
repository-root AGENTS.md for development instructions and a root
PROJECT_STATUS.md for verified progress. Do not reuse MiniMe's practice
instructions, credentials or patient-data workspace.

Use C#, .NET 10 LTS and WPF, with a separate background collector that can
run as a Windows Service from boot. Add an optional per-user startup mode.
The WPF app must have light/dark/follow-system themes, a notification-area
icon, resource dashboards, per-process/per-model/per-slot views and honest
capability indicators.

Start with Milestone 0 and Milestone 1. Implement a useful vertical slice,
not placeholder screens for every future feature. Use simulated fixtures
first, then read-only native Windows telemetry and authenticated llama.cpp
monitoring after the endpoint is explicitly configured.

Do not change my working Hermes runtime, install a service, change ACLs,
read credentials automatically or run benchmarks without asking first.
Do not load sleeping models. Never store prompts, responses or API keys.
Unknown measurements must remain unavailable rather than being estimated
silently. Keep theoretical bandwidth separate from actual measurements.

Read the whole brief, maintain PROJECT_STATUS.md, scaffold the solution incrementally,
choose and pin supported dependencies, implement tests, and report the
commands actually executed. If Windows or GPU access is unavailable in
your environment, use the simulator and clearly mark live tests pending.

After each milestone, update the handover so a fresh chat can continue.

Establish Git and the initial private remote/push under Section 6.8.
I authorise this dedicated repository and reviewed initial push. Verify
the intended account and destination; preserve existing history. Do not
force-push, publish a release or upload credentials or practice data.
If remote authentication is unavailable, deliver the local boilerplate
and record the push as pending rather than blocking the handover.

After Milestones 0–1, update README.md, PROJECT_STATUS.md and
docs/rider-handover.md with what actually exists, which tests ran,
what remains unimplemented, the Git status and the next task. Commit
and push reviewed files where possible; verify before claiming success.

I will personally open/link the existing local repository in Rider and
connect Codex there. Do not configure Rider for me, create a second
solution, or require a new clone of the checkout I already have.
Stop at this handover point so I can continue development in Rider.
```

### 22.2 Resume in the existing Rider checkout

```text
I have opened/linked the existing local LLM Monitor repository in
Rider and connected Codex. Continue this project; do not recreate it.

Read AGENTS.md, PROJECT_STATUS.md, README.md, docs/rider-handover.md
and docs/LLM_Monitor_Technical_Specification.md. Inspect actual source
files, the solution and Git status. Preserve uncommitted changes.

The prior session was intended to create the boilerplate and initial
simulated dashboard. Establish what was really completed and tested.
Do not treat planned providers, services or UI screens as implemented.

Run the documented build/tests that this environment supports, report
any missing prerequisites and resume the next unfinished milestone.
Do not regenerate the solution, reinitialise Git or clone over it.
Do not change Hermes or access patient data or credentials.

Keep the handover current. Use the verified existing remote for
reviewed commits/pushes; report a missing remote as pending rather than
inventing one. The specification's approval boundaries still apply.
```

---

## 23. Source register and maintenance notes

Checked 30 December 2026. These are primary project/vendor references. The product architecture, thresholds, screen layouts, retention limits and implementation sequence above are **proposed engineering requirements**, not statements that vendors provide or guarantee them. Recheck current documentation when implementation begins. User-provided hardware/runtime snapshots are identified separately in Section 2.

- **[S01] InferenceInquire — project repository:** https://github.com/nisesen/inferenceinquire
- **[S02] llama.cpp Monitor Dashboard — project repository:** https://github.com/abhiFSD/llama.cpp-Monitor-Dashboard
- **[S03] llmtop — project repository:** https://github.com/juliantsu/llmtop
- **[S04] Llama Monitor — project repository:** https://github.com/arte-fact/llama-monitor
- **[S05] NVIDIA Nsight Systems — user guide:** https://docs.nvidia.com/nsight-systems/UserGuide/
- **[S06] AMD uProf — user-guide introduction:** https://docs.amd.com/r/en-US/57368-uProf-user-guide/Introduction
- **[S07] llama.cpp server README, observed build commit:** https://raw.githubusercontent.com/ggml-org/llama.cpp/74e7f4465/tools/server/README.md
- **[S08] llama.cpp implementation, observed build:** https://raw.githubusercontent.com/ggml-org/llama.cpp/74e7f4465/tools/server/server-context.cpp and https://raw.githubusercontent.com/ggml-org/llama.cpp/74e7f4465/tools/server/server-models.cpp
- **[S09] NVIDIA NVML utilisation semantics:** https://docs.nvidia.com/deploy/nvml-api/620/api/structnvmlUtilization__t.html
- **[S10] NVIDIA NVML per-process memory and WDDM limitation:** https://docs.nvidia.com/deploy/nvml-api/latest/api/structnvmlProcessInfo__t.html
- **[S11] NVIDIA NVML device queries, including PCIe throughput:** https://docs.nvidia.com/deploy/nvml-api/latest/api/group__nvmlDeviceQueries.html
- **[S12] Microsoft GPU memory/accounting background:** https://devblogs.microsoft.com/directx/gpus-in-the-task-manager/
- **[S13] Microsoft memory performance information:** https://learn.microsoft.com/windows/win32/memory/memory-performance-information
- **[S14] Microsoft Win32_PhysicalMemory:** https://learn.microsoft.com/en-us/windows/win32/cimwin32prov/win32-physicalmemory
- **[S15] Microsoft .NET Windows Service implementation:** https://learn.microsoft.com/en-us/dotnet/core/extensions/windows-service
- **[S16] Microsoft interactive-service guidance:** https://learn.microsoft.com/en-us/windows/win32/services/interactive-services
- **[S17] Microsoft .NET support policy:** https://dotnet.microsoft.com/en-us/platform/support/policy
- **[S18] Microsoft MVVM Toolkit:** https://learn.microsoft.com/en-us/windows/communitytoolkit/mvvm/introduction/
- **[S19] ScottPlot WPF integration:** https://scottplot.net/quickstart/wpf/
- **[S20] Microsoft.Data.Sqlite concurrency and errors:** https://learn.microsoft.com/en-us/dotnet/standard/data/sqlite/database-errors
- **[S21] Microsoft named-pipe ACL creation:** https://learn.microsoft.com/en-us/dotnet/api/system.io.pipes.namedpipeserverstreamacl.create
- **[S22] Microsoft .NET single-file deployment:** https://learn.microsoft.com/en-us/dotnet/core/deploying/single-file/overview
- **[S23] JetBrains Rider desktop application tooling:** https://www.jetbrains.com/help/rider/Get_started_with_net_desktop_apps.html
- **[S24] Microsoft DPAPI scope limitations:** https://learn.microsoft.com/en-us/dotnet/api/system.security.cryptography.dataprotectionscope

### Versioning this specification

| Version | Date | Change |
|---|---|---|
| 1.0 | 30 December 2026 | Initial detailed product specification and implementation handover. |
| 1.1 | 30 December 2026 | Expanded Section 6 with the Codex/Rider source root, canonical specification path, detailed component/file tree, dependencies, light/dark theme locations, service/runtime directories, development AGENTS.md template, source-control exclusions and phased scaffolding. Updated the starter commands and handover prompt to match. No application or service has been built or installed by this document update. |
| 1.2 | 30 December 2026 | Git creation, private remote, initial reviewed push and Rider handover workflow requested; incorporated and clarified in 1.3. |
| 1.3 | 30 December 2026 | Clarified that Raza personally opens/links the same local repository in Rider and connects Codex there. Added initial boilerplate status requirements, docs/rider-handover.md, non-blocking remote setup, safe Git/push verification and initial/resume prompts. This specification update creates no application, repository or push. |

Record substantial requirement changes in a changelog. Do not retroactively label conditional metrics as supported until demonstrated on a recorded hardware/runtime combination. Future releases should carry a capability table and known limitations alongside the installer.

**End of specification.**
