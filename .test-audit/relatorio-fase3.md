# Relatório da Fase 3 — Auditoria oficial de testes SlinkyNotes

Auditor: subagente auditor-testes (independente; execução oficial com mutação manual — substitui o relatório anterior de ac278a5, nota 5.2, cujas diferenças estão na seção 9).
Data: 28/12/2026. Baseline: git 00696ce, árvore limpa (apenas .test-audit/ untracked). Durante a auditoria o HEAD avançou para ac278a5 (somente o arquivo do relatório anterior — nenhum código/teste alterado; git diff --stat 00696ce..ac278a5 = 1 arquivo de doc).
Nenhum arquivo de produção ou teste foi alterado nesta auditoria. O processo SlinkyNotes PID 2508 (app Avalonia de bin/Release, travando o build da suíte Avalonia com MSB3027) foi encerrado COM AUTORIZAÇÃO do usuário (pergunta registrada na sessão).
Worktree temporário de mutação (%TEMP%\opencode\slb-mut) criado em 00696ce e removido ao final; git worktree list final mostra só o repo principal.

## 1. Execução das suítes (evidência)

| Suíte | Comando | Resultado |
|---|---|---|
| Core (Tests/SlinkyNotes.Tests) | dotnet test Tests/SlinkyNotes.Tests.csproj -c Release | Aprovado 416/416 — 3 execuções seguidas verdes (86/85/87 ms) |
| Avalonia headless | dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release | Aprovado 84/84 — 3 execuções seguidas verdes (31/32/32 s) |
| Integração WinRT | dotnet test Tests/SlinkyNotes.IntegrationTests -c Release | Aprovado 8/8 — 3 execuções seguidas verdes (640/647/667 ms) |
| UITests WinUI | dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64 | ANULADA: COMException 0x80040154 (REGDB_E_CLASSNOTREG) em WinRT.ActivationFactory.ManifestFreeGet ao ativar Microsoft.UI.Xaml.Application.Start (UITestFixture.cs:43). Reproduzido nesta auditoria; zero testes executados. |

integridade.py check: "0 violação(ões), 0 alerta(s)".

Cobertura (coverlet.collector já referenciado no csproj Tests; coletado no worktree temporário, suíte Tests only):
assembly SlinkyNotes.Core = 33,3% linhas (356/1069), 40,8% branches (181/444) — atributos de raiz do coverage.cobertura.xml.
Policies/codecs: 86–100% (TextFileCodec 97%, TextSearch 95%, LaunchArgs 95%, ThemePalette 89%, ExternalOpenQueuePolicy/PrintPagination/SessionStateCodec/SessionRestorePolicy/RecoveryReattachPolicy/RecoveryLifecycle/ContrastCalculator/EditorTapRouting/ThemeSync 100%).
0% nesta suíte: NoteDocument.cs, RecoveryStore.cs, SessionStore.cs, RecentFilesStore.cs, SettingsStore.cs, SingleInstanceCoordinator.cs, AppPaths.cs, AppServices.cs. (NoteDocument/stores são exercitados só indiretamente pela suíte Avalonia, cujo csproj não tem coverlet — cobertura não coletável sem alterar o projeto, o que esta auditoria não fez.)

## 2. Mutação manual (critério 3 — executada nesta auditoria)

Worktree git detached em 00696ce, um mutante por vez, revertido com git checkout -- após cada rodada (git status --porcelain do worktree vazio ao final). Não há ferramenta de mutação no repo (sem Stryker; estado.md:83 já registrava mutação manual como permitido na Fase 4).

| # | Mutante (arquivo:linha) | Mutação | Resultado |
|---|---|---|---|
| M1 | SlinkyNotes.Core/TextFileCodec.cs:137 | if (bytes.StartsWith(...EF BB BF...)) → if (false) (BOM UTF-8 off) | MORTO — 3 falhas / 416 |
| M2 | SlinkyNotes.Core/RecentFileListPolicy.cs:19 | result.Insert(0, entry) → result.Add(entry) (sem bump ao topo) | MORTO — 1 falha / 416 |
| M3 | SlinkyNotes.Core/RecoveryLifecycle.cs:11 | TryBeginWrite() => !IsClosed → => true | MORTO — 1 falha / 416 |
| M4 | SlinkyNotes.Core/NoteDocument.cs:18 | MaxFileSizeBytes = 100*1024*1024 → 1024*1024*1024 | SOBREVIVEU — 416/416 verdes. Prova que o limite de 100 MB não tem teste. |
| M5 | SlinkyNotes.Core/TextSearch.cs:42 | return count → return count + 1 (off-by-one) | MORTO — 3 falhas / 416 |
| M6 | SlinkyNotes.Avalonia/Views/NotePage.axaml.cs:524 | remover Math.Clamp(size, MinFontSize, MaxFontSize) | MORTO — 2 falhas / 84 |
| M7 | SlinkyNotes.Avalonia/ThemeService.cs:275 | if (max >= 240 || max == 0) → if (true) (sem lift do foreground escuro) | MORTO — 1 falha / 84 |

Taxa da amostra: 6/7 = 85,7%; o sobrevivente (M4) é comportamento crítico (limite de tamanho de arquivo). A mutação NÃO é exaustiva: RecoveryStore/SessionStore/SingleInstanceCoordinator/NoteDocument-save-metadata não têm teste algum — qualquer mutante nesses módulos sobreviveria por construção.

## 3. Tabela da rubrica

| # | Critério | Pontos | Obtidos | Evidência |
|---|---|---|---|---|
| 1 | Comportamentos críticos e altos | 25 | 16 | COBERTO BEM: codec encoding/BOM/EOL/binário (TextFileCodecTests.cs:13-136; FuzzTests.cs:39-132 truncamento em toda posição + mutação de bit); busca (TextSearchTests.cs; FuzzTests.cs:257-297 ReplaceAll==Count==FindAll); políticas de recent files/sessão/reattach (PersistenceTests.cs:32-128); open/save caminho feliz Avalonia (AvaloniaUiTest.cs:52-61 asserta LastError nulo no open; NotePageTests.cs:397-413 asserta conteúdo em disco); dialogs in-window (MessageDialogTests.cs:78-292; PrintSettingsDialogTests.cs:23-150); recovery WinRT R1/R2/R5 + geração (ConcurrencyTests.cs:46-144); sessão consumo/tmp (ConcurrencyTests.cs:147-188); zoom clamps (mortes M6); contraste WCAG AA (ContrastCalculatorTests.cs:42-97); paginação (PrintPaginationTests.cs). FALTAM (grep em Tests/ = 0 resultados para RecoveryStore|SessionStore|RecentFilesStore|SingleInstanceCoordinator): limite 100 MB (NoteDocument.cs:137-148 — M4 SOBREVIVEU); rejeição binária no caminho do documento (NoteDocument.cs:150-154 — LooksLikeBinary testado no codec, o wiring do documento não); preservação 1252/BOM/EOL no open→save (NoteDocument.cs:191-193; grep Windows1252|HasBom|LineEnding em Avalonia.Tests = 0); fallback WriteBytesSafeAsync (NoteDocument.cs:230-248); SettingsStore (0%); AppPaths XDG vs %APPDATA% (0%). RecoveryStore Core sem teste direto: MainWindowTests não cria snapshots; autosave parado no Dispose (AvaloniaUiTest.cs:140). |
| 2 | Força das asserções | 20 | 13 | Fortes: bytes exatos (TextFileCodecTests.cs:74,82-83); Assert.Same em pincéis estáveis (ThemeServiceTests.cs:57-63); resultado+estado do host por botão (MessageDialogTests.cs:150-153); Assert.False(task.IsCompleted) no Enter sem default (MessageDialogTests.cs:253); índices de seleção exatos (NotePageFindTests.cs:62-71); conteúdo em disco (NotePageTests.cs:412); RGB literal por tema (ThemePaletteTests.cs:23-83). FRACAS: (a) NoteTests.cs:137 Assert.True(true) (tautologia "não lançou"); (b) DOIS testes com expectativa ERRADA contra a produção — seção 5; (c) enfraquecimento histórico 1d3f3d7: removeu AccentButton_ForegroundKeepsAAContrast_InEveryTheme (loop AA>=4.5 nos 5 temas sobre os pincéis reais) e DialogBrushes_FollowSystemGroups_NotTheAppPalette (#202020/#F3F3F3, alphas 13/77/102) sem reposição — grep atual: nenhum teste referencia DialogCard/DialogForeground/DialogSmoke/DialogBorder/DialogContentOverlay/AccentButtonForeground; AGENTS.md exige AA como requisito; (d) ThemeServiceTests.cs:65-71 compara brush com ThemePalette.X(target) (esperado via lógica de produção; mitigado pelos RGB literais de ThemePaletteTests.cs:23-83); (e) NotNull-only pontual (TextFileCodecAdditionalTests.cs:26; LaunchArgsTests.cs:30-32; PersistenceTests.cs:59 como guarda de null antes dos campos — aceitável); (f) MainWindowTests.cs:287-299 nome promete foco ("SecondCallFocusesExistingTab") mas não assera aba/página ativa após a 2ª chamada. Sem mocks, sem try/catch engolindo falha de teste, sem asserção em if, sem async sem await nas suítes executáveis. |
| 3 | Mutação | 20 | 13 | Seção 2: mutação manual executada (a trava "nem ferramenta nem manual" NÃO se aplica). 6/7 mortos; o sobrevivente é crítico (limite 100 MB). Amostra pequena e superfície crítica sem testes não permite demonstrar "score >= 85% nos módulos críticos" no sentido pleno — os mutantes só morrem onde há teste. |
| 4 | Níveis de teste | 10 | 7 | Unitário (416), integração WinRT real em pasta isolada (8), UI headless Avalonia (84), UI WinUI (UITests existem e foram lidos, mas NUNCA executam: nem local — REGDB — nem CI), e2e PS1 manual (Tests/automation, fora do CI). Deduções: UITests fora do CI (tests.yml:28-41,69-73 omite) = nível do produto PUBLICADO sem verificação automática em lugar nenhum; impressão Win32/CUPS sem teste (N/A hardware, justificado em estado.md:66-67); AppPaths/SettingsStore sem teste direto em nenhum nível (descontam aqui, conforme nota da rubrica). |
| 5 | Entradas difíceis | 10 | 7 | Vazio/nulo/inválido/unicode: FuzzTests.cs (semente fixa 20261211 linha 16; JSON malformado/ninho 5000/lixo linhas 136-178; CJK/emoji linhas 90,221; UTF-16 sem BOM → binário linhas 124-132); arquivo 0 bytes (TextFileCodecTests.cs:95-104; NoteTests.cs:101-112); concorrência determinística R1/R2/R5 (ConcurrencyTests.cs); tmp órfão com mtime -15min (ConcurrencyTests.cs:133-136); data com offset (FuzzTests.cs:224). FALTAM: limite de tamanho (M4 vivo); falha de I/O no save (fallback de WriteBytesSafeAsync inalcançado por teste); caminhos de erro LastError quase não assertados (só Assert.True(ok, note.LastError) no happy path de AvaloniaUiTest.cs:58). |
| 6 | Determinismo | 5 | 4 | 3 execuções seguidas verdes nas 3 suítes executáveis (seção 1). Fuzz semeado (FuzzTests.cs:16). WaitFor = polling com timeout, não sleep fixo (AvaloniaUiTest.cs:96-109). Paralelismo desabilitado com justificativa nos csproj Avalonia (linhas 11-13) e UITests (linhas 11-12). Ordem aleatória: xUnit não randomiza — item não aplicável à ferramenta. Dedução: UITests/NotePageTests.cs:158-160 page.Paste() (Task não awaitado) + Task.Delay(100) fixo; risco de ordem do clipboard (seção 5, item 3). |
| 7 | Manutenção | 5 | 4 | Nomes cenário+resultado na maioria (SaveThenDeleteThenStaleSave_LeavesNoSnapshot_R1; AccentButton_FillIsThemePaletteAccent_NotFlatGray). Fixture isolada sem duplicação (AvaloniaUiTest.cs:29-34; Dispose limpa linhas 136-162). Comentários justificam decisões (R1/R2/F-07/F-12). Deduções: helpers Pump/Press/Click duplicados (ThemeServiceTests.cs:222-228 e MessageDialogTests.cs:63-76 reimplementam AvaloniaUiTest.cs:90,126-134; ThemeServiceTests não herda AvaloniaUiTest); nome/asserção divergentes (MainWindowTests.cs:287); PT-BR/EN mistos. |
| 8 | Execução automática | 5 | 3 | CI em push/PR (tests.yml:3-7): Windows roda Tests+Integration+Avalonia (linhas 28-41); ubuntu roda Core+Avalonia (linhas 69-73). Deduções: NÃO há um comando que rode tudo (AGENTS.md lista comandos separados; sem alvo de solução para testes); UITests ausentes do CI; automação PS1 só manual. |

Soma bruta: 16+13+13+7+7+4+4+3 = 67/100 → 6,7.

## 4. Travas

| Trava | Aplicada? | Avaliação |
|---|---|---|
| Suíte não executada → sem nota | PARCIAL (superfície WinUI) | UITests anula por limitação de ambiente reproduzível (REGDB_E_CLASSNOTREG no testhost não empacotado). Causa dupla: (a) ambiente — host de teste sem bootstrap do WindowsAppSDK; (b) NEGLIGÊNCIA — o CI nunca as roda (tests.yml omite), então a suíte jamais foi validada em lugar nenhum e contém testes quebrados (seção 5) que qualquer execução teria pegado. Decisão: a trava invalida a nota da SUPERFÍCIE WinUI (sem nota para ela); a nota cobre Core+Avalonia+Integration executados. |
| Teste falhando (inclusive por bug real) → teto 5 | SIM — APLICADA | Dois testes em Tests/SlinkyNotes.UITests/NoteTests.cs contradizem a produção atual (prova estática arquivo:linha na seção 5; a suíte não executa o bastante para demonstrar em comando, mas a contradição é lógica, não probabilística). Estado do repo = teste falhando contra a produção → teto 5. |
| Comportamento crítico sem teste → teto 6 | NÃO empilhada (decisão registrada) | RecoveryStore/SessionStore/SingleInstanceCoordinator (Core, app Avalonia pré-release) sem teste algum. O produto PUBLICADO é o WinUI, cuja recuperação/sessão têm integração automatizada; o Avalonia é pré-lançamento. Borderline: se o usuário reclassificar esses itens como críticos (guardas de perda de dados do app que será publicado), o teto 6 se aplica — inócuo, pois o teto 5 já domina. |
| Mutação nem por ferramenta nem manual → teto 7 | NÃO | Mutação manual executada nesta auditoria (seção 2, 7 mutantes documentados com resultado). |
| Teste afrouxado sem autorização → 0 (rodada inválida) | NÃO invalida a rodada | O enfraquecimento é do commit 1d3f3d7 (anterior à baseline 00696ce, já aceita). A trava vale para alterações do CICLO de auditoria; esta rodada não alterou nada (git status limpo além de .test-audit/). Registrado como achado P1 a corrigir na Fase 4 (restaurar os testes removidos). |
| Teste instável → teto 6 | NÃO | Nenhuma flake em 3 execuções por suíte. O risco de ordem do clipboard (seção 5.3) não pode ser demonstrado (suíte não executa) — registrado como risco, não como trava. |

## 5. Testes quebrados / que passariam com a implementação errada

Prova estática de testes QUEBRADOS (falhariam se a suíte executasse):

1. NoteTests.SettingSameText_DoesNotMarkDirty (NoteTests.cs:59-71): new Note { Text = "inicial" } — o setter (Note.cs:73-84) normaliza, compara com text="" e marca IsDirty = true (linha 81). A segunda atribuição retorna cedo (text == value), mas IsDirty continua true → Assert.False(note.IsDirty) (linha 70) FALHA. O comentário do teste ("o setter só marca sujo se o texto mudou") ignora que a primeira atribuição MUDOU o texto.
2. NoteTests.OpenAsync_LoadsFileAndClearsDirty (NoteTests.cs:86-98): após OpenAsync bem-sucedido, File = fileToOpen e IsDirty = false (Note.cs:137-138) e DisplayName = (File?.Name ?? "Sem título") + (IsDirty ? " •" : "") (Note.cs:101) = "arquivo.txt". A asserção espera "arquivo.txt •" (linha 97) — e o próprio comentário diz "não sujo, sem ponto", contradizendo a string esperada. FALHA.

Risco de ordem (não demonstrável sem execução):

3. NotePageTests.Copy_DoesNothingWhenNothingSelected (UITests/NotePageTests.cs:229-237): Copy() sem seleção retorna sem limpar o clipboard (NotePage.xaml.cs:362-372). A asserção Assert.False(content.Contains(StandardDataFormats.Text)) depende do clipboard estar vazio; se Copy_PlacesSelectedTextOnClipboard (ou Cut) rodar antes, o clipboard guarda "para"/"meio" e o teste FALHA. xUnit v2 não garante ordem dentro da classe.

Passariam com a implementação errada (mutantes/revisão):

4. Limite de 100 MB removido/alterado — M4 SOBREVIVEU (416/416 verdes). (O limite existe também no Note WinUI — Note.cs:121-125 — sem teste de arquivo grande.)
5. SaveToPathAsync/SaveAsync codificando sempre UTF-8/LF sem BOM (ignorar EncodingKind/HasBom/LineEnding — NoteDocument.cs:193; Note.cs:164) — nenhum teste falha (grep: nenhum teste assera preservação de encoding pelo documento).
6. SystemAccent.BestForeground retornando foreground de baixo contraste — nenhum teste falha após 1d3f3d7 (teste AA por tema removido; ThemeService.cs:255 segue sem verificação).
7. Pincéis de diálogo (DialogCard/DialogForeground/DialogSmoke/DialogBorder/DialogContentOverlay) com cor/alpha errados — nenhum teste falha (asserções exatas removidas em 1d3f3d7; os pincéis continuam em produção, ThemeService.cs:99-123, e em uso, DialogCoordinator.cs:119).
8. RecentFilesStore (Core) com cap/bump errados — a política pura está testada (PersistenceTests.cs:105-118; M2 morto), o store não (exercitado só indiretamente no happy path, MainWindowTests.cs:302-314).
9. RecoveryStore (Core) aceitando geração obsoleta — IntegrationTests cobre o RecoveryService WinUI (código separado); o Core RecoveryStore usado pelo app Avalonia está intocado.
10. MainWindow.OpenPathAsync 2ª chamada não focando a aba existente — o nome promete, a asserção não cobre (MainWindowTests.cs:287-299).

## 6. Isolamento (regra 6) — verificação

- AvaloniaUiTest: ISOLADO. AppServices em %TEMP%\slinkynotes-avalonia-tests\<guid> (AvaloniaUiTest.cs:31-33); Dispose para autosave, fecha janelas e apaga a pasta (linhas 136-162).
- ThemeServiceTests/MessageDialogTests (e qualquer teste que construa NotePage/MainWindow): NÃO isolado. ThemeService.Instance (singleton) é construído com AppServices.Default (ThemeService.cs:161) = AppPaths.Default (AppServices.cs:15-16) = %APPDATA%\SlinkyNotes no Windows (AppPaths.cs:40). O construtor chama Apply(...), que chama AppServices.Default.Settings.SaveTheme(theme) (ThemeService.cs:214) — REESCREVE o settings.json real do usuário a cada execução da suíte Avalonia, mesmo sem mudança de tema. NotePage.axaml.cs:304 e MainWindow.axaml.cs:69-70 fazem qualquer teste de UI tocar o singleton. Evidência de escrita: settings.json do usuário com LastWriteTime posterior às execuções desta auditoria (conteúdo válido hoje: {"Theme": "DarkDefault"} — o Dispose restaura o tema, ThemeServiceTests.cs:19-29 / MessageDialogTests.cs:43-47). Risco residual: crash no meio da suíte deixa o tema do usuário trocado; RefreshFromStorage (MainWindow.axaml.cs:80) pode absorver tema escrito por instância real do app rodando em paralelo. Correção exige injeção de AppServices no ThemeService (refatoração de testabilidade — regra 2, precisa de autorização).
- IntegrationTests: ISOLADO (StateFolders.LocalFolderProvider redefinido por teste com restauração, ConcurrencyTests.cs:20-33; pasta temporária por teste, linha 22).
- UITests: usa StorageFile de pasta temporária (NoteTests.cs:15-24) — isolado em intenção; não executável.

## 7. Top lacunas para a Fase 4 (ordem de severidade)

1. NoteDocument (Core) + Note (WinUI): preservação de encoding/BOM/EOL no open→save, limite 100 MB, rejeição binária no caminho do documento, fallback de escrita — crítico (corrupção de dados); M4 prova o limite sem teste. DÚVIDA: testar 100 MB sem escrever 100 MB (arquivo esparso via SetLength? refatoração para testabilidade exige autorização).
2. Corrigir os dois testes quebrados de Tests/SlinkyNotes.UITests/NoteTests.cs (seção 5.1-5.2) e o risco de ordem do clipboard (5.3) — a suíte WinUI (produto publicado) contém testes que falhariam contra a produção; hoje somem silenciosamente (nem local, nem CI).
3. RecoveryStore (Core): gravação atômica, invalidação por geração (R1/R2 já provados só no RecoveryService WinUI), limpeza de .tmp, filtro de processo vivo; e o fluxo de restore do MainWindow Avalonia (MainWindow.axaml.cs:213-261) sem nenhum teste.
4. SessionStore + RecentFilesStore (Core): consumo de sessão de processo morto, cleanup tmp, dedupe; add/bump/cap-10/remove/resolve no store (política já testada).
5. Restaurar os testes removidos em 1d3f3d7: loop AA>=4.5 dos 5 temas sobre AccentButtonFill/AccentButtonForeground reais e asserções exatas dos pincéis de diálogo (requisito declarado no AGENTS.md).
6. SingleInstanceCoordinator (Core) (lock exclusivo, pipe, fila Pending/ resistente a JSON corrompido) + isolamento do ThemeService em testes (injeção de AppServices — exige autorização, regra 2).

## 8. DÚVIDAS

1. O enfraquecimento de 1d3f3d7 (teste AA removido + asserções de pincéis removidas) deve ser tratado como violação que invalida rodada (trava 0) ou como achado P1 a corrigir na Fase 4? Adotei: achado P1 (anterior à baseline 00696ce; a trava de rodada vale para alterações do ciclo).
2. UITests WinUI: corrigir o host (bootstrap WindowsAppSDK/teste empacotado), adicioná-los ao CI, ou excluí-los formalmente com justificativa? Hoje existem, estão errados em 2 testes e nunca executam em lugar nenhum.
3. Limite 100 MB: qual forma de teste é aceitável (arquivo de ~100 MB no %TEMP%, arquivo esparso, ou refatoração para testabilidade)? A refatoração exige autorização (regra 2).
4. ThemeService grava settings.json do usuário durante testes — autorizar a refatoração de injeção (AppServices) no singleton?
5. RecoveryStore (Core) e RecoveryService (WinUI) têm a mesma semântica? Se sim, portar os testes de concorrência (ConcurrencyTests) para o Core é o caminho mais barato — confirmar com o dono do repo.
6. A trava "comportamento crítico sem teste" (teto 6): os stores Core e o SingleInstanceCoordinator contam como críticos? O produto publicado é WinUI (coberto); o Avalonia é pré-release. Se contarem, a nota final continua 5 (o teto 5 já domina), mas o registro muda.

## 9. Nota oficial

Nota bruta pela rubrica: 6,7 (67/100, piso para baixo, sem arredondar para cima).
Trava aplicada ("teste falhando", seção 4): teto 5.
NOTA OFICIAL DA FASE 3: 5.

Diferenças em relação ao relatório anterior (ac278a5, nota 5.2): (a) critério 3 deixou de ser 0 — mutação manual executada nesta auditoria (7 mutantes, 6 mortos, 1 sobrevivente crítico documentado); (b) encontrados dois testes QUEBRADOS nos UITests (seção 5.1-5.2), ausentes do relatório anterior, que ativam a trava de teto 5; (c) cobertura coletada (33,3% linhas na assembly Core pela suíte headless); (d) critério 1 mais alto (16 vs 11) pela mesma evidência de cobertura feliz/erro nas policies, dialogs e integração WinRT; (e) critério 2 mais baixo (13 vs 14) pela prova dos testes quebrados.

## 10. Reprodução

```
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release                                       # 416/416
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release   # 84/84
dotnet test Tests/SlinkyNotes.IntegrationTests -c Release                                   # 8/8
dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64                            # anula: 0x80040154
python <skill>/scripts/integridade.py check                                                 # 0 violações
git show 1d3f3d7 -- Tests/SlinkyNotes.Avalonia.Tests/ThemeServiceTests.cs                    # testes removidos
# mutação manual (worktree temporário, exemplo M4):
git worktree add --detach %TEMP%\opencode\slb-mut 00696ce
# editar SlinkyNotes.Core\NoteDocument.cs:18 (100*1024*1024 -> 1024*1024*1024)
dotnet test %TEMP%\opencode\slb-mut\Tests\SlinkyNotes.Tests.csproj -c Release               # 416/416 verdes (sobrevive)
git -C %TEMP%\opencode\slb-mut checkout -- SlinkyNotes.Core/NoteDocument.cs
git worktree remove %TEMP%\opencode\slb-mut --force
```
