# Correções achadas no smoke Linux real (01/01/2027)

Dois defeitos encontrados ao abrir o app Avalonia num Linux real (Zorin OS 18.2,
GNOME/Wayland + XWayland) durante a validação de 01/01/2027
([`docs/AVALONIA.MD`](../AVALONIA.MD)). Ambos valem para Windows e Linux — são
de código compartilhado; o Linux foi onde apareceram porque foi o primeiro smoke
interativo real do app.

## 1. “Cancelar”/Esc no diálogo “Alterações não salvas” descartavam o texto

**Sintoma (Linux real)**: fechar a janela com uma aba suja abre o card
“Alterações não salvas” (Salvar / Não salvar / Cancelar). Clicar **Cancelar** ou
apertar **Esc** encerrava o app e descartava o texto — o esperado é cancelar o
fechamento e manter a aba com o texto (parity com o `ContentDialog` do WinUI).

**Causa raiz**: no WinUI o botão de fechar devolve `ContentDialogResult.None`, e
`ConfirmCloseNoteAsync` tratava `None` como “cancelar” (`return false`). No
porto Avalonia, o botão de fechar (`OkButton`, texto “Cancelar”) devolve
`DialogResult.Close` e o light dismiss (clique no smoke) devolve
`DialogResult.None` — dois resultados distintos. A checagem era apenas
`result is null or DialogResult.None`, então `DialogResult.Close` caía no
`return true` final (mesmo caminho do “Não salvar”) e a aba/janela fechavam
descartando. O teste headless antigo até documentava esse comportamento como
“parity”, mas a parity real do WinUI é cancelar.

**Correção** (`SlinkyNotes.Avalonia/MainWindow.axaml.cs`,
`ConfirmCloseNoteAsync`):

```csharp
// WinUI's ContentDialog returns ContentDialogResult.None for the close
// button ("Cancelar") as well as Esc; here the close button maps to
// DialogResult.Close and light dismiss to None — both cancel.
if (result is null or DialogResult.None or DialogResult.Close)
{
    return false;
}
```

**Testes** (`Tests/SlinkyNotes.Avalonia.Tests/MainWindowTests.cs`):
`DirtyTabClose_OpensTheDialogInsideTheMainWindowHost` reescrito para cobrir os
três caminhos — “Cancelar” (`OkButton`) mantém a aba e o texto; `Esc` mantém;
“Não salvar” (`SecondaryButton`) é o único que descarta. Os testes que usavam
o clique em `OkButton` para limpar aba suja passaram a usar `SecondaryButton`
(`Startup_RecoverySnapshot_OpensDialogAndRestoreConsumesIt` e
`OpenDialog_BlocksShortcutsBehindTheOverlay`).

**Evidência Linux real (01/01)**: com texto sujo, `WM_DELETE_WINDOW` abre o card
(pixel diff de 654.580 px sobre a captura anterior); `Esc` → app segue vivo e a
captura volta a ser idêntica ao estado anterior ao diálogo (AE=0);
`Tab`+`Enter` (“Não salvar”) → app encerra, arquivo no disco inalterado e
recovery consumido.

## 2. Marcador `•` de não salvo ficava preso no título após salvar

**Sintoma (Linux real)**: abrir um arquivo, digitar (título vira
`arquivo.txt • - Slinky Notes`) e pressionar `Ctrl+S` grava o arquivo no disco,
mas o título (e o pill da aba) continua com o `•` de não salvo. O estado interno
`IsDirty` estava correto (fechar em seguida saía sem diálogo); só a UI não
atualizava.

**Causa raiz**: `NoteDocument` executa as operações de I/O com
`ConfigureAwait(false)`, então `SaveToPathAsync` termina em continuation de
thread pool e emite `PropertyChanged` (IsDirty/DisplayName) **fora da UI
thread**. Os handlers de UI tocavam direto em `Window.Title`, `TextBlock.Text`
e menus; no Linux/X11 a atualização não chegava à tela. O caminho de abrir
arquivo escapava porque o título era reposicionado após a abertura
(`SelectTab`/`UpdateWindowTitle`); o de salvar não tinha esse re-passe.

**Correção** (marshal para a UI thread nos três handlers):

- `SlinkyNotes.Avalonia/MainWindow.axaml.cs`: `titleHandler` (título da janela)
  e `fileHandler` (pill da aba + sessão/recentes) agora usam
  `Dispatcher.UIThread.CheckAccess()`/`Post`; a atualização do pill/sessão/recentes
  foi extraída para `RefreshFileUi(note, title, propertyName)`.
- `SlinkyNotes.Avalonia/Views/NotePage.axaml.cs`: `NoteModel_PropertyChanged`
  (linha de caminho do editor) faz o mesmo marshal para `UpdatePathRow()`.

O Core permanece agnóstico de UI (continua com `ConfigureAwait(false)`); quem
conhece a UI thread é a camada Avalonia.

**Teste novo** (`Tests/SlinkyNotes.Avalonia.Tests/MainWindowTests.cs`):
`SaveViaPage_ClearsDirtyMarkerFromWindowTitle` abre um arquivo, digita (título
com `•`), chama `NotePage.SaveAsync()` e espera o título limpar +
`IsDirty == false` + arquivo gravado. Sem a correção o teste falha por timeout
(o `WaitFor` do título nunca chega).

**Evidência Linux real (01/01)**: `Ctrl+S` grava o arquivo e o título volta a
`arquivo.txt - Slinky Notes` (sem `•`); fechar em seguida sai sem diálogo.

## Validação

- `dotnet test Tests/SlinkyNotes.Tests.csproj -c Release` (Linux): **468/468**.
- `dotnet test Tests/SlinkyNotes.Avalonia.Tests/... -c Release` (Linux):
  **90/90** (89 anteriores + `SaveViaPage_ClearsDirtyMarkerFromWindowTitle`).
- Smoke Linux real (Zorin OS 18.2): os dois cenários acima reproduzidos antes e
  verificados depois; detalhes em [`docs/AVALONIA.MD`](../AVALONIA.MD)
  (seção “Validação em Linux real”).
