using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using SlinkyNotes.Core;

namespace SlinkyNotes.Tests;

/// <summary>
/// Dublês único do seam IFileIo usado por NoteDocumentTests e SettingsStoreTests:
/// grava no disco real (para asserções de conteúdo e de temporários órfãos),
/// registra as chamadas na ordem ("write:tmp", "write:target", "move") e pode
/// simular falha no temporário ou no rename — estados que a API de arquivos real
/// não reproduz de forma determinística.
/// </summary>
internal sealed class RecordingFileIo : IFileIo
{
    public List<string> Calls { get; } = new();

    /// <summary>Falha apenas escritas para arquivo temporário (".tmp").</summary>
    public bool FailTempWrite { get; set; }

    /// <summary>Falha apenas o rename (Move).</summary>
    public bool FailMove { get; set; }

    public async Task WriteAllBytesAsync(string path, byte[] bytes)
    {
        var isTemp = path.EndsWith(".tmp", StringComparison.Ordinal);
        Calls.Add(isTemp ? "write:tmp" : "write:target");
        if (FailTempWrite && isTemp)
        {
            throw new IOException("pasta não aceita temporário");
        }

        await File.WriteAllBytesAsync(path, bytes);
    }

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