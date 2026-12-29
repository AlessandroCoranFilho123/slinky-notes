using Avalonia.Controls;
using Avalonia.Interactivity;

namespace SlinkyNotes;

/// <summary>
/// Cross-platform replacement for the WinUI ContentDialog: title, message and up
/// to three buttons (primary / secondary / close). Hosted in-window by
/// <see cref="DialogHost"/> - no window of its own, so no title bar with
/// minimize/maximize/close over a dialog the WinUI app never gave one.
/// Mirrors ContentDialog semantics: Enter triggers the default button, Esc the
/// close button, smoke click dismisses with <see cref="DialogResult.None"/>.
/// </summary>
public sealed partial class MessageDialog : DialogCard
{
    public DialogResult Result { get; private set; } = DialogResult.None;

    /// <summary>
    /// Parameterless constructor required by the XAML runtime loader (AVLN3001);
    /// the app itself always uses the full constructor below.
    /// </summary>
    public MessageDialog() : this(string.Empty, string.Empty)
    {
    }

    public MessageDialog(
        string title,
        string message,
        string? primaryText = null,
        string? secondaryText = null,
        string closeText = "OK",
        bool primaryIsDefault = false,
        bool closeIsDefault = false)
    {
        InitializeComponent();

        TitleText.Text = title;
        MessageText.Text = message;
        OkButton.Content = closeText;

        if (primaryText is not null)
        {
            PrimaryButton.Content = primaryText;
            PrimaryButton.IsVisible = true;
        }

        if (secondaryText is not null)
        {
            SecondaryButton.Content = secondaryText;
            SecondaryButton.IsVisible = true;
            ExpandSecondaryColumn();
        }

        // WinUI's DefaultButton mapping: Primary when the caller marked it default,
        // Close when the caller marked it default (the delete dialog does), and NO
        // default button at all for the single-OK info dialogs (measured on the
        // published app: their OK button is neutral, not accent).
        CloseButton = OkButton;
        DefaultButton = primaryIsDefault ? PrimaryButton : closeIsDefault ? OkButton : null;

        ApplyButtonStyles();
    }

    /// <summary>
    /// Three visible buttons need the middle columns of the WinUI command grid:
    /// FirstSpacer 0 -> 8 and SecondaryColumn 0 -> * (the AllVisible visual state
    /// in DefaultContentDialogStyle), giving three equal columns with 8 px gaps.
    /// </summary>
    private void ExpandSecondaryColumn()
    {
        var columns = CommandSpace.ColumnDefinitions;
        columns[1].Width = new GridLength(8);
        columns[2].Width = new GridLength(1, GridUnitType.Star);
    }

    private void ApplyButtonStyles()
    {
        foreach (var button in new[] { PrimaryButton, SecondaryButton, OkButton })
        {
            button.Classes.Set("dialogAccent", ReferenceEquals(button, DefaultButton));
            button.Classes.Set("dialogNeutral", !ReferenceEquals(button, DefaultButton));
        }
    }

    public override void LightDismiss()
    {
        Result = DialogResult.None;
        RaiseClosed();
    }

    private void CloseButton_Click(object? sender, RoutedEventArgs e) => LightDismiss();

    private void PrimaryButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = DialogResult.Primary;
        RaiseClosed();
    }

    private void SecondaryButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = DialogResult.Secondary;
        RaiseClosed();
    }

    private void OkButton_Click(object? sender, RoutedEventArgs e)
    {
        Result = DialogResult.Close;
        RaiseClosed();
    }
}