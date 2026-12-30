using System.Drawing;
using LLMMonitor.App.ViewModels;
using Forms = System.Windows.Forms;

namespace LLMMonitor.App.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.ContextMenuStrip _menu = new() { ShowImageMargin = false };
    private readonly Forms.NotifyIcon _icon;
    private readonly Icon _image;
    private readonly DashboardViewModel _dashboard;
    private readonly Forms.ToolStripItem _pause;

    public TrayService(DashboardViewModel dashboard, Action open, Action exit)
    {
        _dashboard = dashboard;
        _menu.Items.Add("Open dashboard", null, (_, _) => open());
        _pause = _menu.Items.Add(dashboard.PauseLabel, null, (_, _) => dashboard.TogglePauseCommand.Execute(null));
        _menu.Items.Add("Exit UI", null, (_, _) => exit());
        using var stream = Application.GetResourceStream(new Uri(
            "/LLMMonitor.App;component/Resources/Icons/Monitor.ico", UriKind.Relative)).Stream;
        _image = new Icon(stream, 32, 32);
        _icon = new Forms.NotifyIcon { Text = "LLM Monitor · DEMO", Icon = _image, ContextMenuStrip = _menu, Visible = true };
        _icon.DoubleClick += (_, _) => open();
        _dashboard.PropertyChanged += Refresh;
        ApplyTheme();
        Refresh(null, new(null));
    }

    public void ApplyTheme()
    {
        static System.Drawing.Color Get(string key)
        {
            var c = ((SolidColorBrush)Application.Current.FindResource(key)).Color;
            return System.Drawing.Color.FromArgb(c.R, c.G, c.B);
        }

        _menu.BackColor = Get("Card");
        _menu.ForeColor = Get("Ink");
        _menu.Renderer = new Forms.ToolStripProfessionalRenderer(new TrayColours(Get("Hover"), Get("Focus")));
    }

    private sealed class TrayColours(System.Drawing.Color hover, System.Drawing.Color focus) : Forms.ProfessionalColorTable
    {
        public override System.Drawing.Color MenuItemSelected => hover;
        public override System.Drawing.Color MenuItemBorder => focus;
    }

    private void Refresh(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        _pause.Text = _dashboard.PauseLabel;
        if (_dashboard.Display != null)
            _icon.Text = _dashboard.Display.TrayText + (_dashboard.IsPaused ? " · Paused" : "");
    }

    public void Dispose()
    {
        _dashboard.PropertyChanged -= Refresh;
        _icon.Visible = false;
        _icon.Dispose();
        _menu.Dispose();
        _image.Dispose();
    }
}
