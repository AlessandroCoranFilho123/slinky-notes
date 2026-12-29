using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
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

    /// <summary>
    /// Dublês do seam IFileIo: grava no disco real e registra a ordem das
    /// chamadas; pode falhar só no rename para provar a atomicidade tmp→move.
    /// </summary>
    private sealed class RecordingFileIo : IFileIo
    {
        public List<string> Calls { get; } = new();
        public bool FailMove { get; set; }

        public Task WriteAllBytesAsync(string path, byte[] bytes) => File.WriteAllBytesAsync(path, bytes);

        public void WriteAllText(string path, string text, Encoding encoding)
        {
            Calls.Add(path.EndsWith(".tmp", StringComparison.Ordinal) ? "write:tmp" : "write:target");
            File.WriteAllText(path, text, encoding);
        }

        public void Move(string source, string destination)
        {
            Calls.Add("move");
            if (FailMove)
            {
                throw new IOException("rename bloqueado");
            }

            File.Move(source, destination, overwrite: true);
        }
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
        // Atomicidade: se o rename falhar, o settings.json anterior sobrevive
        // intacto. Um mutante que gravasse direto no alvo sobrescreveria o
        // arquivo e este teste ficaria vermelho (hoje nada o impede).
        var io = new RecordingFileIo();
        var seamStore = new SettingsStore(new AppPaths(directory), io);
        seamStore.SaveTheme(AppTheme.DarkDracula);

        io.FailMove = true;
        seamStore.SaveTheme(AppTheme.DarkBluish); // best-effort: a falha é engolida

        Assert.Equal(AppTheme.DarkDracula, seamStore.LoadTheme());
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }
}