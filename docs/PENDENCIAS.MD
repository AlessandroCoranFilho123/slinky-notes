# Pendências — Slinky Notes

Somente itens ainda não implementados, cada um com o que falta e os arquivos
envolvidos.

## 1. Verbo “Editar” no menu de contexto e app padrão para todos os tipos de texto (Windows e Linux)

A associação base de `.txt` (ícone + ProgId + “Abrir com”) foi registrada na máquina
local em 29/12 por `scripts/install-file-associations.ps1` — ver
`docs/correcoes/ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD`.
**Falta (Windows):** empacotar a associação num instalador do zip Avalonia, estendê-la
aos demais tipos de texto suportados e registrar o verbo “Editar” no menu de contexto
(`SystemFileAssociations\<extensão>\shell\…`).
**Falta (Linux):** estender o `.desktop` gerado pelo `install.sh` com `MimeType`
para “Abrir com Slinky Notes” e, se necessário, ação customizada para Nautilus
e/ou Thunar.
**Arquivos:** `scripts/install-file-associations.ps1`, `scripts/` (instalador +
`install.sh`), `docs/` (evidência).

## 2. Associação de `.bat` / `.cmd`

**Falta:** registrar `.bat` e `.cmd` no mesmo instalador/registro do item 1 e
garantir a ativação correta do Slinky Notes para esses arquivos.
**Arquivos:** `scripts/` (instalador Windows), `SlinkyNotes.Core/LaunchArgs.cs`.

## 3. Validação manual em Linux real (app Avalonia)

**Falta:** abrir a janela em um Linux real e validar decorações do gerenciador de
janelas, drag & drop, zoom e impressão CUPS. Sem fonte empacotada, `Segoe UI`/
`Cascadia Mono`/`Consolas` caem para o fallback do sistema.
**Arquivos:** `SlinkyNotes.Avalonia/` (execução manual),
`scripts/build-linux-package.sh`, `.github/workflows/tests.yml`.

## 4. Impressão nativa sem teste de ponta a ponta (app Avalonia)

**Falta:** teste automatizado de ponta a ponta do envio (depende de
impressora/spooler no Windows e de fila CUPS no Linux); o envio CUPS ainda não
foi validado em um Linux real.
**Arquivos:** `SlinkyNotes.Avalonia/Printing/`, `Tests/` (novo teste E2E).

## 5. “Novo > Arquivo de texto” no fluxo de instalação/associação

O `ShellNew`/ProgId de `.txt` foi registrado na máquina local em 29/12
(`scripts/install-file-associations.ps1`, ProgId `SlinkyNotes.txt`).
**Falta:** garantir que o fluxo de instalação/associação mantenha “Novo > Arquivo
de texto” funcionando com o Slinky como editor principal — Windows: levar o
`ShellNew`/ProgId do item 1 para o instalador; Linux: templates XDG
(`~/Templates` ou `~/.local/share/templates`) para “Novo documento” dos
gerenciadores de arquivos — e validar o menu “Novo” no Windows após a
instalação/associação.
**Arquivos:** `scripts/install-file-associations.ps1`, `scripts/` (instaladores),
`docs/` (evidência).
