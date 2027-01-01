using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using SlinkyNotes.Core;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// Document-model contracts that guard the user's data: open/save must preserve
/// the original encoding, BOM and line ending; hostile inputs (binary, oversized,
/// missing) must be rejected with LastError instead of throwing or corrupting.
/// Every test uses its own temporary directory (rule 6: never touch user data).
/// </summary>
public sealed class NoteDocumentTests : IDisposable
{
    private readonly string directory;

    public NoteDocumentTests()
    {
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-note-tests-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
    }

    public void Dispose()
    {
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    private string Path_(string name) => Path.Combine(directory, name);

    [Fact]
    public async Task Open_Windows1252WithoutBom_SavePreservesEncodingAndLineEnding()
    {
        var path = Path_("acao.txt");
        var encoding = Encoding.GetEncoding(1252);
        await File.WriteAllBytesAsync(path, encoding.GetBytes("ação\r\nlinha 2"));

        var note = new NoteDocument(new AppServices(directory));
        Assert.True(await note.OpenAsync(path), note.LastError);
        Assert.Equal(TextEncodingKind.Windows1252, note.EncodingKind);
        Assert.False(note.HasBom);
        Assert.Equal(LineEndingKind.CrLf, note.LineEnding);

        note.Text = note.Text + "!";
        Assert.True(await note.SaveAsync(), note.LastError);

        var decoded = TextFileCodec.Decode(await File.ReadAllBytesAsync(path));
        Assert.Equal("ação\nlinha 2!", decoded.Text);
        Assert.Equal(TextEncodingKind.Windows1252, decoded.Encoding);
        Assert.False(decoded.HasBom);
        Assert.Equal(LineEndingKind.CrLf, decoded.LineEnding);
    }

    [Fact]
    public async Task Open_Utf8BomWithLf_SavePreservesBomAndLf()
    {
        var path = Path_("bom-lf.txt");
        await File.WriteAllBytesAsync(path, new byte[] { 0xEF, 0xBB, 0xBF, (byte)'a', (byte)'\n', (byte)'b' });

        var note = new NoteDocument(new AppServices(directory));
        Assert.True(await note.OpenAsync(path), note.LastError);
        Assert.True(note.HasBom);
        Assert.Equal(LineEndingKind.Lf, note.LineEnding);

        note.Text = "a\nb\nc";
        Assert.True(await note.SaveAsync(), note.LastError);

        var bytes = await File.ReadAllBytesAsync(path);
        Assert.Equal(new byte[] { 0xEF, 0xBB, 0xBF }, bytes[..3]);
        Assert.DoesNotContain((byte)0x0D, bytes);
        Assert.Equal("a\nb\nc", TextFileCodec.Decode(bytes).Text);
    }

    [Fact]
    public async Task Open_BinaryContent_IsRejectedWithError()
    {
        var path = Path_("binario.bin");
        await File.WriteAllBytesAsync(path, new byte[] { 0x00, 0x01, 0x02, 0x80, 0x81 });

        var note = new NoteDocument(new AppServices(directory));

        Assert.False(await note.OpenAsync(path));
        Assert.Equal("O arquivo não parece ser um documento de texto (conteúdo binário).", note.LastError);
    }

    [Fact]
    public async Task Open_AboveSizeLimit_IsRejectedWithoutReadingTheFile()
    {
        // Sparse file: the size check must reject on FileInfo.Length, before any
        // read (a 100 MB+1 read would allocate the whole document).
        var path = Path_("grandao.txt");
        await using (var stream = new FileStream(path, FileMode.Create, FileAccess.Write))
        {
            stream.SetLength(100L * 1024 * 1024 + 1);
        }

        var note = new NoteDocument(new AppServices(directory));

        Assert.False(await note.OpenAsync(path));
        Assert.Equal("Arquivo acima do limite suportado (100 MB).", note.LastError);
    }

    [Fact]
    public async Task Open_ZeroBytes_IsAValidEmptyDocument()
    {
        var path = Path_("vazio.txt");
        await File.WriteAllBytesAsync(path, Array.Empty<byte>());

        var note = new NoteDocument(new AppServices(directory));

        Assert.True(await note.OpenAsync(path), note.LastError);
        Assert.Equal(string.Empty, note.Text);
        Assert.False(note.IsDirty);
    }

    [Fact]
    public async Task Open_MissingFile_ReturnsFalseWithError()
    {
        var note = new NoteDocument(new AppServices(directory));

        Assert.False(await note.OpenAsync(Path_("sumiu.txt")));
        Assert.NotNull(note.LastError);
        // Stable production prefix; the exception message varies by OS, but the
        // contract (false + "Failed to open file: ...") does not.
        Assert.StartsWith("Não foi possível abrir o arquivo: ", note.LastError);
    }

    [Fact]
    public async Task SaveToPath_AdoptsTheNewFileAndClearsDirty()
    {
        var original = Path_("original.txt");
        var target = Path_("novo.txt");
        await File.WriteAllTextAsync(original, "conteúdo");

        var note = new NoteDocument(new AppServices(directory));
        Assert.True(await note.OpenAsync(original), note.LastError);
        note.Text = "conteúdo editado";
        Assert.True(note.IsDirty);

        Assert.True(await note.SaveToPathAsync(target), note.LastError);

        Assert.Equal(target, note.FilePath);
        Assert.False(note.IsDirty);
        Assert.Equal("conteúdo editado", await File.ReadAllTextAsync(target));
        Assert.Equal("conteúdo", await File.ReadAllTextAsync(original));
    }

    [Fact]
    public async Task SaveToPath_WhenTheFolderCannotBeWritten_ReportsLastErrorInsteadOfThrowing()
    {
        // Folder that is actually a file: neither temp nor direct write
        // can create the target. The contract is to report LastError (the UI shows
        // the dialog), never throw inside an async void handler.
        var blocker = Path.Combine(directory, "bloco.txt");
        await File.WriteAllTextAsync(blocker, "x");

        var note = new NoteDocument(new AppServices(directory));
        note.Text = "conteúdo";

        Assert.False(await note.SaveToPathAsync(Path.Combine(blocker, "x.txt")));
        Assert.NotNull(note.LastError);
        Assert.StartsWith("Não foi possível salvar: ", note.LastError);
    }

    [Fact]
    public async Task SaveToPath_WritesThroughTempAndRename()
    {
        var io = new RecordingFileIo();
        var note = new NoteDocument(new AppServices(directory), io);
        note.Text = "conteúdo";

        var target = Path_("salvar.txt");
        Assert.True(await note.SaveToPathAsync(target), note.LastError);

        Assert.Equal(new[] { "write:tmp", "move" }, io.Calls);
        Assert.Equal("conteúdo", await File.ReadAllTextAsync(target));
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }

    [Fact]
    public async Task SaveToPath_WhenTempWriteFails_FallsBackToDirectWrite()
    {
        // Folder doesn't accept temp but accepts direct write: the success
        // fallback must write the correct content (not just avoid throwing).
        var io = new RecordingFileIo { FailTempWrite = true };
        var note = new NoteDocument(new AppServices(directory), io);
        note.Text = "conteúdo";

        var target = Path_("direto.txt");
        Assert.True(await note.SaveToPathAsync(target), note.LastError);

        Assert.Equal("conteúdo", await File.ReadAllTextAsync(target));
        Assert.Equal(new[] { "write:tmp", "write:target" }, io.Calls);
    }

    [Fact]
    public async Task SaveToPath_TwiceToTheSamePath_UsesTempAndRenameBothTimes()
    {
        // Atomicity in overwrite-save: saving over an existing target
        // must also go through tmp→rename. The mutant "existing target → direct
        // write" survived because save tests only saved to new targets.
        var io = new RecordingFileIo();
        var note = new NoteDocument(new AppServices(directory), io);
        var target = Path_("sobrescrever.txt");

        note.Text = "primeiro";
        Assert.True(await note.SaveToPathAsync(target), note.LastError);
        Assert.Equal(new[] { "write:tmp", "move" }, io.Calls);

        io.Calls.Clear();
        note.Text = "segundo";
        Assert.True(await note.SaveToPathAsync(target), note.LastError);

        Assert.Equal(new[] { "write:tmp", "move" }, io.Calls);
        Assert.Equal("segundo", await File.ReadAllTextAsync(target));
    }

    [Fact]
    public async Task SaveToPath_WithARootPath_ReportsErrorWithoutThrowing()
    {
        // Invalid path guard in WriteBytesSafeAsync: a root has no
        // name component. Portable ("C:\" on Windows, "/" on Linux): hits the
        // guard or fails on direct write — the contract is the same (false +
        // LastError), never throw to the caller.
        var root = Path.GetPathRoot(Path.GetTempPath());
        var note = new NoteDocument(new AppServices(directory));

        Assert.False(await note.SaveToPathAsync(root));
        Assert.NotNull(note.LastError);
        Assert.StartsWith("Não foi possível salvar: ", note.LastError);
    }

    [Fact]
    public async Task SaveToPath_WhenRenameFails_WritesDirectlyAndCleansTheTemp()
    {
        var io = new RecordingFileIo { FailMove = true };
        var note = new NoteDocument(new AppServices(directory), io);
        note.Text = "conteúdo";

        var target = Path_("renomear.txt");
        Assert.True(await note.SaveToPathAsync(target), note.LastError);

        Assert.Equal("conteúdo", await File.ReadAllTextAsync(target));
        Assert.Equal(new[] { "write:tmp", "move", "write:target" }, io.Calls);
        Assert.Empty(Directory.GetFiles(directory, "*.tmp"));
    }

    [Fact]
    public async Task Delete_RemovesTheFileAndClearsDirty()
    {
        var path = Path_("excluir.txt");
        await File.WriteAllTextAsync(path, "x");

        var note = new NoteDocument(new AppServices(directory));
        Assert.True(await note.OpenAsync(path), note.LastError);
        note.Text = "sujo";

        Assert.True(await note.DeleteAsync());
        Assert.False(File.Exists(path));
        Assert.False(note.IsDirty);
    }

    [Fact]
    public void RestoreFromSnapshot_AppliesTextEncodingAndMarksDirty()
    {
        var note = new NoteDocument(new AppServices(directory));
        var snapshot = new RecoverySnapshot
        {
            Text = "texto recuperado\r\nsegunda",
            Encoding = TextEncodingKind.Utf16LittleEndian,
            HasBom = true,
            LineEnding = LineEndingKind.CrLf,
        };

        note.RestoreFromSnapshot(snapshot);

        Assert.Equal("texto recuperado\nsegunda", note.Text);
        Assert.Equal(TextEncodingKind.Utf16LittleEndian, note.EncodingKind);
        Assert.True(note.HasBom);
        Assert.True(note.IsDirty);
    }

    [Fact]
    public async Task TryReattachSavedFile_RequiresTokenAndExistingSamePath()
    {
        var existing = Path_("reatach.txt");
        await File.WriteAllTextAsync(existing, "x");

        var note = new NoteDocument(new AppServices(directory));

        // No token (legacy snapshot): never reconnects.
        Assert.False(await note.TryReattachSavedFileAsync(new RecoverySnapshot { FilePath = existing }));

        // Token present and file alive: adopts the path.
        Assert.True(await note.TryReattachSavedFileAsync(new RecoverySnapshot
        {
            FileToken = existing,
            FilePath = existing,
        }));
        Assert.Equal(existing, note.FilePath);
        Assert.True(note.IsDirty);

        // Token present but file gone: stays untitled.
        var orphan = new NoteDocument(new AppServices(directory));
        Assert.False(await orphan.TryReattachSavedFileAsync(new RecoverySnapshot
        {
            FileToken = Path_("morreu.txt"),
            FilePath = Path_("morreu.txt"),
        }));
        Assert.Null(orphan.FilePath);
    }
}