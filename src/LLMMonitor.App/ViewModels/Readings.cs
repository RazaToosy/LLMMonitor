using System.Globalization;
using System.Numerics;
using LLMMonitor.Contracts.Metrics;
using LLMMonitor.Contracts.Snapshots;
using static LLMMonitor.Core.Calculations.Measurements;

namespace LLMMonitor.App.ViewModels;

public sealed record Cell(string Text, string? Hint = null, bool Highlight = false);
public sealed record Column(string Label, double Weight = 1);
public sealed record Table(Column[] Headers, Cell[][] Rows);
public sealed record Card(string Title, string Glyph, string Value, string Unit,
    double? Fill, string Caption, string Hint, bool Warning = false)
{
    public override string ToString() => $"{Title} {Value} {Unit} · {Caption}";
}

public sealed class Readings
{
    private static readonly CultureInfo Uk = CultureInfo.GetCultureInfo("en-GB");
    private readonly DateTimeOffset _now;

    public Readings(TelemetrySnapshot frame)
    {
        _now = frame.TimestampUtc;
        Timestamp = _now.ToString("dd MMM yyyy   HH:mm:ss 'UTC'", Uk);
        var host = frame.Host;
        var gpu = frame.Gpus.Single();
        var model = frame.Model;
        var used = PhysicalUsed(host);
        var slots = frame.Slots;
        int active = slots.Count(s => s.State != SlotState.Idle);
        var pressure = Percent(host.Available.Current, host.Total.Current) < 10;
        var gpuOk = gpu.Used.Current.HasValue;
        var gpuStatus = gpuOk ? $"{Format(gpu.Temperature).Text} °C   ·   {Format(gpu.Power).Text} W"
            : Unavailable(gpu.Used);
        var commit = $"Commit  {Format(host.Commit).Text} / {Format(host.CommitLimit).Text} GiB";
        MemorySummary = $"Available  {Format(host.Available).Text} GiB    ·    {commit}    ·    Physical use = total − available";

        Cards =
        [
            new("Physical RAM", "\uE950", Format(used).Text, $"/ {Format(host.Total, "0").Text} GiB",
                Percent(used.Current, host.Total.Current), pressure ? "Low available memory" : commit,
                $"{Format(used).Hint}\n{Format(host.Available).Text} GiB available\n{commit}", pressure),
            new("Dedicated VRAM", "\uE7F4", Format(gpu.Used).Text, gpuOk ? $"/ {Format(gpu.Total, "0").Text} GiB" : "GiB",
                Percent(gpu.Used.Current, gpu.Total.Current), gpuStatus, Format(gpu.Used).Hint!, !gpuOk),
            new("Active slots", "\uE8A9", active.ToString(Uk), $"/ {slots.Count}",
                Percent(active, slots.Count), $"{model.Alias}   ·   {model.State}",
                $"Simulated runtime · {Timestamp}\nSlots processing a task")
        ];
        Cpu = Format(host.Cpu);
        Gpu = Format(gpu.Activity);
        Generation = Format(frame.GenerationRate);
        Prefill = Format(frame.PrefillRate);
        ModelTitle = $"{model.Alias}   /   {model.Quantisation}";
        ModelState = model.State;

        SlotSummary = new([new("Slot", 0.65), new("State", 1.25), new("Task", 0.8), new("Prompt", 1.1),
            new("Generated", 1.15), new("Limit", 1.1), new("Decode · tok/s", 1.45)],
            slots.Select(s => new Cell[]
            {
                new($"#{s.Slot}"), State(s), new(s.Request?.TaskId ?? "—"), Format(s.Prompt),
                Format(s.Generated), Format(s.ContextLimit), Format(s.DecodeRate)
            }).ToArray());
        TokenDetails = new([new("Slot", 0.65), new("Task", 0.8), new("Processed", 1.2), new("Cached"),
            new("Caller"), new("Age", 0.8)],
            slots.Select(s => new Cell[]
            {
                new($"#{s.Slot}"), new(s.Request?.TaskId ?? "—"), Format(s.Processed), Format(s.Cached),
                new(s.Request is null ? "—" : "Unknown"), new(Age(s.ContextLimit.Origin))
            }).ToArray());
        Allocations = new([new("Backend", 1.4), new("Weights"), new("Context / state", 1.4),
            new("Compute"), new("Age", 0.7)], model.Allocations.Select(a => new Cell[]
            {
                new(a.Backend), Format(a.Weights, "0.000"), Format(a.ContextState, "0.000"),
                Format(a.Compute, "0.000"), new(Age(a.Weights.Origin))
            }).ToArray());
        Processes = new([new("Process", 1.55), new("PID", 0.7), new("Role"), new("Parent PID"),
            new("CPU %", 0.85), new("Working set", 1.1), new("Private commit", 1.35)],
            frame.Processes.Select(p => new Cell[]
            {
                new(p.Name, $"Started {p.Identity.StartedAtUtc:u}"), new(p.Identity.Pid.ToString(Uk)),
                new(p.Role), new(p.ParentPid?.ToString(Uk) ?? "—"), Format(p.Cpu, "0.0"),
                Format(p.WorkingSet, "0.00"), Format(p.PrivateCommit, "0.00")
            }).ToArray());
        ProcessGpu = new([new("Process"), new("Dedicated"), new("Shared"), new("Attribution", 1.6)],
            frame.Processes.Select(p => new Cell[]
            {
                new(p.Name), Format(p.Dedicated, "0.00"), Format(p.Shared, "0.00"),
                new(p.Dedicated.Reason ?? "Simulated process counters")
            }).ToArray());
        Bandwidth = new([new("Scope", 1.25), new("Value", 0.7), new("Unit", 0.6), new("Source / availability", 1.8)],
        [
            [new("Host peak"), Format(host.TheoreticalPeak), new("GB/s"), new(host.TheoreticalPeak.Origin.Source)],
            [new("Host DRAM"), Format(host.DramRate), new("GB/s"), new(Unavailable(host.DramRate))],
            [new("GPU DRAM"), Format(gpu.DramRate), new("GB/s"), new(Unavailable(gpu.DramRate))],
            [new("GPU controller"), Format(gpu.ControllerActivity), new("%"),
                new(gpu.ControllerActivity.Current.HasValue ? "Simulated activity" : Unavailable(gpu.ControllerActivity))]
        ]);

        TrayText = $"DEMO · Simulator\nRAM free {Format(host.Available).Text} GiB · VRAM {Format(gpu.Used).Text} GiB\n" +
            $"Decode {Generation.Text} tok/s";
    }

    private static Cell State(SlotSnapshot slot) => new(slot.State.ToString(),
        slot.Request == null ? "No active task" : $"Simulated task · {slot.Request.Model}", slot.Request != null);

    private string Age(Origin origin) => $"{(_now - origin.ObservedAtUtc).TotalSeconds:0} s";

    private string Unavailable<T>(Metric<T> metric) where T : struct, INumber<T> =>
        metric.Availability == Availability.Stale ? $"Stale · {Age(metric.Origin)} old" : metric.Reason ?? "—";

    private Cell Format<T>(Metric<T> metric, string? format = null) where T : struct, INumber<T>
    {
        var origin = metric.Origin;
        var hint = $"{origin.Kind} · {origin.Source} · {origin.ObservedAtUtc:HH:mm:ss} UTC";
        if (origin.Window is { } interval)
            hint += $" · {interval.TotalSeconds:0.#} s window";
        if (metric.Current is not T n)
            return new("—", $"{hint}\n{metric.Availability} · {Unavailable(metric)}");

        string value = metric.Unit switch
        {
            Unit.Bytes => InGiB(long.CreateChecked(n)).ToString(format ?? "0.0", Uk),
            Unit.Tokens => n.ToString("N0", Uk),
            Unit.GigabytesPerSecond => n.ToString("0.###", Uk),
            _ => n.ToString(format ?? "0", Uk)
        };
        return new(value, hint);
    }

    public Card[] Cards { get; }
    public Cell Cpu { get; }
    public Cell Gpu { get; }
    public Cell Generation { get; }
    public Cell Prefill { get; }
    public string Timestamp { get; }
    public string TrayText { get; }
    public string ModelTitle { get; }
    public string ModelState { get; }
    public string MemorySummary { get; }
    public Table SlotSummary { get; }
    public Table TokenDetails { get; }
    public Table Allocations { get; }
    public Table Processes { get; }
    public Table ProcessGpu { get; }
    public Table Bandwidth { get; }
}
