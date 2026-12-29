using System;
using System.Collections.Generic;
using System.IO;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using SlinkyNotes.Core;
using SlinkyNotes.Services;
using Xunit;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// MessageDialog is now an in-window card hosted by <see cref="DialogHost"/> (the
/// ContentDialog overlay), not a Window: these tests drive it through the host and
/// cover the WinUI button/default/close-button semantics the dialog replicates.
/// </summary>
public sealed class MessageDialogTests : IDisposable
{
    private readonly string directory;
    private readonly ThemeService previousInstance;
    private readonly List<Window> windows = new();

    public MessageDialogTests()
    {
        // Regra 6: instância isolada em pasta temporária (mesmo padrão dos
        // ThemeServiceTests) — nenhum teste de diálogo toca o settings.json do
        // usuário, mesmo se um teste futuro trocar o tema.
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-msgdlg-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        previousInstance = ThemeService.SwapForTests(new ThemeService(new AppServices(directory)));
    }

    public void Dispose()
    {
        foreach (var window in windows)
        {
            try
            {
                window.Close();
            }
            catch
            {
                // Headless session tears the window down anyway.
            }
        }

        ThemeService.SwapForTests(previousInstance);
        try { Directory.Delete(directory, recursive: true); } catch { }

        GC.SuppressFinalize(this);
    }

    private (DialogHost Host, Window Window) ShowHost()
    {
        var host = new DialogHost();
        var window = new Window { Content = host, Width = 900, Height = 600 };
        windows.Add(window);
        window.Show();
        window.Activate();
        TestInput.PumpRounds(5);
        return (host, window);
    }

    /// <summary>Press + pump: os testes de diálogo precisam do dispatcher assentado após cada tecla.</summary>
    private static void Press(Window window, PhysicalKey key, RawInputModifiers modifiers = RawInputModifiers.None)
    {
        TestInput.Press(window, key, modifiers);
        TestInput.PumpRounds(5);
    }

    [AvaloniaFact]
    public void InfoDialog_HasOnlyANeutralOkButton()
    {
        var dialog = new MessageDialog("Impressão", "A impressão não está disponível neste dispositivo.");

        Assert.Equal("Impressão", dialog.TitleText.Text);
        Assert.Equal("A impressão não está disponível neste dispositivo.", dialog.MessageText.Text);
        Assert.False(dialog.PrimaryButton.IsVisible);
        Assert.False(dialog.SecondaryButton.IsVisible);
        Assert.Equal("OK", dialog.OkButton.Content);

        // WinUI default-button mapping: a single-OK dialog has NO default button
        // (measured on the published app: its OK button is neutral, not accent).
        Assert.Null(dialog.DefaultButton);
        Assert.Same(dialog.OkButton, dialog.CloseButton);
        Assert.DoesNotContain("dialogAccent", dialog.OkButton.Classes);
        Assert.Contains("dialogNeutral", dialog.OkButton.Classes);
    }

    [AvaloniaFact]
    public void ThreeButtonDialog_WiresTextsAndPrimaryDefault()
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
        Assert.True(dialog.SecondaryButton.IsVisible);
        Assert.Equal("Não salvar", dialog.SecondaryButton.Content);
        Assert.Equal("Cancelar", dialog.OkButton.Content);

        Assert.Same(dialog.PrimaryButton, dialog.DefaultButton);
        Assert.Contains("dialogAccent", dialog.PrimaryButton.Classes);
        Assert.Contains("dialogNeutral", dialog.SecondaryButton.Classes);
        Assert.Contains("dialogNeutral", dialog.OkButton.Classes);
        Assert.Same(dialog.OkButton, dialog.CloseButton);

        // Three visible buttons expand the WinUI command grid: spacer 8 and the
        // middle column become star, giving three equal columns.
        var columns = dialog.CommandSpace.ColumnDefinitions;
        Assert.Equal(8, columns[1].Width.Value);
        Assert.Equal(1, columns[2].Width.Value);
    }

    [AvaloniaFact]
    public void CloseIsDefaultDialog_MakesTheCancelButtonAccent()
    {
        // The delete dialog sets DefaultButton = Close in WinUI: "Cancelar" wears
        // the accent style and Enter activates it.
        var dialog = new MessageDialog("Excluir arquivo", "m", primaryText: "Excluir", closeIsDefault: true);

        Assert.Same(dialog.OkButton, dialog.DefaultButton);
        Assert.Contains("dialogAccent", dialog.OkButton.Classes);
        Assert.Contains("dialogNeutral", dialog.PrimaryButton.Classes);
    }

    [AvaloniaFact]
    public void ClickingPrimary_ClosesWithPrimaryResult()
    {
        var (host, _) = ShowHost();
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        dialog.PrimaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TestInput.PumpRounds(5);

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Equal(DialogResult.Primary, dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void ClickingSecondary_ClosesWithSecondaryResult()
    {
        var (host, _) = ShowHost();
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        dialog.SecondaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TestInput.PumpRounds(5);

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Equal(DialogResult.Secondary, dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void ClickingClose_ClosesWithCloseResult()
    {
        var (host, _) = ShowHost();
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TestInput.PumpRounds(5);

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Equal(DialogResult.Close, dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void Escape_TriggersTheCloseButton()
    {
        var (host, window) = ShowHost();
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        Press(window, PhysicalKey.Escape);

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Equal(DialogResult.Close, dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void Enter_WithFocusOutsideActivatesTheDefaultButton()
    {
        var (host, window) = ShowHost();
        var dialog = new MessageDialog(
            "t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar", primaryIsDefault: true);
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        // Move focus off the default button (still inside the card) and press Enter.
        dialog.Focus();
        TestInput.PumpRounds(5);
        Press(window, PhysicalKey.Enter);

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Equal(DialogResult.Primary, dialog.Result);
    }

    [AvaloniaFact]
    public void DismissButton_ClosesWithNoneResult()
    {
        // The card has no title bar anymore: the X button is the explicit close
        // and behaves like the smoke click (DialogResult.None).
        var (host, _) = ShowHost();
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        dialog.DismissButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TestInput.PumpRounds(5);

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Equal(DialogResult.None, dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void Enter_WithoutDefaultButton_DoesNothingAndSmokeDismissesWithNone()
    {
        var (host, window) = ShowHost();
        var dialog = new MessageDialog("Impressão", "A impressão falhou.");
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        Press(window, PhysicalKey.Enter);
        Assert.False(task.IsCompleted);
        Assert.True(host.IsOpen);

        dialog.LightDismiss();
        TestInput.PumpRounds(5);

        Assert.True(task.IsCompleted);
        task.GetAwaiter().GetResult();
        Assert.Equal(DialogResult.None, dialog.Result);
        Assert.False(host.IsOpen);
    }

    [AvaloniaFact]
    public void OpenDialog_SwallowsKeysTheDialogDidNotConsume()
    {
        var (host, window) = ShowHost();
        var dialog = new MessageDialog("t", "m", primaryText: "Sim", secondaryText: "Não", closeText: "Cancelar");
        var task = host.ShowAsync(dialog);
        TestInput.PumpRounds(5);

        KeyEventArgs? seen = null;
        // handledEventsToo: the host swallows the key before it reaches the
        // window's normal handlers, so observe it at the end of the route.
        window.AddHandler(
            InputElement.KeyDownEvent,
            new EventHandler<KeyEventArgs>((s, e) => seen = e),
            RoutingStrategies.Bubble,
            true);
        Press(window, PhysicalKey.T, RawInputModifiers.Control);

        // The host must mark unrelated shortcuts handled so nothing behind the
        // overlay (Ctrl+T new tab, ...) reacts while the modal is up.
        Assert.NotNull(seen);
        Assert.True(seen!.Handled);

        dialog.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        TestInput.PumpRounds(5);
        Assert.True(task.IsCompleted);
        Assert.False(host.IsOpen);
    }
}