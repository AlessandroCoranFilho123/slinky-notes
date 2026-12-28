# Roteiro de smoke test da interface

Este roteiro valida comportamentos que os testes headless não conseguem observar. Execute-o em uma instalação MSIX funcional do SlinkyNotes e registre a data, a versão do Windows, a arquitetura e o resultado de cada cenário. Não marque um cenário como aprovado apenas porque o teste unitário correspondente passou.

## Preparação

- Instalar e iniciar o pacote MSIX em uma máquina Windows com Windows App SDK funcional.
- Usar inicialmente o tema Claro Padrão e uma janela sem diálogos abertos.
- Preparar um arquivo de texto com pelo menos três linhas e palavras repetidas.
- Para os cenários de recovery e múltiplos processos, anotar os PIDs das janelas.

## 1. Edição, caret e cliques

- [x] **Barra de status do editor** (linha dedicada abaixo do editor): valores corretos em cada situação e sem sobrepor o texto nem ser cortado na borda. **PASS 11/11/2026** — automatizado em `Tests/automation/statusbar.ps1` com fotos em `docs/smoke-fotos/2026-11-11/`: novo doc `Ln 1, Col 1 · UTF-8 · CRLF · 0 caracteres`; digitação `Ln 2, Col 4 · … · 13 caracteres` (13 = 9 + CR + 3: o TextBox WinUI insere `\r` no Enter); arquivo LF `· UTF-8 · LF ·`; arquivo Windows-1252 `· Windows-1252 ·` (acentos corretos); arquivo >2 MB sem `Ln/Col` mas com contagem (`UTF-8 · CRLF · 4.465.000 caracteres`); legível no tema escuro (`06-tema-escuro.png`).
- [ ] Abrir uma aba vazia e digitar imediatamente, sem clicar no editor. O texto deve aparecer na primeira linha.
- [ ] Pressionar `Enter` duas vezes, digitar texto nas três linhas e clicar em posições diferentes de cada linha. O caret deve seguir o ponto clicado, sem saltar para o final do documento.
- [ ] Dar duplo clique em uma palavra. Somente essa palavra deve ser selecionada.
- [ ] Clicar na área visual abaixo da última linha. O editor deve receber foco sem criar linhas, alterar o texto ou deslocar o caret de forma inesperada.
- [ ] Clicar fora do editor e voltar a clicar no texto. A edição deve continuar normalmente.
- [ ] Usar `Ctrl+Z` e `Ctrl+Y` após edições e substituições. O histórico nativo deve permanecer utilizável.

## 2. Navegação por teclado e indicador de foco

- [ ] Sair do editor com `Tab`, percorrer os controles e retornar ao editor somente pelo teclado.
- [ ] Confirmar que o editor apresenta o sublinhado de foco na cor de destaque ao receber foco por teclado.
- [ ] Retirar o foco e devolvê-lo com o mouse. O clique não deve apagar texto nem exigir um segundo clique para editar.
- [ ] Repetir a navegação nos cinco temas. O indicador deve permanecer visível sobre cada superfície.
- [ ] Abrir a busca com `Ctrl+F` e percorrer campo, botões e opções com `Tab` e `Shift+Tab`. A ordem deve ser previsível e o foco deve permanecer identificável.

## 3. Busca e substituição

- [ ] Abrir a busca com texto selecionado no editor. O campo deve receber a seleção e manter o foco.
- [ ] Digitar um termo incrementalmente. O foco deve permanecer no campo enquanto as ocorrências são atualizadas.
- [ ] Usar `Enter`, **Próximo** e **Anterior**, incluindo o retorno à primeira/última ocorrência.
- [ ] Abrir **Localizar e substituir**, alternar **Maiúsc/minúsc**, substituir uma ocorrência e depois todas.
- [ ] Fechar a busca com `Esc`. O foco deve retornar ao editor, preservando um caret ou seleção válidos.

## 4. Atalhos e fechamento

- [ ] Validar `Ctrl++` e `Ctrl+-` no teclado principal e no numérico, além de `Ctrl+0` e `Ctrl+NumPad0`.
- [ ] Validar `Ctrl+N`, `Ctrl+O`, `Ctrl+S`, `Ctrl+Shift+S`, `Ctrl+W`, `Ctrl+F`, `Ctrl+H` e `Ctrl+P`.
- [x] Deixar o mouse parado sobre a barra de título/áreas sem controles não pode exibir tooltip de acelerador ("Ctrl+N" flutuando). **PASS 11/11/2026** — automatizado em `Tests/automation/accelerators.ps1` (pixel-diff da captura com margem: 457 px no 1.0.7.0 com defeito → 0 px no 1.0.8.0; atalhos vivos verificados no mesmo script). Causa raiz em `docs/correcoes/ATALHOS-TOOLTIP-2026-11-11.MD`.
- [ ] Modificar uma nota e abrir a confirmação de fechamento. Enquanto o diálogo estiver aberto, atalhos não devem executar comandos na janela ao fundo.
- [ ] Testar separadamente salvar, descartar e cancelar. Cancelar deve manter a aba e o conteúdo modificados.

## 5. Sessão, recovery e dois processos

- [x] Abrir diferentes `.txt` pelo Explorer concentra tudo em abas **na mesma janela** (single-instancing); **Nova janela** continua criando janelas de propósito. **PASS 17/11/2026** — automatizado em `Tests/automation/single-instance.ps1`: abrir `a.txt` e `b.txt` pela rota FUA → 1 processo, 2 abas (foto `docs/smoke-fotos/2026-11-17/single-instancia-abas.png`); Nova janela → 2 processos. Causa raiz e armadilhas em `docs/correcoes/JANELA-UNICA-ABAS-2026-11-17.MD`.
- [ ] Abrir duas janelas por **Nova janela**, anotar os PIDs e manter arquivos diferentes abertos em cada uma.
- [ ] Fechar normalmente apenas uma janela. A outra deve continuar editável e sua sessão/recovery não deve ser apagado.
- [ ] Encerrar os dois processos e reabri-los. Cada sessão deve restaurar somente os documentos do processo correspondente, sem duplicar abas.
- [ ] Em uma nova janela, criar conteúdo não salvo, aguardar o autosave e encerrar o processo sem confirmação. Ao reabrir, o conteúdo deve ser recuperado uma única vez.
- [ ] Repetir com duas janelas ativas para confirmar que snapshots de um PID não são consumidos nem removidos pelo outro.
- [x] Com duas janelas abertas, trocar o tema em uma e ativar a outra. A segunda deve adotar o tema trocado ao receber foco (sincronização por re-leitura da configuração compartilhada; `ThemeSync` coberto por testes headless). **PASS 10/11/2026** — automatizado em `Tests/automation/theme-sync.ps1`: B trocou para Escuro Padrão (fundo pixel-exato `1E1E1E`) e A, ao ser ativada, adotou o mesmo fundo pixel-exato.

- [x] **Hover das abas sem flash azul** em claro e escuro (incl. close button e botão "+"). **PASS 18/11/2026** — automatizado em `Tests/automation/tab-hover.ps1` (CopyFromScreen, 8 áreas × 2 temas, 0 pixels azul-accent; fotos em `docs/smoke-fotos/2026-11-18/escuro-*` e `claro-*`). Causa: recursos WinUI de estados não sobrescritos resolviam para accent do sistema — `AplicarRecursosAba` aplica agora todos os recursos do template.

## 6. Associação de arquivos

- [x] Abrir um `.txt` via SlinkyNotes pelo shell. **PASS 10/11/2026** — E2E automatizado: `ShellExecuteEx` com o ProgId do pacote (`AppXhawrr43…`, registrado em `HKCU\SOFTWARE\Classes\.txt\OpenWithProgids`) abriu o arquivo em aba com o título `slinkynotes-fua-teste.txt - SlinkyNotes` (rota idêntica a "Abrir com > SlinkyNotes"; ver `docs/correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD`). Nuance: registrar a associação adiciona o SlinkyNotes à lista "Abrir com" — torná-lo o aplicativo **padrão** do `.txt` é uma escolha do usuário no Explorer/Configurações (o `UserChoice` é protegido pelo sistema e não pode ser automatizado). O duplo clique físico com o SlinkyNotes definido como padrão segue como confirmação visual manual.

## 7. Tema e impressão

- [x] Com várias abas abertas, percorrer todos os temas. Todas as abas, inclusive a não selecionada, devem adotar a paleta ao serem exibidas — e o "x" deve misturar com o fundo da aba, mostrar a cor de hover apenas com o mouse sobre ele e voltar ao fundo quando o mouse sai. **PASS 20/11/2026** — automatizado em `Tests/automation/tab-hover.ps1` como **matriz 5×5 de transições** (25 de→para, 3 abas garantidas via UIA, geometria via `BoundingRectangle`): hover na aba não selecionada (header vira cor de hover e o "x" mistura), hover no "x" de ambas (cor de hover visível), **pós-leave** ("x" igual ao header, tolerância ±5), botão "+" normal/hover, fundo do strip; 0 px azul-sistema, 0 px de resíduo do tema anterior; fotos em `docs/smoke-fotos/2026-11-20/`. Movimento do cursor via `mouse_event` ABSOLUTE (WM_POINTER — `SetCursorPos` não dispara hover no WinUI 3). Correção do "x" sempre ativo + armadilhas de automação em `docs/correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD`.
- [ ] Verificar texto, texto secundário, superfícies, estados hover e indicador de foco em cada tema.
- [ ] Abrir a impressão com texto claro e escuro, conferir foreground legível, margens, orientação, escala, quebra de palavras longas e ausência de páginas em branco indevidas.


## Registro do resultado

Rodadas concluídas (datas, versões, pacotes e evidências): ver
[`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD).
