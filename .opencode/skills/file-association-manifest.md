# Skill: file-association-manifest

> **Escopo (29/12/2026):** legado WinUI 3. O app Avalonia é exe não empacotado e
> a associação de arquivos no Windows/Linux depende de instalador/registro
> (itens 1, 2 e 5 de `docs/PENDENCIAS.MD`); este documento cobre apenas o
> `Package.appxmanifest` do WinUI legado.

Gerencia associação de tipos de arquivo no manifesto MSIX do Slinky Notes e documenta limitações impostas pelo Windows.

## Quando usar

- Ampliar ou reduzir a lista de `uap:FileType` em `Package.appxmanifest`.
- Validar que um novo tipo de texto chega via `FileActivatedEventArgs` (AppLifecycle), não via argv.
- Documentar por que alguns tipos não podem ser associados (`.bat`/`.cmd` rejeitados pelo MakeAppx; verbo **Editar** preso no Notepad; `UserChoice` não automatizável).

## Regras do manifesto

1. **Container correto**: sob `<Application>`, usar `<Extensions>` do namespace foundation. `uap:Extensions` não existe nesse nível (erro C00CE014).
2. **Uma única FileTypeAssociation**: chamada `textfile`, com todos os `uap:FileType`.
3. **Rota de ativação**: o arquivo chega via `FileActivatedEventArgs` (AppLifecycle), não por argv.
4. **Não registrar `.bat`/`.cmd`**: o MakeAppx rejeita (`Applications can't register for the ".bat" file type association`).
5. **Não substituir verbo Editar**: registrado pelo Windows em `HKLM\...\SystemFileAssociations\text\shell\edit` → `NOTEPAD.EXE`. Pacote MSIX não pode substituir.
6. **UserChoice não automatizável**: protegido por hash; o usuário deve definir nas Configurações.

## Tipos atualmente registrados (exemplo parcial)

```
.txt, .text, .log, .ini, .cfg, .conf, .config, .properties, .env,
.json, .jsonc, .csv, .tsv, .xml, .xsd, .xsl, .xslt, .yaml, .yml,
.toml, .md, .markdown, .rst, .tex, .ps1, .psm1, .sh, .bash, .zsh,
.js, .mjs, .cjs, .jsx, .ts, .tsx, .css, .scss, .less, .html, .htm,
.vue, .svelte, .sql, .py, .rb, .php, .pl, .lua, .java, .kt, .kts,
.cs, .c, .h, .cpp, .hpp, .go, .rs, .r, .diff, .patch, .sln, .csproj,
.props, .targets, .gradle, .gitignore, .gitattributes, .editorconfig,
.nfo, .srt, .vtt
```

## Exemplo de entrada do manifesto

```xml
<uap:Extension Category="windows.fileTypeAssociation">
  <uap:FileTypeAssociation Name="textfile">
    <uap:SupportedFileTypes>
      <uap:FileType>.json</uap:FileType>
      <uap:FileType>.md</uap:FileType>
      ...
    </uap:SupportedFileTypes>
  </uap:FileTypeAssociation>
</uap:Extension>
```

## Como verificar

```powershell
# Ver se o tipo está registrado no pacote instalado
Get-AppxPackageManifest -Name '46cebc95-b2f1-4e6a-819f-0227204d1c62' | 
  Select-Object -ExpandProperty PackageApplications | 
  Select-Object -ExpandProperty Manifest | 
  Select-Object -ExpandProperty Applications | 
  Select-Object -ExpandProperty Extensions
```

## Limitações registradas (não são bugs do app)

| Limitação | Motivo | Workaround |
|---|---|---|
| `.bat`/`.cmd` não associáveis | MakeAppx rejeita | Item de contexto próprio (pendente em `PENDENCIAS.MD`) |
| Verbo **Editar** = Notepad | Windows registra em `SystemFileAssociations` | Não contornável por pacote MSIX |
| `UserChoice` não automatizável | Protegido por hash pelo sistema | Usuário define nas Configurações → Aplicativos padrão |

## Quando considerar a skill cumprida

- `Package.appxmanifest` contém todos os `uap:FileType` desejados em uma única `textfile`.
- Build MSIX passa sem erro de `.bat`/`.cmd`.
- Arquivo de tipo registrado abre via "Abrir com" → Slinky Notes (E2E em `Tests/automation/integrity.ps1` ou `activation-fuzz.ps1`).

## Histórico

- Associação `.txt` funcionando desde 10/11/2026 (`docs/correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD`).
- Lista ampliada para tipos de texto/configuração/código em 08/12/2026 (`docs/correcoes/FIXES-2026-12-08.MD`).
- Script `scripts/Remove-StaleSlinkyNotesOpenWith.ps1` limpa entradas antigas do `.exe` avulso.
