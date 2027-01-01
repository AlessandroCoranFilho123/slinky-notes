using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SlinkyNotes.Core;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// RecentFilesStore (Core): ordered JSON list with bump-to-top, case-insensitive
/// dedupe by path and a 10-entry cap (RecentFileListPolicy), plus best-effort
/// resolution of entries whose file moved. The WinUI MRU-backed service has its
/// own coverage; this is the cross-platform store.
/// </summary>
public sealed class RecentFilesStoreTests : IDisposable
{
    private readonly string directory;
    private readonly RecentFilesStore store;

    public RecentFilesStoreTests()
    {
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-recent-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        store = new RecentFilesStore(new AppPaths(directory));
    }

    public void Dispose()
    {
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    [Fact]
    public async Task Add_BumpsToTop_DedupesCaseInsensitively_AndCapsAtTen()
    {
        var files = Enumerable.Range(1, 10)
            .Select(index => Path.Combine(directory, $"arquivo-{index}.txt"))
            .ToList();
        foreach (var file in files)
        {
            await File.WriteAllTextAsync(file, "x");
        }

        foreach (var file in files)
        {
            await store.AddAsync(file);
        }

        // Reopening the last (with case changed) must bubble to top without duplicating.
        await store.AddAsync(files[0].ToUpperInvariant());

        var entries = await store.LoadAsync();

        // Top: the reopened (case changed); then the previous ones in reverse
        // insertion order, without the removed duplicate (the last of the reversed
        // sequence). Enumerable.Reverse (LINQ), not List<T>.Reverse() (void, in-place).
        var expected = new List<string> { files[0].ToUpperInvariant() };
        expected.AddRange(files.AsEnumerable().Reverse().Take(9));
        Assert.Equal(expected, entries.Select(entry => entry.Path).ToArray());
    }

    [Fact]
    public async Task Add_MoreThanTenDistinctFiles_KeepsOnlyTheTenMostRecent()
    {
        // The cap of the STORE itself (RecentFilesStore.AddAsync), not just the
        // policy: the MaxEntries 10→20 mutant survived with only 10 distinct entries.
        var files = Enumerable.Range(1, 12)
            .Select(index => Path.Combine(directory, $"m-{index}.txt"))
            .ToList();
        foreach (var file in files)
        {
            await File.WriteAllTextAsync(file, "x");
        }

        foreach (var file in files)
        {
            await store.AddAsync(file);
        }

        var entries = await store.LoadAsync();

        Assert.Equal(10, entries.Count);
        Assert.Equal(files.TakeLast(10).AsEnumerable().Reverse(), entries.Select(entry => entry.Path));
    }

    [Fact]
    public async Task Add_BlankPath_IsIgnored()
    {
        await store.AddAsync("   ");

        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public async Task Remove_DropsTheEntry()
    {
        var file = Path.Combine(directory, "tchau.txt");
        await File.WriteAllTextAsync(file, "x");
        await store.AddAsync(file);

        await store.RemoveAsync(file);

        Assert.Empty(await store.LoadAsync());
    }

    [Fact]
    public async Task TryResolveExistingPath_ReturnsFullPathOnlyForLiveFiles()
    {
        var live = Path.Combine(directory, "vivo.txt");
        await File.WriteAllTextAsync(live, "x");

        Assert.Equal(Path.GetFullPath(live), store.TryResolveExistingPath(new RecentFileEntry { Path = live }));
        Assert.Null(store.TryResolveExistingPath(new RecentFileEntry { Path = Path.Combine(directory, "morreu.txt") }));
        Assert.Null(store.TryResolveExistingPath(new RecentFileEntry { Path = "  " }));
    }

    [Fact]
    public async Task Load_CorruptJson_ReturnsEmptyListInsteadOfThrowing()
    {
        await File.WriteAllTextAsync(store.StorePath, "{ não é json");

        Assert.Empty(await store.LoadAsync());
    }
}