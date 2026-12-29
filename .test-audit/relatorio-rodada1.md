# Reauditoria da Rodada 1 — SlinkyNotes (Fase 4, re-score)

Auditor: subagente auditor-testes (independente; leu e executou, não alterou código nem testes).
Data: 28/12/2026. Base auditada: HEAD 59695e5 (durante a auditoria o HEAD avançou de 9212392 para
59695e5 — commit "test(winui): fix the two self-contradictory assertions and isolate the clipboard
check", aprovado pelo usuário conforme a mensagem; diff revisado na seção 5).
Produção inalterada desde a baseline: `git diff 00696ce..HEAD -- SlinkyNotes.Core SlinkyNotes.Avalonia SlinkyNotes Tests/SlinkyNotes.IntegrationTests` = vazio.

## 1. Suítes (evidência desta auditoria)

| Suíte | Comando | Resultado |
|---|---|---|
| Core | dotnet test Tests/SlinkyNotes.Tests.csproj -c Release | Aprovado 446/446 — 3 execuções seguidas verdes (13 s cada) |
| Avalonia headless | dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release | Aprovado 88/88 — 3 execuções seguidas verdes (33/33/32 s) |
| Integração WinRT | dotnet test Tests/SlinkyNotes.IntegrationTests -c Release | Aprovado 8/8 (725 ms) + 3 execuções verdes da Fase 3 em código inalterado (diff vazio) |
| UITests WinUI | dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64 | ANULADA (reproduzido): COMException 0x80040154 (REGDB_E_CLASSNOTREG) em WinRT.ActivationFactory.ManifestFreeGet ao ativar Microsoft.UI.Xaml.Application (UITestFixture.cs:43). Zero testes executados. |

Cobertura (coverlet, suíte Tests, %TEMP%\opencode\slb-cov): assembly SlinkyNotes.Core = 44,7% linhas /
46,6% branches (Fase 3: 33,3%/40,8%). Stores agora cobertas: NoteDocument 82,6%, SessionStore 79,2%,
RecentFilesStore 83,3%, SingleInstanceCoordinator 77,8%, RecoveryStore 63,6% (linhas). Ainda baixas:
SettingsStore 10%, AppPaths 31,4%, WriteBytesSafeAsync 55,5% (fallback de I/O sem teste).

`integridade.py check`: 0 violações, 4 alertas — todos explicados e diffs revisados:
MainWindowTests.cs e ThemeServiceTests.cs (5e1b156: somente adições, nenhuma asserção removida);
NoteTests.cs e NotePageTests.cs (59695e5: correção dos 2 testes quebrados + isolamento do clipboard,
seção 5).

## 2. Mutação independente (critério 3 — executada nesta reauditoria)

Worktree git detached em %TEMP%\opencode\slb-audit-mut @59695e5; um mutante por vez; revertido com
`git checkout --` após cada rodada; worktree removido ao final (git worktree list = só o repo).

| # | Mutante | Mutação | Resultado |
|---|---|---|---|
| MU1 | SlinkyNotes.Core/RecoveryStore.cs:44 | `if (generation < invalidated)` → `if (false)` | MORTO — 1 falha / 6 (RecoveryStoreTests) |
| MU2 | SlinkyNotes.Core/NoteDocument.cs:18 | MaxFileSizeBytes 100 MB → 1 GB | MORTO — 1 falha / 10 (NoteDocumentTests) — o sobrevivente M4 da Fase 3 agora morre |
| MU3 | SlinkyNotes.Core/SessionStore.cs:75 | cutoff de tmp → apaga todos os .tmp | MORTO — 1 falha / 5 (SessionStoreTests) |
| MU4 | SlinkyNotes.Core/RecentFilesStore.cs:25 | MaxEntries 10 → 20 | SOBREVIVEU — 5/5 verdes. O cap do STORE não está travado: RecentFilesStoreTests só insere 10 entradas distintas (dedupe é travado; o Take não). O nome "AndCapsAtTen" promete mais do que entrega. |
| MU5 | SlinkyNotes.Core/RecoveryStore.cs:134 | cutoff -10 min → +10 min (apaga tmp fresco) | MORTO — 1 falha / 6 (RecoveryStoreTests) |
| MU6 | SlinkyNotes.Core/SingleInstanceCoordinator.cs:213 | `return TryWritePending(activation)` → `return false` | MORTO — 1 falha / 4 (SingleInstanceCoordinatorTests) |

Amostra independente: 5/6 = 83%. Combinado com a rodada 1 (6/6 documentados em estado.md) e a Fase 3
(6/7): 17/19 ≈ 89%. O sobrevivente MU4 é real e não provado equivalente (lacuna de teste, severidade
média — cap de recentes é conveniência, e o cap da política está travado em PersistenceTests.cs:114).

## 3. Tabela da rubrica

| # | Critério | Máx | Obtido | Evidência |
|---|---|---|---|---|
| 1 | Comportamentos críticos e altos | 25 | 20 | Todas as lacunas críticas da Fase 3 (§7 itens 1/3/4/6) agora têm teste caminho-feliz+erro+limite: NoteDocument encoding/BOM/EOL open→save com bytes exatos (NoteDocumentTests.cs:35-55, 58-75), binário rejeitado (:78-88), 100 MB+1 esparso rejeitado (:91-106 — mata o M4 da Fase 3), 0 bytes (:109-119), ausente (:122-128), save-as (:131-148), delete (:151-163), restore de snapshot (:166-183), reattach com/sem token (:186-213); RecoveryStore R1/marca-que-não-regride/idempotente/concorrência/leftovers ordenados com filtro de PID (:46-150); SessionStore consome de processo morto/dedupe/corrompido/tmp (:38-104); RecentFilesStore bump/dedupe-caixa/remove/resolve/corrompido (:37-102); SingleInstance lock exclusivo/pipe/fallback Pending/drain com JSON corrompido (:39-106); fluxo de restore no startup do MainWindow Avalonia com título exato do diálogo e snapshot consumido (MainWindowTests.cs:432-475; título bate com MainWindow.axaml.cs:221). FALTAM: SettingsStore (cobertura 10%, zero testes), AppPaths XDG vs %APPDATA% (31%), fallback de escrita WriteBytesSafeAsync (55,5%, sem teste de falha de I/O), limite 100 MB do Note WinUI (sem teste), superfície WinUI sem execução automatizada (trava da seção 4). |
| 2 | Força das asserções | 20 | 16 | Fortes nos novos: bytes exatos (NoteDocumentTests.cs:72-74), lista ordenada exata (RecentFilesStoreTests.cs:60-62), cores/alphas literais dos pincéis de diálogo restaurados (ThemeServiceTests.cs:0x202020/0xF3F3F3/alphas 13/77/102/228), loop AA>=4.5 nos 5 temas sobre os pincéis reais, título exato + texto do editor + snapshot consumido (MainWindowTests.cs:432-475). Restam fraquezas: NoteTests.cs:137 Assert.True(true) (tautologia; suíte não executa); MainWindowTests.cs:287-299 nome promete foco e não assera aba/página ativa; ThemeServiceTests.cs:65-71 compara brush com ThemePalette.X(target) (esperado via lógica de produção; mitigado pelos RGB literais de ThemePaletteTests); Contains na redação da mensagem (NoteDocumentTests.cs:87,105 — quebradiço); NotNull-only pontual (:127). Sem mocks, sem try/catch engolindo falha, sem asserção em if, sem async sem await nas suítes executáveis. |
| 3 | Mutação | 20 | 16 | Seção 2: 6 mutantes independentes, 5 mortos, 1 sobrevivente (MU4 — cap do store não travado; não provado equivalente). O sobrevivente crítico da Fase 3 (M4, 100 MB) agora morre (MU2). Amostra combinada 17/19 ≈ 89%. Não pontua tudo: MU4 vivo + SettingsStore/AppPaths/fallback sem teste (mutante ali sobreviveria por construção). |
| 4 | Níveis de teste | 10 | 7 | Sem mudança estrutural: unitário (446), integração WinRT real (8), UI headless Avalonia (88, agora sequencial de verdade — AssemblyInfo.cs ativa CollectionBehavior no xunit v3, propriedade do csproj era ineficaz), UITests WinUI corrigidos (59695e5) mas NUNCA executam em lugar algum (REGDB reproduzido; tests.yml:28-41,69-73 omite), e2e PS1 manual. Impressão N/A (hardware, justificado em estado.md:66-67). |
| 5 | Entradas difíceis | 10 | 9 | Adicionadas: binário/limite/auscente/0-bytes no caminho do documento; JSON corrompido em 3 stores (SessionStoreTests.cs:80-89, RecentFilesStoreTests.cs:97-102, SingleInstanceCoordinatorTests.cs:96-106); concorrência determinística (RecoveryStoreTests.cs:103-113); filtro PID morto/vivo + tmp velho/fresco (:116-150); caminho vazio; dedupe caixa-trocada; unicode/CJK já em FuzzTests (semente fixa). Faltam: falha de I/O no save (fallback) e SettingsStore corrompido. |
| 6 | Determinismo | 5 | 5 | Core 446 ×3 verdes, Avalonia 88 ×3 verdes, Integration 8/8 (nesta auditoria; código inalterado desde as 3 execuções da Fase 3). AssemblyInfo.cs:1-7 torna o sequencial efetivo no xunit v3 (a propriedade csproj só vale no v2). Sem sleep fixo nas suítes executáveis (Thread.Sleep(50)/Task.Delay(10) dentro de polls com deadline: SingleInstanceCoordinatorTests.cs:64-68, AvaloniaUiTest.cs:96-121). Risco de ordem do clipboard corrigido (NotePageTests.cs:233-235: Clipboard.SetContent vazio antes do Copy). Task.Delay(100) fixo resta em NotePageTests.cs:160,177,191,207 — suíte que não executa. Ordem aleatória: xUnit não randomiza (N/A à ferramenta). |
| 7 | Manutenção | 5 | 4 | Novos: nomes cenário+resultado, fixtures isoladas por pasta %TEMP% com GUID, comentários justificam decisões (R1/R2, PID próprio, sequencial). Deduções remanescentes: helpers Pump/Press/Click duplicados (ThemeServiceTests/MessageDialogTests vs AvaloniaUiTest); nome/asserção divergentes (MainWindowTests.cs:287); PT-BR/EN mistos; ITestOutputHelper injetado e nunca usado (RecentFilesStoreTests.cs:20-24); AssemblyInfo.cs sem newline final. |
| 8 | Execução automática | 5 | 3 | Sem mudança: não há comando único que rode tudo; UITests fora do CI (tests.yml omite); automação PS1 só manual. CI em push/PR roda Core+Avalonia (Windows) e Core+Avalonia (ubuntu). |

Soma bruta: 20+16+16+7+9+5+4+3 = 80/100 → 8,0 (piso para baixo, uma casa).

## 4. Travas

| Trava | Aplicada? | Avaliação |
|---|---|---|
| Teste afrouxado / skip novo / produção alterada sem autorização → 0 | NÃO | A rodada 1 e o 59695e5 não afrouxaram nada: 5e1b156 é só adição (diff revisado: +803/-0 nos testes); 59695e5 corrigiu 2 testes estaticamente impossíveis contra o contrato documentado (seção 5), com aprovação do usuário registrada na mensagem; o enfraquecimento 1d3f3d7 foi REPARADO (testes AA e pincéis de diálogo restaurados, ThemeServiceTests.cs:222-294). Produção inalterada (diff vazio). |
| Suíte não executada → sem nota | PARCIAL (superfície WinUI) — Mantida | UITests anula por REGDB (reproduzido nesta auditoria, UITestFixture.cs:43) e nunca esteve no CI. Decisão da Fase 3 mantida: a trava invalida a nota da SUPERFÍCIE WinUI (sem nota para ela); a nota cobre Core+Avalonia+Integration executados. Rodada 2 deve consertar host + CI. |
| Teste falhando → teto 5 | NÃO MAIS APLICADA (era o teto da Fase 3) | Os 2 testes quebrados (NoteTests.SettingSameText_DoesNotMarkDirty e OpenAsync_LoadsFileAndClearsDirty) foram corrigidos em 59695e5. Verificação estática contra a produção: setter Note.cs:79 retorna cedo em texto igual (IsDirty permanece false após OpenAsync limpar em Note.cs:138) e DisplayName Note.cs:101 sem bullet quando limpo — as novas expectativas (NoteTests.cs:68-70, 97) batem com o contrato. Não há mais nenhum teste sabidamente falho; as 3 suítes executáveis estão 100% verdes nesta auditoria. Risco residual registrado: como a suíte WinUI nunca executou, não há prova de execução de QUE os demais testes dela passem (cobre a trava acima, não esta). |
| Comportamento crítico sem teste → teto 6 | NÃO | Stores Core + NoteDocument + SingleInstanceCoordinator (os itens críticos do mapa de risco da Fase 3) agora têm teste direto com caminho feliz, erro e limite. Sobraram sem teste: SettingsStore (tema — baixo), AppPaths (médio-baixo), fallback de escrita (caminho de erro de contrato já coberto no feliz). Nenhum atinge a barra de "crítico sem teste" do mapa de risco. |
| Mutação nem por ferramenta nem manual → teto 7 | NÃO | Mutação manual executada nesta reauditoria (seção 2, 6 mutantes documentados) + rodada 1 (6/6) + Fase 3 (7). |
| Teste instável → teto 6 | NÃO | 3 execuções verdes por suíte executável; o risco de ordem do clipboard (Fase 3 §5.3) foi corrigido em 59695e5. |

## 5. Diff dos testes editados (revisado asserção por asserção)

- 5e1b156 MainWindowTests.cs (+45/-0): apenas o novo Startup_RecoverySnapshot_OpensDialogAndRestoreConsumesIt. Nenhuma asserção existente tocada. O teste novo é forte: título exato do diálogo, texto no editor, snapshot consumido do disco, teardown descarta a aba suja antes de fechar (sem afrouxar — evita vazar a guarda estática do DialogCoordinator).
- 5e1b156 ThemeServiceTests.cs (+71/-0): apenas adições (os 3 testes P1 restaurados). O teste Apply_MutatesStableBrushesInPlace não foi tocado.
- 59695e5 NoteTests.cs (16 +/-): SettingSameText_DoesNotMarkDirty → SettingSameText_OnCleanNote_DoesNotMarkDirty: agora parte de nota LIMPA (OpenAsync) e reatribui o mesmo texto; asserção mantém a força (Assert.False(IsDirty)) e casa com Note.cs:79 (setter retorna cedo) — a versão antiga nunca poderia passar (o initializer marcava sujo). OpenAsync_LoadsFileAndClearsDirty: expectativa "arquivo.txt •" → "arquivo.txt"; a antiga contradizia o próprio comentário do teste e Note.cs:101+138 (clean = sem bullet); a nova é o contrato documentado. NÃO é troca por asserção mais fraca: não há mais nada aasserir ali (Text/File/IsDirty já verificados nas linhas 94-96).
- 59695e5 NotePageTests.cs (+3/-0): Clipboard.SetContent(new DataPackage()) antes do Copy em Copy_DoesNothingWhenNothingSelected — isola a asserção da ordem de execução; a asserção Assert.False(content.Contains(Text)) permanece.

## 6. Isolamento (regra 6) — verificação

- NoteDocumentTests, RecoveryStoreTests, SessionStoreTests, RecentFilesStoreTests, SingleInstanceCoordinatorTests: ISOLADOS — pasta própria em %TEMP% com GUID por instância, Dispose apaga (ex.: NoteDocumentTests.cs:20-30). Nenhum toca dados do usuário.
- MainWindowTests: herda AvaloniaUiTest com AppServices isolado (%TEMP%\slinkynotes-avalonia-tests\<guid>).
- ThemeServiceTests (e qualquer teste que toque ThemeService.Instance): CONTINUA NÃO ISOLADO — o singleton grava o settings.json REAL do usuário a cada execução (ThemeServiceTests.cs:21-22 admite no próprio Dispose). Evidência desta auditoria: %APPDATA%\SlinkyNotes\settings.json com LastWriteTime 28/12 22:15:03 — durante as execuções Avalonia desta reauditoria. Correção (injeção de AppServices no ThemeService) já autorizada pelo usuário, ainda não implementada.
- IntegrationTests: isolado (StateFolders redefinido por teste, pasta temporária).

## 7. Testes que passariam com a implementação errada (restantes)

1. MU4: cap do RecentFilesStore (RecentFilesStore.cs:25) alterado/removido — 5/5 verdes (seção 2).
2. SettingsStore (cobertura 10%): qualquer mutante de parse/caminho sobrevive por construção.
3. AppPaths (31%): resolução XDG vs %APPDATA% sem teste direto.
4. WriteBytesSafeAsync fallback (NoteDocument.cs:230-248): mutante que remove o fallback ou o rename atômico sobrevive no caminho testado (cobertura 55,5%).
5. Note 100 MB WinUI (Note.cs:121-125): sem teste de arquivo grande (suíte que não executa).
6. MainWindow.OpenPathAsync 2ª chamada não focando a aba existente — nome promete, asserção não cobre (MainWindowTests.cs:287-299).
7. NoteTests.cs:137 Assert.True(true): passa com corpo vazio (cheiro da rubrica; suíte não executa).

## 8. Nota oficial

Nota bruta: 80/100 → 8,0.
Travas aplicadas: nenhuma teto sobre a nota (a trava "suíte não executada" continua sem nota apenas
para a superfície WinUI, decisão herdada da Fase 3; o teto 5 da Fase 3 foi levantado — não existe mais
teste sabidamente falho).

**NOTA OFICIAL DA REAUDITORIA (RODADA 1): 8** (era 5 na Fase 3; o salto vem de: lacunas críticas
cobertas + mutação verificada independentemente + teto 5 levantado com a correção dos 2 testes
quebrados + determinismo 3× verde com sequencial efetivo).

## 9. Lacunas para subir a nota (rodada 2+, ordem de severidade)

1. ISOLAMENTO ThemeService (alto): implementar a injeção de AppServices no ThemeService (autorizada)
   para as suítes pararem de reescrever %APPDATA%\SlinkyNotes\settings.json (evidência: seção 6).
2. UITests host + CI (alto para o produto publicado): consertar o bootstrap do testhost
   (REGDB_E_CLASSNOTREG), incluí-los no tests.yml e rodá-los de fato — os 2 testes corrigidos em
   59695e5 nunca foram executados; junto: remover os Task.Delay(100) fixos (NotePageTests.cs:160,
   177, 191, 207) e o Assert.True(true) (NoteTests.cs:137).
3. Cap do store RecentFilesStore (médio): travar MaxEntries com >10 entradas distintas em
   RecentFilesStoreTests (MU4 sobreviveu); renomear ou completar o teste "AndCapsAtTen".
4. WriteBytesSafeAsync fallback (médio): teste de falha de I/O (pasta sem permissão de tmp, por
   exemplo) provando o fallback de escrita direta e a limpeza do .tmp.
5. SettingsStore (médio-baixo): testes diretos (parse corrompido, caminho, round-trip SaveTheme).
6. AppPaths XDG vs %APPDATA% (médio-baixo): teste de resolução por SO/diretório injetado.
7. Focus da 2ª OpenPathAsync (baixo-médio): asserar aba/página ativa em MainWindowTests.cs:287-299.
8. Comando único de testes + limpeza de cheiros menores (baixo): alvo que rode as 4 suítes;
   ITestOutputHelper não usado (RecentFilesStoreTests.cs:20-24); newline final do AssemblyInfo.cs.

## 10. Reprodução

```
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release                                       # 446/446 x3
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release   # 88/88 x3
dotnet test Tests/SlinkyNotes.IntegrationTests -c Release                                   # 8/8
dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64                            # anula: 0x80040154
python <skill>/scripts/integridade.py check                                                 # 0 violações, 4 alertas explicados
git show 59695e5                                                                            # correção dos 2 UITests quebrados
git show 5e1b156 --stat                                                                     # rodada 1 (+803/-0)
# mutação independente (exemplo MU4):
git worktree add --detach %TEMP%\opencode\slb-audit-mut HEAD
# editar SlinkyNotes.Core\RecentFilesStore.cs:25 (MaxEntries 10 -> 20)
dotnet test %TEMP%\opencode\slb-audit-mut\Tests\SlinkyNotes.Tests.csproj -c Release --filter "FullyQualifiedName~RecentFilesStoreTests"  # 5/5 verdes (sobrevive)
git -C %TEMP%\opencode\slb-audit-mut checkout -- .
git worktree remove %TEMP%\opencode\slb-audit-mut --force
# cobertura:
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release --collect:"XPlat Code Coverage" --results-directory %TEMP%\opencode\slb-cov
```
