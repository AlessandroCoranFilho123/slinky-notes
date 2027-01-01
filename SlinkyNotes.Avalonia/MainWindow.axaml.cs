using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Chrome;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Reactive;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SlinkyNotes.Core;
using SlinkyNotes.Views;

namespace SlinkyNotes;

public sealed partial class MainWindow : Window
{
    private bool closeConfirmed;
    private bool closePromptOpen;
    private bool startupRestorationInProgress = true;

    /// <summary>Abas abertas: uma entrada por nota, com a pill, a página e os handlers.</summary>
    private readonly Dictionary<NoteDocument, NoteTab> tabs = new();
    private Button? _selectedPill;

    /// <summary>Estado (sessão, recentes, recovery, settings) desta janela; injetável nos testes headless.</summary>
    private readonly AppServices services;

    /// <summary>Last print settings used (same lifetime as the WinUI MainWindow field).</summary>
    private PrintSettings currentPrintSettings = new();

    /// <summary>True quando a restauração inicial (recovery, sessão, recentes, arquivo de launch) terminou.</summary>
    internal bool IsStartupCompleted { get; private set; }

    internal int OpenTabCount => tabs.Count;
    internal NoteDocument? ActiveNote => GetActiveNote();
    internal NotePage? ActivePage => GetActiveNotePage();

    private sealed class NoteTab
    {
        public required NoteDocument Note { get; init; }
        public required Button Pill { get; init; }
        public required NotePage Page { get; init; }
        public required TextBlock Title { get; init; }
        public PropertyChangedEventHandler? TitleHandler { get; set; }
        public PropertyChangedEventHandler? FileHandler { get; set; }
    }

    public MainWindow() : this(AppServices.Default)
    {
    }

    public MainWindow(AppServices services)
    {
        this.services = services ?? throw new ArgumentNullException(nameof(services));
        InitializeComponent();

        RequestedThemeVariant = ThemeService.Instance.Variant;
        ThemeService.Instance.ThemeChanged += ThemeService_ThemeChanged;
        Closed += MainWindow_Closed;

        // Outro processo pode ter mudado o tema compartilhado enquanto esta janela
        // estava em segundo plano; re-lê quando ela se torna ativa — o momento em
        // que um tema velho ficaria visível de fato.
        ObserveProperty(IsActiveProperty, active =>
        {
            if (active)
            {
                ThemeService.Instance.RefreshFromStorage();
            }
        });

        try
        {
            Icon = new WindowIcon(new Avalonia.Media.Imaging.Bitmap(
                AssetLoader.Open(new Uri("avares://SlinkyNotes/Assets/AppIcon.ico"))));
        }
        catch
        {
            // Ícone é cosmético; nunca bloquear a janela por causa dele.
        }

        if (OperatingSystem.IsWindows())
        {
            // Hit-test do title bar customizado: a linha arrasta a janela (HTCAPTION),
            // os caption buttons recebem o clique (HTCLIENT). As título/botões desenhados
            // pelo Avalonia são suprimidos para não duplicarem estes.
            WindowDecorationProperties.SetElementRole(TitleBarRow, WindowDecorationsElementRole.TitleBar);
            WindowDecorationProperties.SetElementRole(MinimizeButton, WindowDecorationsElementRole.User);
            WindowDecorationProperties.SetElementRole(MaximizeRestoreButton, WindowDecorationsElementRole.User);
            WindowDecorationProperties.SetElementRole(CloseWindowButton, WindowDecorationsElementRole.User);
            WindowDrawnDecorations.SetTitleBarDecorations(this, TitleBarDecorations.None);
        }
        else
        {
            // Linux: o gerenciador de janelas desenha a title bar; a linha desenhada
            // pelo app a duplicaria. O WM também fornece bordas/redimensionamento.
            TitleBarRow.IsVisible = false;
            ExtendClientAreaToDecorationsHint = false;
        }

        ObserveProperty(WindowStateProperty, state =>
        {
            var maximized = state == WindowState.Maximized;
            MaximizePath.IsVisible = !maximized;
            RestorePath.IsVisible = maximized;
        });

        // Arquivos arrastados do Explorer abrem em abas.
        DragDrop.SetAllowDrop(RootGrid, true);
        DragDrop.AddDragOverHandler(RootGrid, RootGrid_DragOver);
        DragDrop.AddDropHandler(RootGrid, RootGrid_DragDrop);

        // A aba em branco inicial é criada após o restore de sessão/recovery, e só
        // quando nenhum arquivo veio na inicialização (ver MainWindow_Opened).
    }

    private void ThemeService_ThemeChanged(object? sender, EventArgs e)
        => RequestedThemeVariant = ThemeService.Instance.Variant;

    /// <summary>
    /// Avalonia 12 não expõe um Subscribe público para IObservable (nem depende de
    /// System.Reactive), então a observação de propriedades usa um observer mínimo.
    /// </summary>
    private void ObserveProperty<T>(AvaloniaProperty<T> property, Action<T> onNext)
        => this.GetObservable(property).Subscribe(new SimpleObserver<T>(onNext));

    private sealed class SimpleObserver<T> : IObserver<T>
    {
        private readonly Action<T> _onNext;

        public SimpleObserver(Action<T> onNext) => _onNext = onNext;

        public void OnCompleted()
        {
        }

        public void OnError(Exception error)
        {
        }

        public void OnNext(T value) => _onNext(value);
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        ThemeService.Instance.ThemeChanged -= ThemeService_ThemeChanged;
        Closed -= MainWindow_Closed;
    }

    // ----- Startup: crash recovery, session restore, recent files ----------------

    private async void MainWindow_Opened(object? sender, EventArgs e)
    {
        Opened -= MainWindow_Opened; // only run this once, at startup

        try
        {
            var recoveredPaths = await CheckForRecoverableNotesAsync();
            await RestoreSessionAsync(recoveredPaths);
            await RefreshRecentFilesMenuAsync();
        }
        finally
        {
            startupRestorationInProgress = false;
            await RefreshSessionAsync();

            // Documento(s) recebido(s) na ativação (associação de arquivos /
            // "Abrir com"), abertos antes da decisão sobre a aba em branco:
            // abrir um arquivo específico não deve vir com uma aba vazia junto.
            if (PendingLaunchPath is not null)
            {
                var caminho = PendingLaunchPath;
                PendingLaunchPath = null;
                await OpenPathAsync(caminho);
            }

            foreach (var caminho in pendingExternalOpens)
            {
                await OpenPathAsync(caminho);
            }

            pendingExternalOpens.Clear();

            // The blank note only exists when nothing else opened: no session
            // restore, no recovery, no launch file. It also covers a launch
            // file that failed to open, so the window is never empty.
            if (tabs.Count == 0)
            {
                AddNoteTab(new NoteDocument(services));
            }

            UpdateWindowTitle();
            IsStartupCompleted = true;
        }
    }

    /// <summary>Returns the file paths (if any) that were just restored, so session-restore can skip re-opening the same files stale.</summary>
    private async Task<HashSet<string>> CheckForRecoverableNotesAsync()
    {
        var recoveredPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var leftovers = await services.Recovery.FindLeftoverSnapshotsAsync();

        if (leftovers.Count == 0)
        {
            return recoveredPaths;
        }

        var result = (await DialogCoordinator.ShowAsync(new MessageDialog(
            "Notas não salvas encontradas",
            $"O Slinky Notes parece ter sido fechado sem salvar {leftovers.Count} nota(s) da última vez. Restaurar o conteúdo?",
            primaryText: "Restaurar",
            secondaryText: "Descartar",
            closeText: "Decidir depois",
            primaryIsDefault: true), this))?.Result;

        // F-04: só Restaurar e Descartar consomem os snapshots. Esc/fechar
        // ("Decidir depois") preserva tudo no disco para a próxima abertura.
        if (result is DialogResult.Primary or DialogResult.Secondary)
        {
            foreach (var (_, snapshot) in leftovers)
            {
                var note = new NoteDocument(services);
                note.RestoreFromSnapshot(snapshot);

                if (result == DialogResult.Primary)
                {
                    // Reanexa o arquivo em background: nunca trava o fluxo de restauração.
                    _ = ReattachSavedFileSafelyAsync(note, snapshot);
                }

                AddNoteTab(note);

                if (!string.IsNullOrEmpty(snapshot.FilePath))
                {
                    recoveredPaths.Add(snapshot.FilePath);
                }
            }

            foreach (var (snapshotFile, _) in leftovers)
            {
                RecoveryStore.DeleteFileQuietly(snapshotFile);
            }
        }

        return recoveredPaths;
    }

    /// <summary>Reanexa o arquivo salvo ao snapshot em background: nunca trava a restauração do texto.</summary>
    private static async Task ReattachSavedFileSafelyAsync(NoteDocument note, RecoverySnapshot snapshot)
    {
        try
        {
            await note.TryReattachSavedFileAsync(snapshot);
        }
        catch
        {
            // Falha na reanexação: a nota fica com o texto do snapshot, sem arquivo vinculado.
        }
    }

    /// <summary>Reopens whatever real files were open last time — a plain convenience, unrelated to crash recovery.</summary>
    private async Task RestoreSessionAsync(HashSet<string> excludePaths)
    {
        var files = await services.Session.LoadAndClearAsync();

        foreach (var file in SessionRestorePolicy.Filter(files, file => file, excludePaths))
        {
            var note = new NoteDocument(services);
            if (await note.OpenAsync(file))
            {
                AddNoteTab(note);
            }
        }
    }

    private async Task RefreshSessionAsync()
    {
        var openFiles = tabs.Values
            .Select(tab => tab.Note.FilePath)
            .Where(path => path is not null)
            .Select(path => path!);

        await services.Session.SaveOpenFilesAsync(openFiles);
    }

    private async Task RefreshRecentFilesMenuAsync()
    {
        var entries = await services.RecentFiles.LoadAsync();

        RecentFilesMenuItem.Items.Clear();

        if (entries.Count == 0)
        {
            RecentFilesMenuItem.Items.Add(new MenuItem { Header = "(nenhum arquivo recente)", IsEnabled = false });
            return;
        }

        foreach (var entry in entries)
        {
            var item = new MenuItem { Header = entry.DisplayName };
            item.Click += async (s, e) => await OpenRecentFileAsync(entry);
            RecentFilesMenuItem.Items.Add(item);
        }
    }

    private async Task OpenRecentFileAsync(RecentFileEntry entry)
    {
        var resolved = services.RecentFiles.TryResolveExistingPath(entry);
        if (resolved is null)
        {
            await DialogCoordinator.ShowInfoAsync(
                "Não foi possível abrir",
                $"\"{entry.DisplayName}\" não foi encontrado — pode ter sido movido ou excluído.",
                this);
            await services.RecentFiles.RemoveAsync(entry.Path);
            await RefreshRecentFilesMenuAsync();
            return;
        }

        if (FindTabByPath(resolved) is Button existente)
        {
            SelectTab(existente);
            return;
        }

        var note = new NoteDocument(services);
        if (!await note.OpenAsync(resolved))
        {
            await DialogCoordinator.ShowInfoAsync("Não foi possível abrir o arquivo", note.LastError ?? "Erro desconhecido.", this);
            return;
        }

        AddNoteTab(note);
        await RefreshRecentFilesMenuAsync();
    }

    // ----- Tab management -----------------------------------------------------

    private void AddNoteTab(NoteDocument note, int? insertAtIndex = null)
    {
        // Assinaturas de PropertyChanged por aba, guardadas para poderem ser
        // removidas no fechamento (mesma classe de leak do app WinUI).
        var titleHandler = new PropertyChangedEventHandler((s, e) =>
        {
            if (e.PropertyName != nameof(NoteDocument.DisplayName))
            {
                return;
            }

            // Core raises PropertyChanged after ConfigureAwait(false) I/O
            // continuations (thread pool); touch the window only on the UI thread.
            if (Dispatcher.UIThread.CheckAccess())
            {
                UpdateWindowTitle();
            }
            else
            {
                Dispatcher.UIThread.Post(UpdateWindowTitle);
            }
        });
        note.PropertyChanged += titleHandler;

        var page = new NotePage(note);
        page.RequestClose += async (s, e) =>
        {
            if (await ConfirmCloseNoteAsync(note))
            {
                RemoveTab(note);
            }
        };

        var title = new TextBlock
        {
            Text = note.DisplayName,
            VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
            HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left,
            TextTrimming = TextTrimming.CharacterEllipsis,
        };

        var close = new Button
        {
            Content = "✕",
            Theme = Application.Current?.Resources["TabCloseButton"] as ControlTheme,
        };

        // O clique no "x" não pode vazar para a pill (que trocaria de aba).
        // PointerPressed só cobre o aperto; o Click é um evento roteado que
        // borbulha do "x" para a pill e o handler pill.Click selecionaria a
        // pill removida (deixando _selectedPill obsoleto). Marcar Handled no
        // handler do "x" bloqueia a bolha (achado dos testes headless).
        close.PointerPressed += (s, e) => e.Handled = true;
        close.Click += async (s, e) =>
        {
            e.Handled = true;
            if (await ConfirmCloseNoteAsync(note))
            {
                RemoveTab(note);
            }
        };

        var content = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        content.Children.Add(title);
        Grid.SetColumn(close, 1);
        content.Children.Add(close);

        var pill = new Button
        {
            Content = content,
            Theme = Application.Current?.Resources["NoteTabPill"] as ControlTheme,
            Tag = note,
        };
        pill.Click += (s, e) => SelectTab(pill);

        var fileHandler = new PropertyChangedEventHandler((s, e) =>
        {
            if (e.PropertyName != nameof(NoteDocument.DisplayName)
                && e.PropertyName != nameof(NoteDocument.FilePath))
            {
                return;
            }

            if (Dispatcher.UIThread.CheckAccess())
            {
                RefreshFileUi(note, title, e.PropertyName);
            }
            else
            {
                Dispatcher.UIThread.Post(() => RefreshFileUi(note, title, e.PropertyName));
            }
        });
        note.PropertyChanged += fileHandler;

        tabs[note] = new NoteTab
        {
            Note = note,
            Pill = pill,
            Page = page,
            Title = title,
            TitleHandler = titleHandler,
            FileHandler = fileHandler,
        };

        // O "+" é o último filho do strip: as pills são inseridas antes dele.
        var insertAt = insertAtIndex is int index && index >= 0
            ? Math.Min(index, TabStripPanel.Children.Count - 1)
            : TabStripPanel.Children.Count - 1;
        TabStripPanel.Children.Insert(insertAt, pill);

        SelectTab(pill);
        if (!startupRestorationInProgress)
        {
            _ = RefreshSessionAsync();
        }

        ScheduleTabWidthUpdate();
    }

    private void RefreshFileUi(NoteDocument note, TextBlock title, string? propertyName)
    {
        if (propertyName == nameof(NoteDocument.DisplayName))
        {
            title.Text = note.DisplayName;
            ScheduleTabWidthUpdate();
        }

        if (propertyName == nameof(NoteDocument.FilePath))
        {
            if (!startupRestorationInProgress)
            {
                _ = RefreshSessionAsync();
            }

            _ = RefreshRecentFilesMenuAsync();
        }
    }

    /// <summary>Removes a note's tab (if it has one) and clears its recovery snapshot — the one place all tab-closing paths should go through.</summary>
    private void RemoveTab(NoteDocument note)
    {
        if (tabs.TryGetValue(note, out var tab))
        {
            // Soltar tudo que ancora a página ANTES de perder a referência.
            tab.Page.ReleaseForClose();
            note.PropertyChanged -= tab.TitleHandler;
            note.PropertyChanged -= tab.FileHandler;
            tabs.Remove(note);

            var wasSelected = ReferenceEquals(TabContentHost.Content, tab.Page);
            var removedIndex = TabStripPanel.Children.IndexOf(tab.Pill);
            TabStripPanel.Children.Remove(tab.Pill);

            if (wasSelected)
            {
                // O TabView do WinUI selecionava a aba vizinha automaticamente ao
                // remover a selecionada; replicar com a pill adjacente.
                var remaining = TabStripPanel.Children.OfType<Button>()
                    .Where(b => b.Tag is NoteDocument)
                    .ToList();
                if (remaining.Count > 0)
                {
                    SelectTab(remaining[Math.Min(removedIndex, remaining.Count - 1)]);
                }
            }
        }

        note.StopAutosave();
        _ = note.ClearRecoveryAsync();
        _ = RefreshSessionAsync();

        // Devolver memória grande ao SO logo após o fechamento (sem o GC
        // explícito, a string UTF-16 de ~20 MB + a árvore nativa da página
        // só voltariam sob pressão de memória). Não-bloqueante.
        if (note.Text.Length > 5_000_000)
        {
            GC.Collect(2, GCCollectionMode.Optimized, blocking: false, compacting: false);
        }

        ScheduleTabWidthUpdate();
    }

    private void SelectTab(Button pill)
    {
        foreach (var child in TabStripPanel.Children)
        {
            if (child is not Button button || button.Tag is not NoteDocument)
            {
                continue;
            }

            var selected = ReferenceEquals(button, pill);
            button.Classes.Set("selected", selected);
            if (tabs.TryGetValue((NoteDocument)button.Tag, out var tab))
            {
                tab.Title.FontWeight = selected
                    ? Avalonia.Media.FontWeight.SemiBold
                    : Avalonia.Media.FontWeight.Normal;
            }
        }

        _selectedPill = pill;
        if (pill.Tag is NoteDocument note && tabs.TryGetValue(note, out var activeTab))
        {
            TabContentHost.Content = activeTab.Page;
        }

        UpdateWindowTitle();

        // Foco adiado: durante a troca, o clique no cabeçalho ainda pode tomar o
        // foco de volta, e o conteúdo da aba recém-selecionada pode ainda não
        // estar no visual tree.
        Dispatcher.UIThread.Post(
            () => GetActiveNotePage()?.FocusEditorForTabActivation(),
            DispatcherPriority.Background);
    }

    /// <summary>
    /// TabWidthMode=Equal do WinUI: todas as pills com a mesma largura. O WinUI
    /// divide a largura útil do strip (descontando o botão "+") igualmente entre
    /// as abas, com teto (~240) para não esticar demais; medido no app WinUI:
    /// 1–2 abas ≈ 236 px, 10 abas ≈ 110 px numa janela de 1200 px. Replicado
    /// abaixo recalculando a cada mudança de abas E de tamanho da janela.
    /// </summary>
    private void ScheduleTabWidthUpdate()
        => Dispatcher.UIThread.Post(UpdateTabWidths, DispatcherPriority.Background);

    private void MainWindow_SizeChanged(object? sender, SizeChangedEventArgs e)
        => ScheduleTabWidthUpdate();

    private void UpdateTabWidths()
    {
        var pills = TabStripPanel.Children.OfType<Button>()
            .Where(b => b.Tag is NoteDocument)
            .ToList();
        if (pills.Count == 0)
        {
            return;
        }

        var stripWidth = TabStripHost.Bounds.Width;
        if (stripWidth <= 0)
        {
            return; // ainda sem layout
        }

        // Largura útil = strip menos o slot do "+" (32 + margem esquerda 3).
        var addSlot = AddTabButton.Bounds.Width + 3;
        const double gap = 4; // margem 2+2 entre pills vizinhas
        var available = Math.Max(0, stripWidth - addSlot);
        var perTab = (available - (pills.Count - 1) * gap) / pills.Count;
        var width = Math.Clamp(perTab, 100, 240);
        foreach (var pill in pills)
        {
            pill.Width = width;
        }
    }

    private NotePage? GetActiveNotePage() => TabContentHost.Content as NotePage;

    private NoteDocument? GetActiveNote() => _selectedPill?.Tag as NoteDocument;

    /// <summary>Caminho de documento recebido na ativação (associação de arquivos / "Abrir com"), aberto após o restore.</summary>
    public string? PendingLaunchPath { get; set; }

    /// <summary>
    /// Caminhos chegando enquanto o startup ainda restaura sessão/recovery (ativas
    /// redirecionadas por single-instancing): enfileirados até o restore terminar
    /// para não disputar com ele; depois, abertura imediata.
    /// </summary>
    private readonly List<string> pendingExternalOpens = new();

    public void EnqueueOpenPath(string path)
    {
        if (startupRestorationInProgress)
        {
            pendingExternalOpens.Add(path);
            return;
        }

        _ = OpenPathAsync(path);
    }

    /// <summary>
    /// Traz esta janela de volta para primeiro plano para uma ativação externa
    /// (documento aberto com o app minimizado).
    /// </summary>
    public void RestoreAndActivate()
    {
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Show();
        Activate();
    }

    /// <summary>
    /// Atualiza o título da janela (taskbar/Alt-Tab) com o nome do documento da
    /// aba ativa, sem o marcador de não salvo. O <c>•</c> de sujo fica apenas no
    /// pill da aba (<see cref="NoteDocument.DisplayName"/>): no Linux o título é
    /// desenhado pelo frame do servidor (mutter-x11-frames), onde o marcador
    /// renderizava como glifo errado na fonte da decoração; o título do SO também
    /// não deve mudar a cada tecla. O caption da title bar customizada fica fixo
    /// em "Slinky Notes" (definido no XAML).
    /// </summary>
    private void UpdateWindowTitle()
    {
        var page = GetActiveNotePage();
        Title = page is null ? "Slinky Notes" : page.NoteTitle + " - Slinky Notes";
    }

    /// <summary>Abre um documento por caminho (ativação por arquivo / drag & drop), focando a aba se já estiver aberto.</summary>
    public async Task OpenPathAsync(string path)
    {
        try
        {
            var normalized = Path.GetFullPath(path);
            if (FindTabByPath(normalized) is Button existente)
            {
                SelectTab(existente);
                return;
            }

            var note = new NoteDocument(services);
            if (!await note.OpenAsync(normalized))
            {
                await DialogCoordinator.ShowInfoAsync("Não foi possível abrir o arquivo", note.LastError ?? "Erro desconhecido.", this);
                return;
            }

            AddNoteTab(note);
            await RefreshRecentFilesMenuAsync();
        }
        catch (Exception ex)
        {
            await DialogCoordinator.ShowInfoAsync("Não foi possível abrir o arquivo", ex.Message, this);
        }
    }

    /// <summary>Finds the open tab backed by the given path, so re-opening a file focuses it instead of forking a second editable copy.</summary>
    private Button? FindTabByPath(string path)
    {
        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        foreach (var tab in tabs.Values)
        {
            if (tab.Note.HasFile && comparer.Equals(tab.Note.FilePath, path))
            {
                return tab.Pill;
            }
        }

        return null;
    }

    private List<NoteDocument> GetOpenNotes() => tabs.Values.Select(tab => tab.Note).ToList();

    private async Task<bool> ConfirmCloseNoteAsync(NoteDocument note)
    {
        if (!note.IsDirty)
        {
            return true;
        }

        if (DialogCoordinator.IsOpen)
        {
            return false;
        }

        var result = (await DialogCoordinator.ShowAsync(new MessageDialog(
            "Alterações não salvas",
            $"Deseja salvar as alterações em \"{note.DisplayName.TrimEnd('•', ' ')}\" antes de continuar?",
            primaryText: "Salvar",
            secondaryText: "Não salvar",
            closeText: "Cancelar",
            primaryIsDefault: true), this))?.Result;

        // WinUI's ContentDialog returns ContentDialogResult.None for the close
        // button ("Cancelar") as well as Esc; here the close button maps to
        // DialogResult.Close and light dismiss to None — both cancel.
        if (result is null or DialogResult.None or DialogResult.Close)
        {
            return false;
        }

        if (result == DialogResult.Primary)
        {
            var saved = await note.SaveAsync();
            if (!saved && note.LastError is string error)
            {
                await DialogCoordinator.ShowInfoAsync("Não foi possível salvar", error, this);
            }

            return saved;
        }

        return true;
    }

    private async void MainWindow_Closing(object? sender, WindowClosingEventArgs e)
    {
        if (closeConfirmed)
        {
            return;
        }

        e.Cancel = true;
        if (closePromptOpen)
        {
            return;
        }

        closePromptOpen = true;
        try
        {
            await ConfirmAndExitAsync();
        }
        finally
        {
            closePromptOpen = false;
        }
    }

    private async Task ConfirmAndExitAsync()
    {
        var notes = GetOpenNotes();

        foreach (var note in notes)
        {
            if (!await ConfirmCloseNoteAsync(note))
            {
                return;
            }
        }

        foreach (var note in notes)
        {
            await note.ClearRecoveryAsync();
        }

        closeConfirmed = true;

        // WinUI usava Application.Current.Exit(): encerra o processo (e qualquer
        // diálogo modal ainda aberto) sem depender do fechamento suave da janela.
        // Shutdown() tem a mesma semântica (força o fechamento das janelas e para
        // o loop de UI), inclusive com diálogo de recovery aberto no startup.
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
        else
        {
            Close();
        }
    }

    // ----- Title bar ----------------------------------------------------------

    private void TitleBarRow_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        // Fallback: no Windows o hit-test TitleBar (HTCAPTION) já resolve o arrasto
        // no nível do SO; se ele não ocorrer (composição DWM desligada), inicia o
        // arrasto aqui — sem atrapalhar os caption buttons.
        var source = e.Source as Visual;
        if (source is not null &&
            (IsDescendantOf(source, MinimizeButton) ||
             IsDescendantOf(source, MaximizeRestoreButton) ||
             IsDescendantOf(source, CloseWindowButton)))
        {
            return;
        }

        if (!e.Handled)
        {
            BeginMoveDrag(e);
        }
    }

    private static bool IsDescendantOf(Visual element, Visual ancestor)
    {
        foreach (var current in element.GetSelfAndVisualAncestors())
        {
            if (ReferenceEquals(current, ancestor))
            {
                return true;
            }
        }

        return false;
    }

    private void MinimizeButton_Click(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void MaximizeRestoreButton_Click(object? sender, RoutedEventArgs e)
        => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void CloseWindowButton_Click(object? sender, RoutedEventArgs e) => Close();

    // ----- Drag & drop ---------------------------------------------------------

    private void RootGrid_DragOver(object? sender, DragEventArgs e)
    {
        e.DragEffects = DataTransferExtensions.TryGetFiles(e.DataTransfer) is not null
            ? DragDropEffects.Copy
            : DragDropEffects.None;
        e.Handled = true;
    }

    private async void RootGrid_DragDrop(object? sender, DragEventArgs e)
    {
        var files = DataTransferExtensions.TryGetFiles(e.DataTransfer);
        if (files is null)
        {
            return;
        }

        foreach (var file in files.OfType<IStorageFile>())
        {
            var path = StorageProviderExtensions.TryGetLocalPath(file);
            if (!string.IsNullOrEmpty(path))
            {
                await OpenPathAsync(path);
            }
        }
    }

    // ----- Menu: Arquivo --------------------------------------------------------

    private async void NovoMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (GetActiveNote() is not NoteDocument currentNote)
        {
            return;
        }

        if (!await ConfirmCloseNoteAsync(currentNote))
        {
            return;
        }

        var index = _selectedPill is not null ? TabStripPanel.Children.IndexOf(_selectedPill) : -1;
        RemoveTab(currentNote);
        AddNoteTab(new NoteDocument(services), index >= 0 ? index : null);
    }

    internal void NovaAba() => AddNoteTab(new NoteDocument(services));

    private async void NovaJanelaMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        try
        {
            var exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath))
            {
                await DialogCoordinator.ShowInfoAsync("Nova janela", "O caminho do aplicativo não está disponível.", this);
                return;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = exePath,
                Arguments = "--new-window",
                // false: caminho absoluto do exe — funciona via CreateProcess no
                // Windows e via exec no Linux (UseShellExecute=true não é
                // confiável em Unix).
                UseShellExecute = false,
            });
        }
        catch (Exception ex)
        {
            await DialogCoordinator.ShowInfoAsync("Não foi possível abrir uma nova janela", ex.Message, this);
        }
    }

    private async void OpenFileButton_Click(object? sender, RoutedEventArgs e) => await OpenFilePickerAsync();

    private async Task OpenFilePickerAsync()
    {
        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        IReadOnlyList<IStorageFile> files;
        try
        {
            files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
            {
                Title = "Abrir",
                AllowMultiple = false,
            });
        }
        catch (Exception ex)
        {
            await DialogCoordinator.ShowInfoAsync("Não foi possível abrir o arquivo", ex.Message, this);
            return;
        }

        var file = files.FirstOrDefault();
        if (file is null)
        {
            return;
        }

        var path = StorageProviderExtensions.TryGetLocalPath(file);
        if (string.IsNullOrEmpty(path))
        {
            return;
        }

        await OpenPathAsync(path);
    }

    private async void SalvarMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (GetActiveNotePage() is NotePage page)
        {
            await page.SaveAsync();
            await RefreshRecentFilesMenuAsync();
        }
    }

    private async void SalvarComoMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (GetActiveNotePage() is NotePage page)
        {
            await page.SaveAsAsync();
            await RefreshRecentFilesMenuAsync();
        }
    }

    private async void ExcluirArquivoMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (GetActiveNotePage() is NotePage page)
        {
            await page.DeleteFileAsync();
        }
    }

    private async void ConfigurarMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        // Theme picker is an in-window modal card (DialogHost) now: the old
        // ThemeWindow was a separate window and floated above any dialog open in
        // the main window (product request: no window over modals).
        await DialogCoordinator.ShowAsync(new ThemeDialog(), this);
    }

    private async void SairMenuItem_Click(object? sender, RoutedEventArgs e) => await ConfirmAndExitAsync();

    // ----- Menu: Editar ----------------------------------------------------------

    private void UndoMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.Undo();
    private void CutMenuItem_Click(object? sender, RoutedEventArgs e) => _ = GetActiveNotePage()?.Cut();
    private void CopyMenuItem_Click(object? sender, RoutedEventArgs e) => _ = GetActiveNotePage()?.Copy();

    private async void PasteMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        var page = GetActiveNotePage();
        if (page is not null)
        {
            await page.Paste();
        }
    }

    private void DeleteSelectionMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.DeleteSelection();
    private void SelectAllMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.SelectAllText();
    private void ZoomInMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.ZoomIn();
    private void ZoomOutMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.ZoomOut();
    private void ZoomResetMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.ResetZoom();

    private void FindMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.OpenFindBar(withReplace: false);

    private void FindReplaceMenuItem_Click(object? sender, RoutedEventArgs e) => GetActiveNotePage()?.OpenFindBar(withReplace: true);

    // ----- Atalhos de teclado -------------------------------------------------------
    // Only for actions with no native default handler. Ctrl+Z/X/C/V/A already work as
    // soon as NoteEditor has focus (TextBox handles those on its own) — adding a global
    // accelerator for them too would be redundant and risks fighting with that default
    // behavior, so they're intentionally left out here.

    private async void MainWindow_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Handled || !e.KeyModifiers.HasFlag(KeyModifiers.Control))
        {
            return;
        }

        var shift = e.KeyModifiers.HasFlag(KeyModifiers.Shift);

        switch (e.Key)
        {
            case Key.N:
                e.Handled = true;
                NovoMenuItem_Click(this, new RoutedEventArgs());
                break;
            case Key.T:
                e.Handled = true;
                NovaAba();
                break;
            case Key.O:
                e.Handled = true;
                await OpenFilePickerAsync();
                break;
            case Key.S:
                e.Handled = true;
                if (closePromptOpen || DialogCoordinator.IsOpen)
                {
                    return;
                }

                if (shift)
                {
                    SalvarComoMenuItem_Click(this, new RoutedEventArgs());
                }
                else
                {
                    SalvarMenuItem_Click(this, new RoutedEventArgs());
                }

                break;
            case Key.F:
                e.Handled = true;
                FindMenuItem_Click(this, new RoutedEventArgs());
                break;
            case Key.H:
                e.Handled = true;
                FindReplaceMenuItem_Click(this, new RoutedEventArgs());
                break;
            case Key.P:
                e.Handled = true;
                ImprimirMenuItem_Click(this, new RoutedEventArgs());
                break;
            case Key.W:
                e.Handled = true;
                await FecharAbaAsync();
                break;
            case Key.Add:
            case Key.OemPlus:
                e.Handled = true;
                ZoomInMenuItem_Click(this, new RoutedEventArgs());
                break;
            case Key.Subtract:
            case Key.OemMinus:
                e.Handled = true;
                ZoomOutMenuItem_Click(this, new RoutedEventArgs());
                break;
            case Key.D0:
            case Key.NumPad0:
                e.Handled = true;
                ZoomResetMenuItem_Click(this, new RoutedEventArgs());
                break;
        }
    }

    private async Task FecharAbaAsync()
    {
        if (closePromptOpen || DialogCoordinator.IsOpen || GetActiveNote() is not NoteDocument note)
        {
            return;
        }

        if (await ConfirmCloseNoteAsync(note))
        {
            RemoveTab(note);
            if (tabs.Count == 0)
            {
                NovaAba();
            }
        }
    }

    // ----- Imprimir ---------------------------------------------------------------

    private async void ImprimirMenuItem_Click(object? sender, RoutedEventArgs e)
    {
        if (GetActiveNotePage() is not NotePage page)
        {
            return;
        }

        // Sem impressoras/CUPS: mesma mensagem do fallback do app WinUI (PrintManager.IsSupported).
        if (!PrintService.IsSupported)
        {
            await DialogCoordinator.ShowInfoAsync("Impressão", "A impressão não está disponível neste dispositivo.", this);
            return;
        }

        var settingsDialog = new PrintSettingsDialog(currentPrintSettings);
        var settings = await DialogCoordinator.ShowPrintAsync(settingsDialog, this);
        if (settings is null)
        {
            return; // Cancelar
        }

        currentPrintSettings = settings;
        var outcome = PrintService.Print(this, page.NoteTitle, page.NoteText, settings);
        if (outcome == PrintOutcome.Failed)
        {
            await DialogCoordinator.ShowInfoAsync("Impressão", "A impressão falhou.", this);
        }
        else if (outcome == PrintOutcome.Unavailable)
        {
            await DialogCoordinator.ShowInfoAsync("Impressão", "A impressão não está disponível neste dispositivo.", this);
        }
    }

    private void NovaAbaMenuItem_Click(object? sender, RoutedEventArgs e) => NovaAba();

    private void AddTabButton_Click(object? sender, RoutedEventArgs e) => NovaAba();
}
