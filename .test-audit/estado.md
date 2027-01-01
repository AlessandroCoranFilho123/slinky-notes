# Estado da auditoria de testes (skill auditoria-testes)

Modo: ciclo completo. Baseline criada em 28/12 (git 00696ce, árvore limpa).

## Rodada 6 (01/01/2027, HEAD f48e944) — reauditoria após remoção do WinUI

- **Nota oficial: 9,8** (autoavaliação; subagente `auditor-testes` indisponível)
  — bruta 98/100 (25+20+20+9+10+5+4+5), sem travas. Relatório:
  `.test-audit/relatorio-rodada6.md`.
- **Gatilho**: remoção do legado WinUI (elimina o resíduo de superfície WinUI do
  critério 4), novos testes Avalonia (90), correções de produção testadas
  (cancel do diálogo + marshal de UI thread), smoke Linux real e instalador.
- **Mutação (worktree)**: R6-M1 (cancel volta a descartar) e R6-M2 (sem marshal)
  → ambos **MORTOS** um a um. Ciclo segue sem sobreviventes não-equivalentes.
- **Suítes**: Core 468/468, Avalonia 90/90 (Integration/UITests removidas do
  repo). `run-tests.ps1` agora com 2 suítes em qualquer plataforma.
- **integridade.py**: 106 violações/25 alertas, todos adjudicados (drift de
  baseline Windows→Linux para caches `.nuget`; remoções autorizadas do WinUI;
  seam FileIo autorizado; edições de teste fortalecedoras). Baseline NÃO recriada
  (regra 7).
- **RESÍDUOS FINAIS**: critério 4 (−1) E2E automatizado no CI (UIA/X11
  interativo; smoke Linux de 01/01 foi manual) e critério 7 (−1) cheiros
  cosméticos. Impressão CUPS/Windows E2E = N/A (hardware).
- **RECOMENDAÇÃO**: ciclo encerrado; residual é estrutural/decisão do usuário.

## Leitura (Fase 1)

### Lidos por inteiro
- SlinkyNotes.Core: NoteDocument, TextFileCodec, RecoveryStore, SessionStore,
  SettingsStore, SingleInstanceCoordinator, LaunchArgs, TextSearch,
  ContrastCalculator, PrintPagination, ExternalOpenQueuePolicy, SessionStateCodec,
  SessionRestorePolicy, RecentFileListPolicy, ThemeSync, RecoverySnapshot,
  RecoveryLifecycle, RecoveryReattachPolicy, EditorTapRouting, AppPaths,
  AppServices, AppTheme, ThemePalette, RecentFilesStore (parcial no início da
  sessão, relido? NÃO — ler completo na próxima etapa se necessário)
- Tests/SlinkyNotes.Avalonia.Tests: AvaloniaUiTest, TestAppBuilder,
  MessageDialogTests, PrintSettingsDialogTests, ThemeServiceTests, MainWindowTests
- SlinkyNotes.Avalonia: ThemeService, SystemAccent, App.axaml(.cs),
  DialogCoordinator, Dialogs/* (DialogCard, DialogHost, MessageDialog,
  PrintSettingsDialog, ThemeDialog), MainWindow.axaml(.cs), NotePage.axaml.cs
  (parcial: regiões de diálogo/salvar/excluir)
- Tests/SlinkyNotes.IntegrationTests/ConcurrencyTests
- Tests/SlinkyNotes.UITests: UITestFixture, TestApp

### Lidos por inteiro (continuação)
- Tests/SlinkyNotes.Tests: os 12 arquivos
- Tests/SlinkyNotes.Avalonia.Tests: NotePageTests, NotePageFindTests, SmokeTests
- Tests/SlinkyNotes.UITests: NoteTests, NotePageTests, UITestFixture, TestApp
- SlinkyNotes.Core: RecentFilesStore (completo)
- SlinkyNotes.Avalonia: Views/NotePage.axaml.cs, Printing/PrintService.cs,
  Printing/WindowsPrintJob.cs, Program.cs
- SlinkyNotes (WinUI): App.xaml.cs, MainWindow.xaml.cs (completo, 1417 linhas),
  Models/Note.cs, Views/NotePage.xaml.cs, RecoveryService, SessionService,
  RecentFilesService, Services/DialogCoordinator, Services/ExternalOpenQueue,
  ThemeService, ThemeWindow.xaml.cs, StateFolders, WindowIconService,
  Diagnostics/EditorDiag
- .github/workflows/tests.yml (gates de teste em push/PR)

### Não lidos (justificativa)
- release.yml, codeql.yml, dependabot.yml, scripts/*: packaging/segurança, não
  comportamento testável; tests.yml já lido (critério 8).
- XAML/AXAML de layout e AppPackages/**: gerados/layout puro.

## Mapa de risco (Fase 2) — resumo para o auditor

CRÍTICO (perda/corrupção de dados):
1. NoteDocument/Note open+save+encoding/BOM/EOL; WriteBytesSafeAsync (temp+rename
   + fallback); limite 100 MB; rejeição binária. Testes: PersistenceTests,
   TextFileCodecTests, FuzzTests (codec); Avalonia NotePageTests.SaveAsync (via
   page). LACUNA: NoteDocument save preservando 1252/BOM/EOL originais; limite
   100 MB; binário no caminho Avalonia; fallback de escrita.
2. Recovery (Core RecoveryStore): gravação atômica, invalidação por geração
   (R1/R2), cleanup de .tmp velhos, filtro de processo vivo, leftover ordenado.
   LACUNA ALTA: RecoveryStore não tem teste no Core (IntegrationTests cobre o
   RecoveryService WinUI, código separado).
3. Session (Core SessionStore): consome sessão de processo morto, cleanup tmp,
   dedupe. LACUNA ALTA: sem teste no Core (IntegrationTests cobre SessionService
   WinUI).
4. RecentFilesStore (Core): add bump/cap 10, remove, resolve existente.
   LACUNA MÉDIA-ALTA: política pura testada; store não.
5. SingleInstanceCoordinator (Core): lock exclusivo, pipe, fila Pending/, drain
   ordenado e resistente a JSON corrompido. LACUNA MÉDIA-ALTA: sem teste.
6. ThemeService (Avalonia) grava settings.json do USUÁRIO durante testes
   (singleton AppServices.Default) — violação da regra 6 (teste toca arquivo do
   usuário); restaura o tema no Dispose, mas crash deixaria tema errado.
   ACHADO de teste; correção exige refatoração de testabilidade (autorização).
7. Impressão: PrintPagination testado; WindowsPrintJob/UnixPrintJob/PrintService
   sem teste — dependem de impressora/CUPS (N/A com motivo).
8. WinUI (produto publicado): Note/NotePage/MainWindow têm UITests próprios, mas
   a suíte ANULA neste ambiente (REGDB_E_CLASSNOTREG no testhost) — registrado;
   automação PS1 existe mas é manual/interativa.
9. Diálogos Avalonia: cobertos (MessageDialog/PrintSettings/ThemeDialog/
   DialogHost); smoke click e swallow de teclas — verificar cobertura.
10. AppPaths: resolução XDG vs %APPDATA% sem teste (médio-baixa).
11. EditorDiag: diagnóstico opt-in, sem comportamento de produto (N/A).

MÉDIO: NoteDocument.DeleteAsync + RequestClose; NotePage save-as cancelado;
FindBar replace-all ordem; Zoom clamps (coberto); ExternalOpenQueue (WinUI,
LocalSettings — N/A headless); ThemeSync (coberto).

BAIXO: WindowIconService, StateFolders (provider testável via IntegrationTests já
usado), EditorTapRouting (coberto), LaunchArgs (coberto).

Ferramentas: sem Stryker/coverlet no repo (mutação manual em cópia temporária na
Fase 4; cobertura por recomendação, não pontua).

## Rodada 4 (28/12, HEAD 15c7d67) — reauditoria oficial

- **Nota oficial: 9,0** (Fase 3: 5; rodada 1: 8; rodada 3: 8,6) — bruta 90/100 (24+17+18+8+9+5+4+5), nenhuma trava. Relatório: `.test-audit/relatorio-rodada4.md`.
- **Seam verificado**: produção idêntica (SystemFileIo em todos os construtores públicos; grep sem uso do seam em produção; diffs de teste +84/-0 e +62/-0 puramente aditivos).
- **Mutação independente (worktree)**: 6/7 mortos um a um; TODOS os sobreviventes históricos mortos (M4, MU4, R3-M3, R3-M5 re-checado, fallback de sucesso). Sobrevivente novo: **R4-M7** (overwrite-save não-atômico: alvo existente → escrita direta; 552 verdes) — lacuna de teste, correção só-teste (teste de seam salvando 2× no mesmo caminho + teste direto de SystemFileIo.Move).
- **Cobertura** (Core apenas): 85,8% linhas/78,6% branches; WriteBytesSafeAsync 15/18 (fallback de sucesso coberto; falta guarda 235 + catch 254/257); SettingsStore 95,3%; SystemFileIo 100%.
- **CI**: tests.yml:27/57 rodam o mesmo run-tests.ps1 verificado localmente (critério 8 = 5).
- **Parada recomendada**: rodada 5 curta (itens 1-3 do §8 do relatório, só-teste, ~9,8) e depois parar — residual (critério 4, −2) depende de decisão do usuário.
## Rodada 5 (28/12, commit 66ec6e3) — só-de-teste (recomendação do auditor)

- **Escopo**: itens 1-3 do relatório da rodada 4, sem autorização extra
  (nenhuma mudança de produção).
- **R4-M7 morto**: `SaveToPath_TwiceToTheSamePath_UsesTempAndRenameBothTimes`
  trava a atomicidade em overwrite-save (2ª gravação no mesmo alvo também vai
  por tmp→rename). Mutante "alvo existente → escrita direta" → vermelho.
- **SystemFileIo direto** (novo `Tests/FileIoTests.cs`): Move sobrescreve alvo
  existente (mata `overwrite:false` → vermelho), bytes exatos, encoding
  fornecido é respeitado (bytes 1252). Registro do provedor de codepage no
  construtor do teste (independente de ordem — a 1ª execução falhou por isso,
  defeito do teste novo, não da produção; asserção inalterada).
- **Guarda de caminho inválido**: `SaveToPath_WithARootPath_ReportsErrorWithoutThrowing`
  (raiz portável: "C:\"/""). Contrato False+LastError com prefixo estável.
- **Fraquezas herdadas corrigidas**: ThemeServiceTests compara com RGB
  **literais** da paleta (não deriva mais do `ThemePalette` — os dois alvos
  possíveis, DarkDracula/LightYellowish, ficam fora do lift de foreground);
  NoteDocumentTests pinam as mensagens exatas da produção onde estáveis
  ("...conteúdo binário).", "Arquivo acima do limite suportado (100 MB).") e o
  prefixo estável ("Não foi possível abrir/salvar o arquivo: ") onde o texto da
  exceção varia por SO. Nenhuma asserção enfraquecida (só fortalecimento).
- **Suítes**: Core 468/468, Avalonia 89/89, Integration 8/8 (run-tests.ps1
  verde). **integridade.py check**: mesma lista da rodada 4 (8/7, todas
  adjudicadas).
- **Reauditoria oficial de FECHAMENTO (concluída)**: nota **9,7** — bruta
  97/100 (25+20+20+8+10+5+4+5), piso, sem travas. Relatório:
  .test-audit/relatorio-rodada5.md. Suítes 468/89/8 ×3 verdes; settings.json
  hash+mtime idênticos por medição; mutação independente 4 mutantes em worktree
  (R5-M1 overwrite direto MORTO; R5-M2 overwrite:false MORTO; R5-M3 mensagem
  pinada MORTO; R5-M4 remoção da guarda de caminho SOBREVEVEU = EQUIVALENTE por
  evidência — GetFullPath normaliza, contrato externo indistinguível);
  integridade.py: mesma lista adjudicada (8/7), rodada 5 não adicionou linhas.
  Amostra combinada do ciclo: 31 mutantes, zero sobreviventes não-equivalentes.
- **RESÍDUOS FINAIS ACEITOS (decisão de produto, não de teste)**: critério 4 (−2):
  E2E automatizado no CI (UIA é interativo por natureza) e superfície WinUI
  coberta por equivalentes até a release Avalonia (decisoes.md). Critério 7 (−1):
  cheiros cosméticos (Pump/Press/Click, RecordingFileIo ×2, PT-BR/EN mistos).
  Impressão N/A (hardware/CUPS).
- **RECOMENDAÇÃO FINAL: PARAR O CICLO.** Residual de 0,3 é 100% estrutural/decisão
  do usuário; não há mutante sobrevivente não-equivalente nem fraqueza de
  asserção não cosmética.

## Rodada 4 (28/12, commit 25ea013) — seam de escrita (autorizada)

- **Autorização do usuário**: "Rodada 4 com seam" (extração de seam de escrita
  em WriteBytesSafeAsync/SaveTheme + testes de fallback de sucesso e
  atomicidade; reauditar e fechar em ~9+).
- **Produção (seam interno, forma pública intacta)**: novo
  `SlinkyNotes.Core/FileIo.cs` com `IFileIo` (WriteAllBytesAsync/WriteAllText/
  Move) + `SystemFileIo`. `NoteDocument` ganha campo `io` e construtores
  internos com seam (`WriteBytesSafeAsync` virou instância); `SettingsStore`
  ganha construtor interno com seam (`SaveTheme` grava via `io`). Produção
  sempre usa `SystemFileIo` — comportamento idêntico.
- **Testes novos (5)**: NoteDocumentTests — forma tmp→rename no caminho
  feliz; fallback de sucesso quando o temporário não pode ser criado (conteúdo
  correto + ordem de chamadas); rename falhando → escrita direta + limpeza do
  tmp. SettingsStoreTests — forma tmp→rename; rename falhando mantém o
  arquivo anterior intacto e não deixa tmp (mata o mutante "gravar direto").
- **Mutação verificada (worktree, 3/3 mortos)**: MA fallback removido
  (rethrow) → 2 vermelhos; MB SettingsStore direto → 2 vermelhos; MC
  NoteDocument direto → 1 vermelho. Todos os sobreviventes das rodadas
  anteriores (MU4, R3-M3, R3-M5, fallback de sucesso) agora estão mortos.
- **Suítes**: Core 463/463, Avalonia 89/89, Integration 8/8 (run-tests.ps1
  verde). **integridade.py check**: 8 violações/7 alertas, todas as linhas
  conferidas com as autorizações deste ciclo (seams rodada 4; ThemeService
  rodada 2; UITests aposentadoria; comando único de CI; FileIo.cs novo fora
  dos testes = o seam).
- **Reauditoria oficial (subagente, concluída)**: nota **9,0** — .test-audit/relatorio-rodada4.md. 7 mutantes independentes (6 mortos: fallback removido, SettingsStore direto, NoteDocument direto, limpeza do tmp, SystemFileIo overwrite:false, R3-M5 re-checado; 1 sobrevivente não-equivalente R4-M7 = atomicidade de overwrite-save, severidade média-baixa). Suítes ×3 verdes; settings.json estável hash+mtime (medição). Travas: nenhuma. Recomendação: rodada 5 curta só-teste (overwrite-save + caminho inválido + asserções herdadas → ~9,8), depois parar (residual crítico = decisão do usuário: E2E CI / surface WinUI).

## Rodada 3 (28/12, HEAD 716786c) — reauditoria oficial

- **Nota oficial: 8,6** (rodada 1: 8; Fase 3: 5) — relatório `.test-audit/relatorio-rodada3.md`.
  Bruta 86/100 (22+17+17+8+9+5+4+4), nenhuma trava aplicada.
- **Suítes**: Core 458/458 x3; Avalonia 88/88 x3; Integration 8/8; run-tests.ps1 verde (comando único
  verificado). **Regra 6 verificada por medição**: settings.json do usuário com hash+mtime IDÊNTICOS
  antes/depois das 3 execuções Avalonia (correção 716786c funciona).
- **Rota A reproduzida como falha**: worktree em 7ef332b com MICROSOFT_WINDOWSAPPSDK_AUTOINITIALIZE_BOOTSTRAP
  anula com REGDB_E_CLASSNOTREG (UITestFixture.cs:46) — aposentadoria das UITests (rota B) confirmada.
- **Mutação independente**: 7 mutantes, 5 mortos (MU4 do round-1 MORTO; SettingsStore default, AppPaths
  raiz, foco da 2ª open, fallback removido — todos mortos). 2 sobreviventes não equivalentes: R3-M3
  (atomicidade SaveTheme) e R3-M5 (construtor persistindo ao carregar — 88/88 verdes E settings.json
  reescrito com conteúdo idêntico). Combinado 16/20 = 80%.
- **integridade.py check**: 6 violações/3 alertas, TODAS adjudicadas como autorizadas e documentadas
  (ThemeService.cs pré-autorizado na rodada 1; UITests aposentadoria com aprovação do usuário em
  decisoes.md). Nenhuma asserção enfraquecida nos diffs (MainWindowTests +6 adições; ThemeServiceTests
  só fixture; asserções idênticas relidas por inteiro).
- **Cobertura** (suíte Tests): Core 47,2% linhas/48,7% branches; SettingsStore 87,5%, AppPaths 54,3%,
  WriteBytesSafeAsync 63% branches (fallback de sucesso sem teste).
- **Lacunas para rodada 4+** (todas exigem decisão/autorização do usuário ou são cheiros): (1) travar
  "carregar não persiste" com teste (mata R3-M5); (2) seam de escrita para o fallback de sucesso do
  WriteBytesSafeAsync (refatoração — regra 2); (3) atomicidade SettingsStore (idem seam); (4) ligar
  run-tests.ps1 ao CI; (5) isolar MessageDialogTests igual ao ThemeServiceTests; (6) cheiros menores
  (helpers duplicados, ITestOutputHelper órfão, InternalsVisibleTo UITests órfão).
## Rodada 3 (28/12, commits 3413131 auditor + a7bc4ba follow-ups)

- **Nota oficial: 8,6/10** (bruta 86/100, sem travas) — `.test-audit/relatorio-rodada3.md`.
- **Follow-ups executados (a7bc4ba)**: teste "carregar não persiste"
  (mata R3-M5, verificado em worktree); MessageDialogTests isolado (swap da
  singleton); `scripts/run-tests.ps1` como comando único de CI (windows: 3
  suítes; ubuntu: -SkipIntegration); órfãos removidos (ITestOutputHelper,
  InternalsVisibleTo da UITests aposentada). Core 458/458, Avalonia 89/89,
  Integration 8/8 num comando só.
- **Resíduos aceitos/pendentes de decisão**: fallback de sucesso do
  WriteBytesSafeAsync e atomicidade do SettingsStore.SaveTheme (mutantes vivos
  R3-M3/M5-antigos) exigiam seam de escrita em produção (regra 2: autorização);
  cheiro residual Pump/Press/Click duplicados entre classes de teste.
  **Decisão do usuário**: rodada 4 com seam → executada na seção Rodada 4
  (commit 25ea013). Cheiro Pump/Press/Click permanece aceito (cosmético).

## Rodada 2 (28/12, commits 7ef332b + aposentamento UITests)

- **Tests adicionados**: SettingsStoreTests (5), AppPathsTests (5),
  RecentFilesStoreTests cap >10 (mata o mutante MU4 MaxEntries 10→20, verificado
  em worktree), NoteDocumentTests falha de escrita (LastError em vez de throw),
  MainWindowTests foco da aba reaberta. Core 458/458, Avalonia 88/88.
- **UITests aposentadas (rota B, pré-aprovada)**: `.test-audit/decisoes.md`.
  Rota A tentada (P/Invoke do bootstrap nativo) e falhou: ModuleInitializer do
  assembly do app roda no primeiro toque a tipo do app e falha com REGDB antes
  do registro ter efeito; sem documentação pública da assinatura. Projeto
  removido (slnx + AGENTS.md atualizados); histórico em 7ef332b/59695e5.
- **Reauditoria da rodada 1** (subagente): nota 8/10 — `.test-audit/relatorio-rodada1.md`.

## Rodada 1 (28/12, commit 5e1b156)

- **Nota Fase 3 (oficial, subagente)**: 5/10 (bruta 6,7; trava "teste falhando"
  teto 5) — relatório `.test-audit/relatorio-fase3.md` (commit 3d14b8d).
- **Tests adicionados** (todos vermelhos sob mutante correspondente):
  NoteDocumentTests (10), RecoveryStoreTests (6), SessionStoreTests (5),
  RecentFilesStoreTests (5), SingleInstanceCoordinatorTests (4),
  MainWindowTests.Startup_RecoverySnapshot (1), ThemeServiceTests restaurados
  (3: AA contrast, dialog brushes exatos, fill diff).
- **Mutação manual (worktree temporário, removido)**: 6 mutantes → 6 MORTOS
  (limite 100 MB→1 GB; recovery sem marca de geração; recent-files sem cap;
  save ignora metadados; session apaga tmp fresco; notify sem fallback).
- **Suítes**: Core 446/446; Avalonia 88/88 (sequencial agora — AssemblyInfo.cs,
  estado compartilhado por processo); Integration 8/8; UITests anula (REGDB).
- **integridade.py check**: 0 violações, 2 alertas (edições em MainWindowTests e
  ThemeServiceTests revisadas: teste de restore adicionado + teardown que
  descarta a aba suja antes de fechar (vazamento da guarda estática do
  DialogCoordinator); restauração dos testes P1 de 1d3f3d7).
- **Pendente (rodada 2, com aprovação do usuário)**: consertar os 2 testes
  quebrados de Tests/SlinkyNotes.UITests/NoteTests.cs + ordem do clipboard em
  Copy_DoesNothingWhenNothingSelected (antes/depois apresentado); host UITests +
  CI; injeção de AppServices no ThemeService (autorizada).

## Resultados de suíte (antes de mudar qualquer coisa)
- `dotnet test Tests/SlinkyNotes.Tests.csproj -c Release`: 416/416 (28/12)
- `dotnet test Tests/SlinkyNotes.Avalonia.Tests/... -c Release`: 84/84 (28/12)
- `dotnet test Tests/SlinkyNotes.IntegrationTests -c Release`: 8/8 (28/12)
- `dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64`:
  ANULADA — COMException 0x80040154 (REGDB_E_CLASSNOTREG) em
  WinRT.ActivationFactory.ManifestFreeGet ao ativar Microsoft.UI.Xaml.Application
  no testhost. Limitação de ambiente/ferramenta (host de teste não empacotado
  sem bootstrap do WindowsAppSDK); registrado, não corrigido (regra 2).
- Automação PS1 (Tests/automation): não roda nesta máquina sem app WinUI
  instalado + UIA; registrada como e2e manual/CI.