# TODO — Itens abertos da auditoria de otimizações

Somente itens ainda não executados. O plano completo (10 análises + Fases 1–6,
todas concluídas em 12/12/2026) e o progresso por fase ficam em
[`arquivados/PLANO-OTIMIZACAO-2026-12.MD`](arquivados/PLANO-OTIMIZACAO-2026-12.MD);
os relatórios de cada fase estão em `desempenho/` e `correcoes/`.

## 1. Soak testing prolongado

**Falta:** rodada de 12–24 h com operações automatizadas e monitoramento de RAM,
CPU, threads e erros ao longo do tempo. A Fase 4 executou fuzz e stress curtos;
o soak prolongado ficou registrado como pendente no relatório dela.
**Arquivos:** `Tests/automation/` (novo script de soak),
`docs/desempenho/TESTES-AVANCADOS-2026-12-12.MD`.

## 2. Análise de heap com depurador nativo

**Falta:** abrir os dumps do WER (`%LOCALAPPDATA%\CrashDumps`) e os heap dumps
da Fase 3 com WinDbg/`cdb`; a máquina não tinha o depurador instalado quando a
Fase 4 foi executada.
**Arquivos:** `%LOCALAPPDATA%\CrashDumps`,
`docs/desempenho/PROFILING-MEMORIA-2026-12-11.MD`.

## 3. Observabilidade além do crash.log

**Falta:** métricas e traces de runtime (tempo de partida, alocações por
operação, operações lentas) para investigar problemas sem reprodução manual;
hoje só existe o `crash.log` com rotação.
**Arquivos:** `SlinkyNotes.Avalonia/App.axaml.cs`, `SlinkyNotes/App.xaml.cs`,
`SlinkyNotes.Core/` (pontos de medição).

## 4. Mutation testing

**Falta:** avaliar um mutador para C# (o PIT citado no plano original é Java) e
medir se a suíte detecta mutantes nos módulos críticos (codificação, recovery,
single-instancing).
**Arquivos:** `Tests/SlinkyNotes.Tests.csproj`,
`Tests/SlinkyNotes.Avalonia.Tests/`.