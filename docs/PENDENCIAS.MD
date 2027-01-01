# Pendências — Slinky Notes

Somente itens ainda não implementados. Cada item traz o que falta e os arquivos
envolvidos.

## 1. Verbo “Editar” no menu de contexto e app padrão para todos os tipos de texto (Windows e Linux)

**Falta (Windows):** estender a associação de arquivos aos demais tipos de texto
suportados (`.md`, `.json`, `.xml`, `.log`, `.csv`, `.ini`, `.yaml`, `.ps1`,
`.js`, `.cs`, `.sql`, …) e registrar o verbo “Editar” no menu de contexto
(`SystemFileAssociations\<extensão>\shell\…`).
**Falta (Linux):** estender o `MimeType` do `.desktop` gerado pelo `install.sh`
aos demais tipos suportados e, se necessário, ação customizada para Nautilus
e/ou Thunar.
**Arquivos:** `scripts/install-file-associations.ps1`, `scripts/installer/slinkynotes.iss`,
`scripts/build-linux-package.sh`, `docs/` (evidência).

## 2. Associação de `.bat` / `.cmd`

**Falta:** registrar `.bat` e `.cmd` no mesmo instalador/registro do item 1 e
garantir a ativação correta do Slinky Notes para esses arquivos.
**Arquivos:** `scripts/installer/slinkynotes.iss`, `scripts/install-file-associations.ps1`,
`SlinkyNotes.Core/LaunchArgs.cs`.

## 3. Impressão nativa sem teste de ponta a ponta contra spooler real (app Avalonia)

**Falta:** teste automatizado de ponta a ponta do envio contra uma fila CUPS
real/impressora no Linux e do `PrintDlgEx` no Windows (hoje o caminho Unix só
foi validado com um `lp` stub e o Windows com "Microsoft Print to PDF" em smoke
manual).
**Arquivos:** `SlinkyNotes.Avalonia/Printing/`, `Tests/` (novo teste E2E).

## 4. “Novo > Arquivo de texto” no fluxo de instalação/associação

**Falta:** Windows — levar o `ShellNew`/ProgId do item 1 para o instalador e
validar o menu “Novo” após a instalação; Linux — templates XDG
(`~/Templates` ou `~/.local/share/templates`) para “Novo documento” dos
gerenciadores de arquivos.
**Arquivos:** `scripts/install-file-associations.ps1`, `scripts/installer/slinkynotes.iss`,
`scripts/build-linux-package.sh`, `docs/` (evidência).
