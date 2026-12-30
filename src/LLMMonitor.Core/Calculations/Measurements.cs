using LLMMonitor.Contracts.Metrics;
using LLMMonitor.Contracts.Snapshots;

namespace LLMMonitor.Core.Calculations;

public static class Measurements
{
    public const long MiB = 1L << 20;
    public const long GiB = 1L << 30;
    public static double InGiB(long bytes) => (double)bytes / GiB;
    public static double InMiB(long bytes) => (double)bytes / MiB;
    public static double? Percent(long? part, long? total) =>
        total > 0 && part >= 0 && part <= total ? part * 100d / total : null;

    public static Metric<long> PhysicalUsed(HostSnapshot host)
    {
        var total = host.Total;
        var free = host.Available;
        var origin = free.Origin with
        {
            Source = $"{free.Origin.Source} · total minus available",
            Kind = free.Origin.Kind == MeasurementKind.Simulated ? MeasurementKind.Simulated : MeasurementKind.Derived
        };
        if (total.Current is null || free.Current is null)
        {
            var missing = free.Current is null ? free : total;
            return new(null, Unit.Bytes, origin with { ObservedAtUtc = missing.Origin.ObservedAtUtc },
                missing.Availability, missing.Reason);
        }
        if (total.Unit != Unit.Bytes || free.Unit != Unit.Bytes || free.Value < 0 || free.Value > total.Value)
            return new(null, Unit.Bytes, origin, Availability.Error, "Invalid physical memory counters");
        return new(total.Current - free.Current, Unit.Bytes, origin);
    }

    // Decimal GB/s. A topology is required even for this theoretical figure.
    public static double? PeakGBps(int? megaTransfers, int? aggregateBits) =>
        megaTransfers > 0 && aggregateBits > 0 ? megaTransfers * (double?)aggregateBits / 8_000 : null;

    public static double? SampledRate(RequestIdentity? previous, long? before,
        RequestIdentity? current, long? after, TimeSpan elapsed)
    {
        if (current is null || previous != current || string.IsNullOrWhiteSpace(current.TaskId)
            || before is null or < 0 || after is null || after < before
            || elapsed <= TimeSpan.Zero || elapsed > TimeSpan.FromSeconds(3))
            return null;

        return (after.Value - before.Value) / elapsed.TotalSeconds;
    }
}
