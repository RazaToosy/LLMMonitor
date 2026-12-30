using LLMMonitor.Contracts.Snapshots;

namespace LLMMonitor.Core.Abstractions;

public interface ISnapshotSource
{
    IAsyncEnumerable<TelemetrySnapshot> SubscribeAsync(CancellationToken cancellationToken);
}
