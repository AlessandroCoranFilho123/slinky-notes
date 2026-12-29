using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SlinkyNotes.Core;
using SlinkyNotes.Services;

namespace SlinkyNotes;

/// <summary>
/// Theme picker shown as an in-window modal card (DialogHost) instead of the old
/// ThemeWindow: a separate window could float above any dialog open in the main
/// window, and the product request was "no window over modals". Radios apply the
/// theme immediately (same semantics as the old window); the X button closes
/// without touching the theme.
/// </summary>
public sealed partial class ThemeDialog : DialogCard
{
    public ThemeDialog()
    {
        InitializeComponent();
        SelectRadioForCurrentTheme();

        // Esc closes the card (same mapping as the other dialogs).
        CloseButton = DismissButton;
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

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => RaiseClosed();

    public override void LightDismiss() => RaiseClosed();
}