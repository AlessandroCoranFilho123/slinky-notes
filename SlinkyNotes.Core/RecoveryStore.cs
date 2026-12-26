using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SlinkyNotes;

namespace SlinkyNotes.Core;

public sealed record LeftoverRecoverySnapshot(string Path, RecoverySnapshot Snapshot);

/// <summary>
/// Cross-platform recovery snapshots: one JSON file per open dirty note under
/// {DataDirectory}/Recovery. Atomic write (temp + rename), snapshot generation
/// invalidation to prevent a stale in-flight write from resurrecting a snapshot
/// after save/close (RACE-AUDIT R1/R2), and startup cleanup of old temp files.
/// </summary>
public sealed class RecoveryStore
{
    private static readonly UTF8Encoding Utf8NoBom = new(encoderShouldEmitUTF8Identifier: false);
    private readonly AppPaths paths;
    private readonly SemaphoreSlim gate = new(1, 1);
    private readonly Dictionary<string, int> invalidatedGenerations = new(StringComparer.OrdinalIgnoreCase);

    public RecoveryStore(AppPaths paths)
    {
        this.paths = paths ?? throw new ArgumentNullException(nameof(paths));
    }

    public string RecoveryDirectory => paths.RecoveryDirectory;

    public async Task SaveSnapshotAsync(Guid recoveryId, RecoverySnapshot snapshot, int generation)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        await gate.WaitAsync().ConfigureAwait(false);
        string? temporaryFile = null;
        var fileName = $"{recoveryId}.json";

        try
        {
            Directory.CreateDirectory(RecoveryDirectory);
            if (invalidatedGenerations.TryGetValue(fileName, out var invalidated))
            {
                if (generation < invalidated)
                {
                    invalidatedGenerations.Remove(fileName);
                    var stalePath = Path.Combine(RecoveryDirectory, fileName);
                    try
                    {
                        if (File.Exists(stalePath))
                        {
                            File.Delete(stalePath);
                        }
                    }
                    catch
                    {
                        // best-effort cleanup
                    }
                    return;
                }

                invalidatedGenerations.Remove(fileName);
            }

            temporaryFile = Path.Combine(RecoveryDirectory, $"{fileName}.{Guid.NewGuid():N}.tmp");
            var json = await Task.Run(() => RecoverySnapshotCodec.Serialize(snapshot)).ConfigureAwait(false);
            await File.WriteAllTextAsync(temporaryFile, json, Utf8NoBom).ConfigureAwait(false);
            File.Move(temporaryFile, Path.Combine(RecoveryDirectory, fileName), overwrite: true);
            temporaryFile = null;
        }
        finally
        {
            if (temporaryFile is not null)
            {
                try
                {
                    File.Delete(temporaryFile);
                }
                catch
                {
                    // best-effort cleanup
                }
            }

            gate.Release();
        }
    }

    public async Task DeleteSnapshotAsync(Guid recoveryId, int generation)
    {
        await gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var fileName = $"{recoveryId}.json";
            invalidatedGenerations[fileName] = Math.Max(
                invalidatedGenerations.TryGetValue(fileName, out var current) ? current : 0,
                generation);

            var snapshotPath = Path.Combine(RecoveryDirectory, fileName);
            if (File.Exists(snapshotPath))
            {
                File.Delete(snapshotPath);
            }
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>Reads every leftover snapshot. Corrupt or partial files are skipped rather than blocking startup.</summary>
    public async Task<List<LeftoverRecoverySnapshot>> FindLeftoverSnapshotsAsync()
    {
        var results = new List<LeftoverRecoverySnapshot>();
        try
        {
            Directory.CreateDirectory(RecoveryDirectory);
        }
        catch
        {
            return results;
        }

        IEnumerable<string> files;
        try
        {
            files = Directory.EnumerateFiles(RecoveryDirectory);
        }
        catch
        {
            return results;
        }

        var cutoffUtc = DateTime.UtcNow.AddMinutes(-10);
        foreach (var file in files)
        {
            try
            {
                if (file.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase))
                {
                    // Fresh .tmp may belong to another live window still writing; only
                    // remove old leftovers whose writer died between write and rename.
                    if (File.GetLastWriteTimeUtc(file) > cutoffUtc)
                    {
                        continue;
                    }

                    try
                    {
                        File.Delete(file);
                    }
                    catch
                    {
                        // best-effort cleanup
                    }
                    continue;
                }

                var json = await File.ReadAllTextAsync(file, Encoding.UTF8).ConfigureAwait(false);
                RecoverySnapshot? snapshot = null;
                var deserialized = await Task.Run(() => RecoverySnapshotCodec.TryDeserialize(json, out snapshot))
                    .ConfigureAwait(false);
                if (deserialized && snapshot is not null && !IsOwnedByLiveProcess(snapshot.OwnerProcessId))
                {
                    results.Add(new LeftoverRecoverySnapshot(file, snapshot));
                }
            }
            catch
            {
                // Recovery is best-effort: unreadable files must not block startup.
            }
        }

        results.Sort((left, right) => left.Snapshot.SavedAt.CompareTo(right.Snapshot.SavedAt));
        return results;
    }

    public static void DeleteFileQuietly(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch
        {
            // leftover snapshot just causes one harmless extra prompt later
        }
    }

    internal static bool IsOwnedByLiveProcess(int processId)
    {
        if (processId <= 0)
        {
            return false;
        }

        if (processId == Environment.ProcessId)
        {
            return false;
        }

        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch
        {
            return false;
        }
    }
}
