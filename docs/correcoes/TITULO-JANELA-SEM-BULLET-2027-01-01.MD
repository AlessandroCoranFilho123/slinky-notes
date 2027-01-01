# Título da janela sem o marcador `•` de não salvo (01/01/2027)

## Sintoma

No Linux real (Zorin OS 18.2, GNOME/Wayland + XWayland), o título da janela do
app aparecia como `Sem título ܁ - Slinky Notes` — um glifo estranho no lugar do
marcador de não salvo — e o usuário determinou que o título do sistema deve ser
sempre `Sem título - Slinky Notes` (e, para arquivos, `arquivo.txt - Slinky Notes`),
sem o `•`.

## Causa raiz

- `NoteDocument.DisplayName` retorna `(FileName ?? "Sem título") + (IsDirty ? " •" : "")`
  (marcador U+2022). `MainWindow.UpdateWindowTitle` montava o título do SO com
  `page.NoteDisplayName`, então o `•` ia junto para `Window.Title`.
- No Linux, o frame da janela X11 é desenhado pelo **servidor**
  (`mutter-x11-frames`), não pelo Avalonia: é ele quem renderiza o título na
  decoração, com a fonte/template do GNOME (neste ambiente, título em
  Inter Bold 10). A fonte/fallback desse processo não renderiza o `•` como o
  Avalonia renderiza dentro do app (o pill da aba usa a fonte do app e mostra o
  mesmo `•` corretamente).
- Evidência de que o texto estava correto e o problema é renderização do frame:
  `xprop -id <janela> _NET_WM_NAME` devolvia os bytes UTF-8 corretos
  (`Sem título ` + `E2 80 A2` = U+2022 + ` - Slinky Notes`). Não era
  codificação nem string corrompida.
- Além do glifo, o título do SO mudava a cada tecla (entrada/saída do estado
  sujo), ruído desnecessário para taskbar/Alt-Tab.

## Decisão de produto

O marcador de não salvo continua existindo **só no pill da aba**, renderizado
pelo Avalonia (mesmo lugar onde o WinUI mostrava o indicador na aba). O título
da janela (taskbar/Alt-Tab/decorção do sistema) passa a levar apenas o nome
limpo do documento.

## Correção

- `SlinkyNotes.Avalonia/MainWindow.axaml.cs` (`UpdateWindowTitle`): troca
  `page.NoteDisplayName` por `page.NoteTitle` (propriedade que já existe em
  `NotePage`: `noteModel.FileName ?? "Sem título"`). O `DisplayName` do
  `NoteDocument` e o pill da aba não mudam.
- O handler de `PropertyChanged(DisplayName)` permanece: ele também cobre a
  troca de `FileName` (Salvar como), que continua atualizando o título.
- O texto do diálogo "Alterações não salvas" segue usando
  `DisplayName.TrimEnd('•', ' ')` — inalterado.

## Testes

- `SaveViaPage_ClearsDirtyMarkerFromWindowTitle` renomeado para
  `SaveViaPage_ClearsDirtyMarkerFromTabPill_AndWindowTitleNeverHasMarker`:
  após digitar, o título continua `salvar.txt - Slinky Notes` e o pill mostra
  `salvar.txt •`; após salvar, o pill volta a `salvar.txt` e o título permanece
  limpo.
- Novo `DirtyUntitledNote_KeepsWindowTitlePlain_ButShowsBulletOnPill`: nota
  sem título suja → título `Sem título - Slinky Notes` e pill
  `Sem título •`. O teste descarta a aba suja ao final (padrão do
  `DirtyTabClose...`) para não vazar o diálogo/`DialogCoordinator` para os
  testes seguintes.
- Suítes no Linux (01/01/2027): Core **468/468**, Avalonia **91/91**.

## Evidência Linux real (X11/XWayland, XTest)

Instância isolada (XDG config/data temporários), teclas injetadas com
`XTestFakeKeyEvent` + `XSetInputFocus`:

- Antes de digitar: `_NET_WM_NAME = "Sem título - Slinky Notes"`.
- Depois de `x` + `ã` + `á` (nota suja):
  `_NET_WM_NAME` continua `"Sem título - Slinky Notes"` (sem bytes `E2 80 A2`)
  e o snapshot de recovery contém `xãá` — ou seja, o texto e o estado sujo
  funcionam; só o marcador saiu do título.

## Pacote instalado verificado (19:32)

Pacote `dist/SlinkyNotes-1.0.24-linux-x64.tar.gz` (e `.deb`) reconstruído do
commit da correção e reinstalado via `install.sh` em
`~/.local/share/SlinkyNotes` (merge sobre a instalação anterior; `Recovery/`,
`Pending/` e sessão do usuário preservados). Smoke do binário **instalado**,
com XDG config/data isolados: título inicial `Sem título - Slinky Notes`;
após `x` + `ã` + `á` via XTest, `_NET_WM_NAME` permanece
`Sem título - Slinky Notes` (sem `E2 80 A2`) e o snapshot contém `xãá`.

Relação: o marcador `•` já havia sido objeto de correção em
[`CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD`](CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD)
(quando ficava preso após salvar por causa de `PropertyChanged` fora da UI
thread). Este registro não reverte essa correção: o marshal para a UI thread
continua valendo para pill, título e menus; apenas o título deixou de exibir
o marcador.
