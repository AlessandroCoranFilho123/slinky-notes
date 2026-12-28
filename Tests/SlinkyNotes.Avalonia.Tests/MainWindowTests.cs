using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using SlinkyNotes.Core;
using SlinkyNotes.Views;

namespace SlinkyNotes.Avalonia.Tests;

/// <summary>
/// Headless coverage for MainWindow: startup restore flow, tabs, menus, keyboard
/// shortcuts and session/recent-files integration, all against an isolated
/// AppServices injected through the MainWindow(AppServices) constructor.
/// </summary>
public sealed class MainWindowTests : AvaloniaUiTest
{
    private MainWindow ShowMainWindow(string? pendingLaunchPath = null)
    {
        var window = new MainWindow(Services);
        window.PendingLaunchPath = pendingLaunchPath;
        Show(window);
        WaitFor(() => window.IsStartupCompleted);
        Pump();
        return window;
    }

    private List<Button> Pills(MainWindow window)
        => window.TabStripPanel.Children.OfType<Button>()
            .Where(b => b.Tag is NoteDocument)
            .ToList();

    private static Button CloseButtonOf(Button pill)
        => ((Grid)pill.Content!).Children.OfType<Button>().Single();

    private static MenuItem FindMenuItem(ItemsControl parent, string header)
        => TryFindMenuItem(parent, header)
           ?? throw new InvalidOperationException($"MenuItem '{header}' não encontrado.");

    private static MenuItem? TryFindMenuItem(ItemsControl parent, string header)
    {
        foreach (var item in parent.Items.OfType<MenuItem>())
        {
            if (string.Equals(item.Header as string, header, StringComparison.Ordinal))
            {
                return item;
            }

            if (item.Items.Count > 0 && TryFindMenuItem(item, header) is { } nested)
            {
                return nested;
            }
        }

        return null;
    }

    private static void InvokeMenuItem(MenuItem item)
        => item.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));

    private static void Open(MainWindow window, string path)
    {
        var task = window.OpenPathAsync(path);
        WaitFor(() => task.IsCompleted);
        task.GetAwaiter().GetResult();
        Pump();
    }

    // ----- Startup -----------------------------------------------------------

    [AvaloniaFact]
    public void Startup_ShowsOneBlankTab_AndTitlesTheWindow()
    {
        var window = ShowMainWindow();

        Assert.Equal(1, window.OpenTabCount);
        Assert.NotNull(window.ActiveNote);
        Assert.NotNull(window.ActivePage);
        Assert.Equal("Sem título - Slinky Notes", window.Title);
        Assert.Single(Pills(window));
    }

    [AvaloniaFact]
    public void Startup_OpensPendingLaunchFile_WithoutBlankTab()
    {
        var path = Path.Combine(TestDirectory, "lancado.txt");
        File.WriteAllText(path, "conteúdo do arquivo");

        var window = ShowMainWindow(pendingLaunchPath: path);

        Assert.Equal(1, window.OpenTabCount);
        Assert.Equal(path, window.ActiveNote!.FilePath);
        Assert.Equal("lancado.txt", window.ActiveNote.FileName);
        Assert.Equal("conteúdo do arquivo", window.ActivePage!.NoteEditor.Text);
        Assert.Equal("lancado.txt - Slinky Notes", window.Title);
        Assert.True(window.PendingLaunchPath is null);
    }

    [AvaloniaFact]
    public void Startup_RestoresSessionFiles_AsCleanTabs()
    {
        var first = Path.Combine(TestDirectory, "um.txt");
        var second = Path.Combine(TestDirectory, "dois.txt");
        File.WriteAllText(first, "um");
        File.WriteAllText(second, "dois");
        Services.Session.SaveOpenFilesAsync(new[] { first, second }).GetAwaiter().GetResult();

        var window = ShowMainWindow();

        Assert.Equal(2, window.OpenTabCount);
        var paths = Pills(window).Select(p => ((NoteDocument)p.Tag!).FilePath).ToList();
        Assert.Contains(first, paths);
        Assert.Contains(second, paths);
    }

    // ----- Tabs --------------------------------------------------------------

    [AvaloniaFact]
    public void AddTabButton_AddsAndSelectsANewTab()
    {
        var window = ShowMainWindow();
        var first = window.ActiveNote;

        Click(window.AddTabButton);
        Pump();

        Assert.Equal(2, window.OpenTabCount);
        Assert.NotSame(first, window.ActiveNote);
        Assert.Equal(2, Pills(window).Count);
        Assert.Equal("Sem título - Slinky Notes", window.Title);
    }

    [AvaloniaFact]
    public void NovaAba_Shortcut_CtrlT_AddsTab()
    {
        var window = ShowMainWindow();

        Press(window, PhysicalKey.T, RawInputModifiers.Control);
        Pump();

        Assert.Equal(2, window.OpenTabCount);
    }

    [AvaloniaFact]
    public void SelectingAnotherTab_SwitchesPageAndTitle()
    {
        var path = Path.Combine(TestDirectory, "outra.txt");
        File.WriteAllText(path, "x");
        var window = ShowMainWindow();
        var blankPage = window.ActivePage;

        Open(window, path);
        Assert.Equal(2, window.OpenTabCount);
        Assert.Equal("outra.txt - Slinky Notes", window.Title);

        var blankPill = Pills(window).Single(p => ((NoteDocument)p.Tag!).FilePath is null);
        Click(blankPill);
        Pump();

        Assert.Same(blankPage, window.ActivePage);
        Assert.Equal("Sem título - Slinky Notes", window.Title);
    }

    [AvaloniaFact]
    public void CloseTabButton_RemovesTab_AndSelectsNeighbor()
    {
        var path = Path.Combine(TestDirectory, "fechar.txt");
        File.WriteAllText(path, "abc");
        var window = ShowMainWindow();
        Open(window, path);

        var filePill = Pills(window).Single(p => ((NoteDocument)p.Tag!).FilePath == path);
        var close = CloseButtonOf(filePill);
        close.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        WaitFor(() => window.OpenTabCount == 1);

        Assert.Equal(1, window.OpenTabCount);
        Assert.True(window.ActiveNote!.FilePath is null,
            $"ActiveNote={window.ActiveNote.DisplayName} path={window.ActiveNote.FilePath} title={window.Title} tabs={string.Join(",", Pills(window).Select(p => ((NoteDocument)p.Tag!).FilePath ?? "<blank>"))}");
    }

    [AvaloniaFact]
    public void CtrlW_ClosesActiveTab_AndCreatesFreshOneWhenLast()
    {
        var window = ShowMainWindow();
        Assert.Equal(1, window.OpenTabCount);

        Press(window, PhysicalKey.W, RawInputModifiers.Control);
        Pump();
        WaitFor(() => window.OpenTabCount == 1 && window.ActiveNote!.Text.Length == 0 && !window.ActiveNote.IsDirty);

        Assert.Equal(1, window.OpenTabCount);
    }

    [AvaloniaFact]
    public void CtrlW_WithTwoTabs_RemovesActiveOnly()
    {
        var window = ShowMainWindow();
        window.NovaAba();
        Pump();
        Assert.Equal(2, window.OpenTabCount);

        Press(window, PhysicalKey.W, RawInputModifiers.Control);
        Pump();
        WaitFor(() => window.OpenTabCount == 1);

        Assert.Equal(1, window.OpenTabCount);
    }

    // ----- Menu actions ------------------------------------------------------

    [AvaloniaFact]
    public void Menu_Novo_ReplacesCleanNote()
    {
        var window = ShowMainWindow();
        var original = window.ActiveNote;
        var novo = FindMenuItem(window.MainMenuBar, "Novo");

        InvokeMenuItem(novo);
        Pump();
        WaitFor(() => window.OpenTabCount == 1 && !ReferenceEquals(window.ActiveNote, original));

        Assert.Equal(1, window.OpenTabCount);
        Assert.NotNull(window.ActiveNote);
        Assert.NotNull(window.ActivePage);
    }

    [AvaloniaFact]
    public void Menu_NovaAba_AddsTab()
    {
        var window = ShowMainWindow();

        InvokeMenuItem(FindMenuItem(window.MainMenuBar, "Nova aba"));
        Pump();

        Assert.Equal(2, window.OpenTabCount);
    }

    [AvaloniaFact]
    public void Menu_ZoomItems_ChangeActivePageFontSize()
    {
        var window = ShowMainWindow();

        InvokeMenuItem(FindMenuItem(window.MainMenuBar, "Ampliar"));
        Assert.Equal(16d, window.ActivePage!.NoteEditor.FontSize);

        InvokeMenuItem(FindMenuItem(window.MainMenuBar, "Reduzir"));
        Assert.Equal(14d, window.ActivePage!.NoteEditor.FontSize);

        InvokeMenuItem(FindMenuItem(window.MainMenuBar, "Ampliar"));
        InvokeMenuItem(FindMenuItem(window.MainMenuBar, "Restaurar zoom"));
        Assert.Equal(14d, window.ActivePage!.NoteEditor.FontSize);
    }

    // ----- Shortcuts ---------------------------------------------------------

    [AvaloniaFact]
    public void CtrlPlusMinusZero_ChangeZoomOfActivePage()
    {
        var window = ShowMainWindow();

        Press(window, PhysicalKey.Equal, RawInputModifiers.Control);
        Pump();
        Assert.Equal(16d, window.ActivePage!.NoteEditor.FontSize);

        Press(window, PhysicalKey.Minus, RawInputModifiers.Control);
        Pump();
        Assert.Equal(14d, window.ActivePage!.NoteEditor.FontSize);

        Press(window, PhysicalKey.Equal, RawInputModifiers.Control);
        Pump();
        Press(window, PhysicalKey.Digit0, RawInputModifiers.Control);
        Pump();
        Assert.Equal(14d, window.ActivePage!.NoteEditor.FontSize);
    }

    // ----- Open paths / recent files / session --------------------------------

    [AvaloniaFact]
    public void OpenPathAsync_OpensFile_AndSecondCallFocusesExistingTab()
    {
        var path = Path.Combine(TestDirectory, "reabrir.txt");
        File.WriteAllText(path, "texto");
        var window = ShowMainWindow();

        Open(window, path);
        Open(window, path);

        Assert.Equal(2, window.OpenTabCount); // blank tab + file tab
        Assert.Equal(1, Pills(window).Count(p => ((NoteDocument)p.Tag!).FilePath == path));
        Assert.Equal("reabrir.txt - Slinky Notes", window.Title);
    }

    [AvaloniaFact]
    public void OpenPathAsync_RefreshesRecentFilesMenu()
    {
        var path = Path.Combine(TestDirectory, "recente.txt");
        File.WriteAllText(path, "conteúdo");
        var window = ShowMainWindow();

        Open(window, path);

        var headers = window.RecentFilesMenuItem.Items.OfType<MenuItem>()
            .Select(i => i.Header as string)
            .ToList();
        Assert.Contains("recente.txt", headers);
    }

    [AvaloniaFact]
    public void OpeningFile_RefreshesSessionFile()
    {
        var path = Path.Combine(TestDirectory, "sessao.txt");
        File.WriteAllText(path, "conteúdo");
        var window = ShowMainWindow();

        Open(window, path);

        var openFiles = Services.Session.LoadAndClearAsync().GetAwaiter().GetResult();
        Assert.Contains(path, openFiles);
    }

    [AvaloniaFact]
    public void TabWidths_AreEqualAndClamped()
    {
        var window = ShowMainWindow();
        window.Width = 1200;
        window.NovaAba();
        Pump();
        WaitFor(() => Pills(window).All(p => p.Width > 0));
        Pump();

        var widths = Pills(window).Select(p => p.Width).ToList();
        Assert.Equal(2, widths.Count);
        Assert.True(widths[0] > 0 && widths[0] <= 240);
        Assert.Equal(widths[0], widths[1]);
    }
}

