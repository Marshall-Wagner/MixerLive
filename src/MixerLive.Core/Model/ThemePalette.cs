using System.Globalization;

namespace MixerLive.Core.Model;

/// <summary>
/// Builds the "Dark with a colour" theme from one colour. Panel and text-box edges, faders and headings take the
/// colour; everything else is a near-black base lightly tinted toward it. Text colours are lightened until they
/// reach <see cref="TextContrast"/>, so any colour stays readable. A colour close to MUTE's red makes buttons that
/// are on light up white instead, so a routed channel never looks muted.
/// The keys match Themes/Dark.xaml in the app (a test checks this).
/// </summary>
public static class ThemePalette
{
    public sealed record Preset(string Name, string Hex);

    /// <summary>Colours offered as swatches. Red is a deep red on purpose (asked for darker than the first try).</summary>
    public static IReadOnlyList<Preset> Presets { get; } =
    [
        new("Blue", "#2C64B8"),
        new("Red", "#861A2A"),
        new("Purple", "#6E3CBC"),
        new("Green", "#2E8B57"),
        new("Teal", "#1C8C8C"),
        new("Orange", "#C0601C"),
        new("Pink", "#B8407E")
    ];

    public const string DefaultColor = "#2C64B8";

    /// <summary>Minimum contrast for text (WCAG AA for normal text).</summary>
    public const double TextContrast = 4.5;

    /// <summary>Minimum contrast between a button that is on and one that is off.</summary>
    public const double ActiveButtonContrast = 2.0;

    public static string PresetHex(string name)
        => Presets.FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Hex ?? DefaultColor;

    /// <summary>Accepts "#RRGGBB" or "RRGGBB" (any case) and returns "#RRGGBB" in upper case.</summary>
    public static bool TryNormalize(string? text, out string hex)
    {
        hex = DefaultColor;
        if (string.IsNullOrWhiteSpace(text)) return false;
        string t = text.Trim().TrimStart('#');
        if (t.Length != 6 || !int.TryParse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out _)) return false;
        hex = "#" + t.ToUpperInvariant();
        return true;
    }

    /// <summary>The full palette (key to "#RRGGBB") for "Dark with a colour".</summary>
    public static IReadOnlyDictionary<string, string> DarkWithColor(string hex)
    {
        if (!TryNormalize(hex, out hex)) hex = DefaultColor;
        var c = Rgb.Parse(hex);

        // Near-black base, tinted a little toward the colour.
        var bg = Rgb.Parse("#0E0E10").Mix(c, 0.05);
        var panel = Rgb.Parse("#18181B").Mix(c, 0.06);
        var control = Rgb.Parse("#232429").Mix(c, 0.07);
        var hover = Rgb.Parse("#2F3137").Mix(c, 0.08);
        var input = Rgb.Parse("#0F0F11").Mix(c, 0.04);
        var panelBorder = Rgb.Parse("#3A3B41").Mix(c, 0.12);
        var track = Rgb.Parse("#45474E").Mix(c, 0.10);

        var text = Rgb.Parse("#E8E8EA").EnsureContrast(hover, TextContrast);
        var muted = Rgb.Parse("#9A9CA3").EnsureContrast(panel, TextContrast);
        var meterLabel = Rgb.Parse("#ADB0B7").EnsureContrast(panel, TextContrast);

        // Buttons that are on: the colour itself with white or near-black text, whichever reads; white-lit for reds.
        Rgb accent, accentText;
        if (IsNearMuteRed(c))
        {
            accent = Rgb.Parse("#E8E4E5");
            accentText = Rgb.Parse("#141213");
        }
        else
        {
            accent = c.EnsureContrast(control, ActiveButtonContrast);
            accentText = Rgb.White;
            for (int i = 0; i < 40; i++)
            {
                double onWhite = Rgb.White.Contrast(accent), onInk = Rgb.Ink.Contrast(accent);
                if (onWhite >= TextContrast) { accentText = Rgb.White; break; }
                if (onInk >= TextContrast) { accentText = Rgb.Ink; break; }
                accent = onWhite >= onInk ? accent.Mix(Rgb.Black, 0.05) : accent.Mix(Rgb.White, 0.05);
            }
        }
        // MUTE: a red that the button text (white or near-black) reads on.
        var danger = accentText == Rgb.White ? Rgb.Parse("#D23238") : Rgb.Parse("#E5484D");

        return new Dictionary<string, string>
        {
            ["BgBrush"] = bg.Hex,
            ["PanelBrush"] = panel.Hex,
            ["PanelBorderBrush"] = panelBorder.Hex,
            ["FrameBrush"] = c.Hex,
            ["InputBorderBrush"] = c.Hex,
            ["TextBrush"] = text.Hex,
            ["MutedTextBrush"] = muted.Hex,
            ["AccentBrush"] = accent.Hex,
            ["AccentTextBrush"] = accentText.Hex,
            ["HeadingBrush"] = c.EnsureContrast(panel, TextContrast).Hex,
            ["DangerBrush"] = danger.Hex,
            ["DangerTextBrush"] = Rgb.Parse("#FF7A7F").EnsureContrast(panel, TextContrast).Hex,
            ["OkBrush"] = Rgb.Parse("#4CC38A").EnsureContrast(panel, TextContrast).Hex,
            ["WarnBrush"] = Rgb.Parse("#F5A524").EnsureContrast(panel, TextContrast).Hex,
            ["ControlBrush"] = control.Hex,
            ["ControlHoverBrush"] = hover.Hex,
            ["InputBrush"] = input.Hex,
            ["FaderFillBrush"] = c.EnsureContrast(panel, 2.2).Hex,
            ["FaderTrackBrush"] = track.Hex,
            ["BannerBrush"] = "#3E2A0C",
            ["BannerBorderBrush"] = "#6B4A14",
            ["MeterLabelBrush"] = meterLabel.Hex,
            ["ScaleLabelBrush"] = muted.Hex
        };
    }

    /// <summary>True for saturated colours within 20° of red, where a coloured "on" button would look like MUTE.</summary>
    public static bool IsNearMuteRed(string hex) => TryNormalize(hex, out hex) && IsNearMuteRed(Rgb.Parse(hex));

    private static bool IsNearMuteRed(Rgb c)
    {
        var (h, s, l) = c.Hsl();
        return s >= 0.3 && l is > 0.1 and < 0.9 && (h >= 340 || h <= 20);
    }

    /// <summary>WCAG contrast ratio between two "#RRGGBB" colours.</summary>
    public static double Contrast(string a, string b) => Rgb.Parse(a).Contrast(Rgb.Parse(b));

    private readonly record struct Rgb(double R, double G, double B)
    {
        public static readonly Rgb White = new(1, 1, 1);
        public static readonly Rgb Black = new(0, 0, 0);
        public static readonly Rgb Ink = Parse("#141414");

        public static Rgb Parse(string hex)
        {
            string t = hex.TrimStart('#');
            int v = int.Parse(t, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            return new Rgb(((v >> 16) & 0xFF) / 255.0, ((v >> 8) & 0xFF) / 255.0, (v & 0xFF) / 255.0);
        }

        public string Hex => $"#{Byte(R):X2}{Byte(G):X2}{Byte(B):X2}";

        private static int Byte(double x) => (int)Math.Round(Math.Clamp(x, 0, 1) * 255);

        /// <summary>Rounded to whole 8-bit values, so what is measured is what is drawn.</summary>
        private Rgb Quantized => new(Byte(R) / 255.0, Byte(G) / 255.0, Byte(B) / 255.0);

        public Rgb Mix(Rgb other, double t) => new Rgb(R + (other.R - R) * t, G + (other.G - G) * t, B + (other.B - B) * t).Quantized;

        public double Luminance
        {
            get
            {
                static double Lin(double x) => x <= 0.03928 ? x / 12.92 : Math.Pow((x + 0.055) / 1.055, 2.4);
                return 0.2126 * Lin(R) + 0.7152 * Lin(G) + 0.0722 * Lin(B);
            }
        }

        public double Contrast(Rgb other)
        {
            double a = Luminance, b = other.Luminance;
            return (Math.Max(a, b) + 0.05) / (Math.Min(a, b) + 0.05);
        }

        /// <summary>
        /// Lightens (on a dark background) or darkens (on a light one) until the contrast is reached. It changes
        /// the HSL lightness and keeps hue and saturation, so a deep red becomes a clear red, not a greyish pink.
        /// </summary>
        public Rgb EnsureContrast(Rgb background, double min)
        {
            var c = Quantized;
            if (c.Contrast(background) >= min) return c;
            bool lighten = background.Luminance < 0.18;
            var (h, s, l) = Hsl();
            for (int i = 0; i < 60; i++)
            {
                l = Math.Clamp(l + (lighten ? 0.015 : -0.015), 0, 1);
                c = FromHsl(h, s, l);
                if (c.Contrast(background) >= min) return c;
            }
            return lighten ? White : Black;
        }

        public static Rgb FromHsl(double h, double s, double l)
        {
            double q = l < 0.5 ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
            double Channel(double t)
            {
                t = (t % 1 + 1) % 1;
                return t < 1 / 6.0 ? p + (q - p) * 6 * t
                     : t < 0.5 ? q
                     : t < 2 / 3.0 ? p + (q - p) * (2 / 3.0 - t) * 6
                     : p;
            }
            double hh = h / 360;
            return new Rgb(Channel(hh + 1 / 3.0), Channel(hh), Channel(hh - 1 / 3.0)).Quantized;
        }

        public (double H, double S, double L) Hsl()
        {
            double max = Math.Max(R, Math.Max(G, B)), min = Math.Min(R, Math.Min(G, B));
            double l = (max + min) / 2, d = max - min;
            if (d < 1e-9) return (0, 0, l);
            double s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
            double h = max == R ? (G - B) / d % 6 : max == G ? (B - R) / d + 2 : (R - G) / d + 4;
            h *= 60;
            if (h < 0) h += 360;
            return (h, s, l);
        }
    }
}
