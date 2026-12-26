using System.Threading;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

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
/// </summary>
public static class DialogCoordinator
{
    private static int open;

    public static bool IsOpen => Volatile.Read(ref open) != 0;

    public static async Task<DialogResult?> ShowAsync(MessageDialog dialog)
    {
        if (Interlocked.CompareExchange(ref open, 1, 0) != 0)
        {
            return null;
        }

        try
        {
            var owner = (Application.Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
            if (owner is not null)
            {
                await dialog.ShowDialog(owner);
            }
            else
            {
                dialog.Show();
            }

            return dialog.Result;
        }
        finally
        {
            Volatile.Write(ref open, 0);
        }
    }

    /// <summary>Informational dialog with a single OK button; no-op when one is already open.</summary>
    public static async Task ShowInfoAsync(string title, string message)
    {
        if (IsOpen)
        {
            return;
        }

        await ShowAsync(new MessageDialog(title, message));
    }
}
