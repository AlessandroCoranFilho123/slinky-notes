# Pendências — Slinky Notes

Somente itens ainda não implementados, cada um com o que falta e os arquivos
envolvidos. Registros de correções e auditorias concluídas ficam em `correcoes/`
e `auditorias/`; o histórico do roteiro de smoke em `arquivados/`.

## 1. “Editar com Slinky Notes” no menu de contexto do Explorer

**Falta:** item próprio de menu de contexto via
`desktop:Extension Category="windows.fileExplorerContextMenus"` +
`IExplorerCommand` (COM server empacotado com `DllGetClassObject`), registro
`windows.comServer` e `windows.fileExplorerContextMenus` no manifesto, assinatura
do pacote com a DLL e teste nos menus clássico (Windows 10) e novo (Windows 11).
O pacote MSIX não consegue substituir o verbo `edit` registrado pelo Windows
(`SystemFileAssociations\text`, `batfile`, `cmdfile`).
**Arquivos:** `SlinkyNotes/Package.appxmanifest`, novo projeto COM no repositório,
`scripts/` (registro), `Tests/automation/` (validação).

## 2. Associação de `.bat` / `.cmd`

**Falta:** o MakeAppx rejeita essas extensões em `windows.fileTypeAssociation`
("Applications can't register for the \".bat\" file type association"); a
cobertura real depende do item de menu de contexto do item 1 com a ativação
correta do Slinky Notes.
**Arquivos:** `SlinkyNotes/Package.appxmanifest`, `SlinkyNotes.Core/LaunchArgs.cs`.

## 3. Validação manual em Linux real (app Avalonia)

**Falta:** abrir a janela em um Linux real e validar decorações do gerenciador de
janelas, drag & drop, zoom e impressão CUPS. Sem fonte empacotada, `Segoe UI`/
`Cascadia Mono`/`Consolas` caem para o fallback do sistema.
**Arquivos:** `SlinkyNotes.Avalonia/` (execução manual),
`scripts/build-linux-package.sh`, `.github/workflows/tests.yml`.

## 4. Impressão nativa sem teste de ponta a ponta (app Avalonia)

**Falta:** teste automatizado de ponta a ponta do envio (depende de
impressora/spooler no Windows e de fila CUPS no Linux). O caminho Windows foi
validado manualmente em 28/12/2026 com "Microsoft Print to PDF" (PDF de
42.032 bytes gerado a partir do app); o envio CUPS ainda não foi validado em um
Linux real.
**Arquivos:** `SlinkyNotes.Avalonia/Printing/`, `Tests/` (novo teste E2E).