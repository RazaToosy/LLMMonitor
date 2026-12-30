# Reading the simulator

All series, identities and model metadata belong to one fictional workstation. Scenario fixtures live in `src/LLMMonitor.Simulator`. They use a repeatable UTC clock with one simulated second per tick. Busy shows two active slots. Idle shows a loaded model without tasks. Low memory reduces available RAM. GPU unavailable and Stale GPU exercise missing data and gaps.

| Scope and source | Value and unit | Interpretation |
| --- | --- | --- |
| Host | Physical bytes, commit bytes, CPU % | Physical use is total minus available. Commit has a separate limit. No per-DIMM attribution. |
| Adapter | Dedicated bytes, execution %, controller activity %, °C and W | Missing counters have no numerical fallback. Activity cannot measure bandwidth. |
| Memory links | Decimal GB/s | Host theoretical peak uses the fixture's MT/s × aggregate bits ÷ 8,000. Host and GPU DRAM byte counters are unsupported. |
| Process | Working set, private commit, dedicated and shared bytes, CPU % | PID and start time form the identity. Shared mappings may overlap. Never sum these rows to derive host or GPU use. |
| Model | Effective allocated bytes per backend | Weights, context/state and compute are allocations. Residency, global cache occupancy and fitting estimates are separate concepts. |
| Slot | Prompt, processed, cached, generated and limit in tokens | Request identity includes endpoint, epoch, model, slot and task. No global cache or caller inference from these counts. |
| Endpoint | Prefill and decode in tok/s | One-second counter changes. Task changes or resets break a rate series. No inference timing or end-to-end latency claim. |

1 GiB = 1,073,741,824 bytes. 1 MiB = 1,048,576 bytes. 1 GB/s = 1,000,000,000 bytes per second. Available zero is real within the fixture. A dash indicates a missing value with a reason. Stale samples retain their original age and leave gaps in charts.
