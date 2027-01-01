using System;
using System.IO;
using System.Text.Json;
using SlinkyNotes.Core;
using SlinkyNotes.Services;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// SettingsStore: the persisted theme is the single source of truth across
/// processes (ThemeSync re-reads on activate), so round-trip, tolerance to
/// corrupted JSON, and the file path matter.
/// </summary>
public sealed class SettingsStoreTests : IDisposable
{
    private readonly string directory;
    private readonly SettingsStore store;

    public SettingsStoreTests()
    {
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-settings-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
        store = new SettingsStore(new AppPaths(directory));
    }

    public void Dispose()
    {
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void LoadTheme_MissingFile_DefaultsToLightDefault()
    {
        Assert.Equal(AppTheme.LightDefault, store.LoadTheme());
    }

    [Fact]
    public void LoadTheme_UnknownName_DefaultsToLightDefault()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.SettingsFilePath)!);
        File.WriteAllText(store.SettingsFilePath, """{ "Theme": "ModoNoite" }""");

        Assert.Equal(AppTheme.LightDefault, store.LoadTheme());
    }

    [Fact]
    public void LoadTheme_CorruptJson_DefaultsToLightDefault()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(store.SettingsFilePath)!);
        File.WriteAllText(store.SettingsFilePath, "{ quebrado");

        Assert.Equal(AppTheme.LightDefault, store.LoadTheme());
    }

    [Fact]
    public void SaveThenLoad_RoundTripsThroughASecondStoreInstance()
    {
        store.SaveTheme(AppTheme.DarkDracula);

        var reopened = new SettingsStore(new AppPaths(directory));

        Assert.Equal(AppTheme.DarkDracula, reopened.LoadTheme());
        Assert.Equal("DarkDracula", JsonDocument.Parse(File.ReadAllText(store.SettingsFilePath)).RootElement.GetProperty("Theme").GetString());
    }

    [Fact]
    public void SaveTheme_Twice_LeavesASingleFileWithoutTemp()
    {
        store.SaveTheme(AppTheme.LightYellowish);
        store.SaveTheme(AppTheme.DarkBluish);

        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
        Assert.Single(Directory.GetFiles(directory));
        Assert.Equal(AppTheme.DarkBluish, store.LoadTheme());
    }

    [Fact]
    public void SaveTheme_WritesThroughTempAndRename()
    {
        var io = new RecordingFileIo();
        var seamStore = new SettingsStore(new AppPaths(directory), io);

        seamStore.SaveTheme(AppTheme.DarkDracula);

        Assert.Equal(new[] { "write:tmp", "move" }, io.Calls);
        Assert.Equal(AppTheme.DarkDracula, seamStore.LoadTheme());
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }

    [Fact]
    public void SaveTheme_WhenRenameFails_KeepsThePreviousFileAndLeavesNoTemp()
    {
        // Atomicity: if rename fails, the previous settings.json survives
        // intact. A mutant that wrote directly to the target would overwrite the
        // file and this test would fail (nothing prevents it today).
        var io = new RecordingFileIo();
        var seamStore = new SettingsStore(new AppPaths(directory), io);
        seamStore.SaveTheme(AppTheme.DarkDracula);

        io.FailMove = true;
        seamStore.SaveTheme(AppTheme.DarkBluish); // best-effort: failure is swallowed

        Assert.Equal(AppTheme.DarkDracula, seamStore.LoadTheme());
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }
}