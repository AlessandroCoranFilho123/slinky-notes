# Associação de `.txt` e ícone do Slinky Notes (Avalonia) — 29/12/2026

## Sintoma

Relato do usuário após desinstalar o pacote WinUI MSIX e instalar o app Avalonia:

- O ícone dos arquivos `.txt` era o "papel" genérico do sistema, não o do
  Slinky Notes.
- Botão direito > Novo > "Documento de texto" criava `.txt` com o ícone do Bloco
  de Notas.
- `.txt` deixou de abrir por padrão com o Slinky Notes.

## Diagnóstico (registro, read-only)

- `.txt` resolvia para `txtfile` (HKLM). `txtfile\DefaultIcon` =
  `%SystemRoot%\system32\imageres.dll,-102` (o "papel") e
  `txtfile\shell\open\command` = `NOTEPAD.EXE %1`.
- O `UserChoice` de `.txt`
  (`HKCU\...\Explorer\FileExts\.txt\UserChoice`) apontava para o ProgId AppX
  `AppXhawrr43jch19gtams7yqgzdz6pqmnds1` — família do MSIX WinUI **desinstalado**;
  esse ProgId **não existe** no HKCR. Por isso o padrão não abria o Slinky.
- O exe Avalonia instalado (`%LOCALAPPDATA%\Programs\SlinkyNotes\SlinkyNotes.exe`)
  tem ícone próprio (`Assets\AppIcon.ico`, 32×32) e já constava no
  `OpenWithList` de `.txt`.
- O exe **não empacotado** não cria associações de arquivo sozinho (o MSIX antigo
  fazia isso pelo manifesto).

## Correção — `scripts/install-file-associations.ps1` (HKCU, reversível)

Executado em 29/12/2026 para `.txt`:

1. ProgId `HKCU\Software\Classes\SlinkyNotes.txt`:
   - `DefaultIcon` = `"...\SlinkyNotes.exe",0`;
   - `shell\open\command` = `"...\SlinkyNotes.exe" "%1"`;
   - `ShellNew` com `NullFile` (vazio) + `ItemName` = "Documento de texto".
2. `HKCU\Software\Classes\.txt` (valor padrão) = `SlinkyNotes.txt` — HKCU
   sobrescreve o `txtfile` do sistema; ícone e opener passam a ser do Slinky.
3. `HKCU\Software\Classes\Applications\SlinkyNotes.exe` com `FriendlyAppName` e
   `SupportedTypes` = `.txt` → o Slinky aparece como recomendado em "Abrir com".
4. `FileExts\.txt\OpenWithProgids` += `SlinkyNotes.txt`; removido o órfão
   `ZCode Text`.
5. Backup dos valores alterados em
   `%TEMP%\opencode\slinky-assoc-backup-<timestamp>\` antes de aplicar.

O script aceita `-Extensions` (outros tipos) e `-Uninstall` (reversão).

## Limitação do Windows: `UserChoice` é protegido

O app **padrão** de uma extensão fica em
`HKCU\...\Explorer\FileExts\<ext>\UserChoice`. Nessa chave existe um ACE
**`Deny SetValue`** para o usuário (confirmado via `Get-Acl`; o `Deny` sobrepõe o
`Allow FullControl`). Consequências verificadas nesta máquina:

- `OpenSubKey(UserChoice, writeAccess)` → "Acesso ao Registro solicitado não é
  permitido"; `reg delete` do `UserChoice` → "Acesso negado". Ou seja, **não é
  possível gravar nem excluir** o `UserChoice` por script.
- Teste real (abrir um `.txt` temporário com o handler padrão): **nenhum processo
  `SlinkyNotes` subiu** — o `UserChoice` órfão faz o Windows abrir o seletor "Como
  deseja abrir" em vez do Slinky.

Portanto o app padrão **não pode ser forçado** por script; precisa de uma
confirmação única do usuário (o Slinky já está recomendado na lista):

> Botão direito em um `.txt` > **Abrir com** > **Escolher outro aplicativo** >
> **Slinky Notes** > **Sempre**.
>
> Ou: Configurações > Apps > Apps padrão > Slinky Notes > definir `.txt`.

## Verificação

- `HKCR\.txt` (padrão) = `SlinkyNotes.txt`; `Content Type`/`PerceivedType`
  (`text/plain`/`text`) preservados do HKLM.
- `HKCR\SlinkyNotes.txt`: `DefaultIcon`, `shell\open\command` e `ShellNew`
  corretos (consulta de registro).
- Ícone do exe presente (32×32, `ExtractAssociatedIcon`).
- **Pendente confirmação visual do usuário**: ícone no Explorer (pode exigir F5
  ou reiniciar o Explorer para invalidar o cache), item do menu "Novo" e app
  padrão após o "Sempre".

## Reverso

```powershell
powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1 -Uninstall
```

Remove o ProgId, o valor padrão da extensão, a entrada em `OpenWithProgids` e o
`SupportedTypes`, devolvendo `.txt` ao padrão do sistema (`txtfile`/Notepad). O
`UserChoice` órfão não é tocado (protegido).

## Armadilhas encontradas (valem para scripts futuros)

1. **`reg.exe export` em chave inexistente** falha e, com
   `$ErrorActionPreference = 'Stop'`, quebra o pipeline — verificar a existência
   da chave (`OpenSubKey`) antes de exportar.
2. **`SetValue` com `RegistryValueKind::MultiString`** exige `string[]`;
   `@($v) + $ext` devolve scalar quando `$v` é vazio. Montar com `@(...)` e
   converter para `[string[]]`.
3. **`UserChoice` protegido** (`Deny SetValue`): não adianta tentar remover/gravar;
   o correto é orientar o passo manual ("Abrir com > Sempre").
4. O provider do PowerShell e a API .NET de registro funcionaram em
   `HKCU\Software\Classes` nesta máquina (a falha `UnauthorizedAccessException`
   anotada em `NOVO-ARQUIVO-TEXTO-2026-12-29.MD` não se reproduziu).

## Acompanhamento (PENDENCIAS)

- Item 1: verbos de menu de contexto ("Editar"/"Abrir com") para **todos** os
  tipos de texto e o lado Linux (`.desktop` + `MimeType`) seguem abertos; este
  registro cobre a associação/ícone/"Abrir com" de `.txt` no Windows.
- Item 5: o fluxo de **instalação** (não só a máquina local) e os templates XDG
  do Linux seguem abertos.