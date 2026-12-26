using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using SlinkyNotes.Services;

namespace SlinkyNotes;

/// <summary>
/// Cross-platform replacement for the WinUI ContentDialog: a small modal window
/// with a title, a message and up to three buttons (primary / secondary / OK).
/// Mirrors ContentDialog semantics — Enter triggers the default button, Esc
/// triggers the close button, and closing any other way yields <see cref="DialogResult.None"/>.
/// </summary>
public sealed partial class MessageDialog : Window
{
    public DialogResult Result { get; private set; } = DialogResult.None;

    /// <summary>
    /// Parameterless constructor required by the XAML runtime loader (AVLN3001);
    /// the app itself always uses the full constructor below.
    /// </summary>
    public MessageDialog() : this(string.Empty, string.Empty)
    {
    }

    public MessageDialog(
        string title,
        string message,
        string? primaryText = null,
        string? secondaryText = null,
        string closeText = "OK",
        bool primaryIsDefault = false)
    {
        InitializeComponent();

        Title = title;
        TitleText.Text = title;
        MessageText.Text = message;
        OkButton.Content = closeText;
        RequestedThemeVariant = ThemeService.Instance.Variant;
        ThemeService.Instance.ThemeChanged += OnThemeChanged;
        Closed += (_, _) => ThemeService.Instance.ThemeChanged -= OnThemeChanged;

        try
        {
            Icon = new WindowIcon(new Bitmap(AssetLoader.Open(new Uri("avares://SlinkyNotes/Assets/AppIcon.png"))));
        }
        catch
        {
            // Icon is cosmetic; never block a dialog on it.
        }

        if (primaryText is not null)
        {
            PrimaryButton.Content = primaryText;
            PrimaryButton.IsVisible = true;
            PrimaryButton.IsDefault = primaryIsDefault;
        }

        if (secondaryText is not null)
        {
            SecondaryButton.Content = secondaryText;
            SecondaryButton.IsVisible = true;
        }

        // Esc always maps to the close button (WinUI: CloseButtonText / dismiss).
        OkButton.IsCancel = true;
        OkButton.IsDefault = primaryText is null || !primaryIsDefault;
    }

    private void OnThemeChanged(object? sender, EventArgs e)
        => RequestedThemeVariant = ThemeService.Instance.Variant;

    private void PrimaryButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = DialogResult.Primary;
        Close();
    }

    private void SecondaryButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = DialogResult.Secondary;
        Close();
    }

    private void OkButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = DialogResult.Close;
        Close();
    }
}
