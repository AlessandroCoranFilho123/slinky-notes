using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using SlinkyNotes.Core;
using Xunit;

namespace SlinkyNotes.Tests;

/// <summary>
/// SystemFileIo é a implementação de produção do seam IFileIo. O Move precisa
/// sobrescrever: os stores atômicos (NoteDocument, SettingsStore) renomeiam o
/// temporário por cima do alvo existente, e um overwrite:false só quebraria em
/// tempo de execução, no caminho do dado do usuário.
/// </summary>
public sealed class FileIoTests : IDisposable
{
    private readonly string directory;

    public FileIoTests()
    {
        // O codepage 1252 exige o provedor registrado; TextFileCodec registra no
        // construtor estático, mas este teste não passa por ele e não pode
        // depender da ordem de execução das classes de teste.
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        directory = Path.Combine(Path.GetTempPath(), $"slinkynotes-fileio-{Guid.NewGuid():N}");
        Directory.CreateDirectory(directory);
    }

    public void Dispose()
    {
        try { Directory.Delete(directory, recursive: true); } catch { }
        GC.SuppressFinalize(this);
    }

    [Fact]
    public void Move_OverwritesAnExistingTarget()
    {
        var io = new SystemFileIo();
        var source = Path.Combine(directory, "origem.txt");
        var target = Path.Combine(directory, "alvo.txt");
        File.WriteAllText(source, "novo");
        File.WriteAllText(target, "velho");

        io.Move(source, target);

        Assert.Equal("novo", File.ReadAllText(target));
        Assert.False(File.Exists(source));
    }

    [Fact]
    public async Task WriteAllBytesAsync_WritesTheExactBytes()
    {
        var io = new SystemFileIo();
        var path = Path.Combine(directory, "bytes.bin");

        await io.WriteAllBytesAsync(path, new byte[] { 0x00, 0xFF, 0x10 });

        Assert.Equal(new byte[] { 0x00, 0xFF, 0x10 }, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public void WriteAllText_UsesTheSuppliedEncoding()
    {
        // O SettingsStore depende disto para gravar settings.json sem BOM; um
        // mutante que ignorasse o encoding (UTF-8 fixo) mudaria os bytes.
        var io = new SystemFileIo();
        var path = Path.Combine(directory, "codificacao.txt");
        var encoding = Encoding.GetEncoding(1252);

        io.WriteAllText(path, "ação", encoding);

        Assert.Equal(encoding.GetBytes("ação"), File.ReadAllBytes(path));
    }
}