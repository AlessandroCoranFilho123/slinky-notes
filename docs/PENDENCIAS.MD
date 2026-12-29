# Pendências — Slinky Notes

Somente itens ainda não implementados, cada um com o que falta e os arquivos
envolvidos.

## 1. “Editar/Abrir com Slinky Notes” no menu de contexto (Windows e Linux)

**Contexto (29/12):** o plano original (COM server `IExplorerCommand` via
`windows.fileExplorerContextMenus` no MSIX do WinUI) vale só enquanto o WinUI
MSIX for produto publicado. A partir da v1.0.24 o produto é o app Avalonia,
distribuído como zip no Windows (exe **não empacotado** — a extensão MSIX não se
aplica a ele) e tar.gz/.deb no Linux.
**Falta (Windows):** verbos de shell via registro para o exe não empacotado
(`HKCU\Software\Classes\SystemFileAssociations\.txt\shell\…` e equivalentes para
os tipos suportados), criados por um script de instalação Windows — o zip hoje
não tem instalador; essa parte do trabalho é criá-lo. O caminho MSIX/COM só se
mantém se o MSIX WinUI continuar sendo publicado.
**Falta (Linux):** integração com gerenciadores de arquivos — `.desktop` com
`MimeType` para “Abrir com Slinky Notes” (`install.sh` já cria o `.desktop` do
app; estender), script Nautilus e/ou ação customizada do Thunar.
**Dependência:** o item 2 (`.bat`/`.cmd`) usa o mesmo mecanismo de registro.
**Arquivos:** `scripts/` (instalador Windows + extensão do `install.sh`),
`SlinkyNotes/Package.appxmanifest` (só se o MSIX continuar), `docs/` (evidência).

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

## 5. “Novo > Arquivo de texto” ausente no menu de contexto (máquina atual)

**Sintoma (29/12):** botão direito > Novo não oferece mais “Arquivo de texto”
(.txt) como antes.
**Diagnóstico (registro, read-only, 29/12):** `HKCU\Software\Classes\.txt` tem
valor padrão `"ZCode Text"` — ProgId **órfão** (não existe em HKCU, HKLM,
VirtualStore nem WOW6432Node: referência pendurada de outro software). O
`ShellNew` de `.txt` nesta máquina só existe no nível da extensão
(`HKLM\Software\Classes\.txt\ShellNew`, `ItemName` do notepad); não há
`txtfile\ShellNew`. O ProgId do Slinky (`AppXchcjedec…`, ícone da família
`46cebc95…`) está apenas em `OpenWithProgids` — **não afeta o menu Novo**; o
Slinky é bystander do sintoma, e o `.txt` hoje não tem dono funcional.
**Falta (máquina):** decidir o dono do `.txt` e remover o override órfão;
restaurar o `ShellNew` (por usuário: `HKCU\Software\Classes\txtfile\ShellNew`
com `NullFile=""`, sem admin) para o item “Novo > Arquivo de texto” voltar.
**Falta (produto):** o fluxo de instalação/associação do Slinky deve garantir
que “Novo > Arquivo de texto” continue funcionando quando o app for o editor
principal (Windows: `ShellNew`; Linux: templates XDG para “Novo documento” dos
gerenciadores) — casa com o item 1.
**Arquivos:** registro do usuário (decisão do usuário); empacotamento/instalador
(itens 1 e 5-produto).