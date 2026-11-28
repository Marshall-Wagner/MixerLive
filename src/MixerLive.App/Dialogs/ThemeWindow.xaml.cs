using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using MixerLive.App.Themes;
using MixerLive.Core.Model;

namespace MixerLive.App.Dialogs;

/// <summary>
/// "Theme...": Dark, Dark with a colour (presets or any #RRGGBB), Light, Match Windows. Every change is shown on
/// the open windows at once; Cancel restores the theme the window was opened with. <see cref="ResultMode"/> and
/// <see cref="ResultColor"/> hold the choice after OK.
/// </summary>
public partial class ThemeWindow : Window
{
    private readonly AppTheme _originalMode;
    private readonly string _originalColor;
    private readonly List<Button> _swatches = new();
    private bool _ready;

    public AppTheme ResultMode { get; private set; }
    public string ResultColor { get; private set; }

    public ThemeWindow(AppTheme mode, string color)
    {
        InitializeComponent();
        ThemeManager.Attach(this);   // title bar follows the theme

        _originalMode = mode;
        _originalColor = color;
        ResultMode = mode;
        ResultColor = color;

        foreach (var preset in ThemePalette.Presets)
        {
            var swatch = new Button
            {
                Style = (Style)Resources["Swatch"],
                Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(preset.Hex)),
                ToolTip = $"{preset.Name} ({preset.Hex})",
                Tag = preset.Hex
            };
            swatch.Click += Swatch_Click;
            _swatches.Add(swatch);
            Swatches.Children.Add(swatch);
        }
        HexBox.Text = color;

        (mode switch
        {
            AppTheme.Light => LightOption,
            AppTheme.System => SystemOption,
            AppTheme.Color or AppTheme.DarkBlue or AppTheme.DarkRed => ColorOption,
            _ => DarkOption
        }).IsChecked = true;

        _ready = true;
        MarkSelectedSwatch();
        Closed += (_, _) =>
        {
            if (DialogResult != true) ThemeManager.Apply(_originalMode, _originalColor);   // Cancel, Esc or the X
        };
    }

    private void Option_Checked(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        ResultMode = sender == LightOption ? AppTheme.Light
            : sender == SystemOption ? AppTheme.System
            : sender == ColorOption ? AppTheme.Color
            : AppTheme.Dark;
        Preview();
    }

    private void Swatch_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string hex }) return;
        PickColor(hex);
    }

    private void HexBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        TryHexBox();
        e.Handled = true;   // Enter tries the colour; it does not press OK
    }

    private void HexBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (HexBox.Text.Trim() != ResultColor) TryHexBox();
    }

    private bool TryHexBox()
    {
        if (!ThemePalette.TryNormalize(HexBox.Text, out string hex))
        {
            HexHint.Text = "Use #RRGGBB, e.g. #6E3CBC";
            HexHint.SetResourceReference(TextBlock.ForegroundProperty, "DangerTextBrush");
            return false;
        }
        PickColor(hex);
        return true;
    }

    private void PickColor(string hex)
    {
        ResultColor = hex;
        HexBox.Text = hex;
        HexHint.Text = "e.g. #6E3CBC, then Enter";
        HexHint.SetResourceReference(TextBlock.ForegroundProperty, "MutedTextBrush");
        MarkSelectedSwatch();
        if (ColorOption.IsChecked == true)
        {
            ResultMode = AppTheme.Color;
            Preview();
        }
        else
        {
            ColorOption.IsChecked = true;   // Option_Checked previews
        }
    }

    /// <summary>The chosen preset gets a thick outline in the text colour.</summary>
    private void MarkSelectedSwatch()
    {
        foreach (var s in _swatches)
        {
            bool selected = string.Equals((string)s.Tag, ResultColor, StringComparison.OrdinalIgnoreCase);
            s.BorderThickness = new Thickness(selected ? 2.5 : 1);
            s.SetResourceReference(BorderBrushProperty, selected ? "TextBrush" : "PanelBorderBrush");
        }
    }

    private void Preview() => ThemeManager.Apply(ResultMode, ResultColor);

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        if (HexBox.Text.Trim() != ResultColor && ColorOption.IsChecked == true && !TryHexBox()) return;
        DialogResult = true;
    }
}
