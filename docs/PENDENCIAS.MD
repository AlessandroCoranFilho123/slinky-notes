# Pendências — Slinky Notes

Somente itens ainda não concluídos. Cada item traz o que falta e os arquivos
envolvidos. O histórico das implementações e evidências fica em
`docs/correcoes/` e `docs/auditorias/`.

## 1. Smoke Windows das associações expandidas (instalador e script)

O instalador já compila no CI e o `SlinkyNotes-Setup-1.0.24.exe` está publicado
na release v1.0.24 (os erros de compilação do `.iss` foram corrigidos — ver
`correcoes/INSTALLER-RELEASE-CI-2027-01-01.MD`). Falta apenas a execução
interativa no Windows 10/11:

- Instalar o `SlinkyNotes-Setup-1.0.24.exe` marcando a tarefa de associação.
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
