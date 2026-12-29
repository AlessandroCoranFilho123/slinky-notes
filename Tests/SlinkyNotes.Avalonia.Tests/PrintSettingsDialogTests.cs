using System;
using Avalonia.Controls;
using Avalonia.Interactivity;
using SlinkyNotes.Core;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// PrintSettingsDialog is an in-window card hosted by <see cref="DialogHost"/>
/// (ContentDialog parity: no window of its own), so the button tests drive it
/// through the host instead of Show()/IsVisible on a Window.
/// </summary>
public sealed class PrintSettingsDialogTests : AvaloniaUiTest
{
    private DialogHost ShowHost(Window window)
    {
        var host = new DialogHost();
        window.Content = host;
        Show(window);
        return host;
    }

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
    public void Buttons_MirrorWinuiLayoutAndRoles()
    {
        var dialog = new PrintSettingsDialog();

        // WinUI command grid: Primary ("Imprimir") in the left column with the
        // accent style, Close ("Cancelar") in the right one, neutral.
        Assert.Same(dialog.PrintButton, dialog.DefaultButton);
        Assert.Same(dialog.CancelButton, dialog.CloseButton);
        Assert.Contains("dialogAccent", dialog.PrintButton.Classes);
        Assert.Contains("dialogNeutral", dialog.CancelButton.Classes);
        Assert.Equal(0, Grid.GetColumn(dialog.PrintButton));
        Assert.Equal(4, Grid.GetColumn(dialog.CancelButton));
    }

    [AvaloniaFact]
    public void PrintButton_ProducesResultAndClosesHost()
    {
        var window = new Window { Width = 900, Height = 600 };
        var host = ShowHost(window);
        var dialog = new PrintSettingsDialog();
        var task = host.ShowAsync(dialog);
        Pump();

        dialog.LandscapeRadio.IsChecked = true;
        dialog.MarginBox.Value = 0.25m;
        dialog.ScaleSlider.Value = 125;

        Click(dialog.PrintButton);
        Pump();

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.NotNull(dialog.Result);
        Assert.True(dialog.Result!.Landscape);
        Assert.Equal(0.25, dialog.Result.MarginInches);
        Assert.Equal(125.0, dialog.Result.ScalePercent);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void CancelButton_LeavesResultNullAndClosesHost()
    {
        var window = new Window { Width = 900, Height = 600 };
        var host = ShowHost(window);
        var dialog = new PrintSettingsDialog();
        var task = host.ShowAsync(dialog);
        Pump();

        Click(dialog.CancelButton);
        Pump();

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Null(dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void DismissButton_LeavesResultNullAndClosesHost()
    {
        var window = new Window { Width = 900, Height = 600 };
        var host = ShowHost(window);
        var dialog = new PrintSettingsDialog();
        var task = host.ShowAsync(dialog);
        Pump();

        dialog.DismissButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Null(dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void SmokeClick_DismissesWithNullResult()
    {
        var window = new Window { Width = 900, Height = 600 };
        var host = ShowHost(window);
        var dialog = new PrintSettingsDialog();
        var task = host.ShowAsync(dialog);
        Pump();

        dialog.LightDismiss();
        Pump();

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Null(dialog.Result);
        Assert.False(host.IsOpen);
    }
}