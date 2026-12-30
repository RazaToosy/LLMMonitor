using System.IO;
using System.Text.Json;
using Microsoft.Win32;

namespace LLMMonitor.App.Services;

public enum Theme { FollowWindows, Light, Dark }

public sealed record Preferences(Theme Appearance = Theme.FollowWindows, double Width = 1280, double Height = 905,
    double? Left = null, double? Top = null)
{
    private static readonly string FilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "LLMMonitor", "Preferences", "ui.json");

    public static Preferences Load()
    {
        try
        {
            var saved = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(FilePath));
            if (saved != null && Enum.IsDefined(saved.Appearance))
                return saved;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        return new();
    }

    public void Restore(Window window)
    {
        var area = SystemParameters.WorkArea;
        window.Width = Math.Min(Math.Max(Width, window.MinWidth), area.Width);
        window.Height = Math.Min(Math.Max(Height, window.MinHeight), area.Height);
        if (Left is not double x || Top is not double y || !area.Contains(new Rect(x, y, window.Width, window.Height)))
            return;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
        window.Left = x;
        window.Top = y;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Preferences are optional when the user profile is read-only.
        }
    }
}

public sealed class ThemeService : IDisposable
{
    public Theme Choice { get; private set; }
    public event Action? Changed;

    public ThemeService(Theme preference)
    {
        Apply(preference);
        SystemEvents.UserPreferenceChanged += OnSystemChanged;
    }

    public void Apply(Theme preference)
    {
        Choice = preference;
        var theme = SystemParameters.HighContrast ? "HighContrast"
            : preference == Theme.FollowWindows ? WindowsTheme() : preference.ToString();
        Application.Current.Resources.MergedDictionaries[0] = new ResourceDictionary
        {
            Source = new Uri($"/LLMMonitor.App;component/Resources/Themes/{theme}.xaml", UriKind.Relative)
        };
        Changed?.Invoke();
    }

    private static string WindowsTheme()
    {
        try
        {
            return Registry.GetValue(
                @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize",
                "AppsUseLightTheme", 1) is 0 ? "Dark" : "Light";
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or System.Security.SecurityException or IOException)
        {
            return "Light";
        }
    }

    private void OnSystemChanged(object sender, UserPreferenceChangedEventArgs args) =>
        Application.Current?.Dispatcher.InvokeAsync(() => Apply(Choice));

    public void Dispose() => SystemEvents.UserPreferenceChanged -= OnSystemChanged;
}
