using System;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using SlinkyNotes.Core;

namespace SlinkyNotes;

/// <summary>
/// Settings dialog shown before printing: orientation, margins (inches) and
/// scale (%), mirroring the WinUI ContentDialog "Configurações de impressão"
/// (orientation radios, NumberBox 0-3 step 0.25, Slider 25-200 step 5, "Imprimir"
/// as the default/accent button on the left and "Cancelar" neutral on the right).
/// Hosted in-window by <see cref="DialogHost"/> like every other modal.
/// </summary>
public sealed partial class PrintSettingsDialog : DialogCard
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

        PortraitRadio.IsChecked = !this.initial.Landscape;
        LandscapeRadio.IsChecked = this.initial.Landscape;
        MarginBox.Value = (decimal)Math.Clamp(this.initial.MarginInches, 0, 3);
        ScaleSlider.Value = Math.Clamp(this.initial.ScalePercent, 25, 200);
        UpdateScaleText();

        // WinUI: DefaultButton = Primary ("Imprimir") wears the accent style;
        // "Cancelar" is the neutral close button and the Esc target.
        DefaultButton = PrintButton;
        CloseButton = CancelButton;
        PrintButton.Classes.Set("dialogAccent", true);
        PrintButton.Classes.Set("dialogNeutral", false);
        CancelButton.Classes.Set("dialogAccent", false);
        CancelButton.Classes.Set("dialogNeutral", true);
    }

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

    public override void LightDismiss()
    {
        Result = null;
        RaiseClosed();
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => LightDismiss();

    private void PrintButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = BuildSettings();
        RaiseClosed();
    }

    private void CancelButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = null;
        RaiseClosed();
    }
}