using System.Runtime.CompilerServices;
using LLMMonitor.Contracts.Metrics;
using LLMMonitor.Contracts.Snapshots;
using LLMMonitor.Core.Abstractions;
using static LLMMonitor.Core.Calculations.Measurements;

namespace LLMMonitor.Simulator.Scenarios;

public enum Scenario { Busy, Idle, LowMemory, UnsupportedGpu, StaleGpu }

public sealed class DemoSource(Scenario scenario) : ISnapshotSource
{
    public const int HistorySeconds = 60;
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid Endpoint = new("fc1aaa45-6624-45a4-b4c8-afcdda31a50c");
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);
    private const string ModelName = "Atlas-32B";
    private const string GpuName = "Demo GPU · A1";

    // The first minute is replayed immediately. No wall clock, external endpoint or random seed.
    public async IAsyncEnumerable<TelemetrySnapshot> SubscribeAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        long tick = 0;
        while (tick <= HistorySeconds)
        {
            cancellationToken.ThrowIfCancellationRequested();
            yield return At(tick++);
        }

        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(cancellationToken))
            yield return At(tick++);
    }

    public TelemetrySnapshot At(long tick)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(tick);
        var now = Start.AddSeconds(tick);
        Origin OriginFor(string source) => new(source, MeasurementKind.Simulated, now);
        var host = OriginFor("Host");
        var runtime = OriginFor("Model allocator");
        var process = OriginFor("Process counters");
        var endpoint = OriginFor("Endpoint · 1 s delta") with { Window = Interval };
        bool idle = scenario == Scenario.Idle;
        double Wave(double period) => Math.Sin(tick / period);
        long free = scenario switch
        {
            Scenario.LowMemory => 1_520,
            Scenario.Idle => 14_500,
            _ => 8_250
        };
        free += (long)(420 * Wave(6) + 180 * Wave(2.7));
        var memory = new HostSnapshot(Bytes(32_768, host), Bytes(free, host),
            Bytes(32_768 - free + 3_410, host), Bytes(49_152, host),
            new(idle ? 5 + Wave(4) : 36 + 11 * Wave(4) + 5 * Wave(1.4), Unit.Percent, host),
            new(PeakGBps(3200, 128), Unit.GigabytesPerSecond, OriginFor("Theoretical · 3200 MT/s × 128 bits")),
            NoProfiler(host));

        var gpu = Adapter(tick, idle);
        var slots = Enumerable.Range(0, 4).Select(id => Slot(id, tick, idle)).ToArray();
        var model = new ModelSnapshot(Endpoint, ModelName, "Q4_K_M", "Loaded",
        [
            new("Host RAM", Bytes(5_632, runtime), Bytes(1_280, runtime), Bytes(512, runtime)),
            new(GpuName, Bytes(13_824, runtime), Bytes(3_072, runtime), Bytes(640, runtime))
        ]);

        ProcessIdentity Pid(int id) => new(id, Start.AddMinutes(-15).AddSeconds(id % 100));
        var unknown = new Metric<long>(null, Unit.Bytes, process, Availability.NotSupported,
            "No per-process GPU attribution");
        ProcessSnapshot[] processes =
        [
            new(Pid(4100), "demo-router", "Router", null, Bytes(124, process), Bytes(93, process),
                new(0.4, Unit.Percent, process), unknown, unknown),
            new(Pid(4101), "demo-worker", "Worker", 4100, Bytes(7_450 + (long)(85 * Wave(4)), process),
                Bytes(9_046, process), new(idle ? 0 : 23 + 6 * Wave(4), Unit.Percent, process),
                scenario == Scenario.UnsupportedGpu ? unknown : Bytes(17_636, process),
                scenario == Scenario.UnsupportedGpu ? unknown : Bytes(250, process))
        ];

        // One prefill task and one decoder share the same interval. Never average slot rates.
        var prefill = idle ? Zero(endpoint) : Delta(1, tick, endpoint);
        var decode = idle ? Zero(endpoint) : Delta(0, tick, endpoint);
        return new(now, memory, [gpu], processes, model, slots, prefill, decode);
    }

    private GpuSnapshot Adapter(long tick, bool idle)
    {
        bool missing = scenario == Scenario.UnsupportedGpu;
        bool stale = scenario == Scenario.StaleGpu && tick > 50;
        long time = stale ? 50 : tick;
        var source = new Origin(GpuName, MeasurementKind.Simulated, Start.AddSeconds(time));
        Metric<T> Counter<T>(T number, Unit unit) where T : struct, System.Numerics.INumber<T> =>
            missing ? new(null, unit, source, Availability.NotSupported, "GPU counters unsupported") :
            stale ? new(number, unit, source, Availability.Stale, "GPU sampling interrupted") :
            new(number, unit, source);

        double wave = Math.Sin(time / 3.6) + Math.Sin(time / 1.5) * 0.5;
        return new("demo-gpu-a1", GpuName,
            Counter((long)(18_400 + 316 * wave) * MiB, Unit.Bytes), Counter(24 * GiB, Unit.Bytes),
            Counter(idle ? 3 + wave : 78 + 13 * wave, Unit.Percent),
            Counter(idle ? 1 + wave / 2 : 56 + 12 * wave, Unit.Percent),
            Counter((idle ? 37 : 64) + wave, Unit.Celsius),
            Counter(idle ? 34 + 2 * wave : 246 + 27 * wave, Unit.Watts), NoProfiler(source));
    }

    private static Metric<long> Bytes(long mib, Origin source) => new(mib * MiB, Unit.Bytes, source);
    private static Metric<double> NoProfiler(Origin source) =>
        new(null, Unit.GigabytesPerSecond, source, Availability.NotSupported, "No validated byte counter");
    private static Metric<double> Zero(Origin source) => new(0, Unit.TokensPerSecond, source);

    private static RequestIdentity TaskAt(int id, long time) =>
        new(Endpoint, "run-1", ModelName, id, $"T{100 + time / 120 * 2 + id}");

    private static long CountAt(int id, long time)
    {
        long t = time % 120;
        return id == 0 ? t * 38 + (long)(22 * Math.Sin(t / 3.2) + 4 * Math.Sin(t))
                       : t * 675 + (long)(420 * Math.Sin(t / 2.4) + 75 * Math.Sin(t));
    }

    private static Metric<double> Delta(int id, long time, Origin source)
    {
        double? rate = time == 0 ? null : SampledRate(TaskAt(id, time - 1), CountAt(id, time - 1),
            TaskAt(id, time), CountAt(id, time), Interval);
        return rate.HasValue ? new(rate, Unit.TokensPerSecond, source)
            : new(null, Unit.TokensPerSecond, source, Availability.NotConfigured, "Waiting for second task sample");
    }

    private static SlotSnapshot Slot(int id, long tick, bool idle)
    {
        var source = new Origin($"Slot {id}", MeasurementKind.Simulated, Start.AddSeconds(tick));
        Metric<long> Tokens(long n) => new(n, Unit.Tokens, source);
        var limit = Tokens(147_456);
        if (idle || id >= 2)
        {
            var none = new Metric<long>(null, Unit.Tokens, source, Availability.NotLoaded, "Idle slot");
            return new(id, null, SlotState.Idle, none, none, none, none, limit,
                new(null, Unit.TokensPerSecond, source, Availability.NotLoaded, "Idle slot"));
        }

        var sample = source with { Window = Interval };
        return id == 0
            ? new(id, TaskAt(id, tick), SlotState.Decoding, Tokens(39_984), Tokens(37_936),
                Tokens(2_048), Tokens(CountAt(id, tick)), limit, Delta(id, tick, sample))
            : new(id, TaskAt(id, tick), SlotState.Prefill, Tokens(106_812), Tokens(CountAt(id, tick)),
                Tokens(4_096), Tokens(0), limit, Zero(sample));
    }
}
