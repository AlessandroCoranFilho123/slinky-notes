using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using SlinkyNotes.Core;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// SingleInstanceCoordinator (Core): the exclusive lock that decides which
/// instance owns the window, the named-pipe handoff between launches and the
/// Pending/ queue as the no-loss fallback when the pipe is unreachable. A lost
/// activation means a lost document, so these contracts are data-loss guards.
/// </summary>
public sealed class SingleInstanceCoordinatorTests : IDisposable
{
    private readonly string directory;
    private readonly SingleInstanceCoordinator? primary;

    public SingleInstanceCoordinatorTests()
    {
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-instance-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        primary = new SingleInstanceCoordinator(new AppPaths(directory));
        primary.TryBecomePrimary();
    }

    public void Dispose()
    {
        primary?.Dispose();
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void TryBecomePrimary_SecondInstanceFails_ThenSucceedsAfterDispose()
    {
        var second = new SingleInstanceCoordinator(new AppPaths(directory));

        Assert.False(second.TryBecomePrimary(), "lock exclusivo: segunda instância não pode ser primária");

        second.Dispose();
        primary!.Dispose();

        var third = new SingleInstanceCoordinator(new AppPaths(directory));
        Assert.True(third.TryBecomePrimary(), "lock liberado após o dono morrer");
        third.Dispose();
    }

    [Fact]
    public void NotifyPrimary_ReachesTheListenerThroughThePipe()
    {
        var received = new ConcurrentQueue<SingleInstanceActivation>();
        primary!.StartListening(received.Enqueue);

        var second = new SingleInstanceCoordinator(new AppPaths(directory));
        var sent = new SingleInstanceActivation { Paths = { Path.Combine(directory, "a.txt") } };

        Assert.True(second.NotifyPrimary(sent));

        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (received.IsEmpty && DateTime.UtcNow < deadline)
        {
            Thread.Sleep(50);
        }

        Assert.Single(received);
        Assert.Equal(sent.Paths, received.First().Paths);
        second.Dispose();
    }

    [Fact]
    public void NotifyPrimary_WithoutListener_FallsBackToPendingFile_WhichDrainsInOrder()
    {
        // Sem instância escutando: a ativação vira arquivo atômico em Pending/.
        // (Connect sem servidor espera o timeout; o teste aceita esse custo uma vez.)
        var orphan = new SingleInstanceCoordinator(new AppPaths(directory));
        Assert.True(orphan.NotifyPrimary(new SingleInstanceActivation { Paths = { "C:/a.txt" } }));
        orphan.Dispose();

        var pending = Path.Combine(directory, "Pending");
        var files = Directory.GetFiles(pending, "*.json").OrderBy(name => name, StringComparer.Ordinal).ToArray();
        Assert.Single(files);

        var drained = primary!.DrainPending();

        Assert.Single(drained);
        Assert.Equal(new[] { "C:/a.txt" }, drained[0].Paths);
        Assert.Empty(Directory.GetFiles(pending, "*.json"));
    }

    [Fact]
    public void DrainPending_CorruptRequestIsDroppedInsteadOfBlockingStartup()
    {
        var pending = Path.Combine(directory, "Pending");
        Directory.CreateDirectory(pending);
        File.WriteAllText(Path.Combine(pending, "activation-0000000000000000000-corrupt.json"), "{ quebrado");

        var drained = primary!.DrainPending();

        Assert.Empty(drained);
        Assert.Empty(Directory.GetFiles(pending, "*.json"));
    }
}