using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SlinkyNotes.Core;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// RecoveryStore (Core) contracts: atomic snapshot writes, generation
/// invalidation against stale in-flight writes (R1/R2 of the race audit),
/// startup cleanup of dead-process temp files and the live-process filter.
/// The WinUI RecoveryService has its own integration tests; this is the
/// separate cross-platform implementation and must carry the same guarantees.
/// </summary>
public sealed class RecoveryStoreTests : IDisposable
{
    private readonly string directory;
    private readonly AppPaths paths;
    private readonly RecoveryStore store;

    public RecoveryStoreTests()
    {
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-recovery-{Guid.NewGuid():N}");
        paths = new AppPaths(directory);
        store = new RecoveryStore(paths);
    }

    public void Dispose()
    {
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    private string SnapshotPath(Guid id) => Path.Combine(store.RecoveryDirectory, $"{id}.json");

    private static RecoverySnapshot Snapshot(string text, int pid = 999999) => new()
    {
        OwnerProcessId = pid,
        Text = text,
        SavedAt = DateTime.Now,
    };

    [Fact]
    public async Task SaveThenDeleteThenStaleSave_NoSnapshotResurrected_R1()
    {
        var id = Guid.NewGuid();

        await store.SaveSnapshotAsync(id, Snapshot("rascunho"), generation: 1);
        Assert.True(File.Exists(SnapshotPath(id)));

        await store.DeleteSnapshotAsync(id, generation: 2);
        Assert.False(File.Exists(SnapshotPath(id)));

        // Tick capturado antes do salvar: precisa ser recusado, não ressuscitar.
        await store.SaveSnapshotAsync(id, Snapshot("rascunho"), generation: 1);

        Assert.False(File.Exists(SnapshotPath(id)), "snapshot obsoleto ressuscitado após o salvar (R1)");
        Assert.Empty(Directory.GetFiles(store.RecoveryDirectory, "*.tmp"));
    }

    [Fact]
    public async Task StaleSaveThenFreshTick_WritesNormally()
    {
        var id = Guid.NewGuid();

        await store.SaveSnapshotAsync(id, Snapshot("a"), generation: 1);
        await store.DeleteSnapshotAsync(id, generation: 2);
        await store.SaveSnapshotAsync(id, Snapshot("a"), generation: 1); // recusado

        await store.SaveSnapshotAsync(id, Snapshot("b"), generation: 2);

        Assert.Contains("b", await File.ReadAllTextAsync(SnapshotPath(id)));
    }

    [Fact]
    public async Task OlderDeleteNeverLowersTheInvalidatedMark()
    {
        var id = Guid.NewGuid();

        await store.SaveSnapshotAsync(id, Snapshot("a"), generation: 5);
        await store.DeleteSnapshotAsync(id, generation: 6);
        await store.DeleteSnapshotAsync(id, generation: 3); // marca não regride

        await store.SaveSnapshotAsync(id, Snapshot("b"), generation: 6);
        Assert.True(File.Exists(SnapshotPath(id)));
    }

    [Fact]
    public async Task DeleteTwiceIsIdempotent()
    {
        var id = Guid.NewGuid();
        await store.SaveSnapshotAsync(id, Snapshot("a"), generation: 1);

        await store.DeleteSnapshotAsync(id, generation: 2);
        await store.DeleteSnapshotAsync(id, generation: 2);

        Assert.False(File.Exists(SnapshotPath(id)));
    }

    [Fact]
    public async Task ConcurrentSavesLeaveOneFileAndNoTemp()
    {
        var id = Guid.NewGuid();

        await Task.WhenAll(
            store.SaveSnapshotAsync(id, Snapshot("igual"), generation: 1),
            store.SaveSnapshotAsync(id, Snapshot("igual"), generation: 1));

        Assert.True(File.Exists(SnapshotPath(id)));
        Assert.Empty(Directory.GetFiles(store.RecoveryDirectory, "*.tmp"));
    }

    [Fact]
    public async Task FindLeftover_CleansOldTemp_KeepsFreshTempAndDeadPidSnapshots_SkipsLivePidAndCorrupt()
    {
        Directory.CreateDirectory(store.RecoveryDirectory);

        var stale = Path.Combine(store.RecoveryDirectory, "stale.json.aaa.tmp");
        var fresh = Path.Combine(store.RecoveryDirectory, "fresh.json.bbb.tmp");
        var dead = Path.Combine(store.RecoveryDirectory, "dead.json");
        var live = Path.Combine(store.RecoveryDirectory, "live.json");
        var corrupt = Path.Combine(store.RecoveryDirectory, "corrupt.json");

        await File.WriteAllTextAsync(stale, "{}");
        await File.WriteAllTextAsync(fresh, "{}");
        var deadSnapshot = Snapshot("vale", 999999);
        deadSnapshot.SavedAt = DateTime.Now.AddMinutes(-2);
        var liveSnapshot = Snapshot("vivo", Environment.ProcessId);
        liveSnapshot.SavedAt = DateTime.Now.AddMinutes(-1);
        await File.WriteAllTextAsync(dead, System.Text.Json.JsonSerializer.Serialize(deadSnapshot));
        await File.WriteAllTextAsync(live, System.Text.Json.JsonSerializer.Serialize(liveSnapshot));
        await File.WriteAllTextAsync(corrupt, "{ quebrado");

        File.SetLastWriteTimeUtc(stale, DateTime.UtcNow.AddMinutes(-15));

        var leftovers = await store.FindLeftoverSnapshotsAsync();

        Assert.False(File.Exists(stale), ".tmp velho é lixo de processo morto");
        Assert.True(File.Exists(fresh), ".tmp fresco pode estar em voo em outra janela viva");
        Assert.Contains(leftovers, item => item.Snapshot.Text == "vale");
        // PID próprio conta como obsoleto no startup (o processo ainda não produziu
        // snapshot próprio; um PID reciclado é resíduo) — mesma semântica documentada
        // de SessionStore.IsOwnedByLiveProcess.
        Assert.Contains(leftovers, item => item.Snapshot.Text == "vivo");
        Assert.DoesNotContain(leftovers, item => item.Path == corrupt);
        // Ordenação por SavedAt (o mais antigo primeiro).
        Assert.Equal(new[] { "vale", "vivo" }, leftovers.Select(item => item.Snapshot.Text).ToArray());
    }
}