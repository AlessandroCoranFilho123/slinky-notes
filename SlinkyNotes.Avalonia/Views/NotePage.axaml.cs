using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using Avalonia.Reactive;
using Avalonia.Threading;
using Avalonia.VisualTree;
using SlinkyNotes.Core;
using SlinkyNotes.Services;

namespace SlinkyNotes.Views;

public sealed partial class NotePage : UserControl
{
    private const double DefaultFontSize = 14;
    private const double MinFontSize = 10;
    private const double MaxFontSize = 40;

    // A UI é pt-BR (rótulos fixos); a contagem não pode variar com a cultura do
    // sistema/runner (en-US mostrava "2,000,001 caracteres").
    private static readonly NumberFormatInfo CharacterCountFormat = new()
    {
        NumberGroupSeparator = ".",
        NumberDecimalDigits = 0,
    };

    private readonly NoteDocument noteModel;
    private bool suppressEditorChange;

    /// <summary>Raised after this note's file has been deleted, asking the parent to close this tab.</summary>
    public event EventHandler? RequestClose;

    /// <summary>Used by "Imprimir" in MainWindow.</summary>
    public string NoteText => noteModel.Text;
    public string NoteTitle => noteModel.FileName ?? "Sem título";

    /// <summary>Título completo da nota (nome + marcador de não salvo), para o título da janela.</summary>
    public string NoteDisplayName => noteModel.DisplayName;

    public NotePage() : this(new NoteDocument())
    {
    }

    public NotePage(NoteDocument note)
    {
        noteModel = note;
        InitializeComponent();

        // NoteEditor.Text is set here (not via binding) and kept in sync via
        // NoteEditor_TextChanged below — a two-way binding on a live-typing TextBox
        // can fight with the caret position on every keystroke, which is exactly the
        // "can only type on one line" symptom.
        suppressEditorChange = true;
        NoteEditor.Text = noteModel.Text;
        suppressEditorChange = false;

        InstallEditorBrushes();
        UpdatePathRow();
        noteModel.PropertyChanged += NoteModel_PropertyChanged;

        MatchCaseCheckBox.IsCheckedChanged += (_, _) => FindNextFrom(0, forward: true, focusEditor: false);

        // Movimentos de caret sem mudança de texto (clique de mouse entre linhas, setas,
        // seleção) não disparam TextChanged, então Ln/Col ficava desatualizado. O
        // TextBox consome esses eventos internamente, por isso handledEventsToo:
        // true. UpdateEditorStatus é O(1) para documentos > 2 MB.
        NoteEditor.AddHandler(PointerPressedEvent, new EventHandler<PointerPressedEventArgs>(CaretMovedStatusUpdate), RoutingStrategies.Bubble, true);
        NoteEditor.AddHandler(KeyDownEvent, new EventHandler<KeyEventArgs>(CaretMovedStatusUpdate), RoutingStrategies.Bubble, true);
        NoteEditor.AddHandler(KeyUpEvent, new EventHandler<KeyEventArgs>(CaretMovedStatusUpdate), RoutingStrategies.Bubble, true);
    }

    private void CaretMovedStatusUpdate(object? sender, PointerPressedEventArgs e) => UpdateEditorStatus();

    private void CaretMovedStatusUpdate(object? sender, KeyEventArgs e) => UpdateEditorStatus();

    /// <summary>Texto do editor (Avalonia 12 declara TextBox.Text como string?).</summary>
    private string EditorText => NoteEditor.Text ?? string.Empty;

    /// <summary>
    /// Avalonia 12 não tem TextBox.Select(start, length): a seleção é definida por
    /// SelectionStart/SelectionEnd (o presenter normaliza a ordem, como em SelectAll).
    /// </summary>
    private void SelectRange(int start, int length)
    {
        NoteEditor.SelectionStart = start;
        NoteEditor.SelectionEnd = start + length;
    }

    /// <summary>Coloca o caret em <paramref name="position"/> sem seleção.</summary>
    private void SetCaret(int position)
    {
        NoteEditor.SelectionStart = position;
        NoteEditor.SelectionEnd = position;
    }

    /// <summary>
    /// Solta tudo que ancora esta página depois que a aba fecha: a inscrição no modelo
    /// e o buffer do editor. Chamado por MainWindow.RemoveTab, o único caminho de
    /// fechamento de aba. Sem isso, cada página já criada permanece alcançável pelo
    /// NoteDocument até o GC coletar o par.
    /// </summary>
    public void ReleaseForClose()
    {
        noteModel.PropertyChanged -= NoteModel_PropertyChanged;

        // Libera o buffer do editor de imediato (a string gerenciada morre com o grafo
        // no GC; o TextBox só solta com o Text vazio).
        suppressEditorChange = true;
        NoteEditor.Text = string.Empty;
        suppressEditorChange = false;
    }

    private void NoteModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(NoteDocument.PathDisplay))
        {
            return;
        }

        // Core raises PropertyChanged from thread-pool I/O continuations
        // (ConfigureAwait(false)); update the visual tree on the UI thread.
        if (Dispatcher.UIThread.CheckAccess())
        {
            UpdatePathRow();
        }
        else
        {
            Dispatcher.UIThread.Post(UpdatePathRow);
        }
    }

    private void UpdatePathRow()
    {
        var path = noteModel.PathDisplay;
        PathRow.Text = path;
        PathRow.IsVisible = !string.IsNullOrEmpty(path);
    }

    private void NoteEditor_KeyUp(object? sender, KeyEventArgs e) => UpdateEditorStatus();

    /// <summary>
    /// Tab inside the editor inserts indentation instead of moving keyboard focus to
    /// the next control (the TextBox default), which made typing code impossible.
    /// Shift+Tab is left untouched so keyboard-only users can still leave the editor.
    /// SelectedText is used (not Text) so the TextBox keeps its native undo history.
    /// </summary>
    private void NoteEditor_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key != Key.Tab)
        {
            return;
        }

        if (e.KeyModifiers.HasFlag(KeyModifiers.Shift))
        {
            return;
        }

        var caret = NoteEditor.SelectionStart;
        NoteEditor.SelectedText = "\t";
        // Setting SelectedText leaves the inserted text selected; place the caret right
        // after it so Tab produces clean indentation instead of a selected block on
        // every press.
        SetCaret(caret + 1);
        e.Handled = true;
    }

    /// <summary>
    /// Barra de status do editor (Ln/Col, encoding, EOL, contagem de caracteres).
    /// Para documentos acima de 2 MB omite Ln/Col: contar linhas por tecla seria O(n);
    /// a contagem usa string.Length e custa O(1), então permanece sempre.
    /// O editor mantém LF internamente (NoteDocument normaliza), então a contagem de
    /// linhas varre '\n' — cobre tanto LF quanto CRLF colado no editor.
    /// </summary>
    private void UpdateEditorStatus()
    {
        var encoding = TextFileCodec.EncodingLabel(noteModel.EncodingKind);
        var eol = TextFileCodec.LineEndingLabel(noteModel.LineEnding);
        var texto = EditorText;
        var caracteres = texto.Length.ToString("N0", CharacterCountFormat);

        if (noteModel.Text.Length > 2_000_000)
        {
            EditorStatus.Text = $"{encoding} · {eol} · {caracteres} caracteres";
            return;
        }
        var caret = Math.Min(NoteEditor.SelectionStart, texto.Length);
        int ln = 1;
        int ultimaQuebra = -1;
        for (int i = 0; i < caret && i < texto.Length; i++)
        {
            if (texto[i] == '\n')
            {
                ln++;
                ultimaQuebra = i;
            }
        }

        int col = caret - ultimaQuebra;
        EditorStatus.Text = $"Ln {ln}, Col {col} · {encoding} · {eol} · {caracteres} caracteres";
    }

    private void NoteEditor_TextChanged(object? sender, TextChangedEventArgs e)
    {
        UpdateEditorStatus();
        if (suppressEditorChange)
        {
            return;
        }

        noteModel.Text = EditorText;
    }

    /// <summary>Texto atual da barra de status; interno para os testes.</summary>
    internal string EditorStatusText => EditorStatus.Text ?? string.Empty;

    /// <summary>
    /// Restores a visible focus indicator for keyboard (Tab) navigation only — the
    /// TextControl* overrides above intentionally silence it for clicks (see
    /// NotePageRoot_PointerPressed), but a Tab-only user still needs to see where
    /// focus is. The indicator is a dedicated Rectangle because the TextBox visual
    /// states override BorderBrush/BorderThickness set on the control itself.
    /// </summary>
    private void NoteEditor_GotFocus(object? sender, FocusChangedEventArgs e)
    {
        FocusUnderline.IsVisible = e.NavigationMethod is NavigationMethod.Tab or NavigationMethod.Directional;
        UpdateEditorStatus();
    }

    private void NoteEditor_LostFocus(object? sender, FocusChangedEventArgs e)
    {
        FocusUnderline.IsVisible = false;
    }

    /// <summary>
    /// Sem unsubscribe: o host desanexa o conteúdo de uma aba ao deselectar e reanexa
    /// ao selecionar, então Loaded dispara a cada troca de aba. Focar aqui deixa o
    /// editor pronto para digitar sem clique extra (mesmo comportamento de criar aba
    /// nova).
    /// </summary>
    private void NotePage_Loaded(object? sender, RoutedEventArgs e) => FocusEditorForTabActivation();

    /// <summary>
    /// Focus for tab activation (new tab or tab switch) without moving the caret.
    /// Skips while the find bar is open so its text box keeps the focus.
    /// </summary>
    public void FocusEditorForTabActivation()
    {
        if (!FindBar.IsVisible)
        {
            NoteEditor.Focus();
        }
    }

    // ----- Fallback focus for taps outside the editor -----------------

    /// <summary>
    /// The TextBox owns every tap inside its bounds. This is important both for
    /// existing newline-created lines and for the visual area below the only line,
    /// which is not a real document line. Only a tap outside the editor gets the
    /// page-level fallback.
    /// </summary>
    private void NotePageRoot_PointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (e.Handled)
        {
            return;
        }

        var source = e.Source as Visual;
        var tappedInsideEditor = source is not null && IsDescendantOf(source, NoteEditor);
        var tappedInsideFindBar = source is not null && IsDescendantOf(source, FindBar);
        var position = e.GetPosition(NoteEditor);
        var withinEditorBounds = EditorTapRouting.IsWithinEditorBounds(
            position.X,
            position.Y,
            NoteEditor.Bounds.Width,
            NoteEditor.Bounds.Height);

        if (EditorTapRouting.ShouldPreserveNativeHandling(tappedInsideEditor, tappedInsideFindBar))
        {
            return;
        }

        if (withinEditorBounds)
        {
            // The point is inside the editor surface but did not resolve to a text
            // descendant (for example, visual space below the last logical line). Keep
            // the existing valid caret and restore focus without inventing a line or
            // moving the caret to the end of the document.
            NoteEditor.Focus();
            return;
        }

        NoteEditor.Focus();
        var end = EditorText.Length;
        SetCaret(end);
        UpdateEditorStatus();
    }

    /// <summary>
    /// Keeps the current valid caret when the click lands in visual space that is
    /// outside the collapsed native TextBox surface. It intentionally does not select
    /// or create a line; the document remains unchanged.
    /// </summary>
    public void FocusEditorWithoutMovingCaret()
    {
        NoteEditor.Focus();
    }

    /// <summary>
    /// Instala as cores estáveis do editor (foreground/caret). O fundo fica
    /// transparente nos recursos locais acima — a superfície da página (pincel
    /// estável Background) aparece por baixo em todos os estados.
    /// </summary>
    private void InstallEditorBrushes()
    {
        NoteEditor.Foreground = ThemeService.Instance.Foreground;
        NoteEditor.CaretBrush = ThemeService.Instance.Foreground;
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

    // ----- Save / Delete (called from the "Arquivo" menu) ------------------------------

    public async Task SaveAsync()
    {
        if (noteModel.HasFile)
        {
            if (!await noteModel.SaveAsync() && noteModel.LastError is string error)
            {
                await ShowErrorAsync("Não foi possível salvar", error);
            }

            return;
        }

        // Nota sem arquivo: "Salvar" abre o "Salvar como" (comportamento do Note WinUI,
        // que caía em SaveAsAsync quando File era nulo).
        await SaveAsCoreAsync();
    }

    public async Task SaveAsAsync() => await SaveAsCoreAsync();

    private async Task SaveAsCoreAsync()
    {
        var storage = TopLevel.GetTopLevel(this)?.StorageProvider;
        if (storage is null)
        {
            return;
        }

        IStorageFile? chosen;
        try
        {
            chosen = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
            {
                Title = "Salvar como",
                SuggestedFileName = noteModel.HasFile
                    ? Path.GetFileNameWithoutExtension(noteModel.FilePath)
                    : "Nova nota",
                DefaultExtension = "txt",
                FileTypeChoices = new[]
                {
                    new FilePickerFileType("Documento de texto")
                    {
                        Patterns = new[] { "*.txt", "*.log", "*.ini", "*.json", "*.csv", "*.md" },
                    },
                },
            });
        }
        catch (Exception ex)
        {
            await ShowErrorAsync("Não foi possível salvar", ex.Message);
            return;
        }

        if (chosen is null)
        {
            return; // usuário cancelou — não é erro
        }

        var path = StorageProviderExtensions.TryGetLocalPath(chosen);
        if (string.IsNullOrEmpty(path))
        {
            await ShowErrorAsync("Não foi possível salvar", "Caminho de arquivo inválido.");
            return;
        }

        if (!await noteModel.SaveToPathAsync(path) && noteModel.LastError is string error)
        {
            await ShowErrorAsync("Não foi possível salvar", error);
        }
    }

    public async Task DeleteFileAsync()
    {
        // WinUI marks DefaultButton = Close here: "Cancelar" is the accent button
        // and the Enter target in this dialog.
        var result = (await DialogCoordinator.ShowAsync(new MessageDialog(
            "Excluir arquivo",
            noteModel.HasFile
                ? $"Isso vai apagar \"{noteModel.FileName}\" do disco definitivamente. Continuar?"
                : "Esta nota ainda não foi salva em disco. Fechar mesmo assim?",
            primaryText: "Excluir",
            primaryIsDefault: false,
            closeIsDefault: true), TopLevel.GetTopLevel(this) as Window))?.Result;

        if (result is not DialogResult.Primary)
        {
            return;
        }

        if (!await noteModel.DeleteAsync())
        {
            await ShowErrorAsync("Não foi possível excluir", noteModel.LastError ?? "Erro desconhecido.");
            return;
        }

        RequestClose?.Invoke(this, EventArgs.Empty);
    }

    private async Task ShowErrorAsync(string title, string message)
        => await DialogCoordinator.ShowAsync(new MessageDialog(title, message), TopLevel.GetTopLevel(this) as Window);

    // ----- Edit menu operations (called from MainWindow's "Editar" menu) ------------------------------

    public void Undo()
    {
        if (NoteEditor.CanUndo)
        {
            NoteEditor.Undo();
        }
    }

    public void Redo()
    {
        if (NoteEditor.CanRedo)
        {
            NoteEditor.Redo();
        }
    }

    public async Task Copy()
    {
        if (string.IsNullOrEmpty(NoteEditor.SelectedText))
        {
            return;
        }

        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is not null)
            {
                await clipboard.SetTextAsync(NoteEditor.SelectedText);
            }
        }
        catch
        {
            // Clipboard é recurso compartilhado e best-effort.
        }
    }

    public async Task Cut()
    {
        if (string.IsNullOrEmpty(NoteEditor.SelectedText))
        {
            return;
        }

        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is not null)
            {
                await clipboard.SetTextAsync(NoteEditor.SelectedText);
            }
        }
        catch
        {
            // Clipboard é recurso compartilhado e best-effort.
        }

        NoteEditor.SelectedText = string.Empty;
    }

    public async Task Paste()
    {
        try
        {
            var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
            if (clipboard is null)
            {
                return;
            }

            var text = await clipboard.TryGetTextAsync();
            if (text is null)
            {
                return;
            }

            NoteEditor.SelectedText = text;
        }
        catch
        {
            // Clipboard é recurso compartilhado e best-effort: falha aqui não deve
            // travar o editor (ver auditoria de estática A1).
        }
    }

    public void DeleteSelection() => NoteEditor.SelectedText = string.Empty;

    public void SelectAllText() => NoteEditor.SelectAll();

    // ----- Zoom ------------------------------

    public void ZoomIn() => ApplyFontSize(NoteEditor.FontSize + 2);

    public void ZoomOut() => ApplyFontSize(NoteEditor.FontSize - 2);

    public void ResetZoom() => ApplyFontSize(DefaultFontSize);

    private void ApplyFontSize(double size)
    {
        size = Math.Clamp(size, MinFontSize, MaxFontSize);
        NoteEditor.FontSize = size;
    }

    // ----- Localizar / Localizar e substituir ------------------------------

    /// <summary>Opens the find bar (and the replace row, if requested).</summary>
    public void OpenFindBar(bool withReplace)
    {
        FindBar.IsVisible = true;
        ReplaceRow.IsVisible = withReplace;

        if (!string.IsNullOrEmpty(NoteEditor.SelectedText))
        {
            FindTextBox.Text = NoteEditor.SelectedText;
        }

        FindTextBox.Focus();
        FindTextBox.SelectAll();
        UpdateFindStatus();
    }

    private void CloseFindBar_Click(object? sender, RoutedEventArgs e) => CloseFindBar();

    private void CloseFindBar()
    {
        FindBar.IsVisible = false;
        NoteEditor.Focus();
    }

    private void FindBar_KeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            FindNextFrom(NoteEditor.SelectionStart + (NoteEditor.SelectionEnd - NoteEditor.SelectionStart), forward: true);
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            CloseFindBar();
            e.Handled = true;
        }
    }

    private void FindTextBox_TextChanged(object? sender, TextChangedEventArgs e)
        => FindNextFrom(0, forward: true, focusEditor: false);

    private void FindNext_Click(object? sender, RoutedEventArgs e) =>
        FindNextFrom(NoteEditor.SelectionStart + (NoteEditor.SelectionEnd - NoteEditor.SelectionStart), forward: true);

    private void FindPrevious_Click(object? sender, RoutedEventArgs e) =>
        FindNextFrom(NoteEditor.SelectionStart - 1, forward: false);

    private void FindNextFrom(int fromIndex, bool forward, bool focusEditor = true)
    {
        var term = FindTextBox.Text;
        if (string.IsNullOrEmpty(term))
        {
            FindStatusText.Text = string.Empty;
            return;
        }

        var comparison = MatchCaseCheckBox.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var text = EditorText;
        var index = TextSearch.FindNextIndex(text, term, fromIndex, forward, comparison);

        if (index < 0)
        {
            FindStatusText.Text = "Não encontrado";
            return;
        }

        if (focusEditor)
        {
            NoteEditor.Focus();
        }

        SelectRange(index, term.Length);
        UpdateFindStatus();
        UpdateEditorStatus();
    }

    private void UpdateFindStatus()
    {
        var term = FindTextBox.Text;
        if (string.IsNullOrEmpty(term))
        {
            FindStatusText.Text = string.Empty;
            return;
        }

        var comparison = MatchCaseCheckBox.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var count = TextSearch.CountOccurrences(EditorText, term, comparison);
        FindStatusText.Text = count == 0 ? "Não encontrado" : $"{count} ocorrência(s)";
    }

    private void Replace_Click(object? sender, RoutedEventArgs e)
    {
        var term = FindTextBox.Text;
        if (string.IsNullOrEmpty(term))
        {
            return;
        }

        var comparison = MatchCaseCheckBox.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;

        if (NoteEditor.SelectionEnd - NoteEditor.SelectionStart == term.Length &&
            string.Equals(NoteEditor.SelectedText, term, comparison))
        {
            var start = NoteEditor.SelectionStart;
            var replacement = ReplaceTextBox.Text ?? string.Empty;
            NoteEditor.SelectedText = replacement;
            FindNextFrom(start + replacement.Length, forward: true);
        }
        else
        {
            FindNextFrom(NoteEditor.SelectionStart, forward: true);
        }
    }

    private void ReplaceAll_Click(object? sender, RoutedEventArgs e)
    {
        var term = FindTextBox.Text;
        if (string.IsNullOrEmpty(term))
        {
            return;
        }

        var comparison = MatchCaseCheckBox.IsChecked == true ? StringComparison.Ordinal : StringComparison.OrdinalIgnoreCase;
        var replacement = ReplaceTextBox.Text;

        // Aplicar de trás para frente via SelectedText preserva o undo nativo do
        // TextBox; atribuir Text = resultado zeraria o histórico (Ctrl+Z inútil).
        var positions = TextSearch.FindAll(EditorText, term, comparison);
        if (positions.Count == 0)
        {
            FindStatusText.Text = "Não encontrado";
            return;
        }

        for (int i = positions.Count - 1; i >= 0; i--)
        {
            SelectRange(positions[i], term.Length);
            NoteEditor.SelectedText = replacement;
        }

        FindStatusText.Text = $"{positions.Count} substituição(ões) feita(s)";
    }
}
