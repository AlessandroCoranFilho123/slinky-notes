using System;
using System.IO;
using System.Threading.Tasks;
using SlinkyNotes.Core;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// SessionStore (Core) contracts: one session file per process, consumed only
/// from dead processes at startup, atomic write (temp + rename) and temp
/// cleanup. Mirrors the guarantees the WinUI SessionService proves in
/// IntegrationTests; this is the cross-platform implementation.
/// </summary>
public sealed class SessionStoreTests : IDisposable
{
    private readonly string directory;
    private readonly AppPaths paths;
    private readonly SessionStore store;

    public SessionStoreTests()
    {
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-session-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        paths = new AppPaths(directory);
        store = new SessionStore(paths);
    }

    public void Dispose()
    {
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    private string SessionFile(int pid) => Path.Combine(directory, $"session-{pid}.json");

    [Fact]
    public async Task SaveOpenFiles_WritesOwnSessionFileWithoutTempLeft()
    {
        var file = Path.Combine(directory, "a.txt");
        await File.WriteAllTextAsync(file, "x");

        await store.SaveOpenFilesAsync(new[] { file });

        Assert.True(File.Exists(SessionFile(Environment.ProcessId)));
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }

    [Fact]
    public async Task SaveOpenFiles_DeduplicatesAndNormalizesPaths()
    {
        var a = Path.Combine(directory, "a.txt");
        await File.WriteAllTextAsync(a, "x");

        await store.SaveOpenFilesAsync(new[] { a, a, "  ", Path.Combine(directory, ".", "a.txt") });

        var json = await File.ReadAllTextAsync(SessionFile(Environment.ProcessId));
        var tokens = System.Text.Json.JsonSerializer.Deserialize<string[]>(json)!;
        Assert.Single(tokens);
    }

    [Fact]
    public async Task LoadAndClear_ConsumesDeadProcessSessionAndKeepsExistingFiles()
    {
        var file = Path.Combine(directory, "aberto.txt");
        await File.WriteAllTextAsync(file, "x");

        var deadFile = SessionFile(999999);
        await File.WriteAllTextAsync(deadFile,
            System.Text.Json.JsonSerializer.Serialize(new[] { file, Path.Combine(directory, "sumiu.txt") }));

        var result = await store.LoadAndClearAsync();

        Assert.Equal(new[] { file }, result);
        Assert.False(File.Exists(deadFile), "sessão consumida deve sumir");
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }

    [Fact]
    public async Task LoadAndClear_DiscardsCorruptSessionFile()
    {
        var deadFile = SessionFile(999999);
        await File.WriteAllTextAsync(deadFile, "[token");

        var result = await store.LoadAndClearAsync();

        Assert.Empty(result);
        Assert.False(File.Exists(deadFile));
    }

    [Fact]
    public async Task LoadAndClear_CleansOldTemp_KeepsFreshTemp()
    {
        var stale = Path.Combine(directory, "session-999999.json.tmp");
        var fresh = Path.Combine(directory, "session-999998.json.tmp");
        await File.WriteAllTextAsync(stale, "[]");
        await File.WriteAllTextAsync(fresh, "[]");
        File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddMinutes(-15));

        await store.LoadAndClearAsync();

        Assert.False(File.Exists(stale));
        Assert.True(File.Exists(fresh));
    }
}