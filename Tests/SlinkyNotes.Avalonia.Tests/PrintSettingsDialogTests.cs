using System;
using Avalonia.Controls;
using SlinkyNotes.Core;

namespace SlinkyNotes.Avalonia.Tests;

public sealed class PrintSettingsDialogTests : AvaloniaUiTest
{
    [AvaloniaFact]
    public void Defaults_MatchWinUI()
    {
        var dialog = new PrintSettingsDialog();

        Assert.True(dialog.PortraitRadio.IsChecked);
        Assert.False(dialog.LandscapeRadio.IsChecked);

        var settings = dialog.BuildSettings();
        Assert.False(settings.Landscape);
        Assert.Equal(1.0, settings.MarginInches);
        Assert.Equal(100.0, settings.ScalePercent);
        Assert.Equal("100%", dialog.ScaleValueText.Text);
    }

    [AvaloniaFact]
    public void InitialSettings_AreReflectedInControls()
    {
        var dialog = new PrintSettingsDialog(new PrintSettings
        {
            Landscape = true,
            MarginInches = 0.5,
            ScalePercent = 150,
        });

        Assert.False(dialog.PortraitRadio.IsChecked);
        Assert.True(dialog.LandscapeRadio.IsChecked);

        var settings = dialog.BuildSettings();
        Assert.True(settings.Landscape);
        Assert.Equal(0.5, settings.MarginInches);
        Assert.Equal(150.0, settings.ScalePercent);
        Assert.Equal("150%", dialog.ScaleValueText.Text);
    }

    [AvaloniaFact]
    public void PrintButton_ProducesResultAndCloses()
    {
        var dialog = Show(new PrintSettingsDialog());
        dialog.LandscapeRadio.IsChecked = true;
        dialog.MarginBox.Value = 0.25m;
        dialog.ScaleSlider.Value = 125;

        Click(dialog.PrintButton);
        Pump();

        Assert.NotNull(dialog.Result);
        Assert.True(dialog.Result!.Landscape);
        Assert.Equal(0.25, dialog.Result.MarginInches);
        Assert.Equal(125.0, dialog.Result.ScalePercent);
        Assert.False(dialog.IsVisible);
    }

    [AvaloniaFact]
    public void CancelButton_LeavesResultNullAndCloses()
    {
        var dialog = Show(new PrintSettingsDialog());

        Click(dialog.CancelButton);
        Pump();

        Assert.Null(dialog.Result);
        Assert.False(dialog.IsVisible);
    }
}
