using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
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
        var filePage = window.ActivePage;

        // Leave the file tab before second Open: reopening must focus the
        // existing tab, not create a copy or leave selection where it was.
        Click(Pills(window).Single(p => ((NoteDocument)p.Tag!).FilePath is null));
        Open(window, path);

        Assert.Same(filePage, window.ActivePage);
        Assert.Equal(2, window.OpenTabCount); // blank tab + file tab
        Assert.Equal(1, Pills(window).Count(p => ((NoteDocument)p.Tag!).FilePath == path));
        Assert.Equal("reabrir.txt - Slinky Notes", window.Title);
    }

    [AvaloniaFact]
    public void SaveViaPage_ClearsDirtyMarkerFromTabPill_AndWindowTitleNeverHasMarker()
    {
        var path = Path.Combine(TestDirectory, "salvar.txt");
        File.WriteAllText(path, "conteúdo");
        var window = ShowMainWindow();

        Open(window, path);
        var pill = Pills(window).Single(p => ((NoteDocument)p.Tag!).FilePath == path);
        window.ActiveNote!.Text = "alterado";
        Pump();

        // The OS window title carries the plain document name only; the dirty
        // bullet lives in the tab pill (it renders as a wrong glyph in the
        // Linux server-drawn window frame).
        Assert.Equal("salvar.txt - Slinky Notes", window.Title);
        Assert.Equal("salvar.txt •", PillTitle(pill));

        // SaveAsync clears IsDirty after an I/O continuation (thread pool in the
        // real app): the pill handler must marshal the refresh to the UI thread.
        var saveTask = window.ActivePage!.SaveAsync();
        WaitFor(() => saveTask.IsCompleted);
        saveTask.GetAwaiter().GetResult();
        WaitFor(() => PillTitle(pill) == "salvar.txt");
        Assert.Equal("salvar.txt - Slinky Notes", window.Title);
        Assert.False(window.ActiveNote.IsDirty);
        Assert.Equal("alterado", File.ReadAllText(path));
    }

    [AvaloniaFact]
    public void DirtyUntitledNote_KeepsWindowTitlePlain_ButShowsBulletOnPill()
    {
        var window = ShowMainWindow();
        var pill = Pills(window).Single(p => ((NoteDocument)p.Tag!).FilePath is null);

        window.ActiveNote!.Text = "digitado";
        Pump();

        // The OS title never carries the dirty bullet (wrong glyph in the Linux
        // server-drawn frame); the in-app tab pill keeps it.
        Assert.Equal("Sem título - Slinky Notes", window.Title);
        Assert.Equal("Sem título •", PillTitle(pill));

        // Discard the dirty tab before teardown: leaving it open makes Dispose's
        // Close() open the save confirmation and leaks DialogCoordinator state.
        ClickTabCloseButton(window);
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);
        var card = Assert.IsType<MessageDialog>(window.DialogHost.CurrentCard);
        card.SecondaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); // Don't save
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen && !DialogCoordinator.IsOpen);
    }

    private static string PillTitle(Button pill)
        => ((Grid)pill.Content!).Children.OfType<TextBlock>().Single().Text ?? string.Empty;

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

    // ----- Drag & drop -------------------------------------------------------

    /// <summary>
    /// Real Avalonia local-file wrapper (BclStorageFile) for DataTransferItem. IStorageFile
    /// is not client-implementable, and the headless platform has no StorageProvider, so
    /// build it through Avalonia's own internal factory.
    /// </summary>
    private static IStorageFile StorageFileFor(string path)
    {
        var helpers = typeof(DataFormat).Assembly.GetType(
            "Avalonia.Platform.Storage.FileIO.StorageProviderHelpers", throwOnError: true)!;
        var factory = helpers.GetMethod(
            "TryCreateBclStorageItem",
            System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static)!;
        return (IStorageFile)factory.Invoke(null, new object?[] { path })!;
    }

    private static DataTransfer FileTransfer(string path)
    {
        var transfer = new DataTransfer();
        transfer.Add(DataTransferItem.Create(DataFormat.File, StorageFileFor(path)));
        return transfer;
    }

    private static DragEventArgs DragArgs(RoutedEvent<DragEventArgs> routedEvent, IDataTransfer transfer, Interactive target)
        => new(routedEvent, transfer, target, new Point(10, 10), KeyModifiers.None);

    [AvaloniaFact]
    public void DragOver_FileOverEditor_ReportsCopyAndHandles()
    {
        var path = Path.Combine(TestDirectory, "arrastado.txt");
        File.WriteAllText(path, "conteudo");
        var window = ShowMainWindow();
        var editor = window.ActivePage!.NoteEditor;

        var args = DragArgs(DragDrop.DragOverEvent, FileTransfer(path), editor);
        editor.RaiseEvent(args);

        Assert.True(args.Handled);
        Assert.Equal(DragDropEffects.Copy, args.DragEffects);
    }

    [AvaloniaFact]
    public void Drop_FileOverEditor_RoutesThroughEditorAndOpensTab()
    {
        var path = Path.Combine(TestDirectory, "arrastado.txt");
        File.WriteAllText(path, "conteudo arrastado");
        var window = ShowMainWindow();
        var editor = window.ActivePage!.NoteEditor;

        editor.RaiseEvent(DragArgs(DragDrop.DropEvent, FileTransfer(path), editor));

        WaitFor(() => window.OpenTabCount == 2 && window.Title == "arrastado.txt - Slinky Notes");
        Assert.Equal("conteudo arrastado", window.ActivePage!.NoteEditor.Text);
    }

    [AvaloniaFact]
    public void Drop_TextOverEditor_DoesNotOpenTab()
    {
        var window = ShowMainWindow();
        var editor = window.ActivePage!.NoteEditor;
        var transfer = new DataTransfer();
        transfer.Add(DataTransferItem.CreateText("texto arrastado"));

        editor.RaiseEvent(DragArgs(DragDrop.DropEvent, transfer, editor));
        Pump();

        Assert.Equal(1, window.OpenTabCount);
    }

    [AvaloniaFact]
    public void Menu_Configurar_OpensThemeDialogInsideTheHost()
    {
        // The theme picker is an in-window modal card now (no ThemeWindow
        // floating over whatever else is open).
        var window = ShowMainWindow();

        InvokeMenuItem(FindMenuItem(window.MainMenuBar, "Configurar..."));
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);

        var card = Assert.IsType<ThemeDialog>(window.DialogHost.CurrentCard);
        card.DismissButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen);
    }

    [AvaloniaFact]
    public void Startup_RecoverySnapshot_OpensDialogAndRestoreConsumesIt()
    {
        // Dead process snapshot: startup offers restore and the "Restore" button
        // must consume the snapshot (F-04) and open the tab with the text.
        var recoveryDir = Services.Recovery.RecoveryDirectory;
        Directory.CreateDirectory(recoveryDir);
        var id = Guid.NewGuid();
        var snapshotFile = Path.Combine(recoveryDir, $"{id}.json");
        File.WriteAllText(snapshotFile,
            System.Text.Json.JsonSerializer.Serialize(new RecoverySnapshot
            {
                OwnerProcessId = 999999,
                Text = "texto recuperado",
                SavedAt = DateTime.Now,
            }));

        var window = new MainWindow(Services);
        window.Show();
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);

        var card = Assert.IsType<MessageDialog>(window.DialogHost.CurrentCard);
        Assert.Equal("Notas não salvas encontradas", card.TitleText.Text);

        card.PrimaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); // Restaurar
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen);
        WaitFor(() => window.IsStartupCompleted);

        Assert.Equal("texto recuperado", window.ActivePage!.NoteEditor.Text);
        Assert.False(File.Exists(snapshotFile), "Restaurar consome o snapshot");

        // The restored note is born dirty: discard the tab before closing the
        // window, otherwise the close confirmation leaves a live dialog and leaks
        // the DialogCoordinator static guard to the next test.
        ClickTabCloseButton(window);
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);
        ((MessageDialog)window.DialogHost.CurrentCard).SecondaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); // Don't save
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen && !DialogCoordinator.IsOpen);
        window.Close();
    }

    // ----- In-window dialogs (ContentDialog parity) --------------------------

    private void ClickTabCloseButton(MainWindow window)
        => CloseButtonOf(Pills(window).Single()).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    [AvaloniaFact]
    public void DirtyTabClose_OpensTheDialogInsideTheMainWindowHost()
    {
        var window = ShowMainWindow();
        window.ActiveNote!.Text = "alterado";

        ClickTabCloseButton(window);
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);

        var card = Assert.IsType<MessageDialog>(window.DialogHost.CurrentCard);
        Assert.Equal("Alterações não salvas", card.TitleText.Text);

        // Parity with the published WinUI app: WinUI's ContentDialog returns
        // ContentDialogResult.None for the close button ("Cancelar") and Esc, and
        // ConfirmCloseNoteAsync returns false — the tab stays open with the text.
        // Here the close button maps to DialogResult.Close and light dismiss to
        // None; both must cancel. Only "Não salvar" (Secondary) discards.
        card.OkButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); // Cancel
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen && !DialogCoordinator.IsOpen);

        Assert.Equal(1, window.OpenTabCount);
        Assert.Equal("alterado", window.ActiveNote!.Text);

        // Esc takes the same close-button path and must also keep the tab.
        ClickTabCloseButton(window);
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);
        Press(window, PhysicalKey.Escape);
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen && !DialogCoordinator.IsOpen);
        Assert.Equal(1, window.OpenTabCount);
        Assert.Equal("alterado", window.ActiveNote!.Text);

        // "Não salvar" is the only path that discards the dirty tab.
        ClickTabCloseButton(window);
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);
        ((MessageDialog)window.DialogHost.CurrentCard).SecondaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen && !DialogCoordinator.IsOpen);
        Assert.Equal(0, window.OpenTabCount);
    }

    [AvaloniaFact]
    public void OpenDialog_BlocksShortcutsBehindTheOverlay()
    {
        var window = ShowMainWindow();
        window.ActiveNote!.Text = "alterado";
        ClickTabCloseButton(window);
        Pump();
        WaitFor(() => window.DialogHost.IsOpen);

        // Ctrl+T must not reach the window while the modal is up.
        Press(window, PhysicalKey.T, RawInputModifiers.Control);
        Pump();
        Assert.Equal(1, window.OpenTabCount);

        var card = (MessageDialog)window.DialogHost.CurrentCard!;
        card.SecondaryButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); // Don't save
        Pump();
        WaitFor(() => !window.DialogHost.IsOpen && !DialogCoordinator.IsOpen);
    }
}

