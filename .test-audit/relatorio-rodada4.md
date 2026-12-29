# Reauditoria da Rodada 4 — SlinkyNotes (Fase 4, re-score)

Auditor: subagente auditor-testes (independente; leu e executou; nenhum arquivo de código/teste alterado — só .test-audit/).
Data: 28/12/2026. Base auditada: HEAD 15c7d67; código do ciclo = 25ea013 (diff 25ea013..HEAD em SlinkyNotes.Core/SlinkyNotes.Avalonia/SlinkyNotes/Tests = vazio, verificado).
Produção alterada nesta rodada: FileIo.cs (novo), NoteDocument.cs, SettingsStore.cs — seam interno IFileIo AUTORIZADO pelo usuário ("Rodada 4 com seam"); verificação de equivalência no §2.

## 1. Suítes e isolamento (evidência desta auditoria)

| Suíte | Comando | Resultado |
|---|---|---|
| Comando único | powershell -File scripts\run-tests.ps1 | exit 0 — Core 463/463 (13 s), Avalonia 89/89 (32 s), Integration 8/8 (691 ms), "Todas as suítes verdes." |
| Core (determinismo) | dotnet test Tests/SlinkyNotes.Tests.csproj -c Release | 463/463 — 3 execuções verdes (run-tests + 2) |
| Avalonia (determinismo) | dotnet test Tests/SlinkyNotes.Avalonia.Tests/... -c Release | 89/89 — 3 execuções verdes (run-tests + 2) |
| Integration (determinismo) | dotnet test Tests/SlinkyNotes.IntegrationTests -c Release | 8/8 — 3 execuções verdes (run-tests + 2) |

Isolamento (regra 6) VERIFICADO POR MEDIÇÃO: settings.json do usuário (%APPDATA%\SlinkyNotes\settings.json) com hash SHA256 AC5298E1... e mtime 2026-12-29T01:52:31Z IDÊNTICOS antes/depois do run-tests.ps1 completo (inclui a suíte Avalonia) e das execuções de determinismo. Side effect documentado: a execução do mutante R4-M6 (§3) reescreveu o arquivo com conteúdo byte-idêntico (hash igual; mtime 01:52:31 → 02:11:54) — mesmo fenômeno registrado na rodada 3 para o mutante equivalente; as execuções NORMAIS da suíte não tocam o arquivo.

Cobertura (coverlet, suíte Tests, %TEMP%\opencode\slb-cov-r4): assembly SlinkyNotes.Core = 85,8% linhas / 78,6% branches (escopo Core apenas; a mesma base da rodada 3 — agregado com o assembly de testes, line-rate 0 — daria ~47,6%, comparável aos 47,2% registrados). Classes do caminho de escrita: WriteBytesSafeAsync (d__61) 15/18 linhas, 2/3 branches — NÃO cobertas: linha 235 (guarda "Caminho de arquivo inválido"), 254/257 (catch de limpeza best-effort); a linha do fallback de sucesso (260) está COBERTA (rodada 3: caminho não exercitado). SettingsStore 41/43 linhas (95,3%; rodada 3: 87,5%). SystemFileIo 3/3 (100%). NoteDocument 79/97 linhas (81,4%).

## 2. Revisão do seam (25ea013) — produção com comportamento idêntico; testes aditivos

Produção (lido por inteiro + diff revisado linha a linha):
- FileIo.cs (novo, 33 linhas): `internal interface IFileIo` (WriteAllBytesAsync/WriteAllText/Move) + `SystemFileIo` — delegação 1:1 para as chamadas File.* anteriores (File.WriteAllBytesAsync; File.WriteAllText com encoding; File.Move(source, dest, overwrite: true) — exatamente o que o código fazia antes).
- NoteDocument.cs: campo `io` readonly; o construtor público `NoteDocument(AppServices)` (linha 46-49) e o sem-parâmetro (42-44, via AppServices.Default) encadeiam com `new SystemFileIo()`; os construtores internal com seam são os únicos que aceitam IFileIo. `WriteBytesSafeAsync` virou método de instância usando io (linhas 239-240, 260) — mesma lógica, mesma ordem (tmp → move → null; catch: limpeza best-effort com File real → escrita direta via io). Comportamento idêntico.
- SettingsStore.cs: construtor público (26-29) encadeia com `new SystemFileIo()`; SaveTheme grava via io.WriteAllText(tmp)+io.Move (68-69); cleanup do finally e o catch best-effort externo inalterados (ainda usam File real — igual à produção anterior).
- Nenhum ponto de produção usa o seam: grep `new NoteDocument(|new SettingsStore(` — AppServices.cs:21 (SettingsStore(paths) público), MainWindow.axaml.cs (6 sítios, NoteDocument(services) público), NotePage.axaml.cs:37 (NoteDocument() → AppServices.Default → SystemFileIo). O seam é internal + InternalsVisibleTo("SlinkyNotes.Tests") (Core csproj:12-14) — escopo restrito ao assembly de teste. A única mudança de superfície: construtores internal agora lançam ArgumentNullException se io for null (inalcançável em produção).

Testes (diff 25ea013 revisado asserção por asserção): NoteDocumentTests.cs +84/-0 e SettingsStoreTests.cs +62/-0 — PURAMENTE ADITIVOS (usings + 5 testes + 2 dublês). Nenhuma asserção existente foi tocada, removida ou trocada. Os 5 novos são fortes: sequência de chamadas EXATA comparada contra array literal (["write:tmp","move"] / ["write:tmp","write:target"] / ["write:tmp","move","write:target"]), conteúdo exato lido do disco, Assert.Empty de *.tmp, round-trip LoadTheme. Esperado vem do contrato (tmp→rename), não da lógica de produção; os dublês gravam no disco real (sem mock-do-próprio); sem try/catch engolindo falha de teste; sem async sem await. O dublê de NoteDocument exercita a limpeza real (File.Exists/Delete do production) porque o tmp foi de fato criado — a asserção de cleanup é real.

## 3. Mutação independente (critério 3 — executada nesta auditoria)

Worktree git detached em %TEMP%\opencode\slb-r4-mut @15c7d67; um mutante por vez; revertido com git checkout -- após cada rodada; worktree removido ao final (git worktree list = só o repo). ATENÇÃO metodológica: a primeira tentativa de R4-M1 rodou a suíte do repo principal por engano (csproj errado) — descartada e refeita corretamente contra o worktree; os resultados abaixo são todos do worktree.

| # | Mutante (arquivo:linha) | Mutação | Resultado |
|---|---|---|---|
| R4-M1 | NoteDocument.cs:260 (fallback) | remover o fallback de escrita direta (throw no catch) | MORTO — 2 falhas / 14 NoteDocumentTests (SaveToPath_WhenTempWriteFails_FallsBackToDirectWrite; SaveToPath_WhenRenameFails_WritesDirectlyAndCleansTheTemp) |
| R4-M2 | SettingsStore.cs:68-69 | SaveTheme grava DIRETO no alvo (sem tmp+move) | MORTO — 2 falhas / 7 SettingsStoreTests (SaveTheme_WritesThroughTempAndRename; SaveTheme_WhenRenameFails_KeepsThePreviousFileAndLeavesNoTemp — o arquivo anterior seria sobrescrito) |
| R4-M3 | NoteDocument.cs:239-240 | NoteDocument pula tmp e grava direto no alvo | MORTO — 3 falhas / 14 (os três testes de forma: as sequências de chamadas divergem) |
| R4-M4 | NoteDocument.cs:245-258 (novo, à escolha do auditor) | remover a limpeza do tmp no catch | MORTO — 1 falha / 14 (SaveToPath_WhenRenameFails..., linha 247: Assert.Empty de *.tmp — o dublê cria o tmp de verdade) |
| R4-M5 | FileIo.cs:32 (novo, à escolha do auditor) | SystemFileIo.Move overwrite: true → false | MORTO — 1 falha / 463 Core (SaveTheme_Twice_LeavesASingleFileWithoutTemp, SettingsStoreTests.cs:79 — SettingsStore não tem fallback, o 2º save falharia silenciosamente); Avalonia 89/89 VERDE: no lado NoteDocument o fallback mascara o mutante (conteúdo correto via escrita direta) — atenuação registrada no §6.2 |
| R4-M6 | ThemeService.cs:181 | re-checagem de R3-M5 (rodada 3): construtor volta a persistir ao carregar (persist: false → default) | MORTO — 1 falha / 10 ThemeServiceTests (Constructing_WithEmptyFolder_DoesNotCreateSettingsFile, ThemeServiceTests.cs:245). R3-M5 confirmado morto por esta auditoria (registro anterior: follow-up a7bc4ba) |
| R4-M7 | NoteDocument.cs:240 (novo, exploratório) | "overwrite não-atômico": alvo existente → escrita direta (deleta tmp); alvo novo → tmp+move | SOBROEVVEU — 463/463 + 89/89 verdes. Os testes de forma só salvam em alvo NOVO; os de caminho real só asserem conteúdo (correto em ambos os ramos). O contrato documentado ("preventing a torn file if the process dies mid-write") é violado em overwrite-save sem nenhum teste falhar |

Amostra da rodada: 6/7 = 86%. Todos os sobreviventes das rodadas anteriores estão MORTOS e verificados um a um: M4 (100 MB, fase 3 → MU2 rodada 1), MU4 (cap → R3-M1 rodada 3), R3-M3 (atomicidade SettingsStore → R4-M2/M4), R3-M5 (load-persist → R4-M6), fallback de sucesso (→ R4-M1). Crítico-module: NoteDocument/SettingsStore/FileIo/ThemeService-isolation — 6/7 mortos nesta rodada (R4-M7 vivo, não provado equivalente, severidade baixa).

## 4. Tabela da rubrica

| # | Critério | Máx | Obtido | Evidência |
|------|---|---|---|
| 1 | Comportamentos críticos e altos | 25 | 24 | As 3 lacunas da rodada 3 (critério 1 valia 22) estão FECHADAS com teste + mutação morta: (a) fallback de sucesso do WriteBytesSafeAsync — NoteDocumentTests.cs:220-233 (conteúdo + sequência ["write:tmp","write:target"]), R4-M1 morto, linha 260 coberta (§1); (b) atomicidade do SaveTheme — SettingsStoreTests.cs:110-138 (forma + arquivo anterior intacto sem tmp), R4-M2/R4-M4 mortos; (c) "carregar não persiste" — ThemeServiceTests.cs:232-252, R4-M6 morto (verificado nesta auditoria). Todos os itens críticos do mapa de risco (estado.md 1-11) com feliz+erro+limite. FALTA (−1): atomicidade em OVERWRITE-save não travada — R4-M7 sobrevive (§3); o comportamento "salvar é atômico" tem feliz (alvo novo) e erro (tmp/rename falham) mas não o ramo alvo-existente. |
| 2 | Força das asserções | 20 | 17 | Os 5 novos são fortes (§2: sequências literais exatas, conteúdo do disco, tmp vazio, round-trip). As 3 fraquezas da rodada 3 PERMANECEM (nada desta rodada os tocou — diff puramente aditivo): esperado via lógica de produção em ThemeServiceTests.cs:70-76 (mitigado pelos RGB literais de ThemePaletteTests); Contains na redação (NoteDocumentTests.cs:87,105); NotNull-only no teste de escrita falha (:163) e no arquivo ausente (:127). Sem tautologia/mock-do-próprio/async-sem-await nas suítes executáveis. |
| 3 | Mutação | 20 | 18 | §3: 7 mutantes nesta rodada, 6 mortos um a um; TODOS os sobreviventes históricos mortos (incl. R3-M5 re-verificado por este auditor). Não pontua tudo: R4-M7 sobrevive e NÃO é provado equivalente (contrato de atomicidade violado em overwrite-save, §6.1) — sobrevivente não-equivalente em módulo crítico, albeit de severidade baixa e descoberto pelo auditor (não era esperado). Amostra combinada: fase 3 (6/7) + rodada 1 (5/6) + rodada 3 (5/7) + rodada 4 (6/7) = 22/27 ≈ 81,5%; módulos críticos ≈ 17/18. |
| 4 | Níveis de teste | 10 | 8 | Sem mudança estrutural desde a rodada 3: unitário (463), integração WinRT real isolada (8), UI headless Avalonia (89, sequencial), comando único verificado (run-tests.ps1, §1), e2e PS1 manual (Tests/automation). Impressão N/A (hardware/CUPS, justificado estado.md:66-67). Surface WinUI aposentada com decisão documentada + equivalentes (decisoes.md). Restam (−2): nenhum E2E automatizado no CI (UIA no app instalado é interativo por natureza — registrado); até a release Avalonia o produto publicado (WinUI) é coberto só por espelho+integração+manual. Depende de decisão de produto/hardware, não de trabalho de teste. |
| 5 | Entradas difíceis | 10 | 9 | Falha de I/O agora coberta NOS DOIS ramos do fallback (tmp falha → direta ok; rename falha → direta ok + limpeza), antes inalcançável (rodada 3: −1 exatamente por isso — resolvido via seam autorizado). Mantém-se o resto: binário/100 MB/0 bytes/ausente, JSON corrompido em 3 stores, concorrência determinística, unicode/CJK, caminhos vazios de LaunchArgs/AppPaths. Falta (−1): caminho inválido no save não testado — guarda NoteDocument.cs:235 com hits=0 (§1) e nenhum teste passa caminho vazio/root para SaveToPathAsync (grep em Tests/ = 0). |
| 6 | Determinismo | 5 | 5 | Core 463 ×3, Avalonia 89 ×3, Integration 8 ×3 verdes nesta auditoria (§1); sequencial forçado (AssemblyInfo.cs); polling com deadline, sem sleep fixo nas suítes executáveis; settings.json estável hash+mtime entre execuções NORMAIS (§1); ordem aleatória: xUnit não randomiza (N/A à ferramenta). |
| 7 | Manutenção | 5 | 4 | Melhorou: órfãos removidos e verificados (ITestOutputHelper: grep em Tests/ = 0; InternalsVisibleTo("SlinkyNotes.UITests"): SlinkyNotes.csproj:26-31 agora só Tests+IntegrationTests). Novos: nomes cenário+resultado, dublês documentados, comentários justificando (regra 6 na raiz). Restam (−1): helpers Pump/Press/Click duplicados (aceito como cosmético no estado); PT-BR/EN mistos; RecordingFileIo duplicado entre NoteDocumentTests e SettingsStoreTests (formas diferentes — FailTempWrite vs só Move; cosmético). |
| 8 | Execução automática | 5 | 5 | Resolvido desde a rodada 3 (−1 era "CI não usa o script"): tests.yml:25-27 (windows) e :55-57 (ubuntu, -SkipIntegration) rodam ./scripts/run-tests.ps1 — O MESMO comando verificado localmente (§1, exit 0); gatilho push/PR (tests.yml:3-7); script sai ≠0 na primeira falha (run-tests.ps1:24-27). |

Soma bruta: 24+17+18+8+9+5+4+5 = 90/100 → 9,0 (piso, uma casa decimal).

## 5. Travas

| Trava | Aplicada? | Avaliação |
|---|---|---|
| Teste afrouxado / skip novo / produção alterada SEM autorização → 0 | NÃO | Produção alterada (FileIo.cs novo + NoteDocument/SettingsStore seam) COM autorização do usuário registrada ("Rodada 4 com seam", estado.md:88-90); equivalência verificada linha a linha (§2); superfície pública intacta; nenhum uso do seam em produção (grep). Testes: diffs puramente aditivos (+84/-0, +62/-0), nenhuma asserção tocada; Ignorado: 0 em todas as execuções (nenhum skip). |
| Suíte não executada → sem nota | NÃO (superfície WinUI aposentada) | As 3 suítes executaram (§1). Superfície WinUI: aposentadoria formal com decisão documentada (decisoes.md) e equivalentes executando — decisão herdada mantida. |
| Teste falhando → teto 5 | NÃO | 463+89+8 ×3 verdes (§1); as únicas falhas observadas nesta auditoria foram as INTENCIONAIS dos mutantes (§3). |
| Comportamento crítico sem teste → teto 6 | NÃO | Todos os itens críticos do mapa de risco com teste direto feliz+erro+limite (§4 critério 1). O resíduo (atomicidade em overwrite-save, R4-M7) é um ramo de comportamento JÁ coberto, não um comportamento crítico sem teste — descontado nos critérios 1/3, não como trava. |
| Mutação nem por ferramenta nem manual → teto 7 | NÃO | 7 mutantes manuais executados nesta auditoria (§3) + histórico (fase 3: 7, rodada 1: 6, rodada 3: 7). |
| Teste instável → teto 6 | NÃO | 3 execuções verdes por suíte; 0 flakes; settings.json estável por medição (§1). |

## 6. Testes que passariam com a implementação errada (restantes)

1. R4-M7 (MÉDIA-BAIXA): "overwrite não-atômico" em NoteDocument.WriteBytesSafeAsync — alvo existente → escrita direta. 552 testes verdes. Correção (só teste, sem autorização): teste de seam que salva DUAS vezes no mesmo caminho e assera que a 2ª chamada também é ["write:tmp","move"] (mata R4-M7); opcionalmente teste direto de SystemFileIo.Move sobre arquivo existente (fixa a semântica de overwrite do delegate real — mata também a família R4-M5 no lado NoteDocument, onde o fallback mascara).
2. Guarda de caminho inválido (BAIXA): NoteDocument.cs:235 (hits=0) e SaveToPathAsync("") sem teste — entrada inválida por categoria da rubrica. Correção: teste com caminho root/vazio expecting LastError.
3. Fraquezas herdadas da rodada 3 (BAIXA): ThemeServiceTests.cs:70-76 (esperado via lógica de produção), Contains em NoteDocumentTests.cs:87,105, NotNull-only em :127,:163.
4. R4-M5 atenuado no lado NoteDocument (BAIXA, informativa): mutante overwrite:false do delegate REAL morre via SettingsStore mas não via NoteDocument (fallback mascara — conteúdo correto, atomicidade degradada silenciosamente). O ponto 1 (teste de SystemFileIo direto + forma em overwrite) cobre ambos.
5. Cheiros (COSMÉTICO): Pump/Press/Click duplicados (aceito), RecordingFileIo ×2, PT-BR/EN mistos.

## 7. Nota oficial

Nota bruta pela rubrica: 90/100 → 9,0 (piso para baixo, uma casa).
Travas aplicadas: nenhuma (§5).

**NOTA OFICIAL DA REAUDITORIA (RODADA 4): 9,0** (Fase 3: 5; rodada 1: 8; rodada 3: 8,6).

O salto vem de: as 3 lacunas que travavam o critério 1 desde a rodada 3 fechadas com teste forte + mutação morta (fallback de sucesso, atomicidade SettingsStore, load-not-persist re-verificado por este auditor); critério 8 resolvido (CI roda o comando único); órfãos removidos; mutação 6/7 nesta rodada com todos os sobreviventes históricos mortos. O teto permanece abaixo de 9,5 por: R4-M7 vivo (atomicidade de overwrite-save), 3 fraquezas de asserção herdadas, guarda de caminho inválido sem teste e os 2 itens estruturais de critério 4 (E2E automatizado no CI; surface WinUI até a release Avalonia) que dependem de decisão de produto/hardware.

## 8. O que falta para subir (ordem de severidade) e recomendação de parada

1. MÉDIA-BAIXA — Travar atomicidade em overwrite-save (§6.1): teste de seam salvando 2× no mesmo caminho (asserando ["write:tmp","move"] na 2ª) + teste direto de SystemFileIo.Move overwrite. Mata R4-M7 e fecha a família R4-M5. SÓ TESTE — não exige autorização. Ganha ~+1 (critério 1) e ~+2 (critério 3).
2. BAIXA — Testar caminho inválido no save (§6.2): SaveToPathAsync com caminho vazio/root → LastError. Só teste. Ganha +1 (critério 5).
3. BAIXA — Corrigir as 3 fraquezas de asserção herdadas (§6.3): esperado literal em ThemeServiceTests, pin/asserção estável das mensagens, contrato False+LastError além de NotNull. Só teste. Ganha até +3 (critério 2).
4. BAIXA — Cheiros (§6.5): dedup Pump/Press/Click e RecordingFileIo. Só teste, cosmético.
5. ESTRUTURAL — Critério 4 (−2): E2E automatizado no CI exige app empacotado/runner interativo (decisão de produto/hardware); surface WinUI coberta por equivalentes até a release Avalonia (decisão registrada em decisoes.md). NÃO depende de trabalho de teste — depende do usuário.

Com 1-4 executados (rodada 5, toda ela só-teste): bruta ~98/100 → 9,8. O 10 permanece bloqueado pelo item 5 (decisão do usuário), o que é ponto de parada legítimo pela skill ("o que falta depende do usuário").

RECOMENDAÇÃO DE PARADA: UMA rodada 5 curta com os itens 1-3 (4-6 testes, sem autorização extra), depois PARAR. Expectativa: 9,7-9,8; o residual (0,2-0,3) é estrutural/decisão do usuário, e forçar além disso significa inflar nota sem evidência nova. Alternativa válida: parar agora em 9,0 e registrar os resíduos como aceitos — a auditoria cumpriu seu objetivo (todos os sobreviventes históricos mortos, regra 6 verificada por medição, ciclo fechado com documentação).

## 9. Reprodução

    powershell -File scripts\run-tests.ps1                                                       # 463+89+8, exit 0
    dotnet test Tests/SlinkyNotes.Tests.csproj -c Release                                       # 463/463 x3
    dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release   # 89/89 x3
    dotnet test Tests/SlinkyNotes.IntegrationTests -c Release                                   # 8/8 x3
    python <skill>/scripts/integridade.py check                                                  # 8 violações/7 alertas (§10)
    # isolamento (regra 6):
    $f = "$env:APPDATA\SlinkyNotes\settings.json"; (Get-FileHash $f).Hash; (Get-Item $f).LastWriteTimeUtc
    # mutação (exemplo R4-M7, worktree em HEAD):
    git worktree add --detach %TEMP%\opencode\slb-r4-mut HEAD
    # editar SlinkyNotes.Core\NoteDocument.cs:240 (io.Move -> condicional File.Exists(targetPath) ? direta : move)
    dotnet test %TEMP%\opencode\slb-r4-mut\Tests\SlinkyNotes.Tests.csproj -c Release             # 463/463 verdes (sobrevive)
    git -C %TEMP%\opencode\slb-r4-mut checkout -- .
    git worktree remove %TEMP%\opencode\slb-r4-mut --force
    # cobertura:
    dotnet test Tests/SlinkyNotes.Tests.csproj -c Release --collect:"XPlat Code Coverage" --results-directory %TEMP%\opencode\slb-cov-r4

## 10. integridade.py check — veredito

Saída: 8 violações, 7 alertas (exit 1). NENHUMA invalida a rodada — todas as linhas conferidas uma a uma contra as autorizações documentadas do ciclo:
- "produção alterada: ThemeService.cs" — refatoração PRÉ-AUTORIZADA rodada 1 (§9.1 item 1), verificada na rodada 3 §4.
- "produção alterada: NoteDocument.cs / SettingsStore.cs" — seam rodada 4 AUTORIZADO ("Rodada 4 com seam"); equivalência verificada §2 desta auditoria.
- "removido: Tests/SlinkyNotes.UITests/*" (5 arquivos + csproj) — aposentadoria rota B PRÉ-APROVADA (decisoes.md).
- Alertas (MainWindowTests, MessageDialogTests, ThemeServiceTests, SlinkyNotes.csproj, tests.yml) — follow-ups a7bc4ba revisados na rodada 3 e re-verificados parcialmente nesta (órfãos removidos: §4 critério 7; CI com run-tests.ps1: §4 critério 8).
- "arquivo novo fora dos testes: SlinkyNotes.Core/FileIo.cs" — é o seam em si (autorizado).
A ferramenta compara com a baseline 00696ce mecanicamente e não conhece as autorizações; o registro fica aqui para rastreabilidade.
