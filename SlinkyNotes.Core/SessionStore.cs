using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SlinkyNotes;

namespace SlinkyNotes.Core;

/// <summary>
/// Remembers which real files are open right now so the next launch can reopen
/// them (a convenience, like a browser restoring tabs). One session file per
/// process; dead processes' files are consumed at startup, live ones are left
/// alone so multiple open windows do not steal each other's session.
/// </summary>
public sealed class SessionStore
{
    private const string LegacySessionFileName = "session.json";
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private readonly AppPaths paths;
    private readonly SemaphoreSlim gate = new(1, 1);

    public SessionStore(AppPaths paths)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
    }

    private static string SessionFileName => $"session-{Environment.ProcessId}.json";
    private static string TemporarySessionFileName => $"{SessionFileName}.tmp";

    public async Task SaveOpenFilesAsync(IEnumerable<string> openFiles)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
            var normalized = openFiles
                .Where(path => !string.IsNullOrWhiteSpace(path))
                .Select(Path.GetFullPath)
                .Distinct(comparer)
                .ToList();

            paths.EnsureDataDirectory();
            var temporaryPath = Path.Combine(paths.DataDirectory, TemporarySessionFileName);
            var sessionPath = Path.Combine(paths.DataDirectory, SessionFileName);
            await File.WriteAllTextAsync(temporaryPath, SessionStateCodec.Serialize(normalized), Utf8NoBom)
                .ConfigureAwait(false);
            File.Move(temporaryPath, sessionPath, overwrite: true);
        }
        catch
        {
            // best-effort; never interrupt normal tab open/close
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<List<string>> LoadAndClearAsync()
    {
        var result = new List<string>();
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            paths.EnsureDataDirectory();
            var cutoffUtc = DateTime.UtcNow.AddMinutes(-10);
            var allFiles = Directory.EnumerateFiles(paths.DataDirectory).ToList();

            foreach (var file in allFiles.Where(path => path.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase)))
            {
                try
                {
                    if (File.GetLastWriteTimeUtc(file) > cutoffUtc)
                    {
                        continue;
                    }

                    File.Delete(file);
                }
                catch
                {
                    // best-effort cleanup
                }
            }

            var sessionFiles = allFiles
                .Select(Path.GetFileName)
                .Where(name => name is not null && IsSessionFile(name) && !IsOwnedByLiveProcess(name))
                .Select(name => Path.Combine(paths.DataDirectory, name!))
                .OrderByDescending(File.GetLastWriteTimeUtc)
                .ToList();

            foreach (var sessionFile in sessionFiles)
            {
                try
                {
                    if (!SessionStateCodec.TryDeserialize(await File.ReadAllTextAsync(sessionFile, Encoding.UTF8)
                            .ConfigureAwait(false), out var storedPaths))
                    {
                        TryDelete(sessionFile);
                        continue;
                    }

                    foreach (var path in storedPaths)
                    {
                        if (!string.IsNullOrWhiteSpace(path) && File.Exists(path))
                        {
                            result.Add(Path.GetFullPath(path));
                        }
                    }

                    TryDelete(sessionFile);
                }
                catch
                {
                    // best-effort per file
                }
            }
        }
        catch
        {
            // best-effort
        }
        finally
        {
            gate.Release();
        }

        var comparer = OperatingSystem.IsWindows() ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;
        return result.Distinct(comparer).ToList();
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch
        {
            // best-effort
        }
    }

    private static bool IsSessionFile(string fileName)
        => fileName.Equals(LegacySessionFileName, StringComparison.OrdinalIgnoreCase)
           || (fileName.StartsWith("session-", StringComparison.OrdinalIgnoreCase)
               && fileName.EndsWith(".json", StringComparison.OrdinalIgnoreCase));

    private static bool IsOwnedByLiveProcess(string fileName)
    {
        if (!fileName.StartsWith("session-", StringComparison.OrdinalIgnoreCase))
        {
            // The legacy file has no owner metadata and is safe to consume once.
            return false;
        }

        var pidText = fileName["session-".Length..^".json".Length];
        if (!int.TryParse(pidText, out var processId))
        {
            return false;
        }

        if (processId == Environment.ProcessId)
        {
            // This process has not written its session yet during startup; a reused
            // PID therefore represents stale state, not a live owner.
            return false;
        }

        return RecoveryStore.IsOwnedByLiveProcess(processId);
    }
}
