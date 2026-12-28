using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.LogicalTree;
using SlinkyNotes.Core;

namespace SlinkyNotes;

/// <summary>Which button closed a <see cref="MessageDialog"/> (mirrors WinUI ContentDialogResult).</summary>
public enum DialogResult
{
    None,
    Primary,
    Secondary,
    Close,
}

/// <summary>
/// Only one modal dialog at a time per process (each SlinkyNotes process owns a
/// single main window). The guard mirrors the WinUI DialogCoordinator: a second
/// request while a dialog is open is dropped instead of stacking dialogs.
///
/// Dialogs are shown through the owner window's <see cref="DialogHost"/> (the
/// in-window ContentDialog overlay), never as windows of their own - a window per
/// dialog is what gave every modal a minimize/maximize/close title bar the WinUI
/// app never had. The owner is resolved from the call site; when no host can be
/// found (exotic embedding) a chrome-less fallback window keeps the dialog usable.
/// </summary>
public static class DialogCoordinator
{
    private static int open;

    public static bool IsOpen => Volatile.Read(ref open) != 0;

    public static async Task<DialogResult?> ShowAsync(MessageDialog dialog, Window? owner = null)
    {
        if (Interlocked.CompareExchange(ref open, 1, 0) != 0)
        {
            return null;
        }

        try
        {
            await ShowCoreAsync(owner, dialog);
            return dialog.Result;
        }
        finally
        {
            Volatile.Write(ref open, 0);
        }
    }

    /// <summary>Print settings dialog; same single-dialog guard, null when cancelled.</summary>
    public static async Task<PrintSettings?> ShowPrintAsync(PrintSettingsDialog dialog, Window? owner = null)
    {
        if (Interlocked.CompareExchange(ref open, 1, 0) != 0)
        {
            return null;
        }

        try
        {
            await ShowCoreAsync(owner, dialog);
            return dialog.Result;
        }
        finally
        {
            Volatile.Write(ref open, 0);
        }
    }

    /// <summary>Informational dialog with a single OK button; no-op when one is already open.</summary>
    public static async Task ShowInfoAsync(string title, string message, Window? owner = null)
    {
        if (IsOpen)
        {
            return;
        }

        await ShowAsync(new MessageDialog(title, message), owner);
    }

    private static async Task ShowCoreAsync(Window? owner, DialogCard card)
    {
        var host = ResolveHost(owner);
        if (host is not null)
        {
            await host.ShowAsync(card);
            return;
        }

        await ShowInFallbackWindowAsync(owner, card);
    }

    private static DialogHost? ResolveHost(Window? owner)
    {
        owner ??= (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
        if (owner is MainWindow mainWindow)
        {
            return mainWindow.DialogHost;
        }

        // Any host already placed inside the window (tests, future embedding).
        return owner?.GetLogicalDescendants().OfType<DialogHost>().FirstOrDefault();
    }

    /// <summary>
    /// Last resort for owners without a host: a borderless window holding the card
    /// centered over the owner. No smoke layer (it cannot cover another window),
    /// but still no title bar - production always resolves a MainWindow host.
    /// </summary>
    private static async Task ShowInFallbackWindowAsync(Window? owner, DialogCard card)
    {
        var window = new Window
        {
            Content = card,
            WindowDecorations = Avalonia.Controls.WindowDecorations.None,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = owner is null ? WindowStartupLocation.CenterScreen : WindowStartupLocation.CenterOwner,
            ShowInTaskbar = false,
            CanResize = false,
            Background = ThemeService.Instance.DialogCard,
        };

        var closed = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        void OnClosed(object? sender, EventArgs e) => closed.TrySetResult();
        card.DialogClosed += OnClosed;

        try
        {
            if (owner is null)
            {
                window.Show();
            }
            else
            {
                await window.ShowDialog(owner);
            }
        }
        finally
        {
            card.DialogClosed -= OnClosed;
            if (window.IsVisible)
            {
                window.Close();
            }
        }
    }
}