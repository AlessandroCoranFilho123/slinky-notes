using System;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Threading;

namespace SlinkyNotes;

/// <summary>
/// Hosts one <see cref="DialogCard"/> at a time inside a window (added as the top
/// layer of MainWindow's root panel): smoke layer, centered rounded card, and the
/// input/keyboard blocking a modal needs. <see cref="DialogCoordinator"/> is the
/// only intended caller; the headless tests use it directly to drive dialogs
/// without a separate window.
/// </summary>
public sealed partial class DialogHost : UserControl
{
    public DialogHost()
    {
        InitializeComponent();
    }

    private DialogCard? current;

    /// <summary>True while a card is being shown through this host.</summary>
    public bool IsOpen => current is not null;

    /// <summary>The card currently shown (internal for the headless tests).</summary>
    internal DialogCard? CurrentCard => current;

    public async Task ShowAsync(DialogCard card)
    {
        if (current is not null)
        {
            throw new InvalidOperationException("DialogHost already shows a dialog.");
        }

        current = card;
        CardHost.Content = card;
        RootGrid.IsVisible = true;

        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnClosed(object? sender, EventArgs e)
        {
            card.DialogClosed -= OnClosed;
            closed.TrySetResult();
        }

        card.DialogClosed += OnClosed;

        // Focus inside the card after layout so Enter/Esc land on the dialog and
        // not on whatever had focus behind the overlay.
        Dispatcher.UIThread.Post(card.FocusForOpen, DispatcherPriority.Background);

        try
        {
            await closed.Task;
        }
        finally
        {
            card.DialogClosed -= OnClosed;
            CardHost.Content = null;
            RootGrid.IsVisible = false;
            current = null;
        }
    }

    /// <summary>Smoke click = WinUI light dismiss (ContentDialogResult.None).</summary>
    private void Smoke_PointerPressed(object? sender, PointerPressedEventArgs e)
        => current?.LightDismiss();

    /// <summary>
    /// Swallow every key the dialog did not consume so shortcuts behind the overlay
    /// (Ctrl+T, Ctrl+N, ...) cannot fire while a modal is up. Tab/Shift+Tab must
    /// keep bubbling: window-level focus navigation handles them after this point.
    /// </summary>
    private void RootGrid_KeyDown(object? sender, KeyEventArgs e)
    {
        if (!e.Handled && e.Key != Key.Tab)
        {
            e.Handled = true;
        }
    }
}