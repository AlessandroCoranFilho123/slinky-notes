# TODO — Itens abertos da auditoria de otimizações

Somente itens ainda não executados. O plano completo (10 análises + Fases 1–6
concluídas em 12/12/2026) e o progresso por fase ficam em
[`arquivados/PLANO-OTIMIZACAO-2026-12.MD`](arquivados/PLANO-OTIMIZACAO-2026-12.MD).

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

## 4. Mutador automatizado de mutação

**Falta:** avaliar e integrar um mutador automatizado para C# na CI (o PIT citado
no plano original é Java; candidato: Stryker.NET). A medição manual já foi feita
em 28/12 pela auditoria de testes (31 mutantes nos módulos críticos, zero
sobreviventes não-equivalentes — evidência em `.test-audit/relatorio-rodada5.md`);
falta apenas automatizá-la.
**Arquivos:** `Tests/SlinkyNotes.Tests.csproj`,
`Tests/SlinkyNotes.Avalonia.Tests/`, `.github/workflows/tests.yml`.