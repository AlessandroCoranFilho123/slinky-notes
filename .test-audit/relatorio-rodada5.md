# Reauditoria de FECHAMENTO — Rodada 5 — SlinkyNotes (Fase 4, score final)

Auditor: subagente auditor-testes (independente; leu e executou; nenhum arquivo de
codigo/teste alterado — so .test-audit/).
Data: 28/12/2026. Base auditada: HEAD e0c715a; codigo da rodada 5 = 66ec6e3 (so-de-teste,
diff 66ec6e3 revisado: 3 arquivos de teste, +143/-11, ZERO producao).

## 1. Suítes e isolamento (evidência desta auditoria)

| Suíte | Comando | Resultado |
|---|---|---|
| Comando único (exec 1) | powershell -File scripts\run-tests.ps1 | Core 468/468 (13 s), Avalonia 89/89 (32 s), Integration 8/8 (632 ms), "Todas as suítes verdes." |
| Comando único (exec 2) | idem | 468/468, 89/89, 8/8 (logs %TEMP%\opencode\r5-runtests{,-2,-3}.log) |
| Comando único (exec 3) | idem | 468/468, 89/89, 8/8 |

Isolamento (regra 6) VERIFICADO POR MEDIÇÃO: settings.json do usuário
(%APPDATA%\SlinkyNotes\settings.json) hash SHA256 AC5298E1...BC431 e mtime
2026-12-29T02:11:54Z IDÊNTICOS antes, após a exec 1 e após a exec 3 (incluindo a
suíte Avalonia completa). Nenhum side effect em execuções normais.

Aviso de build registrado (não bloqueia): CS8604 em NoteDocumentTests.cs:269
(Path.GetPathRoot pode ser nulo — cosmético no teste; a asserção do contrato não
depende disso).

## 2. Revisão do diff da rodada 5 (66ec6e3) — só fortalecimento

Diff lido asserção por asserção (git show 66ec6e3):

- Tests/FileIoTests.cs (NOVO, 3 testes): Move sobrescreve alvo existente
  (conteúdo "novo" lido do disco + origem sumiu); WriteAllBytesAsync grava bytes
  exatos (0x00/0xFF/0x10 round-trip); WriteAllText usa o encoding fornecido
  (bytes 1252 comparados contra Encoding.GetEncoding(1252).GetBytes — esperado
  independente da lógica de produção). Registro do CodePagesEncodingProvider no
  construtor (independente de ordem — correção do defeito do próprio teste novo,
  asserção inalterada, produção intocada).
- Tests/NoteDocumentTests.cs: Contains("binário") → Assert.Equal da mensagem
  EXATA (更强); Contains("100 MB") → Assert.Equal exato (mais forte); +StartsWith
  do prefixo estável nos 2 testes que antes eram NotNull-only (mais fortes);
  +SaveToPath_TwiceToTheSamePath (sequência ["write:tmp","move"] nas DUAS
  gravações + conteúdo "segundo" do disco); +SaveToPath_WithARootPath (contrato
  False + LastError + prefixo, caminho portável via GetPathRoot).
- Tests/SlinkyNotes.Avalonia.Tests/ThemeServiceTests.cs: esperado derivado de
  ThemePalette.* → RGB LITERAIS por tema. Verificação independente desta
  auditoria: os 14 literais conferem com ThemePalette.cs:14-95 (DarkDracula e
  LightYellowish, 7 papéis cada). O teste não chama mais a lógica que verifica.

Nenhuma asserção removida, trocada por mais fraca, skip ou tolerância aumentada.
Contagem de Ignorado: 0 em todas as execuções.

## 3. Mutação independente (worktree %TEMP%\opencode\r5-mut @e0c715a, removido ao final)

ATENÇÃO metodológica: a 1ª tentativa do mutante de mensagem pinada foi APLICADA COM
FALHA (PowerShell 5.1 leu UTF-8 como ANSI; git diff vazio) — o "verde" resultante
foi DESCARTADO e a mutação refeita via Python UTF-8 explícito. Resultados abaixo
são todos com diff git confirmado no worktree.

| # | Mutante | Mutação | Resultado |
|---|---|---|---|
| R5-M1 | NoteDocument.cs WriteBytesSafeAsync | R4-M7 re-checado: alvo existente → escrita direta (bypass tmp+rename) | MORTO — SaveToPath_TwiceToTheSamePath vermelho na linha 255 (asserção de forma da 2ª gravação) |
| R5-M2 | FileIo.cs:32 | SystemFileIo.Move overwrite: true → false | MORTO — Move_OverwritesAnExistingTarget vermelho (IOException em FileIoTests.cs:45); 2/3 FileIoTests verdes (os outros 2 não dependem de alvo existente) |
| R5-M3 | NoteDocument.cs:164 (à escolha do auditor) | Mensagem pinada alterada na produção ("documento de texto" → "documento de teste") | MORTO — Open_BinaryContent_IsRejectedWithError vermelho na linha 86 (Assert.Equal exato) |
| R5-M4 | NoteDocument.cs:233-236 (exploratório) | REMOVER a guarda de caminho inválido | SOBROEVVEU (16/16 NoteDocumentTests verdes) — PROVAS DE EQUIVALÊNCIA: SaveToPathAsync normaliza com Path.GetFullPath (NoteDocument.cs:202), então a guarda só dispara em caminho raiz; nesse caso o fallback de escrita direta na raiz também falha e a exceção que chega ao LastError é a da escrita direta — a mensagem/exceção da guarda NUNCA é observável pela API pública. Mutante equivalente por evidência (experimental + argumental), registrado como atenuação (§6.1), não como falha de teste. |

Amostra da rodada: 3/3 não-equivalentes mortos um a um; 1 equivalente provado.
Histórico do ciclo: TODOS os sobreviventes conhecidos estão mortos e re-verificados
(R4-M7 re-checado nesta auditoria como R5-M1; MU4, R3-M3, R3-M5, fallback de
sucesso, load-persist — rodadas 1-4). Amostra combinada do ciclo: fase 3 (7) +
rodada 1 (6) + rodada 3 (7) + rodada 4 (7) + rodada 5 (4) = 31 mutantes; zero
sobreviventes não-equivalentes em aberto.

## 4. Tabela da rubrica (fechamento)

| # | Critério | Máx | Obtido | Evidência |
|---|------|---|---|
| 1 | Comportamentos críticos e altos | 25 | 25 | Rodada 4 valia 24 (−1: atomicidade em overwrite-save, R4-M7 vivo). FECHADO: SaveToPath_TwiceToTheSamePath (NoteDocumentTests.cs:238-257) + FileIoTests.Move_OverwritesAnExistingTarget; mutantes R5-M1 e R5-M2 mortos um a um (§3). Todos os itens críticos do mapa de risco (estado.md 1-11) com feliz+erro+limite. |
| 2 | Força das asserções | 20 | 20 | Rodada 4 valia 17 (−3: esperado derivado da produção, Contains, NotNull-only). As 3 corrigidas: literais RGB verificados contra ThemePalette.cs independentemente (§2); mensagens exatas pinadas — mutante R5-M3 morto (§3); NotNull-only + StartsWith do contrato. Sem tautologia/mock-do-próprio/async-sem-await. Resíduo cosmético registrado (§6.2): ThemeServiceTests.cs:136,220,224 ainda derivam esperado de ThemePalette em asserções secundárias (os primários dos mesmos testes são literais ou NotEqual com hex). |
| 3 | Mutação | 20 | 20 | §3: 3/3 mutantes não-equivalentes mortos + 1 equivalente provado; todos os sobreviventes históricos do ciclo mortos (R4-M7 re-checado por este auditor). Amostra combinada 31 mutantes, 0 sobreviventes não-equivalentes em aberto; módulos críticos ≥ 85%. |
| 4 | Níveis de teste | 10 | 8 | Sem mudança estrutural: unitário (468), integração WinRT real isolada (8), UI headless Avalonia (89), comando único verificado (§1), e2e PS1 manual (Tests/automation). Impressão N/A (hardware/CUPS, justificado). Surface WinUI aposentada com decisão documentada (decisoes.md) + equivalentes. Restam (−2): nenhum E2E automatizado no CI (UIA no app instalado é interativo por natureza); até a release Avalonia o produto publicado (WinUI) é coberto só por espelho+integração+manual. DECISÃO DE PRODUTO/HARDWARE, não de teste (§7). |
| 5 | Entradas difíceis | 10 | 10 | Rodada 4 valia 9 (−1: caminho inválido no save sem teste). FECHADO: SaveToPath_WithARootPath (NoteDocumentTests.cs:260-272) cobre a categoria entrada inválida no save (contrato False+LastError+prefixo, caminho portável). Mantém-se o resto: binário/100 MB/0 bytes/ausente, JSON corrompido, concorrência, unicode/CJK, encoding 1252 direto no seam (FileIoTests). |
| 6 | Determinismo | 5 | 5 | Core 468 ×3, Avalonia 89 ×3, Integration 8 ×3 verdes (§1); sequencial forçado (AssemblyInfo.cs); sem sleep fixo; settings.json estável hash+mtime por MEDIÇÃO (§1); ordem aleatória: xUnit não randomiza (N/A à ferramenta). |
| 7 | Manutenção | 5 | 4 | Nomes cenário+resultado, dublês documentados, comentários justificando regra 6/atomicidade; FileIoTests limpo. Restam (−1, aceitos como cosméticos desde rodada 3/4): Pump/Press/Click duplicados entre classes, RecordingFileIo ×2 (formas diferentes), PT-BR/EN mistos, FileIoTests.cs sem newline final. Item 4 do §8 da rodada 4 (cheiros) não executado na rodada 5 — opcional/cosmético. |
| 8 | Execução automática | 5 | 5 | tests.yml:27 (windows) e :57 (ubuntu, -SkipIntegration) rodam ./scripts/run-tests.ps1 — o MESMO comando verificado 3× localmente (§1); gatilho push/PR; script sai ≠0 na primeira falha (run-tests.ps1:24-27). |

Soma bruta: 25+20+20+8+10+5+4+5 = 97/100 → 9,7 (piso, uma casa decimal).

## 5. Travas

| Trava | Aplicada? | Avaliação |
|---|---|---|
| Teste afrouxado / skip novo / produção alterada SEM autorização → 0 | NÃO | Rodada 5 é só-de-teste (diff 66ec6e3: 3 arquivos em Tests/, zero produção — verificado no --stat e linha a linha); todas as mudanças de asserção são fortalecimento (§2); Ignorado: 0. |
| Suíte não executada → sem nota | NÃO | As 3 suítes executaram 3× (§1). Superfície WinUI: aposentadoria formal documentada (decisoes.md) com equivalentes — decisão herdada mantida. |
| Teste falhando → teto 5 | NÃO | 468+89+8 ×3 verdes (§1); as únicas falhas observadas foram as INTENCIONAIS dos mutantes (§3). |
| Comportamento crítico sem teste → teto 6 | NÃO | Todos os itens críticos cobertos com teste direto; o último ramo descoberto (overwrite-save atômico) foi fechado nesta rodada com mutante morto. |
| Mutação nem por ferramenta nem manual → teto 7 | NÃO | 4 mutantes manuais nesta auditoria (§3) + histórico do ciclo (27 anteriores). |
| Teste instável → teto 6 | NÃO | 3 execuções verdes por suíte; 0 flakes; settings.json estável por medição (§1). |

## 6. Testes que passariam com a implementação errada (resíduos finais)

1. BAIXA (atenuação registrada, mutante PROVADO equivalente): R5-M4 — remoção da
   guarda de caminho inválido (NoteDocument.cs:233-236) sobrevive porque a guarda
   só é atingível em caminho raiz (GetFullPath normaliza o resto) e o fallback de
   escrita direta falha com o MESMO contrato externo. SaveToPath_WithARootPath
   trava o contrato (False+LastError+prefixo), não a guarda em si. A guarda é
   defesa em profundidade cujo comportamento é indistinguível pela API pública.
2. COSMÉTICO: ThemeServiceTests.cs:136,220,224 derivam esperado de ThemePalette
   em asserções secundárias (primários são literais); Pump/Press/Click e
   RecordingFileIo duplicados; PT-BR/EN mistos; FileIoTests.cs sem newline final.
3. ESTRUTURAL (decisão de produto, ver §7): critério 4 (−2).

Nenhum teste sobrevive a um mutante NÃO-equivalente.

## 7. Resíduos finais aceitos (decisão de produto, não de teste)

- Critério 4 (−2): (a) E2E automatizado no CI exigiria app empacotado/runner
  interativo (UIA no app instalado é manual por natureza — Tests/automation/*.ps1
  existem e são executados manualmente com evidência registrada nas correções);
  (b) até a release Avalonia, a superfície WinUI publicada é coberta por
  IntegrationTests (WinRT real) + espelho Avalonia headless + automação manual —
  aposentadoria formal em decisoes.md com rota de reversão documentada.
- Critério 7 (−1): cheiros cosméticos listados em §6.2 (aceitos desde rodada 3/4).
- Impressão: N/A (hardware/CUPS) com justificativa no mapa de risco.

## 8. Nota oficial e recomendação de parada

**NOTA OFICIAL DE FECHAMENTO (RODADA 5): 9,7** — bruta 97/100, piso, sem travas.
(Histórico: Fase 3: 5; rodada 1: 8; rodada 3: 8,6; rodada 4: 9,0; rodada 5: 9,7.)

A rodada 5 cumpriu exatamente a expectativa do §8 da rodada 4 (9,7-9,8): os itens
1-3 (overwrite-save, caminho inválido, fraquezas herdadas) executados só-de-teste,
todos com mutante morto ou fortalecimento verificado.

RECOMENDAÇÃO: **PARAR O CICLO.** O residual (0,3) é 100% estrutural/decisão do
usuário (§7): E2E automatizado no CI e superfície WinUI até a release Avalonia.
Não há mais mutante sobrevivente não-equivalente, nenhuma fraqueza de asserção
não cosmética, nenhuma lacuna de categoria de entrada. Forçar além de 9,7 exigiria
inflar nota sem evidência nova — a skill trata parada dependente do usuário como
ponto de parada legítimo.

## 9. Reprodução

    powershell -File scripts\run-tests.ps1                                                       # 468+89+8, x3
    python <skill>/scripts/integridade.py check                                                   # 8 violações/7 alertas (§10)
    # isolamento (regra 6):
    $f = "$env:APPDATA\SlinkyNotes\settings.json"; (Get-FileHash $f).Hash; (Get-Item $f).LastWriteTimeUtc
    # mutação (exemplo R5-M1, worktree em HEAD; usar Python UTF-8 para editar — PS 5.1 corrompe acentos):
    git worktree add --detach %TEMP%\opencode\r5-mut HEAD
    # NoteDocument.cs WriteBytesSafeAsync: inserir no topo do try
    #   if (File.Exists(targetPath)) { await io.WriteAllBytesAsync(targetPath, bytes); return; }
    dotnet test %TEMP%\opencode\r5-mut\Tests\SlinkyNotes.Tests.csproj -c Release --filter "FullyQualifiedName~SaveToPath_TwiceToTheSamePath"   # VERMELHO
    git -C %TEMP%\opencode\r5-mut checkout -- .
    git worktree remove %TEMP%\opencode\r5-mut --force

## 10. integridade.py check — veredito

Saída: 8 violações, 7 alertas (exit 1). NENHUMA invalida a rodada — MESMA lista
adjudicada da rodada 4 (relatorio-rodada4.md §10), conferida linha a linha:
ThemeService.cs (pré-autorizado rodada 1), NoteDocument/SettingsStore.cs (seam
rodada 4 autorizado), UITests removidos (rota B pré-aprovada, decisoes.md),
alertas de MainWindowTests/MessageDialogTests (follow-up a7bc4ba revisado na
rodada 3), tests.yml/SlinkyNotes.csproj (comando único de CI), FileIo.cs (o seam).
A rodada 5 NÃO adicionou nenhuma linha nova à lista: o diff 66ec6e3 toca só
arquivos de teste (o alerta "teste existente editado: ThemeServiceTests" já existia
na rodada 4 e foi re-revisado aqui: §2, fortalecimento).
