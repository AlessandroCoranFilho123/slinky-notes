using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SlinkyNotes.Core;

public sealed class SingleInstanceActivation
{
    public List<string> Paths { get; set; } = new();
    public bool Activate { get; set; } = true;
}

/// <summary>
/// Cross-platform single-instancing: the first window holds a lock file and
/// listens on a named pipe; later launches send the list of files to open (and
/// an activation request) to the primary window and exit. If the pipe is not
/// reachable, the launch drops an atomic request file into Pending/, which the
/// primary drains on startup and while running — so no document is lost.
/// </summary>
public sealed class SingleInstanceCoordinator : IDisposable
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private readonly string lockFilePath;
    private readonly string pendingDirectory;
    private readonly string pipeName;
    private readonly object pendingSync = new();
    private FileStream? lockStream;
    private CancellationTokenSource? listenerCts;
    private Action<SingleInstanceActivation>? onActivation;
    private bool disposed;

    public bool IsPrimary { get; private set; }

    public SingleInstanceCoordinator(AppPaths paths)
    {
        ArgumentNullException.ThrowIfNull(paths);
        lockFilePath = Path.Combine(paths.DataDirectory, "instance.lock");
        pendingDirectory = paths.PendingDirectory;
        pipeName = BuildPipeName(paths.DataDirectory);
    }

    private static string BuildPipeName(string dataDirectory)
    {
        var normalized = OperatingSystem.IsWindows() ? dataDirectory.ToLowerInvariant() : dataDirectory;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..20];
        return $"SlinkyNotes-{hash}";
    }

    /// <summary>
    /// Tries to become the primary instance by exclusively opening the lock file.
    /// The OS releases the lock automatically when this process exits or crashes.
    /// </summary>
    public bool TryBecomePrimary()
    {
        if (IsPrimary)
        {
            return true;
        }

        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(lockFilePath)!);
            lockStream = new FileStream(lockFilePath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
            try
            {
                lockStream.SetLength(0);
                using var writer = new StreamWriter(lockStream, Utf8NoBom, leaveOpen: true);
                writer.Write(Environment.ProcessId.ToString(System.Globalization.CultureInfo.InvariantCulture));
                writer.Flush();
            }
            catch
            {
                // Recording the PID is diagnostic only.
            }

            IsPrimary = true;
            return true;
        }
        catch (IOException)
        {
            return false;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>Starts receiving activations from later launches. Handler runs on a background thread.</summary>
    public void StartListening(Action<SingleInstanceActivation> onActivationReceived)
    {
        if (!IsPrimary)
        {
            throw new InvalidOperationException("Only the primary instance can listen for activations.");
        }

        if (listenerCts is not null)
        {
            return;
        }

        onActivation = onActivationReceived ?? throw new ArgumentNullException(nameof(onActivationReceived));
        listenerCts = new CancellationTokenSource();
        _ = Task.Run(() => PipeLoopAsync(listenerCts.Token));
        _ = Task.Run(() => PendingLoopAsync(listenerCts.Token));
    }

    private async Task PipeLoopAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(
                    pipeName,
                    PipeDirection.InOut,
                    1,
                    PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(token).ConfigureAwait(false);
                using var reader = new StreamReader(server, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
                var line = await reader.ReadLineAsync(token).ConfigureAwait(false);
                if (string.IsNullOrWhiteSpace(line))
                {
                    continue;
                }

                var activation = JsonSerializer.Deserialize<SingleInstanceActivation>(line);
                if (activation is not null)
                {
                    onActivation?.Invoke(activation);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch
            {
                // A client that disconnected mid-message must not stop the listener.
                if (token.IsCancellationRequested)
                {
                    break;
                }
            }
        }
    }

    private async Task PendingLoopAsync(CancellationToken token)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        try
        {
            while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
            {
                foreach (var activation in DrainPending())
                {
                    onActivation?.Invoke(activation);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // normal shutdown
        }
    }

    /// <summary>
    /// Sends an activation to the primary instance. Falls back to an atomic
    /// request file when the pipe is unreachable. Returns false only when both
    /// transports failed, in which case the caller may show its own window.
    /// </summary>
    public bool NotifyPrimary(SingleInstanceActivation activation)
    {
        ArgumentNullException.ThrowIfNull(activation);
        var json = JsonSerializer.Serialize(activation);

        for (var attempt = 0; attempt < 60; attempt++)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
                client.Connect(150);
                using var writer = new StreamWriter(client, Utf8NoBom, leaveOpen: true);
                writer.WriteLine(json);
                writer.Flush();
                return true;
            }
            catch (TimeoutException)
            {
                Thread.Sleep(50);
            }
            catch (IOException)
            {
                Thread.Sleep(50);
            }
            catch
            {
                break;
            }
        }

        return TryWritePending(activation);
    }

    private bool TryWritePending(SingleInstanceActivation activation)
    {
        try
        {
            Directory.CreateDirectory(pendingDirectory);
            var name = $"activation-{DateTime.UtcNow.Ticks:D19}-{Guid.NewGuid():N}.json";
            var target = Path.Combine(pendingDirectory, name);
            var temporary = target + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(activation), Utf8NoBom);
            File.Move(temporary, target, overwrite: true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Consumes every queued activation request, oldest first.</summary>
    public IReadOnlyList<SingleInstanceActivation> DrainPending()
    {
        var results = new List<SingleInstanceActivation>();
        lock (pendingSync)
        {
            if (!Directory.Exists(pendingDirectory))
            {
                return results;
            }

            List<string> files;
            try
            {
                files = new List<string>(Directory.EnumerateFiles(pendingDirectory, "*.json"));
            }
            catch
            {
                return results;
            }

            files.Sort(StringComparer.Ordinal);
            foreach (var file in files)
            {
                try
                {
                    var json = File.ReadAllText(file, Encoding.UTF8);
                    File.Delete(file);
                    var activation = JsonSerializer.Deserialize<SingleInstanceActivation>(json);
                    if (activation is not null)
                    {
                        results.Add(activation);
                    }
                }
                catch
                {
                    // Corrupt/partial request: drop it rather than blocking startup.
                    try
                    {
                        File.Delete(file);
                    }
                    catch
                    {
                        // best-effort
                    }
                }
            }
        }

        return results;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        try
        {
            listenerCts?.Cancel();
        }
        catch
        {
            // best-effort
        }

        listenerCts?.Dispose();
        listenerCts = null;
        try
        {
            lockStream?.Dispose();
        }
        catch
        {
            // best-effort
        }

        lockStream = null;
        IsPrimary = false;
    }
}
