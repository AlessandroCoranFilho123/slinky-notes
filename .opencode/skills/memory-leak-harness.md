# Skill: memory-leak-harness

Harness de ciclos abrir/fechar aba para medir retenção de memória do Slinky Notes e validar critério de aceitação de leak.

## Quando usar
- Validar correções de vazamento de memória (ex.: após mexer em `NotePage.ReleaseForClose`, `Note.StopAutosave`, handlers de `PropertyChanged`).
- Detectar regressão de memória antes de commitar alterações na camada de UI/Tema.
- Medir working set gerenciado ocioso após ciclos de abrir/fechar abas com arquivo.

## Critério de aceitação (do repo)
- Antes da correção: ~62–82 MB retidos após ciclos.
- Depois da correção: gerenciado ocioso pós-ciclos → **~1,4 MB**; residual nativo em platô (não linear).
- Para docs >5 MB: `GC.Collect` não-bloqueante.

## Como rodar (local, máquina do Alessandro)
Os scripts de ciclo estão em `%TEMP%\opencode\slinkynotes-mem\scripts\` (ativação por arquivo + UIA Invoke, sem foco). Reusar na Fase 5 como critério de aceitação.

## Medição
- Private Working Set do processo `SlinkyNotes`.
- Comparar antes de N ciclos abrir/fechar vs após N ciclos, com app ocioso.
- Se subir linearmente (105–123 MB por ciclo) → leak ativo. Se platô → aceitável.

## Histórico
- Leak confirmado (Fase 3, 11/12/2026): cada abrir/fechar de aba com arquivo retinha ~105–123 MB porque `Note.PropertyChanged` nunca era removido (`MainWindow.xaml.cs` + x:Bind em `NotePage.g.cs`); abas em branco não disparam.
- Correção aplicada na Fase 5 (commit `af9d62a`): `NotePage.ReleaseForClose()`, handlers nomeados com `-=` no `RemoveTab`, `Note.StopAutosave()`.
