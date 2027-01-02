# Documentação — Slinky Notes

Documentação em PT-BR. Organização: arquivos **ativos do produto na raiz**,
demais documentos agrupados por categoria e **registros históricos em
`arquivados/`**. O mapa com contexto de uso de cada documento está no
[`AGENTS.md`](../AGENTS.md) (seção "Documentação de referência"). O legado
WinUI 3/MSIX foi removido do repo em 01/01/2027 (histórico no git e em
`arquivados/`).

## Raiz — ativos do produto atual

| Arquivo | Conteúdo |
|---|---|
| [`TODO.MD`](TODO.MD) | Itens abertos da auditoria de otimizações (heap com depurador, observabilidade, mutation testing) |
| [`PENDENCIAS.MD`](PENDENCIAS.MD) | Pendências conhecidas e limitações registradas |
| [`AVALONIA.MD`](AVALONIA.MD) | App atual em Avalonia (Windows+Linux): mapeamento WinUI→Avalonia, armadilhas do Avalonia 12.2.2, evidência da verificação e limitações |
| [`CONVENCAO-NOMES.MD`](CONVENCAO-NOMES.MD) | Checklist de uniformidade para renomeação/rebranding de projetos |

## `desempenho/` — medições e otimizações

| Arquivo | Conteúdo |
|---|---|
| [`DESEMPENHO-E-TAMANHO.MD`](desempenho/DESEMPENHO-E-TAMANHO.MD) | Medições de CPU/RAM/partida/tamanho, experimentos (FDD, GC) e decisões |
| [`DESEMPENHO-PROFILING-2026-12-10.MD`](desempenho/DESEMPENHO-PROFILING-2026-12-10.MD) | Profiling em runtime: abertura/digitação/busca/autosave, evidências e recomendações P0–P3 |
| [`ANALISE-ESTATICA-2026-12-11.MD`](desempenho/ANALISE-ESTATICA-2026-12-11.MD) | Fase 2 do TODO: analisadores, dependências, padrões perigosos, complexidade |
| [`PROFILING-MEMORIA-2026-12-11.MD`](desempenho/PROFILING-MEMORIA-2026-12-11.MD) | Fase 3 do TODO: leak confirmado (PropertyChanged sem unsubscribe), heap dump, armazenamento |
| [`TESTES-AVANCADOS-2026-12-12.MD`](desempenho/TESTES-AVANCADOS-2026-12-12.MD) | Fase 4 do TODO: fuzz headless 252 casos + fuzz E2E 11 cenários |
| [`VALIDACAO-POS-OTIMIZACAO-2026-12-12.MD`](desempenho/VALIDACAO-POS-OTIMIZACAO-2026-12-12.MD) | Fase 6 do TODO: validação pós-otimização, sem regressão de desempenho |
| [`LATENCIA-ABA-2026-12-18.MD`](desempenho/LATENCIA-ABA-2026-12-18.MD) | Criação de aba: transições do strip removidas e latência medida (UIA, seleção lógica, quadros) |
| [`DESEMPENHO-AVALONIA-2026-12-30.MD`](desempenho/DESEMPENHO-AVALONIA-2026-12-30.MD) | App Avalonia: cold start (~913 ms até a janela), timing por operação (microbenchmarks do núcleo) e otimizações P0–P3 (digitação O(n)/tecla é o P0) |

## `auditorias/` — auditorias e QA

| Arquivo | Conteúdo |
|---|---|
| [`AUDITORIA-ARQUITETURA-E-PLANO.MD`](auditorias/AUDITORIA-ARQUITETURA-E-PLANO.MD) | Auditoria completa da arquitetura e plano original |
| [`QA-2026-10-30.MD`](auditorias/QA-2026-10-30.MD) | QA profundo: codificações, arquivos grandes (limites), stress, integridade, segurança |
| [`RACE-AUDIT-2026-10-30.MD`](auditorias/RACE-AUDIT-2026-10-30.MD) | Auditoria de corridas: R1/R2 (snapshot ressuscitado), R5 (tmp órfão) |
| [`REVISAO-AUDITORIA-CLAUDE-2026-10-30.MD`](auditorias/REVISAO-AUDITORIA-CLAUDE-2026-10-30.MD) | Revisão cruzada de auditoria externa: achados M/H corrigidos |
| [`AUDITORIA-CERTIFICADOS-2026-11-02.MD`](auditorias/AUDITORIA-CERTIFICADOS-2026-11-02.MD) | Certificados: decisões, stores, rejeição de major bump isolado |
| [`QA-2026-11-17.MD`](auditorias/QA-2026-11-17.MD) | Auditoria da single-instancing: 7 achados corrigidos + bateria completa |

## `correcoes/` — registros de correções e features

| Arquivo | Conteúdo |
|---|---|
| [`ASSOCIACAO-ARQUIVOS-2026-11-10.MD`](correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD) | Associação `.txt`: causa raiz do C00CE014, rota de ativação por arquivo, evidência E2E |
| [`ATALHOS-TOOLTIP-2026-11-11.MD`](correcoes/ATALHOS-TOOLTIP-2026-11-11.MD) | Tooltip "Ctrl+N" flutuante: causa raiz e correção |
| [`JANELA-UNICA-ABAS-2026-11-17.MD`](correcoes/JANELA-UNICA-ABAS-2026-11-17.MD) | Single-instancing com abas: design, armadilhas (argv vazio, chave órfã), E2E |
| [`TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD`](correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD) | Tema: causa raiz (pincéis trocados vs `{ThemeResource}`), pincéis estáveis, matriz 5×5 |
| [`TEMA-ABAS-SELECAO-2026-12-18.MD`](correcoes/TEMA-ABAS-SELECAO-2026-12-18.MD) | Abas: pill de 4 cantos, Selection mais escura que Hover, hover do "x" visível, "+" alinhado, foco ao trocar de aba |
| [`FIXES-2026-12-08.MD`](correcoes/FIXES-2026-12-08.MD) | Tab no editor, restauração de janela minimizada, associação de tipos de texto |
| [`FIX-LEAK-MEMORIA-2026-12-11.MD`](correcoes/FIX-LEAK-MEMORIA-2026-12-11.MD) | Leak de memória: causa raiz, correção e armadilha de build do XamlCompiler |
| [`JANELA-SNAP-MAXIMIZAR-2026-12-24.MD`](correcoes/JANELA-SNAP-MAXIMIZAR-2026-12-24.MD) | Snap/maximizar pela barra de título não redimensionava o conteúdo: bug do WinAppSDK 1.8.1 (#10374), upgrade para 1.8.12 e regressão `window-snap.ps1` |
| [`DIALOGOS-ACENTRO-E-FECHO-2026-12-28.MD`](correcoes/DIALOGOS-ACENTRO-E-FECHO-2026-12-28.MD) | Botão default cinza (divisão inteira na math HSL) → accent da paleta; `ThemeWindow` → card in-window `ThemeDialog`; botão X nos cartões |
| [`NOVO-ARQUIVO-TEXTO-2026-12-29.MD`](correcoes/NOVO-ARQUIVO-TEXTO-2026-12-29.MD) | “Novo > Arquivo de texto”: ProgId órfão em `.txt` + falta de `txtfile\ShellNew`; correção + limpeza de 22 valores pendurados + armadilhas de script |
| [`ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD`](correcoes/ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD) | Associação de `.txt` + ícone do Slinky (Avalonia, exe não empacotado): ProgId `SlinkyNotes.txt`, ícone, menu Novo e “Abrir com”; `UserChoice` protegido exige “Sempre” uma vez; script reversível |
| [`CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD`](correcoes/CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD) | Correções achadas no smoke Linux real: “Cancelar”/Esc no diálogo de alterações não salvas descartavam o texto (`DialogResult.Close`) e o marcador `•` ficava preso após salvar (`PropertyChanged` fora da UI thread) |
| [`TITULO-JANELA-SEM-BULLET-2027-01-01.MD`](correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD) | Marcador `•` saiu do título do SO (glifo errado no frame `mutter-x11-frames`); sujo fica só no pill da aba; título sempre com nome limpo |
| [`TECLAS-ACENTO-LINUX-LAYOUT-IBUS-2027-01-01.MD`](correcoes/TECLAS-ACENTO-LINUX-LAYOUT-IBUS-2027-01-01.MD) | Acentos/dead keys não funcionavam no Linux: engine ibus/XWayland ativo `us` apesar de `br` no gsettings; diagnóstico, `ibus engine xkb:br::por` e matriz ABNT2 verificada |
| [`ASSOCIACOES-TIPOS-E-EDITAR-2027-01-01.MD`](correcoes/ASSOCIACOES-TIPOS-E-EDITAR-2027-01-01.MD) | Associações expandidas: 75 extensões no script Windows, verbo Editar (inclusive `.bat`/`.cmd` sem roubar o open), ShellNew só `.txt`, `.iss` alinhado; Linux com 56 MIME types no `.desktop` e template XDG de Novo documento |
| [`IMPRESSAO-E2E-CUPS-2027-01-01.MD`](correcoes/IMPRESSAO-E2E-CUPS-2027-01-01.MD) | E2E de impressão contra CUPS real sem impressora: cupsd privado rootless + fila raw socket + sink Python; `scripts/print-e2e-cups.sh` e teste opt-in `PrintE2ECupsTests` (148 bytes com marcador GUID) |
| [`INSTALLER-RELEASE-CI-2027-01-01.MD`](correcoes/INSTALLER-RELEASE-CI-2027-01-01.MD) | Release v1.0.24: dois erros do ISCC no CI corrigidos (AppId `{{GUID}}` e `/O`+`/F` do compilador), tag movida e release publicada com 4 assets |

## `arquivados/` — registros históricos

| Arquivo | Conteúdo |
|---|---|
| [`PLANO-CORRECOES-E-CHECKLIST.MD`](arquivados/PLANO-CORRECOES-E-CHECKLIST.MD) | Checklist de execução com evidências por item (100% concluído) |
| [`SMOKE-TESTES-2026-10-22.MD`](arquivados/SMOKE-TESTES-2026-10-22.MD) | Registro da tentativa de 22/10 e dos bloqueios da época |
| [`SMOKE-TESTES-2026-10-28.MD`](arquivados/SMOKE-TESTES-2026-10-28.MD) | Registro de 28–29/10: testes, build, MSIX, instalação e lançamento |
| [`VISTORIA-2026-11-19.MD`](arquivados/VISTORIA-2026-11-19.MD) | Vistoria técnica da janela Codex → GLM (19–20/11) |
| [`PLANO-OTIMIZACAO-2026-12.MD`](arquivados/PLANO-OTIMIZACAO-2026-12.MD) | Plano completo da auditoria de otimizações (10 análises + Fases 1–6 concluídas) e progresso por fase |
| [`SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD) | Registro de rodadas do roteiro de smoke (datas, versões e evidências) |

## Assets

- [`smoke-fotos/`](smoke-fotos/) — capturas de tela por data usadas como
  evidência pelos registros acima (paths estáveis; não mover).
- [`assets/readme/`](assets/readme/) — capturas do app (1184×615, um por tema,
  recortadas nos limites visíveis da janela) exibidas no `README.md` da raiz;
  regenerar com um script de captura não destrutivo (instância viva, abas de
  amostra em `%TEMP%`, estado restaurado).
