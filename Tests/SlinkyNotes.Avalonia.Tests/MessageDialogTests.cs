using Avalonia.Controls;
using Avalonia.Interactivity;
using SlinkyNotes.Services;

namespace SlinkyNotes.Avalonia.Tests;

public sealed class MessageDialogTests : IDisposable
{
    private readonly string originalTheme;

    public MessageDialogTests()
    {
        originalTheme = ThemeService.Instance.Current.ToString();
    }

    public void Dispose()
    {
        var original = Enum.Parse<AppTheme>(originalTheme);
        if (ThemeService.Instance.Current != original)
        {
            ThemeService.Instance.Apply(original);
        }

        GC.SuppressFinalize(this);
    }

    private static void ClickClose(MessageDialog dialog)
    {
        if (dialog.PrimaryButton.IsVisible)
        {
            dialog.PrimaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        else if (dialog.SecondaryButton.IsVisible)
        {
            dialog.SecondaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
        else
        {
            dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        }
    }

    [AvaloniaFact]
    public void InfoDialog_HasOnlyOkButtonDefaultAndCancel()
    {
        var dialog = new MessageDialog("Impressão", "A impressão não está disponível neste dispositivo.");

        Assert.Equal("Impressão", dialog.Title);
        Assert.Equal("Impressão", dialog.TitleText.Text);
        Assert.Equal("A impressão não está disponível neste dispositivo.", dialog.MessageText.Text);
        Assert.False(dialog.PrimaryButton.IsVisible);
        Assert.False(dialog.SecondaryButton.IsVisible);
        Assert.Equal("OK", dialog.OkButton.Content);
        Assert.True(dialog.OkButton.IsDefault);
        Assert.True(dialog.OkButton.IsCancel);
    }

    [AvaloniaFact]
    public void ThreeButtonDialog_WiresTextsAndDefaults()
    {
        var dialog = new MessageDialog(
            "Alterações não salvas",
            "Deseja salvar as alterações em \"Sem título\" antes de continuar?",
            primaryText: "Salvar",
            secondaryText: "Não salvar",
            closeText: "Cancelar",
            primaryIsDefault: true);

        Assert.True(dialog.PrimaryButton.IsVisible);
        Assert.Equal("Salvar", dialog.PrimaryButton.Content);
        Assert.True(dialog.PrimaryButton.IsDefault);
        Assert.True(dialog.SecondaryButton.IsVisible);
        Assert.Equal("Não salvar", dialog.SecondaryButton.Content);
        Assert.Equal("Cancelar", dialog.OkButton.Content);
        Assert.False(dialog.OkButton.IsDefault);
        Assert.True(dialog.OkButton.IsCancel);
    }

    [AvaloniaFact]
    public void ClickingPrimary_ClosesWithPrimaryResult()
    {
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        dialog.Show();

        ClickClose(dialog);

        Assert.Equal(DialogResult.Primary, dialog.Result);
        Assert.False(dialog.IsVisible);
    }

    [AvaloniaFact]
    public void ClickingSecondary_ClosesWithSecondaryResult()
    {
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        dialog.Show();

        dialog.SecondaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(DialogResult.Secondary, dialog.Result);
        Assert.False(dialog.IsVisible);
    }

    [AvaloniaFact]
    public void ClickingClose_ClosesWithCloseResult()
    {
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        dialog.Show();

        dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

        Assert.Equal(DialogResult.Close, dialog.Result);
        Assert.False(dialog.IsVisible);
    }
}
