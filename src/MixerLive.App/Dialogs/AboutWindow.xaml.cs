using System;
using System.Reflection;
using System.Windows;

namespace MixerLive.App.Dialogs;

/// <summary>About: app name, version, main features and credits.</summary>
public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        Themes.ThemeManager.Attach(this);   // title bar follows the theme
        LoadVersionInfo();
    }

    private void LoadVersionInfo()
    {
        try
        {
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            VersionText.Text = $"Version {version?.Major}.{version?.Minor}.{version?.Build}";   // e.g. "Version 0.2.0"
        }
        catch (Exception)
        {
            VersionText.Text = "Version unknown";
        }
    }

    private void Ok_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
