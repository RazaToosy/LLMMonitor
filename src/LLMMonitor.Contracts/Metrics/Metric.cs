using System.Numerics;

namespace LLMMonitor.Contracts.Metrics;

public enum Availability
{
    Available, NotSupported, PermissionDenied, Disabled, Offline, NotLoaded, Stale, Error, NotConfigured
}

public enum MeasurementKind { Observed, RuntimeReported, Derived, Estimated, Specification, Simulated }
public enum Unit { Bytes, Percent, Celsius, Watts, Tokens, TokensPerSecond, GigabytesPerSecond }

public sealed record Origin(string Source, MeasurementKind Kind, DateTimeOffset ObservedAtUtc,
    TimeSpan? Window = null);

public sealed record Metric<T> where T : struct, INumber<T>
{
    public Metric(T? value, Unit unit, Origin origin, Availability availability = Availability.Available,
        string? reason = null)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentException.ThrowIfNullOrWhiteSpace(origin.Source);
        if (origin.ObservedAtUtc.Offset != TimeSpan.Zero || origin.Window <= TimeSpan.Zero)
            throw new ArgumentException("Use UTC and a positive sampling window.", nameof(origin));
        if (value is T number && !T.IsFinite(number))
            throw new ArgumentOutOfRangeException(nameof(value));
        if (availability == Availability.Available && value is null)
            throw new ArgumentException("Available metrics need a value.");
        if (availability != Availability.Available && string.IsNullOrWhiteSpace(reason))
            throw new ArgumentException("Missing or stale metrics need a safe reason.");
        if (availability is not (Availability.Available or Availability.Stale) && value is not null)
            throw new ArgumentException("Unavailable counters cannot have a numeric fallback.");

        Value = value;
        Unit = unit;
        Origin = origin;
        Availability = availability;
        Reason = reason;
    }

    public T? Value { get; }
    public Unit Unit { get; }
    public Origin Origin { get; }
    public Availability Availability { get; }
    public string? Reason { get; }

    [System.Text.Json.Serialization.JsonIgnore]
    public T? Current => Availability == Availability.Available ? Value : null;
}
