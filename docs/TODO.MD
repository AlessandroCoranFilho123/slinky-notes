# TODO — Itens abertos da auditoria de otimizações

Somente itens ainda não executados.

## 1. Análise de heap com depurador nativo

**Falta:** abrir os dumps do WER (`%LOCALAPPDATA%\CrashDumps`) e os heap dumps
da Fase 3 com WinDbg/`cdb`; a máquina não tinha o depurador instalado quando a
Fase 4 foi executada.
**Arquivos:** `%LOCALAPPDATA%\CrashDumps`,
`docs/desempenho/PROFILING-MEMORIA-2026-12-11.MD`.

## 2. Observabilidade além do crash.log

**Falta:** métricas e traces de runtime (tempo de partida, alocações por
operação, operações lentas) para investigar problemas sem reprodução manual;
hoje só existe o `crash.log` com rotação.
**Arquivos:** `SlinkyNotes.Avalonia/App.axaml.cs`, `SlinkyNotes/App.xaml.cs`,
`SlinkyNotes.Core/` (pontos de medição).

## 3. Mutador automatizado de mutação

**Falta:** avaliar e integrar um mutador automatizado de mutação para C# na CI
(o PIT citado no plano original é Java; candidato: Stryker.NET) e automatizar a
medição hoje manual.
**Arquivos:** `Tests/SlinkyNotes.Tests.csproj`,
`Tests/SlinkyNotes.Avalonia.Tests/`, `.github/workflows/tests.yml`.
