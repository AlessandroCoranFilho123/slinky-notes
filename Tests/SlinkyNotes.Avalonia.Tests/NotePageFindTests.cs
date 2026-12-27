using System.Threading.Tasks;
using Avalonia.Input;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>Find / replace bar behavior on the Avalonia NotePage.</summary>
public sealed class NotePageFindTests : AvaloniaUiTest
{
    [AvaloniaFact]
    public void OpenFindBar_ShowsFindBarWithoutReplaceRow()
    {
        var (_, page) = ShowPage(CreateNote("alpha beta"));

        page.OpenFindBar(withReplace: false);
        Pump();

        Assert.True(page.FindBar.IsVisible);
        Assert.False(page.ReplaceRow.IsVisible);
        Assert.True(page.FindTextBox.IsFocused);
    }

    [AvaloniaFact]
    public void OpenFindBar_WithReplace_ShowsReplaceRow()
    {
        var (_, page) = ShowPage(CreateNote("alpha beta"));

        page.OpenFindBar(withReplace: true);
        Pump();

        Assert.True(page.FindBar.IsVisible);
        Assert.True(page.ReplaceRow.IsVisible);
    }

    [AvaloniaFact]
    public void FindTextBox_SelectsFirstMatchAndUpdatesStatus()
    {
        var note = CreateNote("alpha beta alpha");
        var (_, page) = ShowPage(note);
        page.OpenFindBar(withReplace: false);

        page.FindTextBox.Text = "alpha";
        Pump();

        Assert.Equal(0, page.NoteEditor.SelectionStart);
        Assert.Equal(5, page.NoteEditor.SelectionEnd - page.NoteEditor.SelectionStart);
        Assert.Equal("alpha", page.NoteEditor.SelectedText);
        Assert.Equal("2 ocorrência(s)", page.FindStatusText.Text);
    }

    [AvaloniaFact]
    public void FindNextAndPrevious_NavigateMatches()
    {
        var note = CreateNote("alpha beta alpha");
        var (_, page) = ShowPage(note);
        page.OpenFindBar(withReplace: false);
        page.FindTextBox.Text = "alpha";
        Pump();
        Assert.Equal(0, page.NoteEditor.SelectionStart);

        Click(page.FindNextButton);
        Pump();
        Assert.Equal(11, page.NoteEditor.SelectionStart);
        Assert.Equal("alpha", page.NoteEditor.SelectedText);

        Click(page.FindNextButton);
        Pump();
        Assert.Equal(0, page.NoteEditor.SelectionStart);

        Click(page.FindPreviousButton);
        Pump();
        Assert.Equal(11, page.NoteEditor.SelectionStart);
    }

    [AvaloniaFact]
    public void MatchCase_FindsCaseSensitiveMatch()
    {
        var note = CreateNote("Alpha alpha");
        var (_, page) = ShowPage(note);
        page.OpenFindBar(withReplace: false);
        page.FindTextBox.Text = "alpha";
        Pump();
        Assert.Equal(0, page.NoteEditor.SelectionStart);

        page.MatchCaseCheckBox.IsChecked = true;
        Pump();

        Assert.Equal(6, page.NoteEditor.SelectionStart);
        Assert.Equal("alpha", page.NoteEditor.SelectedText);
    }

    [AvaloniaFact]
    public void Find_NoMatch_ShowsNotFound()
    {
        var note = CreateNote("alpha beta");
        var (_, page) = ShowPage(note);
        page.OpenFindBar(withReplace: false);

        page.FindTextBox.Text = "zzz";
        Pump();

        Assert.Equal("Não encontrado", page.FindStatusText.Text);
    }

    [AvaloniaFact]
    public void FindBar_EnterMovesToNextMatchAndEscapeCloses()
    {
        var note = CreateNote("alpha beta alpha");
        var (window, page) = ShowPage(note);
        page.OpenFindBar(withReplace: false);
        page.FindTextBox.Text = "alpha";
        Pump();
        Assert.Equal(0, page.NoteEditor.SelectionStart);

        Press(window, PhysicalKey.Enter);
        Pump();
        Assert.Equal(11, page.NoteEditor.SelectionStart);

        page.FindTextBox.Focus();
        Pump();
        Press(window, PhysicalKey.Escape);
        Pump();

        Assert.False(page.FindBar.IsVisible);
        Assert.True(page.NoteEditor.IsFocused);
    }

    [AvaloniaFact]
    public void Replace_ReplacesCurrentMatchAndSelectsNext()
    {
        var note = CreateNote("um dois um dois");
        var (_, page) = ShowPage(note);
        page.OpenFindBar(withReplace: true);
        page.FindTextBox.Text = "um";
        page.ReplaceTextBox.Text = "UM";
        Pump();
        Assert.Equal(0, page.NoteEditor.SelectionStart);

        Click(page.ReplaceButton);
        Pump();

        Assert.Equal("UM dois um dois", page.NoteEditor.Text);
        Assert.Equal("UM dois um dois", note.Text);
        Assert.Equal(8, page.NoteEditor.SelectionStart);
        Assert.Equal("um", page.NoteEditor.SelectedText);
    }

    [AvaloniaFact]
    public void ReplaceAll_ReplacesEveryOccurrenceAndUpdatesStatus()
    {
        var note = CreateNote("um dois um dois");
        var (_, page) = ShowPage(note);
        page.OpenFindBar(withReplace: true);
        page.FindTextBox.Text = "um";
        page.ReplaceTextBox.Text = "X";
        Pump();

        Click(page.ReplaceAllButton);
        Pump();

        Assert.Equal("X dois X dois", page.NoteEditor.Text);
        Assert.Equal("X dois X dois", note.Text);
        Assert.Equal("2 substituição(ões) feita(s)", page.FindStatusText.Text);
    }

    [AvaloniaFact]
    public void ReplaceAll_NoMatch_ShowsNotFound()
    {
        var note = CreateNote("um dois");
        var (_, page) = ShowPage(note);
        page.OpenFindBar(withReplace: true);
        page.FindTextBox.Text = "zzz";
        page.ReplaceTextBox.Text = "X";
        Pump();

        Click(page.ReplaceAllButton);
        Pump();

        Assert.Equal("um dois", page.NoteEditor.Text);
        Assert.Equal("Não encontrado", page.FindStatusText.Text);
    }
}
