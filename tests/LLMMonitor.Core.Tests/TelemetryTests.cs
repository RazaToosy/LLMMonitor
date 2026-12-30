using System.Text.Json;
using LLMMonitor.Contracts.Metrics;
using LLMMonitor.Contracts.Snapshots;
using LLMMonitor.Simulator.Scenarios;
using static LLMMonitor.Core.Calculations.Measurements;

namespace LLMMonitor.Core.Tests;

public class TelemetryTests
{
    private static readonly Origin Source = new("Test", MeasurementKind.Simulated, DateTimeOffset.UnixEpoch);
    private static readonly RequestIdentity TaskA = new(Guid.Empty, "A", "Model", 2, "Task1");

    [Fact]
    public void ZeroAndUnsupportedRemainDistinctThroughJson()
    {
        var zero = new Metric<long>(0, Unit.Bytes, Source);
        var none = new Metric<long>(null, Unit.Bytes, Source, Availability.PermissionDenied, "Access denied");
        var result = JsonSerializer.Deserialize<Metric<long>[]>(JsonSerializer.Serialize(new[] { zero, none }))!;
        Assert.Equal(0L, result[0].Current);
        Assert.Null(result[1].Value);
        Assert.Equal(none, result[1]);
    }

    [Fact]
    public void InconsistentCountersCannotEnterContracts()
    {
        Assert.Throws<ArgumentException>(() => new Metric<long>(null, Unit.Bytes, Source));
        Assert.Throws<ArgumentException>(() => new Metric<long>(0, Unit.Bytes, Source, Availability.Offline, "Offline"));
        Assert.Throws<ArgumentException>(() => new Metric<long>(null, Unit.Bytes, Source, Availability.Error));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Metric<double>(double.NaN, Unit.Percent, Source));
    }

    [Fact]
    public void IntegerCountersAndProcessIdentitySurviveReuse()
    {
        var count = new Metric<long>(9_007_199_254_740_993, Unit.Tokens, Source);
        Assert.Equal(count, JsonSerializer.Deserialize<Metric<long>>(JsonSerializer.Serialize(count)));
        var old = new ProcessIdentity(5, DateTimeOffset.UnixEpoch);
        Assert.NotEqual(old, old with { StartedAtUtc = old.StartedAtUtc.AddSeconds(1) });
    }

    [Fact]
    public void BinaryCapacityAndDecimalPeakAreDifferent()
    {
        Assert.Equal(1.5, InGiB(1_610_612_736));
        Assert.Equal(1.5, InMiB(1_572_864));
        Assert.Equal(34.128, PeakGBps(2133, 128));
        Assert.Null(PeakGBps(3200, null));
        Assert.Null(Percent(0, 0));
        Assert.Equal(0, Percent(0, 42));
    }

    [Fact]
    public void RateUsesCounterDifferencesBeforeRounding()
    {
        Assert.Equal(2, SampledRate(TaskA, long.MaxValue - 1, TaskA, long.MaxValue, TimeSpan.FromSeconds(0.5)));
        Assert.Equal(0, SampledRate(TaskA, 10, TaskA, 10, TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void RateCannotSpanTasksRestartsOrGaps()
    {
        RequestIdentity?[] changes = [null, TaskA with { TaskId = "Task2" }, TaskA with { Epoch = "B" },
            TaskA with { Slot = 3 }, TaskA with { Model = "Other" }, TaskA with { EndpointId = Guid.NewGuid() }];
        foreach (var next in changes)
            Assert.Null(SampledRate(TaskA, 1, next, 50, TimeSpan.FromSeconds(1)));
        Assert.Null(SampledRate(TaskA, 50, TaskA, 1, TimeSpan.FromSeconds(1)));
        Assert.Null(SampledRate(TaskA, 1, TaskA, 50, TimeSpan.Zero));
        Assert.Null(SampledRate(TaskA, 1, TaskA, 50, TimeSpan.FromSeconds(4)));
    }

    [Fact]
    public void PhysicalUsageNeedsTwoValidHostCounters()
    {
        var host = new DemoSource(Scenario.LowMemory).At(10).Host;
        Assert.Equal(host.Total.Value - host.Available.Value, PhysicalUsed(host).Current);
        Assert.Equal(Availability.Error, PhysicalUsed(host with { Available = new(33 * GiB, Unit.Bytes, Source) }).Availability);
        var missing = new Metric<long>(null, Unit.Bytes, Source, Availability.Offline, "Disconnected");
        Assert.Null(PhysicalUsed(host with { Total = missing }).Current);
    }

    [Theory]
    [InlineData(Scenario.Busy)]
    [InlineData(Scenario.Idle)]
    [InlineData(Scenario.LowMemory)]
    [InlineData(Scenario.UnsupportedGpu)]
    [InlineData(Scenario.StaleGpu)]
    public void SnapshotsAreRepeatableAndTransportSafe(Scenario scenario)
    {
        var json = JsonSerializer.Serialize(new DemoSource(scenario).At(60));
        Assert.Equal(json, JsonSerializer.Serialize(new DemoSource(scenario).At(60)));
        Assert.Equal(json, JsonSerializer.Serialize(JsonSerializer.Deserialize<TelemetrySnapshot>(json)));
    }

    [Fact]
    public void SourceReportsIndependentScopesAndResets()
    {
        var source = new DemoSource(Scenario.Busy);
        var frame = source.At(60);
        Assert.Equal(2, frame.Slots.Count(s => s.Request != null));
        Assert.Equal(39_984, frame.Slots[0].Prompt.Current);
        Assert.Equal(106_812, frame.Slots[1].Prompt.Current);
        Assert.All(frame.Slots, s => Assert.Equal(147_456, s.ContextLimit.Current));
        Assert.NotNull(frame.Gpus[0].ControllerActivity.Current);
        Assert.Null(frame.Gpus[0].DramRate.Value);
        Assert.Null(frame.Host.DramRate.Value);
        Assert.Equal(51.2, frame.Host.TheoreticalPeak.Value);
        Assert.Null(source.At(120).GenerationRate.Current);
        Assert.True(source.At(121).GenerationRate.Current > 0);
    }

    [Fact]
    public async Task SubscriptionHonoursCancellationDuringReplay()
    {
        using var stop = new CancellationTokenSource();
        await using var stream = new DemoSource(Scenario.Busy).SubscribeAsync(stop.Token).GetAsyncEnumerator();
        Assert.True(await stream.MoveNextAsync());
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => stream.MoveNextAsync().AsTask());
    }
}
