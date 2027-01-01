# Rodada 6 (01/01/2027, HEAD f48e944) — reauditoria após remoção do WinUI e smoke Linux

Modo: reauditoria de fechamento (ciclo já encerrado na rodada 5 com 9,7).
Subagente `auditor-testes` **não está disponível** neste ambiente (apenas
`explore`/`general`); a nota abaixo é **autoavaliação** pela rubrica e vale
menos que a de subagente, conforme a skill.

## O que mudou desde a rodada 5 (commit 66ec6e3 → f48e944)

- **Legado WinUI 3 removido do repo**: projeto `SlinkyNotes/`,
  `Tests/SlinkyNotes.IntegrationTests/`, `Tests/automation/`, scripts/bat MSIX
  e docs de MSIX. Isso **elimina** um dos dois resíduos do critério 4 da
  rodada 5 ("superfície WinUI coberta por equivalentes"): não há mais
  superfície WinUI a cobrir.
- **Novos testes de UI (Avalonia)**: `SaveViaPage_ClearsDirtyMarkerFromWindowTitle`
  (marca `•` limpa após salvar) e `DirtyTabClose_OpensTheDialogInsideTheMainWindowHost`
  reescrito (Cancelar/Esc cancelam; "Não salvar" descarta). Contagem Avalonia
  89 → 90.
- **Correções de produção testadas**: `ConfirmCloseNoteAsync` trata
  `DialogResult.Close` como cancelamento; handlers de UI em `MainWindow`/
  `NotePage` fazem marshal para a UI thread (`Dispatcher.UIThread`).
- **Empacotamento**: instalador Windows (Inno Setup) e `install.sh`/`.deb`
  Linux — scripts de build, sem comportamento testável headless (N/A).
- **Smoke Linux real** (01/01/2027): caminho Unix de impressão validado só com
  `lp` stub manual; sem teste automatizado (hardware/CUPS — N/A com motivo).

## Suítes (executadas nesta rodada, Linux, `dotnet test -c Release`)

- `Tests/SlinkyNotes.Tests.csproj`: **468/468** verdes.
- `Tests/SlinkyNotes.Avalonia.Tests/`: **90/90** verdes.
- IntegrationTests/UITests: removidas do repo (não existem mais para rodar).
- `scripts/run-tests.ps1`: agora roda 2 suítes (Core + Avalonia) em qualquer
  plataforma; sem `-SkipIntegration`.

## Mutação (worktree temporário `/tmp/opencode/audit-wt`, removido ao fim)

| Mutante | Mudança | Teste que mata | Resultado |
|---|---|---|---|
| R6-M1 | `ConfirmCloseNoteAsync` volta a `result is null or DialogResult.None` (Close descarta) | `DirtyTabClose_OpensTheDialogInsideTheMainWindowHost` | **MORTO** (vermelho) |
| R6-M2 | `titleHandler` chama `UpdateWindowTitle()` direto (sem marshal para UI thread) | `SaveViaPage_ClearsDirtyMarkerFromWindowTitle` | **MORTO** (vermelho) |

Zero sobreviventes não-equivalentes nesta rodada; amostra combinada do ciclo
permanece sem sobreviventes não-equivalentes.

## `integridade.py check`

106 violações / 25 alertas, todos **adjudicados**:

- "VIOLAÇÃO removido: `.dotnet-cli/.nuget/...`" e afins: **drift de ambiente** —
  o baseline foi criado na máquina Windows (28/12); nesta máquina Linux esses
  caminhos de cache não existem. Não é violação de teste; a regra 7 proíbe
  recriar o baseline, então fica registrado.
- "removido: `SlinkyNotes/SlinkyNotes.csproj`", "removido: IntegrationTests",
  "removido: UITests": remoções **autorizadas** (legado WinUI aposentado/removido;
  UITests aposentadas na rodada 2 — `decisoes.md`).
- "arquivo novo fora dos testes: `FileIo.cs`", "RecordingFileIo.cs": seam de
  escrita **autorizado** na rodada 4.
- "teste existente editado": diffs revisados — nenhum afrouxamento; as edições
  da rodada 6 **fortalecem** (reescrita do `DirtyTabClose` alinha o teste ao
  comportamento corrigido de produção com autorização; novo teste aditivo).
- "configuração alterada" (workflows/csproj): testes.yml/run-tests.ps1
  alinhados à remoção do WinUI; release.yml adiciona o instalador.

## Nota oficial (autoavaliação pela rubrica)

| # | Critério | Pontos | Observação |
|---|---|---|---|
| 1 | Comportamentos críticos e altos | 25/25 | caminho feliz/erro/limite cobertos; novos comportamentos (cancel, marshal) testados |
| 2 | Força das asserções | 20/20 | sem "não lançou"/"não é nulo"; valores pinados |
| 3 | Mutação | 20/20 | R6-M1/M2 mortos um a um; ciclo sem sobreviventes não-equivalentes |
| 4 | Níveis de teste | 9/10 | resíduo WinUI eliminado; falta E2E automatizado no CI (UIA interativo) e teste automatizado do envio CUPS (stub manual) |
| 5 | Entradas difíceis | 10/10 | vazio/nulo/limites/inválido/unicode/concorrência/I-O cobertos |
| 6 | Determinismo | 5/5 | suítes sequenciais, sem sleep fixo; 3 execuções verdes no ciclo |
| 7 | Manutenção | 4/5 | cheiros cosméticos residuais (Pump/Press/Click, PT-BR/EN mistos) |
| 8 | Execução automática | 5/5 | comando único `run-tests.ps1` + CI nas duas plataformas |

**Nota: 98/100 → 9,8** (piso, sem travas).

Travas: nenhuma (suíte executada e verde; nenhum teste afrouxado; nenhuma
produção alterada sem autorização nesta rodada).

## Resíduo final (estrutural / decisão do usuário)

- Critério 4 (−1): E2E automatizado no CI. UIA/X11 é interativo por natureza;
  o smoke Linux de 01/01 foi manual (XTest + capturas). Um E2E de UI real em CI
  exigiria ferramenta de automação de desktop no runner — decisão do usuário.
- Critério 7 (−1): cheiros cosméticos de teste.

## Comandos para reproduzir

```bash
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release
python3 ~/.config/opencode/skills/auditoria-testes/scripts/integridade.py check
```
