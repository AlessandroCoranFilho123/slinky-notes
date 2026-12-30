# Roteiro de smoke test da interface

> **Escopo (29/12/2026):** este roteiro se aplica ao app **WinUI 3 legado**
> (`SlinkyNotes/`), cujo pacote MSIX não é mais publicado nem está instalado na
> máquina do Alessandro desde a adoção do app Avalonia como único produto. A
> cobertura atual do produto é a suíte headless `Tests/SlinkyNotes.Avalonia.Tests`
> e o roteiro fica como referência histórica/reuso caso o WinUI volte a ser
> empacotado.

Este roteiro valida comportamentos que os testes headless não conseguem observar. Execute-o em uma instalação MSIX funcional do SlinkyNotes e registre a data, a versão do Windows, a arquitetura e o resultado de cada cenário. Não marque um cenário como aprovado apenas porque o teste unitário correspondente passou.

## Preparação

- Instalar e iniciar o pacote MSIX em uma máquina Windows com Windows App SDK funcional.
- Usar inicialmente o tema Claro Padrão e uma janela sem diálogos abertos.
- Preparar um arquivo de texto com pelo menos três linhas e palavras repetidas.
- Para os cenários de recovery e múltiplos processos, anotar os PIDs das janelas.

## 1. Edição, caret e cliques

- [x] **Barra de status do editor** (linha dedicada abaixo do editor): valores corretos em cada situação e sem sobrepor o texto nem ser cortado na borda. **PASS 11/11/2026** — automatizado em `Tests/automation/statusbar.ps1` (6 cenários); evidência na rodada de 11/11 de [`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD).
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
- [x] Deixar o mouse parado sobre a barra de título/áreas sem controles não pode exibir tooltip de acelerador ("Ctrl+N" flutuando). **PASS 11/11/2026** — automatizado em `Tests/automation/accelerators.ps1` (pixel-diff 457→0 px); evidência na rodada de 11/11 de [`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD); causa raiz em [`correcoes/ATALHOS-TOOLTIP-2026-11-11.MD`](correcoes/ATALHOS-TOOLTIP-2026-11-11.MD).
- [ ] Modificar uma nota e abrir a confirmação de fechamento. Enquanto o diálogo estiver aberto, atalhos não devem executar comandos na janela ao fundo.
- [ ] Testar separadamente salvar, descartar e cancelar. Cancelar deve manter a aba e o conteúdo modificados.

## 5. Sessão, recovery e dois processos

- [x] Abrir diferentes `.txt` pelo Explorer concentra tudo em abas **na mesma janela** (single-instancing); **Nova janela** continua criando janelas de propósito. **PASS 17/11/2026** — automatizado em `Tests/automation/single-instance.ps1`; evidência na rodada de 17/11 de [`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD); causa raiz e armadilhas em [`correcoes/JANELA-UNICA-ABAS-2026-11-17.MD`](correcoes/JANELA-UNICA-ABAS-2026-11-17.MD).
- [ ] Abrir duas janelas por **Nova janela**, anotar os PIDs e manter arquivos diferentes abertos em cada uma.
- [ ] Fechar normalmente apenas uma janela. A outra deve continuar editável e sua sessão/recovery não deve ser apagado.
- [ ] Encerrar os dois processos e reabri-los. Cada sessão deve restaurar somente os documentos do processo correspondente, sem duplicar abas.
- [ ] Em uma nova janela, criar conteúdo não salvo, aguardar o autosave e encerrar o processo sem confirmação. Ao reabrir, o conteúdo deve ser recuperado uma única vez.
- [ ] Repetir com duas janelas ativas para confirmar que snapshots de um PID não são consumidos nem removidos pelo outro.
- [x] Com duas janelas abertas, trocar o tema em uma e ativar a outra. A segunda deve adotar o tema trocado ao receber foco (sincronização por re-leitura da configuração compartilhada; `ThemeSync` coberto por testes headless). **PASS 10/11/2026** — automatizado em `Tests/automation/theme-sync.ps1` (pixel-exato); evidência na rodada de 10/11 de [`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD).
- [x] **Hover das abas sem flash azul** em claro e escuro (incl. close button e botão "+"). **PASS 18/11/2026** — automatizado em `Tests/automation/tab-hover.ps1` (0 pixels azul-accent); evidência na rodada de 18/11 de [`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD); causa e supersessão pela matriz de 20/11 em [`correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD`](correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD).

## 6. Associação de arquivos

- [x] Abrir um `.txt` via SlinkyNotes pelo shell. **PASS 10/11/2026** — E2E automatizado (`ShellExecuteEx` + ProgId do pacote); evidência na rodada de 10/11 de [`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD); causa raiz e rota em [`correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD`](correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD). Nuance: a associação adiciona o app à lista "Abrir com"; torná-lo o **padrão** do `.txt` é escolha do usuário (`UserChoice` protegido pelo sistema, não automatizável) — o duplo clique físico com o padrão definido segue como confirmação visual manual.

## 7. Tema e impressão

- [x] Com várias abas abertas, percorrer todos os temas. Todas as abas, inclusive a não selecionada, devem adotar a paleta ao serem exibidas — e o "x" deve misturar com o fundo da aba, mostrar a cor de hover apenas com o mouse sobre ele e voltar ao fundo quando o mouse sai. **PASS 20/11/2026** — automatizado em `Tests/automation/tab-hover.ps1` como **matriz 5×5 de transições** (hovers reais via `mouse_event`; geometria via UIA); evidência e armadilhas de automação na rodada de 20/11 de [`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD); design e correção do "x" em [`correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD`](correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD).
- [ ] Verificar texto, texto secundário, superfícies, estados hover e indicador de foco em cada tema.
- [ ] Abrir a impressão com texto claro e escuro, conferir foreground legível, margens, orientação, escala, quebra de palavras longas e ausência de páginas em branco indevidas.


## Registro do resultado

Rodadas concluídas (datas, versões, pacotes e evidências): ver
[`arquivados/SMOKE-UI-RODADAS.MD`](arquivados/SMOKE-UI-RODADAS.MD).
