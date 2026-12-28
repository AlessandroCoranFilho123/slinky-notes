using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace SlinkyNotes;

/// <summary>
/// Settings dialog shown before printing: orientation, margins (inches) and
/// scale (%), mirroring the WinUI ContentDialog "Configurações de impressão".
/// </summary>
public sealed partial class PrintSettingsDialog : Window
{
    private readonly PrintSettings initial;

    /// <summary>Chosen settings when "Imprimir" is pressed; null when cancelled.</summary>
    public PrintSettings? Result { get; private set; }

    /// <summary>Parameterless constructor required by the XAML runtime loader (AVLN3001).</summary>
    public PrintSettingsDialog() : this(new PrintSettings())
    {
    }

    public PrintSettingsDialog(PrintSettings initial)
    {
        this.initial = initial?.Clone() ?? new PrintSettings();
        InitializeComponent();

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

        PortraitRadio.IsChecked = !this.initial.Landscape;
        LandscapeRadio.IsChecked = this.initial.Landscape;
        MarginBox.Value = (decimal)Math.Clamp(this.initial.MarginInches, 0, 3);
        ScaleSlider.Value = Math.Clamp(this.initial.ScalePercent, 25, 200);
        UpdateScaleText();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
        => RequestedThemeVariant = ThemeService.Instance.Variant;

    private void ScaleSlider_ValueChanged(object? sender, RangeBaseValueChangedEventArgs e)
        => UpdateScaleText();

    private void UpdateScaleText()
    {
        if (ScaleValueText is not null)
        {
            ScaleValueText.Text = $"{Math.Round(ScaleSlider.Value):0}%";
        }
    }

    /// <summary>Current values as a settings object (internal for the headless tests).</summary>
    internal PrintSettings BuildSettings()
    {
        var margin = MarginBox.Value is decimal value ? (double)value : initial.MarginInches;
        return new PrintSettings
        {
            Landscape = LandscapeRadio.IsChecked == true,
            MarginInches = double.IsNaN(margin) ? initial.MarginInches : Math.Clamp(margin, 0, 3),
            ScalePercent = Math.Clamp(ScaleSlider.Value, 25, 200),
        };
    }

    private void PrintButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = BuildSettings();
        Close();
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = null;
        Close();
    }
}
