using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using MixerLive.Core.Model;
using Xunit;

namespace MixerLive.Tests;

/// <summary>
/// Every palette (Dark.xaml, Light.xaml and the colour theme built in code) must define the same colours, every
/// colour the windows ask for must exist, and the colour theme must stay readable whatever colour is picked.
/// </summary>
public class ThemeTests
{
    private static readonly XNamespace X = "http://schemas.microsoft.com/winfx/2006/xaml";

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private static string AppDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "MixerLive.slnx"))) dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "src", "MixerLive.App");
    }

    private static HashSet<string> Keys(string file)
        => XDocument.Load(file).Root!.Elements().Select(e => (string?)e.Attribute(X + "Key")).OfType<string>().ToHashSet();

    private static HashSet<string> DarkKeys() => Keys(Path.Combine(AppDir(), "Themes", "Dark.xaml"));

    private static bool IsBuildOutput(string file)
        => file.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}") ||
           file.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}");

    [Fact]
    public void Every_palette_defines_the_same_colours()
    {
        var dark = DarkKeys();
        Assert.NotEmpty(dark);
        var palettes = Directory.GetFiles(Path.Combine(AppDir(), "Themes"), "*.xaml")
            .Select(f => (Name: Path.GetFileName(f), Keys: Keys(f)))
            .Append(("colour theme", ThemePalette.DarkWithColor("#6E3CBC").Keys.ToHashSet()));
        foreach (var (name, keys) in palettes)
        {
            Assert.True(!dark.Except(keys).Any(), $"{name} is missing {string.Join(", ", dark.Except(keys))}");
            Assert.True(!keys.Except(dark).Any(), $"{name} has keys Dark.xaml lacks: {string.Join(", ", keys.Except(dark))}");
        }
    }

    [Fact]
    public void Every_colour_the_windows_use_is_in_the_themes()
    {
        string app = AppDir();
        var palette = DarkKeys();
        var used = new SortedSet<string>();
        foreach (var file in Directory.EnumerateFiles(app, "*.xaml", SearchOption.AllDirectories).Where(f => !IsBuildOutput(f)))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\{(?:Dynamic|Static)Resource (\w+Brush)\}"))
                used.Add(m.Groups[1].Value);
        foreach (var file in Directory.EnumerateFiles(app, "*.cs", SearchOption.AllDirectories).Where(f => !IsBuildOutput(f)))
            foreach (Match m in Regex.Matches(File.ReadAllText(file), "\"(\\w+Brush)\""))
                used.Add(m.Groups[1].Value);   // SetResourceReference(..., "MeterLabelBrush") and the like

        Assert.Contains("BgBrush", used);
        Assert.Contains("MeterLabelBrush", used);
        Assert.All(used, key => Assert.Contains(key, palette));
    }

    [Fact]
    public void Palette_colours_are_used_live_so_a_theme_change_reaches_open_windows()
    {
        string app = AppDir();
        var palette = DarkKeys();
        foreach (var file in Directory.EnumerateFiles(app, "*.xaml", SearchOption.AllDirectories))
        {
            if (file.StartsWith(Path.Combine(app, "Themes"), StringComparison.OrdinalIgnoreCase) || IsBuildOutput(file)) continue;
            foreach (Match m in Regex.Matches(File.ReadAllText(file), @"\{StaticResource (\w+)\}"))
                Assert.False(palette.Contains(m.Groups[1].Value), $"{Path.GetFileName(file)} uses StaticResource {m.Groups[1].Value}; use DynamicResource");
        }
    }

    [Fact]
    public void The_light_and_dark_palette_files_exist()
    {
        string themes = Path.Combine(AppDir(), "Themes");
        Assert.True(File.Exists(Path.Combine(themes, "Dark.xaml")));
        Assert.True(File.Exists(Path.Combine(themes, "Light.xaml")));
    }

    /// <summary>The presets plus 200 random colours (fixed seed) across the whole range, very dark and very light included.</summary>
    public static IEnumerable<object[]> Colours()
    {
        foreach (var p in ThemePalette.Presets) yield return [p.Hex];
        foreach (var hex in new[] { "#000000", "#FFFFFF", "#FF0000", "#00FF00", "#0000FF", "#FFFF00", "#808080", "#3A0A10", "#F3C13A" })
            yield return [hex];
        var rng = new Random(20261127);
        for (int i = 0; i < 200; i++) yield return [$"#{rng.Next(0x1000000):X6}"];
    }

    [Theory]
    [MemberData(nameof(Colours))]
    public void The_colour_theme_stays_readable_whatever_colour_is_picked(string hex)
    {
        var p = ThemePalette.DarkWithColor(hex);
        double C(string fg, string bg) => ThemePalette.Contrast(p[fg], p[bg]);
        const double text = ThemePalette.TextContrast;

        foreach (var bg in new[] { "BgBrush", "PanelBrush", "ControlBrush", "ControlHoverBrush", "InputBrush" })
            Assert.True(C("TextBrush", bg) >= text, $"{hex}: text on {bg} {C("TextBrush", bg):0.00}");
        foreach (var fg in new[] { "MutedTextBrush", "HeadingBrush", "DangerTextBrush", "OkBrush", "WarnBrush", "MeterLabelBrush", "ScaleLabelBrush" })
        {
            Assert.True(C(fg, "PanelBrush") >= text, $"{hex}: {fg} on panel {C(fg, "PanelBrush"):0.00}");
            Assert.True(C(fg, "BgBrush") >= text, $"{hex}: {fg} on background {C(fg, "BgBrush"):0.00}");
        }
        Assert.True(C("AccentTextBrush", "AccentBrush") >= text, $"{hex}: text on a button that is on {C("AccentTextBrush", "AccentBrush"):0.00}");
        Assert.True(C("AccentTextBrush", "DangerBrush") >= text, $"{hex}: text on MUTE {C("AccentTextBrush", "DangerBrush"):0.00}");
        Assert.True(C("AccentBrush", "ControlBrush") >= ThemePalette.ActiveButtonContrast,
            $"{hex}: on and off buttons look alike {C("AccentBrush", "ControlBrush"):0.00}");
        Assert.True(C("FaderFillBrush", "PanelBrush") >= 2.2, $"{hex}: fader fill {C("FaderFillBrush", "PanelBrush"):0.00}");
    }

    [Theory]
    [InlineData("#861A2A")]   // the Red preset
    [InlineData("#B02D3B")]
    [InlineData("#E5484D")]   // MUTE's own red
    [InlineData("#C8102E")]
    public void A_red_colour_lights_buttons_white_so_nothing_looks_muted(string hex)
    {
        Assert.True(ThemePalette.IsNearMuteRed(hex));
        var p = ThemePalette.DarkWithColor(hex);
        Assert.False(ThemePalette.IsNearMuteRed(p["AccentBrush"]), $"buttons that are on are {p["AccentBrush"]}");
    }

    [Theory]
    [InlineData("#2C64B8")]
    [InlineData("#6E3CBC")]
    [InlineData("#2E8B57")]
    public void Other_colours_light_buttons_in_the_colour(string hex)
        => Assert.False(ThemePalette.IsNearMuteRed(hex));

    [Theory]
    [InlineData("#6e3cbc", true, "#6E3CBC")]
    [InlineData("6E3CBC", true, "#6E3CBC")]
    [InlineData(" #2c64b8 ", true, "#2C64B8")]
    [InlineData("#6E3CB", false, null)]
    [InlineData("purple", false, null)]
    [InlineData("#GG0000", false, null)]
    [InlineData("", false, null)]
    public void Colour_codes_are_checked_and_tidied(string text, bool ok, string? expected)
    {
        Assert.Equal(ok, ThemePalette.TryNormalize(text, out string hex));
        if (ok) Assert.Equal(expected, hex);
    }

    [Fact]
    public void Settings_from_older_versions_keep_the_dark_look_and_the_choice_round_trips()
    {
        var old = JsonSerializer.Deserialize<AppSettings>("""{ "SampleRate": 768000, "Locked": true }""", Json)!;
        old.NormalizeTheme();
        Assert.Equal(AppTheme.Dark, old.Theme);
        Assert.Equal(ThemePalette.DefaultColor, old.ThemeColor);

        var saved = JsonSerializer.Serialize(new AppSettings { Theme = AppTheme.Color, ThemeColor = "#6E3CBC" }, Json);
        var back = JsonSerializer.Deserialize<AppSettings>(saved, Json)!;
        Assert.Equal(AppTheme.Color, back.Theme);
        Assert.Equal("#6E3CBC", back.ThemeColor);
    }

    [Theory]
    [InlineData("DarkRed", "Red")]
    [InlineData("DarkBlue", "Blue")]
    public void Test_build_themes_load_as_the_colour_theme_and_keep_every_other_setting(string saved, string preset)
    {
        // What a 0.2 test build wrote (the user's real file had "Theme": "DarkRed").
        string json = $$"""
            { "SampleRate": 768000, "Latency": "Normal", "Resampler": "Best",
              "Advanced": { "BlockMs": 2.6666666666666665 }, "AutoStartEngine": true, "Theme": "{{saved}}" }
            """;
        var s = JsonSerializer.Deserialize<AppSettings>(json, Json)!;
        s.NormalizeTheme();
        Assert.Equal(AppTheme.Color, s.Theme);
        Assert.Equal(ThemePalette.PresetHex(preset), s.ThemeColor);
        Assert.Equal(768000, s.SampleRate);
        Assert.Equal(2.6666666666666665, s.Advanced!.BlockMs);
    }

    [Fact]
    public void A_damaged_colour_falls_back_to_the_default()
    {
        var s = new AppSettings { Theme = AppTheme.Color, ThemeColor = "not a colour" };
        s.NormalizeTheme();
        Assert.Equal(ThemePalette.DefaultColor, s.ThemeColor);
    }
}
