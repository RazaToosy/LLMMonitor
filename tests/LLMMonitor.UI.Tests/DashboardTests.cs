using LLMMonitor.App.ViewModels;
using LLMMonitor.Simulator.Scenarios;

namespace LLMMonitor.UI.Tests;

public class DashboardTests
{
    private readonly DemoSource _busy = new(Scenario.Busy);

    [Fact]
    public void PauseFreezesDisplayWhileTheBufferAdvances()
    {
        var vm = new DashboardViewModel();
        vm.Add(_busy.At(1));
        var first = vm.Display;
        vm.TogglePauseCommand.Execute(null);
        for (int second = 2; second <= 125; second++)
            vm.Add(_busy.At(second));

        Assert.Same(first, vm.Display);
        Assert.Equal("Resume display", vm.PauseLabel);
        Assert.Single(vm.Decode!.First);
        vm.TogglePauseCommand.Execute(null);
        Assert.NotSame(first, vm.Display);
        Assert.Equal(61, vm.Decode.First.Length);
        Assert.True(double.IsNaN(vm.Decode.First[^6]));
        Assert.Equal(_busy.At(125).GenerationRate.Current, vm.Decode.First.Last());
    }

    [Fact]
    public void TrayModeSkipsChartUpdatesAndRestoresCurrentValues()
    {
        var vm = new DashboardViewModel();
        vm.Add(_busy.At(60));
        var chart = vm.Activity;
        vm.SetHidden(true);
        vm.Add(_busy.At(61));
        Assert.Same(chart, vm.Activity);
        Assert.Contains("DEMO", vm.Display!.TrayText);
        Assert.Contains("12:01:01", vm.Display.Timestamp);
        vm.SetHidden(false);
        Assert.Equal(2, vm.Activity!.First.Length);
    }

    [Fact]
    public void NavigationAndTaskDetailsAgree()
    {
        var vm = new DashboardViewModel();
        vm.Add(_busy.At(60));
        vm.ShowSlotsCommand.Execute(null);
        Assert.Equal("Slots & tokens", vm.Pages[vm.PageIndex].ToString());
        var rows = vm.Display!.SlotSummary.Rows;
        Assert.Equal("39,984", rows[0][3].Text);
        Assert.Equal("106,812", rows[1][3].Text);
        Assert.Equal("0", rows[1][4].Text);
        Assert.Equal("—", rows[2][4].Text);
        Assert.Contains("Idle slot", rows[2][4].Hint);
        Assert.Equal("2", vm.Display.Cards[2].Value);
        Assert.Contains("Simulated", vm.Display.Generation.Hint);
    }

    [Fact]
    public void StaleDataHasAnAgeAndLeavesAGap()
    {
        var source = new DemoSource(Scenario.StaleGpu);
        var vm = new DashboardViewModel();
        vm.Add(source.At(50));
        vm.Add(source.At(60));
        Assert.Equal("Stale · 10 s old", vm.Display!.Cards[1].Caption);
        Assert.Equal("—", vm.Display.Gpu.Text);
        Assert.Contains("12:00:50", vm.Display.Gpu.Hint);
        Assert.True(double.IsFinite(vm.Activity!.Second![0]));
        Assert.True(double.IsNaN(vm.Activity.Second[1]));
        Assert.True(double.IsFinite(vm.Activity.First[1]));
    }

    [Fact]
    public void UnsupportedAdapterHasNoFillOrNumericFallback()
    {
        var readings = new Readings(new DemoSource(Scenario.UnsupportedGpu).At(60));
        Assert.Null(readings.Cards[1].Fill);
        Assert.Equal("—", readings.Cards[1].Value);
        Assert.Contains("unsupported", readings.Cards[1].Caption);
        Assert.Equal("—", readings.ProcessGpu.Rows[1][1].Text);
        Assert.Equal("—", readings.Bandwidth.Rows[2][1].Text);
        Assert.Equal("51.2", readings.Bandwidth.Rows[0][1].Text);
        Assert.Contains("Theoretical", readings.Bandwidth.Rows[0][3].Text);
    }

    [Fact]
    public void IdleEndpointReportsZeroAndNoActiveTasks()
    {
        var readings = new Readings(new DemoSource(Scenario.Idle).At(60));
        Assert.Equal("0", readings.Generation.Text);
        Assert.Equal("0", readings.Prefill.Text);
        Assert.Equal("0", readings.Cards[2].Value);
        Assert.All(readings.SlotSummary.Rows, row => Assert.Equal("Idle", row[1].Text));
    }

    [Fact]
    public void LowMemoryIsLabelledWithoutDiagnosingPaging()
    {
        var readings = new Readings(new DemoSource(Scenario.LowMemory).At(60));
        Assert.True(readings.Cards[0].Warning);
        Assert.Equal("Low available memory", readings.Cards[0].Caption);
        Assert.Contains("total minus available", readings.Cards[0].Hint);
    }

    [Fact]
    public async Task ReplayRendersOnceAndReplacesOldHistory()
    {
        var vm = new DashboardViewModel();
        vm.Add(_busy.At(1));
        int renders = 0;
        vm.PropertyChanged += (_, args) =>
        {
            if (args.PropertyName == nameof(vm.Display))
                renders++;
        };

        using var stop = new CancellationTokenSource();
        var subscription = vm.FollowAsync(new DemoSource(Scenario.Idle), stop.Token);
        stop.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => subscription);
        Assert.Equal(1, renders);
        Assert.Equal(61, vm.Decode!.First.Length);
        Assert.All(vm.Decode.First, point => Assert.Equal(0, point));
    }
}
