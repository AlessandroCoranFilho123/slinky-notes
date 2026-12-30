# Pendências — Slinky Notes

Somente itens ainda não implementados, cada um com o que falta e os arquivos
envolvidos.

## 1. “Editar/Abrir com Slinky Notes” no menu de contexto (Windows e Linux)

**Falta (Windows):** criar um instalador para o zip do app Avalonia (exe não
empacotado) que registre os verbos de shell em
`HKCU\Software\Classes\SystemFileAssociations\<extensão>\shell\…` para os tipos
de texto suportados, incluindo o comando “Editar” e a opção “Abrir com”.
**Falta (Linux):** estender o `.desktop` gerado pelo `install.sh` com `MimeType`
para “Abrir com Slinky Notes” e, se necessário, ação customizada para Nautilus
e/ou Thunar.
**Arquivos:** `scripts/` (instalador Windows + `install.sh`), `docs/` (evidência).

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

**Falta:** garantir no fluxo de instalação/associação que “Novo > Arquivo de
texto” continue funcionando com o Slinky como editor principal — Windows:
`ShellNew` para `.txt`/ProgId junto do item 1; Linux: templates XDG
(`~/Templates` ou `~/.local/share/templates`) para “Novo documento” dos
gerenciadores de arquivos — e validar o menu “Novo” no Windows após a
instalação/associação.
**Arquivos:** `scripts/` (instaladores), `docs/` (evidência).
