using System.Globalization;
using LLMMonitor.App.Services;
using LLMMonitor.App.ViewModels;
using LLMMonitor.Simulator.Scenarios;

namespace LLMMonitor.App;

public partial class App : Application
{
    private readonly DashboardViewModel _dashboard = new();
    private CancellationTokenSource? _subscription;
    private ThemeService? _themes;
    private TrayService? _tray;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("en-GB");
        var prefs = Preferences.Load();
        _themes = new ThemeService(prefs.Appearance);
        var window = new MainWindow(_dashboard, _themes, StartDemo);
        MainWindow = window;
        prefs.Restore(window);
        _tray = new TrayService(_dashboard, window.RestoreDashboard, window.Close);
        _themes.Changed += _tray.ApplyTheme;
        window.Show();
    }

    private async void StartDemo(Scenario scenario)
    {
        _subscription?.Cancel();
        using var stop = new CancellationTokenSource();
        _subscription = stop;
        try
        {
            await _dashboard.FollowAsync(new DemoSource(scenario), stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally
        {
            if (_subscription == stop)
                _subscription = null;
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _subscription?.Cancel();
        _tray?.Dispose();
        _themes?.Dispose();
        base.OnExit(e);
    }
}
