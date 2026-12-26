using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SlinkyNotes.Core;

public sealed class RecentFileEntry
{
    public string Path { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
}

/// <summary>
/// Cross-platform "Abrir recente". On WinUI the entries carried a
/// MostRecentlyUsedList token; on the plain filesystem the path is stable
/// enough, so the list is simply an ordered JSON file in the config directory.
/// The ordering/insertion rules still come from RecentFileListPolicy.
/// </summary>
public sealed class RecentFilesStore
{
    private const int MaxEntries = 10;
    private const string FileName = "recent-files.json";
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);

    private readonly AppPaths paths;
    private readonly SemaphoreSlim gate = new(1, 1);

    public RecentFilesStore(AppPaths paths)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
    }

    public string StorePath => Path.Combine(paths.ConfigDirectory, FileName);

    public async Task<List<RecentFileEntry>> LoadAsync()
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            return await LoadCoreAsync().ConfigureAwait(false);
        }
        catch
        {
            return new List<RecentFileEntry>();
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<List<RecentFileEntry>> LoadCoreAsync()
    {
        if (!File.Exists(StorePath))
        {
            return new List<RecentFileEntry>();
        }

        var json = await File.ReadAllTextAsync(StorePath, Encoding.UTF8).ConfigureAwait(false);
        return JsonSerializer.Deserialize<List<RecentFileEntry>>(json) ?? new List<RecentFileEntry>();
    }

    private async Task SaveCoreAsync(List<RecentFileEntry> entries)
    {
        paths.EnsureConfigDirectory();
        var temporary = StorePath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            await File.WriteAllTextAsync(temporary, JsonSerializer.Serialize(entries), Utf8NoBom).ConfigureAwait(false);
            File.Move(temporary, StorePath, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
            {
                try
                {
                    File.Delete(temporary);
                }
                catch
                {
                    // best-effort cleanup
                }
            }
        }
    }

    public async Task AddAsync(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var normalized = Path.GetFullPath(path);
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var entries = await LoadCoreAsync().ConfigureAwait(false);
            var updated = RecentFileListPolicy.Insert(
                entries.Select(entry => new RecentFileListEntry(entry.Path, entry.DisplayName, entry.Path)),
                new RecentFileListEntry(normalized, Path.GetFileName(normalized), normalized),
                MaxEntries);

            var saved = updated
                .Select(entry => new RecentFileEntry { Path = entry.Path, DisplayName = entry.DisplayName })
                .ToList();
            await SaveCoreAsync(saved).ConfigureAwait(false);
        }
        catch
        {
            // Recent files are a convenience, never critical data.
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RemoveAsync(string path)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var entries = await LoadCoreAsync().ConfigureAwait(false);
            entries.RemoveAll(entry => string.Equals(entry.Path, path, StringComparison.OrdinalIgnoreCase));
            await SaveCoreAsync(entries).ConfigureAwait(false);
        }
        catch
        {
            // Recent files are a convenience, never critical data.
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Returns the path when the file still exists; null when it was moved or deleted.</summary>
    public string? TryResolveExistingPath(RecentFileEntry entry)
    {
        try
        {
            return !string.IsNullOrWhiteSpace(entry.Path) && File.Exists(entry.Path)
                ? Path.GetFullPath(entry.Path)
                : null;
        }
        catch
        {
            return null;
        }
    }
}
