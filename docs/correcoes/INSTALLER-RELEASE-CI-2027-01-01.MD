# Release v1.0.24: correções do instalador Inno no CI (01/01/2027)

A primeira execução real do `scripts/installer/slinkynotes.iss` foi no
`release.yml` da tag `v1.0.24` (o instalador Inno havia sido criado em
01/01 mas só compilado localmente no Windows; nesta máquina Linux não há ISCC).
Duas falhas consecutivas do job `Avalonia win-x64`, corrigidas antes da release
ser publicada. O job Linux e o zip Windows passaram de primeira.

## Falha 1 — `Cannot convert "8FEB6BAB" to integer` (linha do AppId)

**Erro do ISCC 6.7.1:**

```
Error on line 30 ...slinkynotes.iss: Column 17:
Cannot convert "8FEB6BAB" to integer.
```

**Causa:** o AppId estava escrito como

```ini
AppId={#8FEB6BAB-76A7-42DF-9DAC-CEA02977E9CA}
```

No Inno Setup, `{# ... }` é expressão de **pré-processador** (o mesmo `{#MyAppName}`
das defines); o conteúdo do GUID era avaliado como expressão (`8FEB6BAB-...`
→ conversão inteira falha). Um GUID literal em `AppId` precisa do brace
duplicado como escape:

```ini
AppId={{8FEB6BAB-76A7-42DF-9DAC-CEA02977E9CA}
```

O valor do GUID (identidade de upgrade) é o mesmo; apenas o escape foi
corrigido. Como nenhum instalador com esse AppId havia sido publicado antes
(v1.0.23 não tinha Inno), não havia identidade instalada para preservar.

## Falha 2 — `Value of [Setup] section directive "OutputBaseFileName" is invalid`

Depois de corrigido o AppId, o ISCC abortou em `OutputBaseFilename`.

**Causa:** o `build-windows-installer.ps1` chamava o compilador com

```powershell
"/F$outFile"   # $outFile = D:\a\...\release-assets\SlinkyNotes-Setup-1.0.24.exe
```

A opção `/F` do ISCC substitui `OutputBaseFilename` e espera apenas o **nome
base** do artefato (sem caminho e sem `.exe`); passar o caminho completo com
`:`, `\` e `.exe` produz "valor inválido". O diretório de saída deve ir em
`/O`.

**Correção:**

```powershell
& $iscc `
    "/DSourceDir=$PublishDir" `
    "/DVersion=$VerNum" `
    "/O$OutputDir" `
    "/FSlinkyNotes-Setup-$VerNum" `
    $iss
```

O ISCC então grava `$OutputDir\SlinkyNotes-Setup-1.0.24.exe` — exatamente o
`$outFile` esperado pelo script (a lógica de fallback que procura o arquivo
em `dist/` foi mantida).

## Ajuste preventivo no `[UninstallRun]`

A entrada de reversão do ps1 no uninstall tinha `Tasks: txtassoc`. Para
eliminar o risco de um parâmetro não suportado em `[UninstallRun]` e garantir
limpeza mesmo quando o estado da tarefa não é lembrado, o filtro de task foi
removido: a reversão roda sempre. O `-Uninstall` do
`install-file-associations.ps1` é idempotente e só remove chaves Slinky
(ProgIds, `SupportedTypes`, `OpenWithProgids` e overrides de Editar de
`batfile`/`cmdfile` que ele próprio criou).

## Versionamento dos artefatos

O workflow passa `github.ref_name` (`v1.0.24`, com `v`) para os scripts.
`build-windows-package.ps1` e `build-linux-package.sh` passaram a remover o
`v` inicial do próprio `Version`, para que zip/tarball/deb/instalador usem
`1.0.24` (o instalador já fazia isso via `$VerNum`).

## Evidência

- Run com falha 1: <https://github.com/AlessandroCoranFilho123/slinky-notes/actions/runs/53228631643>
- Run com falha 2: <https://github.com/AlessandroCoranFilho123/slinky-notes/actions/runs/53229252234>
- Run final verde (tag movida para `35a27ba`):
  <https://github.com/AlessandroCoranFilho123/slinky-notes/actions/runs/53229947428>
  — jobs `Avalonia win-x64` (1m58s, incluindo Inno), `Avalonia linux-x64`
  (54s) e `Criar GitHub Release` (33s) com sucesso.
- Release: <https://github.com/AlessandroCoranFilho123/slinky-notes/releases/tag/v1.0.24>
  com `SlinkyNotes-Setup-1.0.24.exe` (52 MB),
  `SlinkyNotes-1.0.24-win-x64.zip` (72 MB),
  `SlinkyNotes-1.0.24-linux-x64.tar.gz` (42 MB) e
  `slinky-notes_1.0.24_amd64.deb` (33 MB).

## Resíduo

O instalador **compila e é empacotado no CI**, mas ainda não foi executado
interativamente no Windows (instalação, tarefa de associação, menu Novo,
Editar em `.bat`/`.cmd`, uninstall). Esse smoke manual é o item 1 de
[`../PENDENCIAS.MD`](../PENDENCIAS.MD).
