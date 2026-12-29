using System;
using System.ComponentModel;
using System.IO;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using SlinkyNotes;

namespace SlinkyNotes.Core;

/// <summary>
/// Cross-platform document model (the Avalonia counterpart of the WinRT
/// StorageFile-based Note). Every disk operation catches its own exceptions and
/// reports them via LastError; editing stays safe even if a file hiccup occurs.
/// Dirty notes periodically write recovery snapshots through RecoveryStore.
/// </summary>
public sealed class NoteDocument : INotifyPropertyChanged
{
    public const int MaxFileSizeBytes = 100 * 1024 * 1024;
    private static readonly TimeSpan DefaultAutosaveDebounce = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan DefaultAutosaveMaximumDelay = TimeSpan.FromSeconds(30);

    public event PropertyChangedEventHandler? PropertyChanged;

    public string? LastError { get; private set; }

    private readonly AppServices services;
    private readonly IFileIo io;
    private readonly Guid recoveryId = Guid.NewGuid();
    private readonly RecoveryLifecycle recoveryLifecycle = new();
    private readonly object autosaveSync = new();
    private readonly TimeSpan autosaveDebounce;
    private readonly TimeSpan autosaveMaximumDelay;
    private Timer? autosaveTimer;
    private DateTime? autosavePendingSince;
    private bool autosaveInFlight;
    private int snapshotGeneration;

    private string? filePath;
    private string text = string.Empty;
    private bool isDirty;

    public NoteDocument() : this(AppServices.Default)
    {
    }

    public NoteDocument(AppServices services)
        : this(services, new SystemFileIo(), DefaultAutosaveDebounce, DefaultAutosaveMaximumDelay)
    {
    }

    internal NoteDocument(AppServices services, IFileIo io)
        : this(services, io, DefaultAutosaveDebounce, DefaultAutosaveMaximumDelay)
    {
    }

    internal NoteDocument(AppServices services, TimeSpan autosaveDebounce, TimeSpan autosaveMaximumDelay)
        : this(services, new SystemFileIo(), autosaveDebounce, autosaveMaximumDelay)
    {
    }

    internal NoteDocument(AppServices services, IFileIo io, TimeSpan autosaveDebounce, TimeSpan autosaveMaximumDelay)
    {
        this.services = services ?? throw new ArgumentNullException(nameof(services));
        this.io = io ?? throw new ArgumentNullException(nameof(io));
        this.autosaveDebounce = autosaveDebounce;
        this.autosaveMaximumDelay = autosaveMaximumDelay;
    }

    public string? FilePath
    {
        get => filePath;
        private set
        {
            if (string.Equals(filePath, value, StringComparison.Ordinal))
            {
                return;
            }

            filePath = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(FileName));
            OnPropertyChanged(nameof(DisplayName));
            OnPropertyChanged(nameof(PathDisplay));
            OnPropertyChanged(nameof(HasFile));
        }
    }

    public string? FileName => filePath is null ? null : Path.GetFileName(filePath);

    public bool HasFile => filePath is not null;

    public TextEncodingKind EncodingKind { get; private set; } = TextEncodingKind.Utf8;
    public bool HasBom { get; private set; }
    public LineEndingKind LineEnding { get; private set; } = LineEndingKind.CrLf;

    public string Text
    {
        get => text;
        set
        {
            // The editor always keeps LF internally; the original on-disk style stays
            // in LineEnding for the next save.
            value = TextFileCodec.NormalizeLineEndings(value ?? string.Empty, out _);
            if (string.Equals(text, value, StringComparison.Ordinal))
            {
                return;
            }

            text = value;
            IsDirty = true;
            OnPropertyChanged();
            ScheduleAutosave();
        }
    }

    public bool IsDirty
    {
        get => isDirty;
        private set
        {
            if (isDirty == value)
            {
                return;
            }

            isDirty = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(DisplayName));
        }
    }

    /// <summary>Tab title: filename (or "Sem título") plus a bullet when there are unsaved changes.</summary>
    public string DisplayName => (FileName ?? "Sem título") + (IsDirty ? " •" : string.Empty);

    /// <summary>Full path shown in the editor toolbar; empty for a never-saved note.</summary>
    public string PathDisplay => filePath ?? string.Empty;

    public async Task<bool> OpenAsync(string path)
    {
        try
        {
            var normalized = Path.GetFullPath(path);
            var info = new FileInfo(normalized);
            if (!info.Exists)
            {
                throw new FileNotFoundException("Arquivo não encontrado.", normalized);
            }

            if (info.Length > MaxFileSizeBytes)
            {
                LastError = "Arquivo acima do limite suportado (100 MB).";
                return false;
            }

            var bytes = await File.ReadAllBytesAsync(normalized).ConfigureAwait(false);
            if (bytes.Length > MaxFileSizeBytes)
            {
                LastError = "Arquivo acima do limite suportado (100 MB).";
                return false;
            }

            if (TextFileCodec.LooksLikeBinary(bytes))
            {
                LastError = "O arquivo não parece ser um documento de texto (conteúdo binário).";
                return false;
            }

            var decoded = TextFileCodec.Decode(bytes);
            text = decoded.Text;
            EncodingKind = decoded.Encoding;
            HasBom = decoded.HasBom;
            LineEnding = decoded.LineEnding;
            OnPropertyChanged(nameof(Text));
            OnPropertyChanged(nameof(EncodingKind));
            OnPropertyChanged(nameof(HasBom));
            OnPropertyChanged(nameof(LineEnding));
            FilePath = normalized;
            IsDirty = false;
            LastError = null;
            await services.RecentFiles.AddAsync(normalized).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            LastError = $"Não foi possível abrir o arquivo: {ex.Message}";
            return false;
        }
    }

    /// <summary>Saves to the current file. Returns false without an error when the note has no file yet.</summary>
    public async Task<bool> SaveAsync()
    {
        var current = filePath;
        return current is not null && await SaveToPathAsync(current).ConfigureAwait(false);
    }

    /// <summary>Writes to the supplied path, adopts it as the note's file and clears recovery.</summary>
    public async Task<bool> SaveToPathAsync(string path)
    {
        try
        {
            var normalized = Path.GetFullPath(path);
            await WriteBytesSafeAsync(
                normalized,
                TextFileCodec.Encode(Text, EncodingKind, HasBom, LineEnding)).ConfigureAwait(false);
            FilePath = normalized;
            IsDirty = false;
            LastError = null;
            await services.RecentFiles.AddAsync(normalized).ConfigureAwait(false);
            await ClearRecoveryAsync(closeNote: false).ConfigureAwait(false);
            return true;
        }
        catch (Exception ex)
        {
            LastError = $"Não foi possível salvar: {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Writes bytes through a temporary file in the same folder and replaces the
    /// target with a rename, preventing a torn file if the process dies mid-write.
    /// Falls back to a direct write when the folder cannot host a temporary file.
    /// The actual writes go through <see cref="io"/> (seam for tests).
    /// </summary>
    private async Task WriteBytesSafeAsync(string targetPath, byte[] bytes)
    {
        string? temporary = null;
        try
        {
            var directory = Path.GetDirectoryName(targetPath);
            var name = Path.GetFileName(targetPath);
            if (string.IsNullOrEmpty(directory) || string.IsNullOrEmpty(name))
            {
                throw new IOException("Caminho de arquivo inválido.");
            }

            temporary = Path.Combine(directory, $"{name}.{Guid.NewGuid():N}.tmp");
            await io.WriteAllBytesAsync(temporary, bytes).ConfigureAwait(false);
            io.Move(temporary, targetPath);
            temporary = null;
        }
        catch
        {
            if (temporary is not null)
            {
                try
                {
                    if (File.Exists(temporary))
                    {
                        File.Delete(temporary);
                    }
                }
                catch
                {
                    // best-effort cleanup
                }
            }

            await io.WriteAllBytesAsync(targetPath, bytes).ConfigureAwait(false);
        }
    }

    public Task<bool> DeleteAsync()
    {
        try
        {
            if (filePath is not null && File.Exists(filePath))
            {
                File.Delete(filePath);
            }

            // The user explicitly confirmed discarding this note's content, so a
            // later close must not prompt "unsaved changes" over a deleted file.
            IsDirty = false;
            LastError = null;
            return Task.FromResult(true);
        }
        catch (Exception ex)
        {
            LastError = $"Não foi possível excluir: {ex.Message}";
            return Task.FromResult(false);
        }
    }

    public void RestoreFromSnapshot(RecoverySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Text = snapshot.Text;
        EncodingKind = snapshot.Encoding;
        HasBom = snapshot.HasBom;
        LineEnding = snapshot.LineEnding;
        IsDirty = true;
    }

    /// <summary>
    /// Reattaches recovered text to its original path when the file still exists.
    /// Snapshots written by the cross-platform app store their path in FileToken;
    /// snapshots without a token stay untitled, matching the WinUI behavior.
    /// </summary>
    public async Task<bool> TryReattachSavedFileAsync(RecoverySnapshot snapshot)
    {
        if (!RecoveryReattachPolicy.CanReattach(snapshot.FileToken, snapshot.FilePath, snapshot.FilePath ?? string.Empty))
        {
            return false;
        }

        try
        {
            if (string.IsNullOrWhiteSpace(snapshot.FilePath) || !File.Exists(snapshot.FilePath))
            {
                return false;
            }

            var normalized = Path.GetFullPath(snapshot.FilePath);
            FilePath = normalized;
            EncodingKind = snapshot.Encoding;
            HasBom = snapshot.HasBom;
            LineEnding = snapshot.LineEnding;
            IsDirty = true;
            await services.RecentFiles.AddAsync(normalized).ConfigureAwait(false);
            return true;
        }
        catch
        {
            // File moved/deleted since: note stays untitled with the recovered text.
            return false;
        }
    }

    public void StopAutosave()
    {
        lock (autosaveSync)
        {
            autosaveTimer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            autosavePendingSince = null;
        }
    }

    private void ScheduleAutosave()
    {
        lock (autosaveSync)
        {
            if (!recoveryLifecycle.CanSchedule)
            {
                return;
            }

            autosavePendingSince ??= DateTime.UtcNow;
            var remaining = autosaveMaximumDelay - (DateTime.UtcNow - autosavePendingSince.Value);
            var due = remaining <= TimeSpan.Zero
                ? TimeSpan.FromMilliseconds(1)
                : remaining < autosaveDebounce ? remaining : autosaveDebounce;

            autosaveTimer ??= new Timer(
                static state => ((NoteDocument)state!).StartAutosaveTick(),
                this,
                Timeout.InfiniteTimeSpan,
                Timeout.InfiniteTimeSpan);
            autosaveTimer.Change(due, Timeout.InfiniteTimeSpan);
        }
    }

    private void StartAutosaveTick()
    {
        lock (autosaveSync)
        {
            autosaveTimer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        _ = RunAutosaveTickAsync();
    }

    private async Task RunAutosaveTickAsync()
    {
        RecoverySnapshot snapshot;
        int generation;
        lock (autosaveSync)
        {
            // F-07: never queue a second serialization while one is in flight.
            if (autosaveInFlight || !recoveryLifecycle.CanSchedule || !IsDirty)
            {
                return;
            }

            if (!recoveryLifecycle.TryBeginWrite() || !IsDirty)
            {
                return;
            }

            autosaveInFlight = true;
            generation = snapshotGeneration;
            var path = filePath;
            snapshot = new RecoverySnapshot
            {
                OwnerProcessId = Environment.ProcessId,
                Text = Text,
                FilePath = path,
                // Cross-platform marker: the path itself is the reattach key.
                FileToken = path,
                SavedAt = DateTime.Now,
                Encoding = EncodingKind,
                HasBom = HasBom,
                LineEnding = LineEnding
            };
        }

        try
        {
            await services.Recovery.SaveSnapshotAsync(recoveryId, snapshot, generation).ConfigureAwait(false);
            lock (autosaveSync)
            {
                autosavePendingSince = null;
            }

            if (IsDirty && !string.Equals(Text, snapshot.Text, StringComparison.Ordinal))
            {
                ScheduleAutosave();
            }
        }
        catch
        {
            lock (autosaveSync)
            {
                autosavePendingSince = null;
            }
        }
        finally
        {
            lock (autosaveSync)
            {
                autosaveInFlight = false;
            }
        }
    }

    /// <summary>Call when this note is closed cleanly so its recovery snapshot does not linger.</summary>
    public async Task ClearRecoveryAsync(bool closeNote = true)
    {
        int generation;
        lock (autosaveSync)
        {
            if (closeNote)
            {
                recoveryLifecycle.Close();
            }

            autosavePendingSince = null;
            if (closeNote)
            {
                autosaveTimer?.Dispose();
                autosaveTimer = null;
            }
            else
            {
                autosaveTimer?.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            }

            snapshotGeneration++;
            generation = snapshotGeneration;
        }

        try
        {
            await services.Recovery.DeleteSnapshotAsync(recoveryId, generation).ConfigureAwait(false);
        }
        catch
        {
            // Non-critical cleanup — a leftover file is one harmless extra prompt later.
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
