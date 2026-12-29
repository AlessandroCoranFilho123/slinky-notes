# "Novo > Arquivo de texto" no menu de contexto — diagnóstico e correção (29/12/2026)

## Sintoma

Botão direito > Novo não oferecia mais "Arquivo de texto" (.txt) (relato do
usuário em 29/12/2026).

## Diagnóstico (registro, read-only)

- `HKCU\Software\Classes\.txt` com valor padrão `"ZCode Text"` — ProgId
  **órfão**: não existe em HKCU, HKLM, VirtualStore nem WOW6432Node (referência
  pendurada de aplicativo desinstalado).
- O menu "Novo" resolve pelo ProgId: `.txt` → `"ZCode Text"` → não encontra
  `ShellNew` → itemsome. O `ShellNew` da máquina só existia no nível da
  extensão (`HKLM\Software\Classes\.txt\ShellNew`, `ItemName` do notepad); o
  local padrão (`txtfile\ShellNew`) não existia.
- O Slinky é **bystander**: o ProgId MSIX (`AppXchcjedec…`, ícone da família
  `46cebc95…`) está apenas em `OpenWithProgids` (lista "Abrir com"), que não
  afeta o menu Novo.
- O usuário confirmou em 29/12 que não usa mais o ZCode e autorizou excluir
  resquícios que atrapalhem o projeto.

## Correção aplicada (reversível)

1. Backup completo: `reg export "HKCU\Software\Classes"
   %TEMP%\opencode\backup-hkcu-classes-2026-12-29.reg` (20 MB; temporário — o
   reverso manual está nos comandos abaixo).
2. `reg delete "HKCU\Software\Classes\.txt" /ve /f` → `.txt` volta a resolver
   para `txtfile` (padrão da máquina).
3. `HKCU\Software\Classes\txtfile\ShellNew` criado com `NullFile` (REG_SZ
   vazio) + `ItemName=@C:\WINDOWS\system32\notepad.exe,-470` (nome exibido; o
   `txtfile` desta máquina não tem `FriendlyName`).
4. Limpeza de **22 valores padrão pendurados** (extensão → ProgId inexistente):
   21 do ZCode (`.conf` `.csv` `.docx` `.gif` `.html` `.ini` `.jpeg` `.jpg`
   `.json` `.log` `.png` `.pptx` `.sql` `.toml` `.webp` `.xls` `.xlsm` `.xlsx`
   `.xml` `.yaml` `.yml`) + `.md` (`'Markdown'`, também órfão — quebrava as
   docs do projeto). `.bbmodel` (`'Blockbench Project'`) **foi mantido**
   (Blockbench não é deste projeto; decisão comunicada ao usuário).
5. Varredura de resquícios do ZCode: nenhuma chave em `HKCU\Software`, nenhum
   ProgId, nenhum desinstalador, nenhum atalho de menu Iniciar, nenhum processo
   — os valores padrão pendurados eram os únicos resquícios.

## Verificação pós-correção (registro)

- `HKCR\.txt` padrão = `txtfile`.
- `HKCR\txtfile\ShellNew`: `NullFile` (vazio) + `ItemName`.
- Re-escaneamento: 0 ProgIds pendurados (exceto `.bbmodel`, mantido de
  propósito).
- **Pendente**: confirmação visual do usuário (botão direito > Novo >
  "Arquivo de texto").

## Reverso

`reg import %TEMP%\opencode\backup-hkcu-classes-2026-12-29.reg` e depois
`reg delete "HKCU\Software\Classes\txtfile\ShellNew" /f`. Se o backup já foi
limpo (%TEMP% é temporário), o estado anterior é reconstruível a partir das
listas acima.

## Armadilhas encontradas (valem para scripts futuros)

1. **PS 5.1 + reg.exe com argumento vazio**: `reg add ... /d '' /f` — o
   PowerShell descarta o argumento de string vazia e o `/f` vira o valor de
   `/d` (o `NullFile` foi criado com o valor literal `/f`). Corrigido via API
   .NET (`RegistryKey.SetValue`).
2. **Provider do PowerShell com abertura restrita**: `Get-Item` +
   `DeleteValue('')`/`SetValue` em chaves de `HKCU\Software\Classes` retornaram
   `UnauthorizedAccessException`, enquanto `reg.exe delete /ve /f` nas mesmas
   chaves funcionou. Para registro nesta máquina, preferir `reg.exe` (com
   argumentos não vazios).
3. **Drive `HKCR:` inexistente** na sessão de teste: verificar a visão mesclada
   com `reg query "HKCR\..."`.

## Acompanhamento de produto (PENDENCIAS item 5)

O fluxo de instalação/associação do Slinky deve garantir que "Novo > Arquivo de
texto" continue funcionando quando o app for o editor principal (Windows:
`ShellNew` para `.txt`/ProgId, junto do item 1; Linux: templates XDG para
"Novo documento" dos gerenciadores de arquivos).