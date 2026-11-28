using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Win32;
using MixerLive.Core.Logging;
using MixerLive.Core.Model;

namespace MixerLive.App.Themes;

/// <summary>
/// Swaps the colour palette at run time: Themes/Dark.xaml, Themes/Light.xaml, or "Dark with a colour" built in
/// code by <see cref="ThemePalette"/>. Also makes the Windows title bars dark or light to match. "Match Windows"
/// follows Settings → Personalization → Colors → "Choose your mode" (the apps setting) and updates when it changes.
/// </summary>
public static class ThemeManager
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    // DwmSetWindowAttribute: dark title bar. 20 on Windows 10 20H1 and later (and 11), 19 before that.
    private const int DwmUseImmersiveDarkMode = 20;
    private const int DwmUseImmersiveDarkModeOld = 19;

    private static AppTheme _mode = AppTheme.Dark;
    private static string _color = ThemePalette.DefaultColor;
    private static string _paletteKey = "Dark";        // App.xaml merges Dark.xaml at start-up
    private static ResourceDictionary? _current;       // the merged palette dictionary, once replaced
    private static bool _listening;

    /// <summary>True unless the light palette is loaded; the title bars follow this.</summary>
    public static bool IsDark => _paletteKey != "Light";

    /// <summary>
    /// Loads the palette for <paramref name="mode"/> (and <paramref name="color"/> for <see cref="AppTheme.Color"/>),
    /// and starts following Windows if it is <see cref="AppTheme.System"/>.
    /// </summary>
    public static void Apply(AppTheme mode, string? color = null)
    {
        _mode = mode;
        if (color != null && ThemePalette.TryNormalize(color, out string hex)) _color = hex;
        if (mode == AppTheme.System && !_listening)
        {
            SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
            _listening = true;
        }
        Refresh();
    }

    /// <summary>Stops listening for Windows setting changes (on exit).</summary>
    public static void Shutdown()
    {
        if (!_listening) return;
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _listening = false;
    }

    /// <summary>Makes <paramref name="window"/>'s title bar follow the theme. Call from the window's constructor.</summary>
    public static void Attach(Window window)
    {
        window.SourceInitialized += (_, _) => SetTitleBar(window, IsDark);
    }

    /// <summary>Windows' apps mode: true when it is Dark. A missing value means Light, Windows' default.</summary>
    public static bool WindowsAppsUseDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>"Dark", "Light" or "Color:#RRGGBB" for a theme choice; Match Windows picks Dark or Light.</summary>
    private static string PaletteKey(AppTheme mode, string color) => mode switch
    {
        AppTheme.Light => "Light",
        AppTheme.System => WindowsAppsUseDark() ? "Dark" : "Light",
        AppTheme.Color => "Color:" + color,
        AppTheme.DarkBlue => "Color:" + ThemePalette.PresetHex("Blue"),
        AppTheme.DarkRed => "Color:" + ThemePalette.PresetHex("Red"),
        _ => "Dark"
    };

    private static void Refresh()
    {
        var app = Application.Current;
        if (app == null) return;
        string key = PaletteKey(_mode, _color);
        if (key == _paletteKey) return;

        ResourceDictionary palette = key.StartsWith("Color:", StringComparison.Ordinal)
            ? Build(ThemePalette.DarkWithColor(key["Color:".Length..]))
            : new ResourceDictionary { Source = new Uri($"pack://application:,,,/Themes/{key}.xaml") };

        var merged = app.Resources.MergedDictionaries;
        int index = -1;
        for (int i = 0; i < merged.Count; i++)
        {
            if (ReferenceEquals(merged[i], _current) ||
                merged[i].Source?.OriginalString.Contains("Themes/", StringComparison.OrdinalIgnoreCase) == true)
            {
                index = i;
                break;
            }
        }
        if (index >= 0) merged[index] = palette;
        else merged.Insert(0, palette);

        _current = palette;
        _paletteKey = key;
        foreach (Window w in app.Windows) SetTitleBar(w, IsDark);
        Log.Info($"Theme: {key} ({_mode})");
    }

    private static ResourceDictionary Build(IReadOnlyDictionary<string, string> colors)
    {
        var dict = new ResourceDictionary();
        foreach (var (name, hex) in colors)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            dict[name] = brush;
        }
        return dict;
    }

    private static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (_mode != AppTheme.System) return;
        // SystemEvents may raise this on its own thread; the palette belongs to the UI thread.
        Application.Current?.Dispatcher.BeginInvoke(new Action(Refresh));
    }

    private static void SetTitleBar(Window window, bool dark)
    {
        try
        {
            var hwnd = new WindowInteropHelper(window).Handle;
            if (hwnd == IntPtr.Zero) return;
            int value = dark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkMode, ref value, sizeof(int)) != 0)
                DwmSetWindowAttribute(hwnd, DwmUseImmersiveDarkModeOld, ref value, sizeof(int));
        }
        catch (Exception ex)
        {
            Log.Warn($"Could not set the title bar colour: {ex.Message}");
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
