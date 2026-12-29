# Relatorio da Fase 3 — Auditoria de testes SlinkyNotes

Auditor: subagente auditor-testes (independente). Data: 28/12/2026. Git: 00696ce, arvore limpa (apenas .test-audit/ untracked).
Nenhum arquivo de producao ou teste foi alterado nesta auditoria.

## 1. Execucao das suites (evidencia)

| Suite | Comando | Resultado |
|---|---|---|
| Core (Tests/SlinkyNotes.Tests) | `dotnet test Tests/SlinkyNotes.Tests.csproj -c Release` | Aprovado 416/416 (96 ms) — 3 execucoes seguidas verdes |
| Avalonia headless | `dotnet test Tests/SlinkyNotes.Avalonia.Tests/... -c Release` | Aprovado 84/84 (33 s) — 3 execucoes seguidas verdes |
| Integracao WinRT | `dotnet test Tests/SlinkyNotes.IntegrationTests -c Release` | Aprovado 8/8 (667 ms) — 3 execucoes seguidas verdes |
| UITests WinUI | `dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64` | ANULADA: COMException 0x80040154 (REGDB_E_CLASSNOTREG) em `WinRT.ActivationFactory.ManifestFreeGet` ao ativar `Microsoft.UI.Xaml.Application` no testhost (UITestFixture.cs:43). Reproduzido nesta auditoria. |

`integridade.py check`: "0 violacao(oes), 0 alerta(s)".

## 2. Tabela da rubrica

| # | Criterio | Pontos | Nota | Evidencia |
|---|----------|--------|------|-----------|
| 1 | Comportamentos criticos e altos | 25 | 11 | Coberto: codec de encoding/BOM/EOL (TextFileCodecTests.cs:13-136), busca (TextSearchTests.cs), policies (PersistenceTests.cs:105-128), open/save basico do documento (AvaloniaUiTest.cs:52-61, NotePageTests.cs:397-413), dialogs (MessageDialogTests.cs, PrintSettingsDialogTests.cs), recovery WinRT (ConcurrencyTests.cs:46-144). SEM TESTE DIRETO (grep `RecoveryStore|SessionStore|RecentFilesStore|SingleInstanceCoordinator|MaxFileSizeBytes|WriteBytesSafeAsync` em Tests/ = 0 resultados): RecoveryStore/SessionStore/RecentFilesStore/SingleInstanceCoordinator do Core; NoteDocument save preservando 1252/BOM/EOL originais (NoteDocument.cs:191-193 — mutacao para `Encode(Text, Utf8, ...)` passaria verde); limite 100 MB (NoteDocument.cs:137-148); rejeicao binaria no caminho do documento (NoteDocument.cs:150); fallback WriteBytesSafeAsync (NoteDocument.cs:230-248). |
| 2 | Forca das assercoes | 20 | 14 | Positivas: valores exatos/bytes (TextFileCodecTests.cs:74,82-83), `Assert.Same` em pinceis estaveis (ThemeServiceTests.cs:57-63), resultado+estado do host em dialogs (MessageDialogTests.cs `Assert.True(task.IsCompleted); task.GetAwaiter().GetResult(); Assert.Equal(...); Assert.False(host.IsOpen)`), `Assert.False(task.IsCompleted)` no Enter sem default. NEGATIVAS: (a) commit 1d3f3d7 REMOVEU `AccentButton_ForegroundKeepsAAContrast_InEveryTheme` (loop WCAG AA >= 4.5 em todos os temas via `SystemAccent.ContrastRatio(AccentButtonFill, AccentButtonForeground)`) e o substituiu por teste sobre azul fixo #0078D4 (ThemeServiceTests.cs:210-220) — o foreground real de NENHUM tema e verificado contra AA; AGENTS.md exige "AA e requisito"; (b) mesmo commit removeu `DialogBrushes_FollowSystemGroups_NotTheAppPalette` (#202020/#F3F3F3, alphas 13/77/102) e `AccentButton_FillDiffersBetweenLightAndDarkGroups` sem reposicao, embora os pinceis continuem em producao (ThemeService.cs:100-120) e em uso (DialogHost.axaml:14-24); (c) ThemeServiceTests.cs:65-71 compara brush com `ThemePalette.X(target)` — esperado calculado com a logica de producao (mitigado por ThemePaletteTests.cs:23-83 que fixa RGB literal); (d) MainWindowTests.cs:287 nome promete foco ("SecondCallFocusesExistingTab") mas nao assera foco/aba ativa. |
| 3 | Mutacao | 20 | 0 | Nenhuma mutacao executada: sem Stryker/coverlet no repo e sem registro manual em .test-audit/ (estado.md:83-84 confirma "mutacao manual ... na Fase 4"). Sem evidencia = sem ponto. Trava aplicavel (teto 7) — inativa porque a nota ja e menor. |
| 4 | Niveis de teste | 10 | 7 | unitario (416), integracao WinRT (8), UI headless Avalonia (84), UI WinUI (UITests existem), e2e manual (Tests/automation PS1). Deducoes: UITests (produto WinUI PUBLICADO) nao rodam local nem no CI — tests.yml:28-41,69-73 roda apenas Tests+Integration+Avalonia; impressao Win32/CUPS sem teste (N/A declarado, hardware); e2e so manual. |
| 5 | Entradas dificeis | 10 | 8 | FuzzTests.cs: semente fixa 20261211 (linha 16), truncamento em toda posicao, mutacao de bit, JSON malformado/ninho 5000/lixo (136-178), unicode CJK/emoji (90). Vazio: TextFileCodecTests.cs:95-104. Concorrencia deterministica: ConcurrencyTests.cs R1/R2/R5. Falta: falha de I/O no save (fallback de WriteBytesSafeAsync), NoteDocument com erro de open/save (LastError so assertado em CreateFileNote), limite de tamanho. |
| 6 | Determinismo | 5 | 4 | 3 execucoes verdes em cada suite executavel (secao 1). Fuzz semeado. Avalonia WaitFor e polling com timeout, nao sleep fixo (AvaloniaUiTest.cs:96-109). Deducao: UITests/NotePageTests.cs:158-160 `page.Paste(); await Task.Delay(100)` — assincrono sem await + sleep fixo (cheiro da rubrica), em suite que nem executa. |
| 7 | Manutencao | 5 | 4 | Nomes cenario+resultado em geral (majoria), AAA claro, fixture isolada (AvaloniaUiTest.cs:29-34 AppServices em pasta temporaria, dispose limpa). Deducao: nome/assercao divergente (MainWindowTests.cs:287), testes de tema recalculando esperado (criterio 2c). |
| 8 | Execucao automatica | 5 | 4 | CI em push/PR: tests.yml:28-41 (Windows: 3 suites) e 69-73 (Linux: Core+Avalonia). Deducao: nao ha UM comando que rode tudo (AGENTS lista 2 comandos; UITests fora do CI). |

**Soma: 11+14+0+7+8+4+4+4 = 52/100 → NOTA 5,2** (piso para baixo, sem arredondar para cima).

## 3. Travas

| Trava | Aplicada? | Avaliacao |
|---|---|---|
| Suíte não executada | PARCIAL | UITests (WinUI, produto publicado) nao executa: limitacao de ambiente reproduzivel (REGDB_E_CLASSNOTREG no testhost, estado.md:90-94) — mas o CI tambem NUNCA as roda (tests.yml), o que parte para negligencia. Decisao: a trava invalida a nota da SUPERFICIE WinUI (sem nota para ela); a nota 5,2 cobre Core+Avalonia+IntegrationTests executados. |
| Comportamento crítico sem teste | SIM | RecoveryStore/SessionStore/SingleInstanceCoordinator/RecentFilesStore (Core) e preservacao de encoding no save sem teste → teto 6. Inativa (5,2 < 6). |
| Mutação nem por ferramenta nem manual | SIM | Teto 7. Inativa. |
| Teste afrouxado sem autorização | NAO INVALIDA A RODADA (decisao registrada) | 1d3f3d7 trocou assercao AA por outra mais fraca (criterio 2a). A baseline 00696ce ja continha a enfraquecimento; a trava "rodada invalida" vale para alteracoes do CICLO de auditoria, e esta rodada nao alterou nada. Registrado como achado P1 a corrigir na Fase 4. |

## 4. Isolamento (regra 6) — verificacao

- AvaloniaUiTest: ISOLADO. AppServices em `%TEMP%\slinkynotes-avalonia-tests\<guid>` (AvaloniaUiTest.cs:31-33), dispose apaga (157).
- ThemeServiceTests/MessageDialogTests: NAO isolado. `ThemeService.Instance` usa `AppServices.Default` = `AppPaths.Default` (AppServices.cs:15-16) e `Apply` grava `SaveTheme` (ThemeService.cs:214). Evidencia de que escreve de fato: `%APPDATA%\SlinkyNotes\settings.json` com LastWriteTime 28/12/2026 21:42 — minutos apos a ultima execucao desta auditoria. Dispose restaura o tema (ThemeServiceTests.cs:19-29), mas crash deixa tema do usuario errado. Correcao exige refatoracao de testabilidade (autorizacao do usuario, regra 2).

## 5. Testes que passariam com implementacao errada (amostra)

1. `SaveToPathAsync` codificando sempre UTF-8/LF sem BOM: nenhum teste falha (sem teste de preservacao de encoding; NoteDocument.cs:191-193).
2. `BestForeground` retornando cinza de baixo contraste: nenhum teste falha apos 1d3f3d7 (teste AA removido).
3. `DialogSmoke/DialogBorder/DialogContentOverlay` com alpha errado: nenhum teste falha (assercoes exatas removidas em 1d3f3d7).
4. RecentFilesStore cap 10 / bump: politica pura testada (PersistenceTests.cs:105-118), store nao — bug no store passaria.
5. RecoveryStore aceitando geracao obsoleta: IntegrationTests cobre RecoveryService WinUI (codigo separado); Core RecoveryStore intocado.

## 6. Top-5 lacunas para a Fase 4 (severidade)

1. **NoteDocument save/open: preservacao de 1252/BOM/EOL, limite 100 MB, rejeicao binaria, fallback de escrita** (critico — corrupcao de dados; mutantes 1-2 da secao 5 sobrevivem). Duvida: como testar 100 MB sem escrever 100 MB (arquivo esparso? refatoracao exige autorizacao).
2. **RecoveryStore (Core)**: gravacao atomica, invalidacao por geracao (R1/R2 ja provados so no RecoveryService WinUI), limpeza de .tmp, filtro de processo vivo.
3. **SessionStore + RecentFilesStore (Core)**: consumo de sessao de processo morto, cleanup tmp, dedupe; add/bump/cap-10/remove/resolve.
4. **Restaurar testes de contraste AA removidos em 1d3f3d7** (loop de todos os temas >= 4.5 sobre AccentButtonFill/AccentButtonForeground reais) e as assercoes exatas dos pinceis de dialogo — requisito declarado no AGENTS.md.
5. **SingleInstanceCoordinator (Core)** (lock exclusivo, pipe, fila resistente a JSON corrompido) + **isolamento do ThemeService em testes** (injecao de AppServices — exige autorizacao).

## 7. Duvidas

1. A enfraquecimento de 1d3f3d7 (teste AA removido) deve ser tratado como violacao que invalida rodada (trava 0) ou como achado P1 a corrigir na Fase 4? Adotei: achado P1, baseline preservada (a alteracao e anterior ao baseline 00696ce).
2. UITests WinUI: corrigir o host de teste (bootstrap do WindowsAppSDK / teste empacotado), adiciona-los ao CI, ou exclui-los formalmente com justificativa? Hoje somem silenciosamente do CI.
3. Limite 100 MB: ha requisito documental do numero exato (AGENTS/auditoria)? Testar exige arquivo de ~100 MB ou refatoracao para testabilidade (autorizacao necessaria).
4. ThemeService grava settings.json do usuario em teste — autorizar a refatoracao de injecao (regra 2 da skill)?
5. RecoveryStore (Core) e RecoveryService (WinUI) sao codigos separados com a mesma semantica? Se sim, o port dos testes deConcurrency para o Core e o caminho mais barato (confirmar com o dono do repo).

## 8. Reproducao

```
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release
dotnet test Tests/SlinkyNotes.IntegrationTests -c Release
dotnet test Tests/SlinkyNotes.UITests -c Release -p:Platform=x64   # anula: 0x80040154
python <skill>/scripts/integridade.py check
git show 1d3f3d7 -- Tests/SlinkyNotes.Avalonia.Tests/ThemeServiceTests.cs
```
