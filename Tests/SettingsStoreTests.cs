using System;
using System.IO;
using System.Text.Json;
using SlinkyNotes.Core;
using SlinkyNotes.Services;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// SettingsStore: o tema persistido é a única fonte de verdade entre processos
/// (ThemeSync re-lê no activate), então round-trip, tolerância a JSON corrompido
/// e o caminho do arquivo importam.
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
}