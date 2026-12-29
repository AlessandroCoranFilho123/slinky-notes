# Reauditoria da Rodada 3 — SlinkyNotes (Fase 4, re-score)

Auditor: subagente auditor-testes (independente; leu e executou, não alterou código nem testes).
Data: 28/12/2026. Base auditada: HEAD 716786c (árvore limpa antes e depois; worktrees de mutação
criados e removidos). Produção alterada desde a rodada 1 (59695e5): SOMENTE SlinkyNotes.Avalonia/ThemeService.cs
(refatoração de injeção de AppServices PRÉ-AUTORIZADA na rodada 1, §9.1 item 1 — ver §4).
Tests/SlinkyNotes.IntegrationTests, SlinkyNotes.Core e SlinkyNotes (WinUI): diff vazio desde a rodada 1.

## 1. Suítes (evidência desta auditoria)

| Suíte | Comando | Resultado |
|---|---|---|
| Core | dotnet test Tests/SlinkyNotes.Tests.csproj -c Release | Aprovado 458/458 — 3 execuções seguidas verdes (13 s cada) |
| Avalonia headless | dotnet test Tests/SlinkyNotes.Avalonia.Tests/... -c Release | Aprovado 88/88 — 3 execuções seguidas verdes (32 s cada) |
| Integração WinRT | dotnet test Tests/SlinkyNotes.IntegrationTests -c Release | Aprovado 8/8 (638-681 ms) |
| Comando único | powershell -File scripts\run-tests.ps1 | 458 + 88 + 8, "Todas as suítes verdes." (executado nesta auditoria) |
| UITests @7ef332b (rota A) | dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64 (worktree detached em 7ef332b) | ANULADA (reproduzida): COMException 0x80040154 (REGDB_E_CLASSNOTREG) em Microsoft.UI.Xaml.Application.Start (UITestFixture.cs:46) MESMO com MICROSOFT_WINDOWSAPPSDK_AUTOINITIALIZE_BOOTSTRAP definido no csproj. Confirma a decisão de aposentadoria (decisoes.md). |

Cobertura (coverlet, suíte Tests, %TEMP%\opencode\slb-cov-r3): assembly SlinkyNotes.Core = 47,2% linhas /
48,7% branches (rodada 1: 44,7%/46,6%). SettingsStore 10% → 87,5% linhas (83,3% branches); AppPaths
31,4% → 54,3% (o ramo XDG só executa no job ubuntu do CI); NoteDocument 82,6%; RecentFilesStore 83,3%;
WriteBytesSafeAsync 28/36 linhas, 63% branches (caminho de sucesso do fallback ainda não exercitado).

## 2. Isolamento (regra 6) — verificação por medição

settings.json do usuário (%APPDATA%\SlinkyNotes\settings.json, conteúdo {"Theme": "DarkDefault"},
hash SHA256 AC5298E1...): hash + LastWriteTime IDÊNTICOS antes e depois das 3 execuções da suíte Avalonia
(antes 2026-12-29T01:29:20Z = 22:29:20 local; depois igual). A correção de 716786c funciona: o
initializer estático e as instâncias isoladas não reescrevem mais o arquivo (ThemeService.cs:181
Apply(..., persist: false)).

Ressalva transparente: o mutante R3-M5 (§6) reverteu persist:false e a suíte reescreveu o settings.json
(conteúdo byte-idêntico, hash igual; mtime 22:29:20 → 22:40:33) com 88/88 verdes — prova de que a
proteção atual é externa (medição desta auditoria), não travada por teste (lacuna 1 do §11). Conteúdo do
arquivo permanece intacto.

MessageDialogTests.cs:26,44-46 ainda toca o singleton real (leitura + Apply condicional no Dispose).
Como nenhum teste dela troca o tema, o Apply nunca dispara e não há escrita — mas se um teste futuro
trocar o tema ali, o Dispose reescreveria o settings.json do usuário via Apply(persist:true). Risco
residual baixo (lacuna 5 do §11).

## 3. Diff dos testes editados (revisado asserção por asserção) — nenhuma asserção enfraquecida

- 7ef332b MainWindowTests.cs (+6/-0): OpenPathAsync_OpensFile_AndSecondCallFocusesExistingTab agora
  clica na aba em branco ANTES do 2º Open e assera Assert.Same(filePage, window.ActivePage) (linha 301).
  Asserções existentes (OpenTabCount==2, 1 pill do path, título) intactas. O helper Open (linhas 67-73)
  chama window.OpenPathAsync de verdade — o teste exercita o caminho de produção (MainWindow.axaml.cs:639-642).
  Mata o mutante R3-M6 (remover SelectTab) — verificado §6.
- 7ef332b NoteDocumentTests.cs (+16/-0): apenas o novo SaveToPath_WhenTheFolderCannotBeWritten...
- 7ef332b RecentFilesStoreTests.cs (+24/-0): apenas o novo Add_MoreThanTenDistinctFiles...
- 2e1fbf1 ThemeServiceTests.cs (21 +/-): SOMENTE o fixture (construtor/Dispose): instância isolada em
  pasta temporária via ThemeService.SwapForTests em vez do singleton real + restauração no Dispose.
  As 8 testes e suas asserções foram relidas por inteiro e estão IDÊNTICAS às da rodada 1 (inclusive o
  loop AA>=4.5 em todos os temas e as cores/alphas literais dos pincéis de diálogo). O Dispose antigo
  (que restaurava o tema do usuário no singleton real) foi removido — não é asserção, é o vazamento da
  regra 6 que foi eliminado.
- 2e1fbf1 Tests/SlinkyNotes.UITests/** removido (5 arquivos, 609 linhas): aposentadoria da rota B,
  PRÉ-APROVADA pelo usuário (decisoes.md: "A com fallback p/ B"). Evidência independente desta auditoria:
  a suíte anula com REGDB_E_CLASSNOTREG mesmo com o define de bootstrap (7ef332b, §1). Nenhuma asserção
  foi "trocada por outra mais fraca" — os testes saíram inteiros do histórico (7ef332b/59695e5).
- 716786c SlinkyNotes.Avalonia/ThemeService.cs (produção): ver §4.

## 4. Produção alterada (716786c) — autorizada e verificada

ThemeService recebe AppServices por construtor; Instance continua new ThemeService(AppServices.Default)
(linha 24) — comportamento de produção preservado; Apply(theme, persist = true) mantém a persistência
nos cambios de tema em runtime (ThemeDialog.axaml.cs:46 e RefreshFromStorage chamam o default);
RefreshFromStorage usa o bundle injetado (mesmo objeto em produção). A única mudança de comportamento:
construir o serviço não reescreve mais o settings.json com o valor recém-lido (ThemeService.cs:179-181)
— era exatamente o vazamento da regra 6. Seam de teste SwapForTests é internal + InternalsVisibleTo
("SlinkyNotes.Avalonia.Tests", csproj:33-35) — escopo restrito ao assembly de teste. Autorização:
rodada 1 §9.1 item 1 ("injeção de AppServices no ThemeService (autorizada)") + contexto da rodada.

## 5. integridade.py check — veredito das violações/alertas

Saída: 6 violações, 3 alertas (exit 1). NENHUMA invalida a rodada:
- "produção alterada: ThemeService.cs" — refatoração PRÉ-AUTORIZADA (§4), verificada linha a linha.
- "removido: Tests/SlinkyNotes.UITests/*" (5 arquivos + csproj) — aposentadoria PRÉ-APROVADA
  (decisoes.md, citação do usuário), justificativa técnica reproduzida nesta auditoria (§1, linha 7ef332b),
  equivalentes de cobertura documentados e executando (IntegrationTests 8/8, espelho Avalonia 88/88,
  Tests/automation/*.ps1).
- Alertas (MainWindowTests, ThemeServiceTests, csproj UITests) — diffs revisados em §3: adições/isolamento,
  zero enfraquecimento.
A ferramenta compara com a baseline 00696ce mecanicamente e não conhece as autorizações documentadas;
o registro fica aqui para rastreabilidade.

## 6. Mutação independente (critério 3 — executada nesta auditoria)

Worktree git detached em %TEMP%\opencode\slb-r3-cov @716786c; um mutante por vez; revertido com
git checkout -- após cada rodada; worktree removido ao final (git worktree list = só o repo).

| # | Mutante (arquivo:linha) | Mutação | Resultado |
|---|---|---|---|
| R3-M1 | SlinkyNotes.Core/RecentFilesStore.cs:25 | MaxEntries 10 → 20 (re-checagem do sobrevivente MU4 da rodada 1) | MORTO — 1 falha / 6 (RecentFilesStoreTests.Add_MoreThanTenDistinctFiles_KeepsOnlyTheTenMostRecent) |
| R3-M2 | SlinkyNotes.Core/SettingsStore.cs:45 | default LightDefault → DarkDefault | MORTO — 3 falhas / 5 (MissingFile, UnknownName, CorruptJson) |
| R3-M3 | SlinkyNotes.Core/SettingsStore.cs:58-62 | SaveTheme sem atomicidade (escreve direto no alvo, sem tmp+move) | SOBREVIVEU — 5/5 verdes. SaveTheme_Twice_LeavesASingleFileWithoutTemp não detecta (escrita direta também deixa 1 arquivo e 0 tmp). |
| R3-M4 | SlinkyNotes.Core/AppPaths.cs:40 | raiz Windows "SlinkyNotes" → "SlinkyNotesX" | MORTO — 1 falha / 5 (CreateDefault_FollowsThePlatformConvention) |
| R3-M5 | SlinkyNotes.Avalonia/ThemeService.cs:181 | construtor volta a persistir ao carregar (persist: false → default true) | SOBREVIVEU — 88/88 verdes E o settings.json do usuário foi reescrito (conteúdo idêntico, mtime mudou — §2). O contrato "carregar não persiste" não tem teste algum. |
| R3-M6 | SlinkyNotes.Avalonia/MainWindow.axaml.cs:641 | remover SelectTab(existente) no 2º Open | MORTO — 1 falha / 1 (OpenPathAsync_OpensFile_AndSecondCallFocusesExistingTab) |
| R3-M7 | SlinkyNotes.Core/NoteDocument.cs:247 | remover o fallback de escrita direta em WriteBytesSafeAsync | MORTO — 1 falha / 11 (SaveToPath_WhenTheFolderCannotBeWritten_ReportsLastErrorInsteadOfThrowing — sem o fallback o método retorna true e o Assert.False falha) |

Amostra da rodada: 5/7 = 71%. Combinada: Fase 3 (6/7) + rodada 1 (5/6) + rodada 3 (5/7) = 16/20 = 80%.
Os 2 sobreviventes não são provados equivalentes (R3-M5 tem regressão demonstrada por medição; R3-M3
muda comportamento em crash mid-write). Nos módulos críticos (NoteDocument, stores de recovery/sessão/
recentes/single-instance, parse do SettingsStore, AppPaths) TODOS os mutantes testados morreram.

## 7. Tabela da rubrica

| # | Critério | Máx | Obtido | Evidência |
|---|---|---|---|---|
| 1 | Comportamentos críticos e altos | 25 | 22 | Todos os itens críticos do mapa de risco (estado.md) com caminho feliz+erro+limite: NoteDocument encoding/BOM/EOL open→save com bytes exatos (NoteDocumentTests.cs:34-75), binário (:77-88), 100 MB+1 esparso (:90-106), 0 bytes (:108-119), ausente (:121-128), save-as (:130-148), FALHA de escrita → LastError em vez de throw (:150-164, mata R3-M7), delete (:166-179), restore/reattach (:181-229); RecoveryStore/SessionStore/SingleInstanceCoordinator (rodada 1, mutantes mortos); RecentFilesStore cap do store travado com 12 arquivos distintos + lista ordenada exata (RecentFilesStoreTests.cs:65-87, mata R3-M1); SettingsStore round-trip/corrompido/desconhecido/faltante + JSON no disco (SettingsStoreTests.cs:33-77, mata R3-M2); AppPaths raiz por SO + derivação + idempotência + rejeição de branco (AppPathsTests.cs:14-75, mata R3-M4); foco da 2ª OpenPathAsync asserado (MainWindowTests.cs:286-305, mata R3-M6); restore no startup (MainWindowTests.cs:432-475, rodada 1). FALTAM (−3): caminho de SUCESSO do fallback de WriteBytesSafeAsync (tmp falha → direta succeed) não exercitado (cobertura 28/36 linhas, 63% branches — o teste novo cobre as DUAS falhas); atomicidade do SaveTheme não travada (R3-M3 vivo); contrato "construtor não persiste" não travado (R3-M5 vivo). |
| 2 | Força das asserções | 20 | 17 | Fortes nos novos: lista ordenada EXATA de 10 caminhos (RecentFilesStoreTests.cs:85-86), count exato, caminho %APPDATA% exato (AppPathsTests.cs:60-62), enum + conteúdo JSON verificado via JsonDocument (SettingsStoreTests.cs:64-65), arquivo único sem .tmp (:74-76), Assert.Same(filePage, ActivePage) (MainWindowTests.cs:301). Sem tautologia/async-sem-await/mock-do-proprio na suíte executável (o Assert.True(true) e os 2 testes errados estavam nos UITests aposentados). Restam (−3): esperado via lógica de produção ainda em ThemeServiceTests.cs:70-76 (compara pincel com ThemePalette.X(target); mitigado pelos RGB literais de ThemePaletteTests.cs:23-83, mas a cadeia é indireta); Contains na redação (NoteDocumentTests.cs:87,105 — quebradiço se a mensagem for reescrita); NotNull-only no teste novo de escrita (:163) e no ausente (:127) — o contrato é False+LastError, mas a mensagem não é pinada. |
| 3 | Mutação | 20 | 17 | §6: 7 mutantes nesta rodada, 5 mortos; MU4 (sobrevivente da rodada 1) MORTO; combinado 16/20 = 80%. Não pontua tudo: R3-M3 e R3-M5 sobrevivem e NÃO são provados equivalentes — R3-M5 com regressão demonstrada (settings.json reescrito com 88/88 verdes). Módulos críticos: 100% dos mutantes mortos. |
| 4 | Níveis de teste | 10 | 8 | Unitário (458), integração WinRT real em pasta isolada (8), UI headless Avalonia (88, sequencial efetivo via AssemblyInfo.cs:7), comando único verificado (run-tests.ps1, §1), e2e PS1 manual (Tests/automation). UITests aposentadas formalmente com decisão documentada + REGDB reproduzido nesta auditoria MESMO com o define de bootstrap (§1) — a deduction "produto publicado sem verificação automática" da rodada 1 deixa de ser estrutural e vira decisão registrada com equivalentes (IntegrationTests = WinRT de verdade; espelho Avalonia; E2E manual). Impressão N/A (hardware/CUPS, justificado em estado.md:66-67). Restam (−2): nenhum E2E automatizado no CI (UIA no app instalado é interativo por natureza — registrado); até a release Avalonia o produto publicado (WinUI) é coberto só por espelho + integração + manual. |
| 5 | Entradas difíceis | 10 | 9 | Adicionadas nesta rodada: settings.json corrompido/desconhecido/faltante (SettingsStoreTests.cs:33-55), pasta-que-é-arquivo no save → LastError (NoteDocumentTests.cs:150-164). Já existentes: binário/limite 100 MB/0 bytes/ausente, JSON corrompido em 3 stores, concorrência determinística, filtro PID, unicode/CJK (FuzzTests semente fixa), caminhos vazio/branco. Falta (−1): falha de I/O no caminho de SUCESSO do fallback (temp falha → direta funciona) — inalcançável sem ACL/abstração (ver lacuna 2). |
| 6 | Determinismo | 5 | 5 | Core 458 ×3 verdes, Avalonia 88 ×3 verdes, Integration 8/8, run-tests.ps1 verde — tudo nesta auditoria (§1). Sequencial forçado (AssemblyInfo.cs:7). Polling com deadline em vez de sleep fixo nas suítes executáveis (AvaloniaUiTest.cs:96-124; SingleInstanceCoordinatorTests.cs:67 é sleep dentro de poll). settings.json estável hash+mtime entre execuções (§2). Ordem aleatória: xUnit não randomiza (N/A à ferramenta). |
| 7 | Manutenção | 5 | 4 | Melhorou: nome/asserção divergentes corrigidos (MainWindowTests.cs:287 agora assera o foco); fixture do ThemeServiceTests documentado e com restauração (§3). Restam (−1): helpers Pump/Press/Click duplicados (ThemeServiceTests.cs:298-304 e MessageDialogTests.cs:63-76 reimplementam AvaloniaUiTest.cs:90,126-134; ThemeServiceTests não herda AvaloniaUiTest); ITestOutputHelper injetado e nunca usado (RecentFilesStoreTests.cs:20-24); PT-BR/EN mistos; InternalsVisibleTo("SlinkyNotes.UITests") órfão no SlinkyNotes/SlinkyNotes.csproj:32 após a aposentadoria. |
| 8 | Execução automática | 5 | 4 | scripts/run-tests.ps1 roda as 3 suítes automatizáveis em um comando — VERIFICADO nesta auditoria (458+88+8, "Todas as suítes verdes", §1); sai com código != 0 na primeira falha (linhas 24-27). CI roda em cada push/PR (tests.yml:3-7). Restam (−1): o CI NÃO usa o script (tests.yml:28-41 e 69-73 seguem com passos dotnet test separados; o job ubuntu roda só 2 das 3 suítes) — drift possível entre o que o script roda e o que o CI roda; sem alvo de solução para testes. |

Soma bruta: 22+17+17+8+9+5+4+4 = 86/100 → 8,6 (piso, uma casa decimal).

## 8. Travas

| Trava | Aplicada? | Avaliação |
|---|---|---|
| Teste afrouxado / skip novo / produção alterada SEM autorização → 0 | NÃO | Produção alterada (ThemeService.cs) com autorização documentada (rodada 1 §9.1 + contexto da rodada; verificação §4). Testes removidos (UITests) com aprovação prévia do usuário registrada em decisoes.md + justificativa técnica reproduzida nesta auditoria (§1). Edições em testes existentes: só adição/isolamento (§3) — nenhuma asserção trocada por outra mais fraca. |
| Suíte não executada → sem nota | NÃO (superfície WinUI aposentada) | As 3 suítes existentes executaram (§1). A superfície WinUI não tem mais suíte: aposentadoria formal, decisão do usuário, REGDB reproduzido mesmo com a tentativa de rota A (§1, 7ef332b). Decisão herdada da Fase 3 mantida: a nota cobre Core+Avalonia+Integration. |
| Teste falhando → teto 5 | NÃO | 458+88+8 (+2 execuções de re-checagem) verdes; nenhuma falha observada em 8 execuções de suíte nesta auditoria. |
| Comportamento crítico sem teste → teto 6 | NÃO | Todos os itens críticos do mapa de risco têm teste direto com feliz+erro+limite (§7 critério 1). Os 3 itens restantes (fallback de sucesso, atomicidade settings, pin do persist-on-load) são desvios de caminhos secundários/contratos de isolamento, não comportamentos críticos sem teste. |
| Mutação nem por ferramenta nem manual → teto 7 | NÃO | Mutação manual executada nesta auditoria (7 mutantes, §6) + rodada 1 (6) + Fase 3 (7). |
| Teste instável → teto 6 | NÃO | 3 execuções verdes por suíte; 0 flakes; settings.json estável por medição. |

## 9. Testes que passariam com a implementação errada (restantes)

1. R3-M5: construtor do ThemeService voltando a persistir ao carregar — 88/88 verdes E settings.json do
   usuário reescrito (medição §2). Correção: teste que constrói ThemeService com AppServices isolado em
   pasta vazia e assera que settings.json NÃO é criado (mata o mutante e trava a regra 6).
2. R3-M3: SaveTheme do SettingsStore sem tmp+move atômico — 5/5 verdes. Correção: asserção do ciclo de
   vida do .tmp exige seam de falha (difícil sem abstração); ou aceitar como risco residual de
   best-effort (settings são reescrevidos a cada cambio de tema).
3. WriteBytesSafeAsync fallback de SUCESSO (temp falha → direta funciona): removê-lo morre (R3-M7), mas
   exercitá-lo como caminho bom exige uma pasta onde criar tmp falhe e escrita direta funcione —
   inalcançável em NTFS sem ACL/abstração (refatoração exige autorização, regra 2).
4. Mensagens de LastError não pinadas (Contains solto em :87/:105; NotNull-only em :127/:163): reescrever
   a redação quebraria 2 testes sem motivo, ou um bug de mensagem passaria. Baixo.
5. MessageDialogTests toca o singleton real (MessageDialogTests.cs:26,44-46): inofensivo hoje (nenhum
   teste dela troca o tema), mas frágil a adições futuras — o Apply condicional do Dispose escreveria o
   settings.json do usuário. Baixo.

## 10. Nota oficial

Nota bruta pela rubrica: 86/100 → 8,6 (piso para baixo, uma casa).
Travas aplicadas: nenhuma teto (§8).

**NOTA OFICIAL DA REAUDITORIA (RODADA 3): 8,6** (rodada 1: 8; Fase 3: 5).

Salto vem de: MU4 morto (cap do store travado com lista exata); SettingsStore/AppPaths/foco da 2ª open
agora testados e provados por mutação; isolamento da regra 6 VERIFICADO POR MEDIÇÃO (hash+mtime do
settings.json estáveis em 3 execuções) em vez de registrado como violação; comando único verificado;
aposentadoria das UITests formalizada com a justificativa técnica reproduzida (REGDB mesmo com o define
de bootstrap em 7ef332b). O teto permanece longe do 10 pelos 2 sobreviventes de mutação não equivalentes
e pelo fallback de I/O sem teste de sucesso.

## 11. O que falta para subir (ordem de severidade)

1. MÉDIA — Travar o contrato "carregar não persiste" (R3-M5 vivo, regressão demonstrada por medição):
   teste novo em ThemeServiceTests — instância isolada em pasta vazia, asserar que settings.json não é
   criado após a construção (e que Apply explícito cria). Mata R3-M5.
2. MÉDIA-BAIXA — Fallback de sucesso do WriteBytesSafeAsync (tem falha de I/O sem teste de sucesso;
   cobertura 63% branches): exige seam injetável de escrita ou cenário ACL — refatoração de testabilidade
   (regra 2, precisa de autorização do usuário). Alternativa sem refatoração: aceitar e documentar.
3. BAIXA — Atomicidade do SettingsStore.SaveTheme (R3-M3 vivo): mesmo dilema de seam; ou aceitar como
   best-effort registrado.
4. BAIXA — Ligar o scripts/run-tests.ps1 ao CI (tests.yml:28-41,69-73) para que o comando único e o CI
   rodem o mesmo conjunto (hoje o job ubuntu roda 2 das 3 suítes e ninguém executa o script no CI).
5. BAIXA — MessageDialogTests: usar o mesmo SwapForTests de isolação (hoje depende de sorte de ordem
   para não escrever o settings.json do usuário se um teste futuro trocar o tema).
6. BAIXA (cheiros) — dedup dos helpers Pump/Press/Click (herdar AvaloniaUiTest ou extrair); remover
   ITestOutputHelper não usado (RecentFilesStoreTests.cs:20-24); remover InternalsVisibleTo
   ("SlinkyNotes.UITests") órfão (SlinkyNotes/SlinkyNotes.csproj:32); pinar redação das mensagens de
   LastError ou trocar Contains por asserção estável.

Critério de parada da skill: nota subiu (8 → 8,6), mas < 10; o que resta (itens 1-3) depende de
decisão/autorização do usuário (seam de escrita; aceitar riscos best-effort) — rodada 4 só vale
se o usuário autorizar o item 2/3 ou aceitar registrá-los como risco.

## 12. Reprodução

    dotnet test Tests/SlinkyNotes.Tests.csproj -c Release                                       # 458/458 x3
    dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release   # 88/88 x3
    dotnet test Tests/SlinkyNotes.IntegrationTests -c Release                                   # 8/8
    powershell -File scripts\run-tests.ps1                                                       # 458+88+8 verdes
    python <skill>/scripts/integridade.py check                                                  # 6 violações/3 alertas adjudicados (§5)
    # isolamento (regra 6):
    $f = "$env:APPDATA\SlinkyNotes\settings.json"; (Get-FileHash $f).Hash; (Get-Item $f).LastWriteTimeUtc
    # reprodução da rota A falha (worktree em 7ef332b):
    git worktree add --detach %TEMP%\opencode\slb-r3-mut 7ef332b
    dotnet test %TEMP%\opencode\slb-r3-mut\Tests\SlinkyNotes.UITests -c Release -p:Platform=x64   # 0x80040154
    # mutação (exemplo R3-M5, worktree em HEAD):
    git worktree add --detach %TEMP%\opencode\slb-r3-cov HEAD
    # editar SlinkyNotes.Avalonia\ThemeService.cs:181 (remover ", persist: false")
    dotnet test %TEMP%\opencode\slb-r3-cov\Tests\SlinkyNotes.Avalonia.Tests\... -c Release        # 88/88 verdes (sobrevive) + settings.json reescrito
    git -C %TEMP%\opencode\slb-r3-cov checkout -- .
    git worktree remove %TEMP%\opencode\slb-r3-cov --force
    # cobertura:
    dotnet test Tests/SlinkyNotes.Tests.csproj -c Release --collect:"XPlat Code Coverage" --results-directory %TEMP%\opencode\slb-cov-r3
