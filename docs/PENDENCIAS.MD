# Pendências — Slinky Notes

Somente itens ainda não concluídos. Cada item traz o que falta e os arquivos
envolvidos. O histórico das implementações e evidências fica em
`docs/correcoes/` e `docs/auditorias/`.

## 1. Smoke Windows das associações expandidas (instalador e script)

**Falta (Windows 10/11):**

- Compilar o instalador com `scripts/build-windows-installer.ps1` e instalar
  marcando a tarefa de associação.
- Conferir no Registro/Explorer: ProgId `SlinkyNotes.<ext>` com
  `shell\open` e `shell\edit` para `.txt`, `.md`, `.json`, `.cs` (e demais
  extensões da lista padrão do script); menu de contexto com **Abrir** e
  **Editar** abrindo o Slinky.
- `.bat`/`.cmd`: **Editar** abre o Slinky (override de
  `batfile\shell\edit\command` / `cmdfile\shell\edit\command`); duplo clique
  continua executando; os dois aparecem em "Abrir com".
- Menu **Novo > Documento de texto** cria `.txt` (ShellNew apenas em `.txt`;
  nenhuma outra extensão ganha entrada no Novo).
- Desinstalar e confirmar que ProgIds, `SupportedTypes`,
  `OpenWithProgids` e os overrides de Editar de `batfile`/`cmdfile` somem,
  devolvendo o Editar padrão do sistema.
- UserChoice protegido: se o Windows mantiver app padrão anterior para alguma
  extensão, registrar a orientação manual ("Abrir com > Sempre") — não é
  automatizável.

**Arquivos:** `scripts/install-file-associations.ps1`,
`scripts/installer/slinkynotes.iss`, `scripts/build-windows-installer.ps1`.

## 2. Impressão nativa sem teste de ponta a ponta contra spooler real (app Avalonia)

**Falta:** teste automatizado de ponta a ponta do envio contra uma fila CUPS
real/impressora no Linux e do `PrintDlgEx` no Windows (hoje o caminho Unix
só foi validado com um `lp` stub e o Windows com "Microsoft Print to PDF" em
smoke manual). Na máquina de desenvolvimento o usuário está no grupo
`lpadmin` e `lpadmin` existe: é possível criar uma fila fake por socket
(listener em espaço de usuário) e validar o `UnixPrintJob` (em
`SlinkyNotes.Avalonia/Printing/PrintService.cs`) entregando os bytes ao
spooler, sem root e sem impressora física.

**Arquivos:** `SlinkyNotes.Avalonia/Printing/`, `Tests/` (novo teste E2E
opt-in) ou `scripts/` (harness CUPS fake + evidência em `docs/correcoes/`).
