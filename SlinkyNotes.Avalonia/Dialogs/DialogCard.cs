using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace SlinkyNotes;

/// <summary>
/// Base for the in-window modal cards (MessageDialog / PrintSettingsDialog), the
/// Avalonia counterpart of the WinUI ContentDialog content: a title, a body and a
/// row of buttons. The card is hosted by <see cref="DialogHost"/> (smoke layer +
/// rounded card border), never by a Window of its own - the old window-per-dialog
/// design gave every modal a minimize/maximize/close title bar the WinUI dialogs
/// never had.
///
/// Keyboard semantics mirror WinUI: Esc triggers the close button, Enter triggers
/// the default button (none when the dialog has no default - a focused button
/// still handles Enter on its own, as any Avalonia Button does). The default and
/// close buttons are plain properties here (not Button.IsDefault/IsCancel): the
/// headless probe showed IsDefault does nothing outside a focused button in
/// Avalonia, while IsCancel fires window-wide and would double-fire.
/// </summary>
public abstract class DialogCard : UserControl
{
    /// <summary>Raised when the dialog is done; the host reads the typed Result after this.</summary>
    public event EventHandler? DialogClosed;

    /// <summary>Button Enter activates and that wears the accent style; null when the dialog has no default.</summary>
    public Button? DefaultButton { get; protected set; }

    /// <summary>Button Esc activates (always the close/OK button in WinUI's mapping).</summary>
    public Button? CloseButton { get; protected set; }

    /// <summary>Dismiss through the smoke layer (WinUI LightDismissOverlayMode.OnOverlayClick).</summary>
    public abstract void LightDismiss();

    internal void RaiseClosed() => DialogClosed?.Invoke(this, EventArgs.Empty);

    /// <summary>
    /// Puts the keyboard inside the card when it opens: the default button when
    /// there is one (WinUI focuses it), the card root otherwise so Esc still
    /// bubbles here instead of reaching whatever had focus behind the overlay.
    /// </summary>
    public void FocusForOpen()
    {
        (DefaultButton as Control ?? this).Focus();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (!e.Handled)
        {
            switch (e.Key)
            {
                case Key.Escape:
                    CloseButton?.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    e.Handled = true;
                    break;

                // The Enter key arrives as Key.Return in Avalonia's Key enum.
                case Key.Return:
                    // A focused button already handles Enter itself (and marks the
                    // event), so reaching here with a non-Button source means focus
                    // is elsewhere: activate the default button, or swallow the key
                    // like WinUI does when the dialog has no default button.
                    if (DefaultButton is not null && e.Source is not Button)
                    {
                        DefaultButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                    }

                    e.Handled = true;
                    break;
            }
        }

        base.OnKeyDown(e);
    }
}