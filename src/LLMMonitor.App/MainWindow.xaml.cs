using LLMMonitor.App.Controls;
using LLMMonitor.App.Services;
using LLMMonitor.App.ViewModels;
using LLMMonitor.Simulator.Scenarios;

namespace LLMMonitor.App;

public partial class MainWindow : Window
{
    private readonly DashboardViewModel _dashboard;
    private readonly ThemeService _themes;
    private WindowState _lastState = WindowState.Normal;

    public MainWindow(DashboardViewModel dashboard, ThemeService themes, Action<Scenario> start)
    {
        InitializeComponent();
        DataContext = _dashboard = dashboard;
        _themes = themes;
        ThemeChoice.ItemsSource = new[] { "Follow Windows", "Light", "Dark" };
        ThemeChoice.SelectedIndex = (int)themes.Choice;
        ThemeChoice.SelectionChanged += (_, _) => themes.Apply((Theme)ThemeChoice.SelectedIndex);
        themes.Changed += Recolour;
        Navigation.SelectionChanged += (_, _) => Scroller.ScrollToTop();

        ScenarioChoice.ItemsSource = new[] { "Busy", "Idle", "Low memory", "GPU unavailable", "Stale GPU" };
        ScenarioChoice.SelectionChanged += (_, _) => start((Scenario)ScenarioChoice.SelectedIndex);
        ScenarioChoice.SelectedIndex = 0;
    }

    private void Recolour()
    {
        static void Redraw(DependencyObject node)
        {
            if (node is TrendChart chart)
                chart.Draw();
            else
                for (int i = 0; i < VisualTreeHelper.GetChildrenCount(node); i++)
                    Redraw(VisualTreeHelper.GetChild(node, i));
        }
        Redraw(this);
    }

    protected override void OnStateChanged(EventArgs e)
    {
        base.OnStateChanged(e);
        if (WindowState == WindowState.Minimized)
        {
            _dashboard.SetHidden(true);
            Hide();
        }
        else
            _lastState = WindowState;
    }

    public void RestoreDashboard()
    {
        Show();
        WindowState = _lastState;
        _dashboard.SetHidden(false);
        Activate();
    }

    protected override void OnClosed(EventArgs e)
    {
        _themes.Changed -= Recolour;
        Rect bounds = RestoreBounds;
        if (!bounds.IsEmpty)
            new Preferences(_themes.Choice, bounds.Width, bounds.Height, bounds.Left, bounds.Top).Save();
        base.OnClosed(e);
    }
}
