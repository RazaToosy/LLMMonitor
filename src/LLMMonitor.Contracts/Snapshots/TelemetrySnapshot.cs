using LLMMonitor.Contracts.Metrics;

namespace LLMMonitor.Contracts.Snapshots;

public sealed record ProcessIdentity(int Pid, DateTimeOffset StartedAtUtc);
public sealed record RequestIdentity(Guid EndpointId, string Epoch, string Model, int Slot, string TaskId);

public sealed record HostSnapshot(Metric<long> Total, Metric<long> Available, Metric<long> Commit,
    Metric<long> CommitLimit, Metric<double> Cpu, Metric<double> TheoreticalPeak, Metric<double> DramRate);

public sealed record GpuSnapshot(string DeviceId, string Name, Metric<long> Used, Metric<long> Total,
    Metric<double> Activity, Metric<double> ControllerActivity, Metric<double> Temperature,
    Metric<double> Power, Metric<double> DramRate);

public sealed record ProcessSnapshot(ProcessIdentity Identity, string Name, string Role, int? ParentPid,
    Metric<long> WorkingSet, Metric<long> PrivateCommit, Metric<double> Cpu,
    Metric<long> Dedicated, Metric<long> Shared);

public sealed record Allocation(string Backend, Metric<long> Weights, Metric<long> ContextState,
    Metric<long> Compute);

public sealed record ModelSnapshot(Guid EndpointId, string Alias, string Quantisation, string State,
    IReadOnlyList<Allocation> Allocations);

public enum SlotState { Idle, Prefill, Decoding }

public sealed record SlotSnapshot(int Slot, RequestIdentity? Request, SlotState State,
    Metric<long> Prompt, Metric<long> Processed, Metric<long> Cached, Metric<long> Generated,
    Metric<long> ContextLimit, Metric<double> DecodeRate);

public sealed record TelemetrySnapshot(DateTimeOffset TimestampUtc, HostSnapshot Host,
    IReadOnlyList<GpuSnapshot> Gpus, IReadOnlyList<ProcessSnapshot> Processes,
    ModelSnapshot Model, IReadOnlyList<SlotSnapshot> Slots,
    Metric<double> PrefillRate, Metric<double> GenerationRate);
