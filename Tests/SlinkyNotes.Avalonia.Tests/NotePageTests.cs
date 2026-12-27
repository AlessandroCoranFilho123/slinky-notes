using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Input.Platform;
using SlinkyNotes.Core;
using SlinkyNotes.Views;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// Headless UI coverage ported from the WinUI NotePageTests plus the Avalonia
/// specific behaviors (focus/caret routing, find bar, Tab insertion).
/// </summary>
public sealed class NotePageTests : AvaloniaUiTest
{
    // ----- Zoom ---------------------------------------------------------------

    [AvaloniaFact]
    public void NewPage_HasDefaultFontSizeOf14()
    {
        var (_, page) = ShowPage(CreateNote("qualquer texto"));

        Assert.Equal(14d, page.NoteEditor.FontSize);
    }

    [AvaloniaFact]
    public void ZoomIn_IncreasesFontSizeByTwo()
    {
        var (_, page) = ShowPage(CreateNote("texto"));

        page.ZoomIn();

        Assert.Equal(16d, page.NoteEditor.FontSize);
    }

    [AvaloniaFact]
    public void ZoomOut_DecreasesFontSizeByTwo()
    {
        var (_, page) = ShowPage(CreateNote("texto"));

        page.ZoomOut();

        Assert.Equal(12d, page.NoteEditor.FontSize);
    }

    [AvaloniaFact]
    public void ResetZoom_ReturnsFontSizeToDefault()
    {
        var (_, page) = ShowPage(CreateNote("linha um\nlinha dois"));

        page.ZoomIn(); // 14 -> 16
        page.ZoomIn(); // 16 -> 18
        page.ResetZoom();

        Assert.Equal(14d, page.NoteEditor.FontSize);
    }

    [AvaloniaFact]
    public void ZoomIn_ClampsAtMaxFontSize()
    {
        var (_, page) = ShowPage(CreateNote("texto"));

        for (int i = 0; i < 20; i++)
        {
            page.ZoomIn();
        }

        Assert.Equal(40d, page.NoteEditor.FontSize);
    }

    [AvaloniaFact]
    public void ZoomOut_ClampsAtMinFontSize()
    {
        var (_, page) = ShowPage(CreateNote("texto"));

        for (int i = 0; i < 20; i++)
        {
            page.ZoomOut();
        }

        Assert.Equal(10d, page.NoteEditor.FontSize);
    }

    // ----- Status bar (Ln/Col) ------------------------------------------------

    [AvaloniaFact]
    public void StatusBar_InitialTextShowsLineColumnAndMetadata()
    {
        var (_, page) = ShowPage(CreateNote("linha um\nlinha dois"));

        Assert.Contains("Ln 1, Col 1", page.EditorStatusText);
        Assert.Contains("UTF-8", page.EditorStatusText);
        Assert.Contains("CRLF", page.EditorStatusText);
        Assert.Contains("19 caracteres", page.EditorStatusText);
    }

    [AvaloniaFact]
    public void StatusBar_UpdatesWhenTextIsTyped()
    {
        var note = CreateNote();
        var (window, page) = ShowPage(note);

        window.KeyTextInput("abc");
        Pump();

        Assert.Equal("abc", note.Text);
        Assert.Contains("Ln 1, Col 4", page.EditorStatusText);
        Assert.Contains("3 caracteres", page.EditorStatusText);
    }

    [AvaloniaFact]
    public void StatusBar_UpdatesLineAndColumnWhenCaretMovesWithArrowKeys()
    {
        var (window, page) = ShowPage(CreateNote("linha um\nlinha dois"));

        page.NoteEditor.SelectionStart = 0;
        page.NoteEditor.SelectionEnd = 0;
        // 8 right presses from index 0: 7 characters of "linha um" plus the newline
        // (arrow keys step over the newline as a single position) land on index 9,
        // the start of the second line.
        for (int i = 0; i < 8; i++)
        {
            Press(window, PhysicalKey.ArrowRight);
        }

        Pump();
        Assert.Contains("Ln 2, Col 1", page.EditorStatusText);

        page.NoteEditor.SelectionStart = 0;
        page.NoteEditor.SelectionEnd = 0;
        Press(window, PhysicalKey.ArrowRight);
        Press(window, PhysicalKey.ArrowRight);
        Pump();
        Assert.Contains("Ln 1, Col 3", page.EditorStatusText);
    }

    [AvaloniaFact]
    public void StatusBar_OmitsLineAndColumnForLargeDocuments()
    {
        var text = new string('a', 2_000_001);
        var (_, page) = ShowPage(CreateNote(text));

        Assert.DoesNotContain("Ln ", page.EditorStatusText);
        Assert.Contains("2.000.001 caracteres", page.EditorStatusText);
    }

    // ----- Typing / dirty state / tabs ---------------------------------------

    [AvaloniaFact]
    public void Typing_UpdatesModelAndDirtyDisplayName()
    {
        var note = CreateNote();
        var (window, page) = ShowPage(note);

        Assert.False(note.IsDirty);
        Assert.Equal("Sem título", page.NoteDisplayName);

        window.KeyTextInput("olá");
        Pump();

        Assert.Equal("olá", page.NoteEditor.Text);
        Assert.Equal("olá", note.Text);
        Assert.True(note.IsDirty);
        Assert.Equal("Sem título •", note.DisplayName);
        Assert.Equal("Sem título •", page.NoteDisplayName);
        Assert.Equal("Sem título", page.NoteTitle);
    }

    [AvaloniaFact]
    public void TabKey_InsertsTabCharacterInsteadOfMovingFocus()
    {
        var note = CreateNote();
        var (window, page) = ShowPage(note);

        Assert.True(page.NoteEditor.IsFocused);
        Press(window, PhysicalKey.Tab);
        Pump();

        Assert.Equal("\t", page.NoteEditor.Text);
        Assert.Equal("\t", note.Text);
        Assert.Equal(1, page.NoteEditor.SelectionStart);
        Assert.Equal(1, page.NoteEditor.SelectionEnd);
    }

    [AvaloniaFact]
    public void ShiftTabKey_DoesNotInsertTabCharacter()
    {
        var note = CreateNote("abc");
        var (window, page) = ShowPage(note);

        Press(window, PhysicalKey.Tab, RawInputModifiers.Shift);
        Pump();

        Assert.Equal("abc", page.NoteEditor.Text);
        Assert.Equal("abc", note.Text);
    }

    // ----- Paste / Copy / Cut -------------------------------------------------

    [AvaloniaFact]
    public async Task Paste_InsertsClipboardTextAtEditorFontSize()
    {
        var note = CreateNote("texto existente");
        var (window, page) = ShowPage(note);
        page.ResetZoom();
        page.NoteEditor.SelectionStart = page.NoteEditor.SelectionEnd = note.Text.Length;

        var clipboard = window.Clipboard!;
        await clipboard.SetTextAsync(" texto colado");
        await page.Paste();
        Pump();

        Assert.Equal("texto existente texto colado", page.NoteEditor.Text);
        Assert.Equal(14d, page.NoteEditor.FontSize);
        Assert.Equal("texto existente texto colado", note.Text);
    }

    [AvaloniaFact]
    public async Task Paste_AdoptsZoomedFontSize()
    {
        var note = CreateNote("texto existente");
        var (window, page) = ShowPage(note);
        page.ZoomIn(); // FontSize 16
        page.NoteEditor.SelectionStart = page.NoteEditor.SelectionEnd = note.Text.Length;

        var clipboard = window.Clipboard!;
        await clipboard.SetTextAsync(" colado");
        await page.Paste();
        Pump();

        Assert.Equal("texto existente colado", page.NoteEditor.Text);
        Assert.Equal(16d, page.NoteEditor.FontSize);
    }

    [AvaloniaFact]
    public async Task Paste_DoesNothingWhenClipboardHasNoText()
    {
        var note = CreateNote("texto existente");
        var (window, page) = ShowPage(note);

        await window.Clipboard!.ClearAsync();
        await page.Paste();
        Pump();

        Assert.Equal("texto existente", page.NoteEditor.Text);
    }

    [AvaloniaFact]
    public async Task Paste_ReplacesSelection()
    {
        var note = CreateNote("início meio fim");
        var (window, page) = ShowPage(note);
        page.NoteEditor.SelectionStart = 7;
        page.NoteEditor.SelectionEnd = 11; // "meio"

        var clipboard = window.Clipboard!;
        await clipboard.SetTextAsync("TERMO");
        await page.Paste();
        Pump();

        Assert.Equal("início TERMO fim", page.NoteEditor.Text);
        Assert.Equal("início TERMO fim", note.Text);
    }

    [AvaloniaFact]
    public async Task Copy_PlacesSelectedTextOnClipboard()
    {
        var note = CreateNote("texto para copiar");
        var (window, page) = ShowPage(note);
        page.NoteEditor.SelectionStart = 6;
        page.NoteEditor.SelectionEnd = 10; // "para"

        await page.Copy();

        Assert.Equal("para", await window.Clipboard!.TryGetTextAsync());
    }

    [AvaloniaFact]
    public async Task Copy_DoesNothingWhenNothingSelected()
    {
        var note = CreateNote("texto");
        var (window, page) = ShowPage(note);
        await window.Clipboard!.ClearAsync();
        page.NoteEditor.SelectionStart = page.NoteEditor.SelectionEnd = 0;

        await page.Copy();

        Assert.Null(await window.Clipboard.TryGetTextAsync());
    }

    [AvaloniaFact]
    public async Task Cut_PlacesSelectedTextOnClipboardAndRemovesFromEditor()
    {
        var note = CreateNote("início meio fim");
        var (window, page) = ShowPage(note);
        page.NoteEditor.SelectionStart = 7;
        page.NoteEditor.SelectionEnd = 11; // "meio"

        await page.Cut();
        Pump();

        Assert.Equal("meio", await window.Clipboard!.TryGetTextAsync());
        Assert.Equal("início  fim", page.NoteEditor.Text);
        Assert.Equal("início  fim", note.Text);
    }

    [AvaloniaFact]
    public async Task Cut_DoesNothingWhenNothingSelected()
    {
        var note = CreateNote("texto");
        var (window, page) = ShowPage(note);
        await window.Clipboard!.ClearAsync();
        page.NoteEditor.SelectionStart = page.NoteEditor.SelectionEnd = 0;

        await page.Cut();

        Assert.Equal("texto", page.NoteEditor.Text);
        Assert.Null(await window.Clipboard.TryGetTextAsync());
    }

    // ----- Delete / SelectAll -------------------------------------------------

    [AvaloniaFact]
    public void DeleteSelection_ClearsSelectedText()
    {
        var note = CreateNote("início meio fim");
        var (_, page) = ShowPage(note);
        page.NoteEditor.SelectionStart = 7;
        page.NoteEditor.SelectionEnd = 11; // "meio"

        page.DeleteSelection();
        Pump();

        Assert.Equal("início  fim", page.NoteEditor.Text);
        Assert.Equal("início  fim", note.Text);
    }

    [AvaloniaFact]
    public void SelectAllText_SelectsEntireDocument()
    {
        var note = CreateNote("abc");
        var (_, page) = ShowPage(note);

        page.SelectAllText();

        Assert.Equal(3, page.NoteEditor.SelectionEnd - page.NoteEditor.SelectionStart);
        Assert.Equal("abc", page.NoteEditor.SelectedText);
    }

    // ----- Undo / Redo --------------------------------------------------------

    [AvaloniaFact]
    public void Undo_CanUndoAfterEdit()
    {
        var note = CreateNote("texto");
        var (_, page) = ShowPage(note);
        page.NoteEditor.SelectionStart = page.NoteEditor.SelectionEnd = note.Text.Length;

        page.NoteEditor.SelectedText = " alterado";
        Pump();
        Assert.True(page.NoteEditor.CanUndo);

        page.Undo();
        Pump();

        Assert.Equal("texto", page.NoteEditor.Text);
        Assert.Equal("texto", note.Text);
    }

    [AvaloniaFact]
    public void Redo_CanRedoAfterUndo()
    {
        var note = CreateNote("texto");
        var (_, page) = ShowPage(note);
        page.NoteEditor.SelectionStart = page.NoteEditor.SelectionEnd = note.Text.Length;

        page.NoteEditor.SelectedText = " alterado";
        Pump();
        page.Undo();
        Pump();
        Assert.True(page.NoteEditor.CanRedo);

        page.Redo();
        Pump();

        Assert.Equal("texto alterado", page.NoteEditor.Text);
        Assert.Equal("texto alterado", note.Text);
    }

    // ----- Save ---------------------------------------------------------------

    [AvaloniaFact]
    public async Task SaveAsync_WritesEditedTextToOriginalFileAndClearsDirty()
    {
        var note = CreateFileNote("nota.txt", "original");
        var (_, page) = ShowPage(note);
        Assert.False(note.IsDirty);
        page.NoteEditor.SelectionStart = page.NoteEditor.SelectionEnd = "original".Length;

        page.NoteEditor.SelectedText = " editado";
        Pump();
        Assert.True(note.IsDirty);

        await page.SaveAsync();
        Pump();

        Assert.False(note.IsDirty);
        Assert.Equal("original editado", File.ReadAllText(Path.Combine(TestDirectory, "nota.txt")));
    }
}
