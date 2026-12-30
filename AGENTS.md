# LLM Monitor development

Use UK English. Continue this checkout and `LLMMonitor.slnx`. Read `PROJECT_STATUS.md`, `README.md`, `docs/rider-handover.md` and the canonical `docs/LLM_Monitor_Technical_Specification.md` first. Inspect Git status and preserve local edits. Raza manages Rider and Codex.

Use C# and WPF for Windows x64. Respect Section 6 and the decisions in `docs/decisions`. Keep the desktop separate from hardware, credentials, writable storage and the independent collector. Preserve integer byte/token counters and provenance. Never replace unavailable metrics with zero or estimates. Label every demo surface.

Use only synthetic fixtures by default. No practice folders, prompts, response bodies, API keys or live discovery. Obtain explicit approval and endpoint configuration before runtime access. Leave Hermes, models, services, startup, permissions and security settings alone. No benchmarks or sleeping-model wake-ups.

Verified from the repository root with SDK 10.0.401 on Windows.

```powershell
dotnet restore LLMMonitor.slnx --locked-mode
dotnet build LLMMonitor.slnx --no-restore
dotnet test LLMMonitor.slnx --no-build
dotnet run --project src/LLMMonitor.App --no-build
```

Pin dependencies centrally and commit reviewed lock files. Record decisions, tests, pending checks and the next task at each milestone. The owner made the existing GitHub repository public after the initial private handover. Inspect the staged paths and diff before committing. Exclude secrets, private data, weights, build output, logs and local configuration. Preserve origin and history. No force-push, release or collaborators without explicit approval.
