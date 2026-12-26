using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SlinkyNotes.Services;

namespace SlinkyNotes;

public sealed partial class ThemeWindow : Window
{
    public ThemeWindow()
    {
        InitializeComponent();

        RequestedThemeVariant = ThemeService.Instance.Variant;
        SelectRadioForCurrentTheme();

        ThemeService.Instance.ThemeChanged += OnThemeChanged;

        // Unsubscribe when this window closes, so short-lived ThemeWindow
        // instances don't pile up as listeners on the long-lived singleton.
        Closed += (_, _) => ThemeService.Instance.ThemeChanged -= OnThemeChanged;

        try
        {
            Icon = new WindowIcon(new Bitmap(AssetLoader.Open(new Uri("avares://SlinkyNotes/Assets/AppIcon.png"))));
        }
        catch
        {
            // Icon is cosmetic; never block a window on it.
        }
    }

    private void SelectRadioForCurrentTheme()
    {
        RadioButton radio = ThemeService.Instance.Current switch
        {
            AppTheme.LightDefault => LightDefaultRadio,
            AppTheme.LightYellowish => LightYellowishRadio,
            AppTheme.DarkDefault => DarkDefaultRadio,
            AppTheme.DarkBluish => DarkBluishRadio,
            AppTheme.DarkDracula => DarkDraculaRadio,
            _ => LightDefaultRadio
        };
        radio.IsChecked = true;
    }

    private void ThemeRadio_IsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        if (sender is RadioButton { IsChecked: true, Tag: string tagName }
            && Enum.TryParse<AppTheme>(tagName, out var theme))
        {
            ThemeService.Instance.Apply(theme);
        }
    }

    private void OnThemeChanged(object? sender, EventArgs e)
        => RequestedThemeVariant = ThemeService.Instance.Variant;
}
