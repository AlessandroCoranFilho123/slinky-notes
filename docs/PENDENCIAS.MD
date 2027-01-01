# Pendências — Slinky Notes

Somente itens ainda não implementados, cada um com o que falta e os arquivos
envolvidos. A validação em Linux real (antigo item 3) foi concluída em
01/01/2027 — evidência em `docs/AVALONIA.MD` (seção “Validação em Linux real”)
e `docs/correcoes/CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD`.

## 1. Verbo “Editar” no menu de contexto e app padrão para todos os tipos de texto (Windows e Linux)

A associação base de `.txt` (ícone + ProgId + “Abrir com”) foi registrada na máquina
local Windows em 29/12 por `scripts/install-file-associations.ps1` — ver
`docs/correcoes/ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD`. A partir da v1.0.24 o
instalador `.exe` (Inno Setup, `scripts/installer/slinkynotes.iss`) empacota esse
script e o roda na tarefa “Associar .txt” (reverte na desinstalação). No Linux, o
`install.sh` do pacote já gera `.desktop` com `MimeType` para os tipos básicos
(testado em 01/01/2027).
**Falta (Windows):** estender a associação aos demais tipos de texto suportados
(`-Extensions .txt,.md,.log,...` no `install-file-associations.ps1`, hoje padrão
só `.txt`) e registrar o verbo “Editar” no menu de contexto
(`SystemFileAssociations\<extensão>\shell\…`).
**Falta (Linux):** estender o `MimeType` do `.desktop` gerado pelo `install.sh` aos
demais tipos suportados e, se necessário, ação customizada para Nautilus e/ou Thunar.
**Arquivos:** `scripts/install-file-associations.ps1`, `scripts/` (instalador +
`install.sh`), `docs/` (evidência).

## 2. Associação de `.bat` / `.cmd`

**Falta:** registrar `.bat` e `.cmd` no mesmo instalador/registro do item 1 e
garantir a ativação correta do Slinky Notes para esses arquivos.
**Arquivos:** `scripts/` (instalador Windows), `SlinkyNotes.Core/LaunchArgs.cs`.

## 3. Impressão nativa sem teste de ponta a ponta contra spooler real (app Avalonia)

O caminho Unix (`UnixPrintJob` → `lp`/`lpr`) foi validado de ponta a ponta em
Linux real com um `lp` stub (01/01/2027:args `-t <título> <arquivo-temp>`,
conteúdo do documento e limpeza do temporário). **Falta:** teste automatizado
contra uma fila CUPS real/impressora (nesta máquina o CUPS está ativo mas sem
destinos configurados) e o teste E2E do `PrintDlgEx` no Windows.
**Arquivos:** `SlinkyNotes.Avalonia/Printing/`, `Tests/` (novo teste E2E).

## 4. “Novo > Arquivo de texto” no fluxo de instalação/associação

O `ShellNew`/ProgId de `.txt` foi registrado na máquina Windows local em 29/12
(`scripts/install-file-associations.ps1`, ProgId `SlinkyNotes.txt`).
**Falta:** garantir que o fluxo de instalação/associação mantenha “Novo > Arquivo
de texto” funcionando com o Slinky como editor principal — Windows: levar o
`ShellNew`/ProgId do item 1 para o instalador; Linux: templates XDG
(`~/Templates` ou `~/.local/share/templates`) para “Novo documento” dos
gerenciadores de arquivos — e validar o menu “Novo” no Windows após a
instalação/associação.
**Arquivos:** `scripts/install-file-associations.ps1`, `scripts/` (instaladores),
`docs/` (evidência).
