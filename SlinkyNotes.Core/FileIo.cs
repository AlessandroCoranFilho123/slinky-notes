using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace SlinkyNotes.Core;

/// <summary>
/// Seam de escrita dos dois caminhos atômicos do Core (salvar de
/// <see cref="NoteDocument"/> e <c>SettingsStore.SaveTheme</c>): gravar um
/// temporário e renomear por cima do alvo. A produção usa <see cref="SystemFileIo"/>;
/// os testes injetam dublês para simular falhas de temporário/renomear que um
/// filesystem real não reproduz de forma determinística (pasta sem permissão de
/// criação de tmp, rename bloqueado). Autorizado pelo usuário em 28/12 (rodada 4
/// da auditoria de testes).
/// </summary>
internal interface IFileIo
{
    Task WriteAllBytesAsync(string path, byte[] bytes);

    void WriteAllText(string path, string text, Encoding encoding);

    void Move(string source, string destination);
}

internal sealed class SystemFileIo : IFileIo
{
    public Task WriteAllBytesAsync(string path, byte[] bytes) => File.WriteAllBytesAsync(path, bytes);

    public void WriteAllText(string path, string text, Encoding encoding) => File.WriteAllText(path, text, encoding);

    public void Move(string source, string destination) => File.Move(source, destination, overwrite: true);
}