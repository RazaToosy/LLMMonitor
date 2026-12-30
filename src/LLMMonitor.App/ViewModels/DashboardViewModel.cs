using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LLMMonitor.Contracts.Snapshots;
using LLMMonitor.Core.Abstractions;

namespace LLMMonitor.App.ViewModels;

public sealed record NavigationItem(string Title, string Icon)
{
    public override string ToString() => Title;
}
public sealed record ChartSeries(double[] First, double[]? Second = null);

public sealed partial class DashboardViewModel : ObservableObject
{
    private const int Capacity = 61;
    private readonly Queue<TelemetrySnapshot> _history = new();
    private bool _hidden;

    public NavigationItem[] Pages { get; } =
    [
        new("Overview", "\uE80F"),
        new("Models & memory", "\uE8F1"),
        new("Slots & tokens", "\uE8A9"),
        new("Processes", "\uE9D9"),
        new("Bandwidth", "\uE968")
    ];

    [ObservableProperty] public partial int PageIndex { get; set; }
    [ObservableProperty] public partial Readings? Display { get; private set; }
    [ObservableProperty] public partial ChartSeries? Activity { get; private set; }
    [ObservableProperty] public partial ChartSeries? Decode { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PauseLabel))]
    public partial bool IsPaused { get; private set; }
    public string PauseLabel => IsPaused ? "Resume display" : "Pause display";

    [RelayCommand]
    private void TogglePause()
    {
        IsPaused = !IsPaused;
        Render();
    }

    [RelayCommand]
    private void ShowSlots() => PageIndex = 2;

    public void SetHidden(bool hidden)
    {
        _hidden = hidden;
        Render();
    }

    public async Task FollowAsync(ISnapshotSource source, CancellationToken token)
    {
        _history.Clear();
        IsPaused = false;
        // A source can replay a whole window synchronously. Drain that burst
        // before notifying the view, then render once per asynchronous sample.
        await using var stream = source.SubscribeAsync(token).GetAsyncEnumerator();
        var next = stream.MoveNextAsync();
        while (await next)
        {
            token.ThrowIfCancellationRequested();
            Buffer(stream.Current);
            next = stream.MoveNextAsync();
            if (!next.IsCompletedSuccessfully)
                Render();
        }
        Render();
    }

    public void Add(TelemetrySnapshot frame)
    {
        Buffer(frame);
        Render();
    }

    private void Buffer(TelemetrySnapshot frame)
    {
        if (_history.Count == Capacity)
            _history.Dequeue();
        _history.Enqueue(frame);
    }

    private void Render()
    {
        if (IsPaused || _history.Count == 0)
            return;

        Display = new Readings(_history.Last());
        if (_hidden)
            return;

        double[] Values(Func<TelemetrySnapshot, double?> select) =>
            _history.Select(frame => select(frame) ?? double.NaN).ToArray();
        Activity = new(Values(s => s.Host.Cpu.Current), Values(s => s.Gpus[0].Activity.Current));
        Decode = new(Values(s => s.GenerationRate.Current));
    }

}
