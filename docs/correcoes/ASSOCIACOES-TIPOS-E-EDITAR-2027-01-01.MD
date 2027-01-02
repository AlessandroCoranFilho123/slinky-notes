# Associações expandidas (tipos de texto/código), verbo Editar e template Novo (01/01/2027)

Itens 1, 2 e 4 de [`../PENDENCIAS.MD`](../PENDENCIAS.MD): o instalador/script
de associação cobria apenas `.txt`; esta mudança leva a associação completa
aos tipos herdados do manifesto MSIX, adiciona o verbo **Editar** (inclusive
para `.bat`/`.cmd`, sem sequestrar o duplo clique) e fecha o lado Linux com
`MimeType` completo e template do menu Novo.

## Decisões de produto

- **Lista canônica do Windows**: as 72 extensões do
  `SlinkyNotes/Package.appxmanifest` legado (recuperadas do git, commit
  `f7781fb^`), mais `.cc`, `.cxx` e `.groovy` (aliases óbvios) — **75
  extensões** no default do script. A lista pode ser sobrescrita com
  `-Extensions .txt,.md,...` (aceita array ou string separada por vírgula/`;`).
- **`.bat`/`.cmd` são edit-only**: o duplo clique continua executando
  (ProgIds do sistema `batfile`/`cmdfile`, `open`/`runas` intocados). O script
  redireciona apenas o comando do verbo **Editar**
  (`HKCU\Software\Classes\batfile\shell\edit\command` e
  `cmdfile\...`) e inclui os dois em `Applications\SlinkyNotes.exe`
  (`SupportedTypes`), para aparecer em "Abrir com".
- **ShellNew só para `.txt`** (`-NewMenuExtensions`): criar ShellNew para
  dezenas de extensões poluiria o menu Novo. O ShellNew continua dentro do
  ProgId `SlinkyNotes.txt` (NullFile + ItemName "Documento de texto").
- **Verbo Editar para os tipos associados**: o ProgId `SlinkyNotes<ext>`
  ganha `shell\edit\command` apontando para o exe, além do `shell\open`.
- **Linux não força padrão**: o `.desktop` passa a listar 56 MIME types
  (equivalente por MIME das extensões). O app entra em "Abrir com"; defaults
  explícitos do usuário são respeitados (ex.: Markdown continua do Obsidian).
  Forçar `xdg-mime default` para dezenas de tipos roubaria associações de
  editores especializados.
- **Ação Nautilus/Thunar customizada: desnecessária**: com o `MimeType`
  registrado, "Abrir com" já cobre o caso; abrir no Slinky é a própria edição.

## Windows — `scripts/install-file-associations.ps1`

- Parâmetros novos: `Extensions` (75 no default), `EditOnlyExtensions`
  (`.bat`, `.cmd`) e `NewMenuExtensions` (`.txt`), com normalização
  (split em `,`/`;`, trim, lowercase, ponto inicial, dedupe).
- Loop principal: ProgId com `DefaultIcon`, `shell\open`, `shell\edit`,
  `ShellNew` condicional; extensão → ProgId; `Applications\SlinkyNotes.exe`
  `SupportedTypes`; `OpenWithProgids`; tentativa de remover `UserChoice`
  órfão (protegido pelo Windows; aviso manual permanece).
- Loop edit-only: override do `shell\edit\command` de `batfile`/`cmdfile` +
  `SupportedTypes`.
- Backup (`%TEMP%\opencode\slinky-assoc-backup-<timestamp>`) inclui as chaves
  `batfile\shell\edit`/`cmdfile\shell\edit`.
- `-Uninstall` reverte tudo: ProgIds, valores de extensão, OpenWithProgids,
  `SupportedTypes` dos dois conjuntos e as árvores HKCU dos verbos edit do
  sistema (o HKLM permanece intacto).

## Windows — `scripts/installer/slinkynotes.iss`

- Descrição da tarefa e comentário atualizados (antes diziam "associar
  arquivos .txt"). A chamada do `[Run]`/`[UninstallRun]` continua passando só
  `-ExePath`; a lista completa agora é o default do script, e o uninstall usa
  a mesma lista default (corrige a necessidade de passar `-Extensions`
  explicitamente).

## Linux — `scripts/build-linux-package.sh`

- Variável `MIME_TYPES` (56 tipos: `text/plain`, markdown, csv, json, xml,
  yaml, toml, sql, shell, bat, powershell, python, C/C++, Java, C#,
  TypeScript, Rust, Ruby, PHP, Perl, Lua, Go, Kotlin, Gradle, TeX, RST, patch,
  SCSS, SRT/VTT e os tipos detectados no Zorin para `.ts`
  (`text/vnd.trolltech.linguist`) e `.tsx` (`application/x-tiled-tsx`).
- Placeholder `__SLINKY_MIME_TYPES__` nos 3 `.desktop` (tarball, install.sh
  interno, `.deb`) substituído por `sed` no build.
- O `install.sh` gerado cria o template do menu Novo no diretório XDG
  `TEMPLATES` (`xdg-user-dir TEMPLATES`, fallback `~/Templates`):
  `Documento de texto.txt` vazio, sem sobrescrever se já existir.

## Evidência (01/01/2027, Zorin OS 18.2)

- `pwsh` 7.4.7 (instalado como ferramenta dotnet em `~/.dotnet/tools`,
  com `DOTNET_ROLL_FORWARD=Major` para o runtime .NET 10):
  **sintaxe do `install-file-associations.ps1` OK** pelo
  `[System.Management.Automation.Language.Parser]`; normalização testada
  (`".txt,.md;.json"`, `" .CS "`, duplicatas → `.txt .md .json .cs`);
  default `Extensions` = 75 itens; `EditOnlyExtensions` = `.bat,.cmd`;
  `NewMenuExtensions` = `.txt`.
- `bash -n scripts/build-linux-package.sh` e `bash -n install.sh` gerado: OK.
- Pacote 1.0.24 reconstruído: `desktop-file-validate` **válido** no
  `.desktop` do tarball e no do `.deb`; 56 MIME types em ambos; zero
  placeholders remanescentes no `install.sh`.
- `install.sh` executado na máquina:
  - `~/.local/share/applications/slinky-notes.desktop` instalado com 56 tipos
    e validado;
  - template criado em `~/Modelos/Documento de texto.txt` (o
    `xdg-user-dir TEMPLATES` desta sessão aponta para `~/Modelos`, nome
    localizado do XDG);
  - `gio mime text/x-csharp` e `gio mime application/x-bat` listam
    `slinky-notes.desktop` como padrão/registrado;
    `gio mime text/markdown` continua `md.obsidian.Obsidian.desktop`
    (default do usuário preservado).

## O que falta (Windows)

O script e o `.iss` não executam/compilam no Linux (sem `pwsh` de sistema,
sem Inno Setup; o `pwsh` instalado aqui só fez parse estático). A validação
real no Windows — instalar via `.exe` com a tarefa marcada, conferir ícone,
Abrir, Editar, menu Novo de `.txt`, Editar de `.bat`/`.cmd` sem alterar o
duplo clique, e desinstalar revertendo tudo — continua pendente e está
registrada em [`../PENDENCIAS.MD`](../PENDENCIAS.MD).
