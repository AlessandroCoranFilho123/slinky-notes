# Slinky Notes em Avalonia (reescrita multiplataforma)

Registro da reescrita do Slinky Notes como app **Avalonia UI 12.2.2** (.NET 10),
com um único código-fonte para **Windows e Linux**, preservando a aparência e o
comportamento do app WinUI 3 existente. Iniciada em 25/12/2026; primeira versão
funcional verificada em **26/12/2026**.

O app WinUI 3 (`SlinkyNotes/`) permanece intacto e é o produto publicado até a
versão Avalonia ser finalizada/empacotada. Os dois apps compartilham
`SlinkyNotes.Core`.

## Projetos

| Projeto | Alvo | Papel |
|---|---|---|
| `SlinkyNotes.Core/` | `net10.0` (sem UI/WinRT) | Modelo de documento (`NoteDocument`), stores de estado (`SettingsStore`, `RecentFilesStore`, `RecoveryStore`, `SessionStore`), políticas puras, `ThemePalette`/`ThemeSync`/`AppTheme`, `SingleInstanceCoordinator`, `LaunchArgs`, `AppPaths`/`AppServices` |
| `SlinkyNotes/` | `net10.0-windows10.0.19041.0` (WinUI 3) | App Windows publicado (referencia `SlinkyNotes.Core`) |
| `SlinkyNotes.Avalonia/` | `net10.0` (Avalonia 12.2.2) | App multiplataforma; `AssemblyName`/exe `SlinkyNotes`, `RootNamespace` `SlinkyNotes` |
| `Tests/SlinkyNotes.Avalonia.Tests/` | `net10.0` (Avalonia.Headless.XUnit 12.2.2) | Testes headless de UI do app Avalonia: `NotePage` (zoom, status Ln/Col, Tab, colar/copiar/cortar, undo/redo, salvar), busca/substituição, `MessageDialog` e `ThemeService`/`ThemeWindow`; `AppServices` isolado por teste |

Os 16 arquivos sem dependência de UI foram movidos do projeto WinUI para o Core
via `git mv` (políticas, codecs, paleta, sync de tema). O WinUI continua
referenciando o Core; nada foi duplicado.

## Mapeamento WinUI → Avalonia

| WinUI | Avalonia | Observações |
|---|---|---|
| `ThemeService` (pincéis estáveis WinRT) | `ThemeService` com `SolidColorBrush` do Avalonia, mutados no lugar | Mesmo padrão de 20/11: bindings resolvem o pincel uma vez; `Apply` só muta `Color`. Mais dois pincéis: `CaptionButtonHover`/`CaptionButtonPressed` (tints 26/51 de preto/branco conforme o grupo do tema) |
| `TitleBar` + `ExtendsContentIntoTitleBar` | `ExtendClientAreaToDecorationsHint=true` + `ExtendClientAreaTitleBarHeightHint=32` + title bar próprio | `WindowDrawnDecorations.SetTitleBarDecorations(win, TitleBarDecorations.None)` suprime título/botões desenhados pelo Avalonia (evita duplicidade); `WindowDecorationProperties.ElementRole`: `TitleBar` na linha (arrasto/HTCAPTION), `User` nos caption buttons (clique/HTCLIENT); caption buttons 46×32 com glifos Path (mesmas geometrias das drawn decorations do Fluent) |
| `MenuBar`/`MenuFlyoutItem` | `Menu`/`MenuItem` (Fluent) | `InputGesture` exibe os aceleradores; foreground dos itens via override do recurso `MenuFlyoutItemForeground` apontando para o pincel estável (instalado uma vez em `App.OnFrameworkInitializationCompleted`). Métricas dos itens de nível superior replicam o WinUI medido por UIA (recuo 4 px, gap 8 px, itens 69/56×32) via `Margin`/`Padding` explícitos no `MainWindow.axaml`, porque o `Menu` Fluent do Avalonia encosta os itens na borda sem espaço |
| `TabView` + `NoteTabItemStyle` (pill) | Strip próprio: `StackPanel` de pills `Button` + `+` | `ControlTheme` `NoteTabPill`/`TabCloseButton`/`TabAddButton` em `App.axaml`: pill CornerRadius 8, margem `2,0,2,4`, MinHeight 32 (slot de 36 px como o WinUI), `MinWidth`/clamp de largura 100–240 replicando `TabWidthMode=Equal` (`UpdateTabWidths`); seleção mantém `Selection` sob hover/pressed (`:not(.selected)` nas regras de hover); hover do "x"/"+" = `ControlHover`. Sem animações no strip. **Largura das abas** replica `TabWidthMode=Equal`: `UpdateTabWidths` divide a largura útil do strip (descontando o slot do "+") igualmente entre as pills, clamp `100–240`, recalculando a cada troca de aba e no `SizeChanged` da janela. Medido no app WinUI (janela 1200 px): 1–2 abas ≈ 236 px, 10 abas ≈ 110 px; o Avalonia agora fica em ~240 px com 1–2 abas e encolhe com muitas |
| `ContentDialog` + `DialogCoordinator` | `MessageDialog` (janela modal) + `DialogCoordinator` | Mesma guarda por processo (`Interlocked`); botões primário/secundário/OK com `IsDefault`/`IsCancel`; `DialogResult` espelha `ContentDialogResult` |
| `Page` (`NotePage`) | `UserControl` (`Views/NotePage`) | Mesmas medidas (toolbar de caminho, barra de busca, editor, sublinhado de foco, status); `TextBox` monofspa com recursos locais `TextControl*` transparentes (mesmo truque do WinUI) |
| `Note` (StorageFile) | `NoteDocument` (Core) | `Text` sempre LF internamente; status conta linhas varrendo `\n`; "Salvar" sem arquivo abre o "Salvar como" (`SaveFilePickerAsync` → `SaveToPathAsync`) |
| `KeyboardAccelerator` no Grid raiz | `KeyDown` da janela (fase de bubbling) | Ctrl+Z/X/C/V/A ficam com o `TextBox` (como no WinUI); Ctrl+S/Ctrl+Shift+S/Ctrl+W guardados por `closePromptOpen`/`DialogCoordinator.IsOpen` |
| `AppInstance`/redirect (AppLifecycle) | `SingleInstanceCoordinator` (Core): lock file + named pipe + fila `Pending/` | `--new-window` pula o lock (multi-janela intencional); secundário encaminha os caminhos e sai **antes** de criar UI (`Program.Main`) |
| `AppWindow.Closing` + `OverlappedPresenter` | `Window.Closing` (cancelável) + `RestoreAndActivate` (`WindowState` + `Activate`) | Saída confirmada (`ConfirmAndExitAsync`) chama `IClassicDesktopStyleApplicationLifetime.Shutdown()` (semântica do `Application.Current.Exit()`: fecha janelas forçado e para o loop de UI, mesmo com diálogo modal aberto); `ShutdownMode.OnMainWindowClose` para o fechamento normal |
| PrintManager/PrintDocument | Diálogo informativo | "Impressão" / "A impressão não está disponível neste dispositivo." (impressão nativa não existe no Avalonia 12) |
| `crash.log` + diálogo único | Igual, via `Dispatcher.UIThread.UnhandledException` (+ `AppDomain` para log sem UI) | Rotação >512 KB → `crash-prev.log`, mesmo formato |

### Plataformas

- **Windows**: title bar customizado (cliente estendido na decoração), caption
  buttons próprios, tudo igual ao app WinUI.
- **Linux**: o gerenciador de janelas desenha a title bar; a linha customizada é
  oculta (`TitleBarRow.IsVisible=false`, `ExtendClientAreaToDecorationsHint=false`)
  para não duplicar a decoração do WM. O X11 sem CSD (`EnableDrawnDecorations`)
  ignora a extensão de cliente — evitar o modo experimental por enquanto.
- **Diferença conhecida de memória**: o piso do Avalonia/Skia medido nesta
  máquina foi ~180 MB de working set logo após a partida (vs ~45 MB do piso
  WinUI). Ainda leves comparados a Electron, mas acima do WinUI; investigar se
  virar bloqueio (Fase de desempenho própria).

## Armadilhas do Avalonia 12.2.2 encontradas no porto

1. **`TextBox.Text` é `string?`** — todo acesso exige `?? string.Empty`
   (helper `EditorText` no `NotePage`).
2. **Não existe `TextBox.Select(start, length)`** — seleção por
   `SelectionStart`/`SelectionEnd` (o presenter normaliza a ordem; ver
   `SelectAll` na fonte). Não existe evento `SelectionChanged` em `TextBox`.
3. **Não há `Subscribe` público para `IObservable`** — `Avalonia.Reactive.Observable`
   é internal e o projeto não depende de System.Reactive. Observação de
   propriedade: observer mínimo (`SimpleObserver`); tracking de caret no editor:
   `AddHandler(..., handledEventsToo: true)` em PointerPressed/KeyDown/KeyUp.
4. **`Grid` não tem `Padding`** — usar `Margin` (ou `Border` com `Padding`).
5. **AVLN3001**: todo XAML compilado com code-behind precisa de construtor
   público sem parâmetros (caso do `MessageDialog`).
6. **Janelas owned não aparecem como filhas da raiz no UIA** — varreduras de
   teste precisam olhar `Children` de cada janela também (foi a causa dos
   "falsos negativos" de janela de tema/diálogo nos smoke tests).
7. **UIA frio**: a primeira consulta UIA a um processo recém-partido pode
   retornar árvore vazia; aquecer com um `FindAll` e/ou sondar até achar.
8. `Window.Show(owner)` ancora janelas auxiliares (ThemeWindow);
   `ShowDialog(owner)` para modais; `Owner` é protected.
9. `Menu`/`MenuItem` do Fluent: itens de nível superior usam
   `FluentTopLevelMenuItem` (foreground = `MenuFlyoutItemForeground`);
   separadores = `<Separator/>`; aceleradores exibidos via `InputGesture`
   (apenas exibição — o disparo é do `KeyDown` da janela).
10. **`Process.CloseMainWindow()` retorna `false` com a janela principal
    desabilitada** — `ShowDialog(owner)` desabilita o owner (`EnableWindow(false)`),
    então, com diálogo modal aberto, o método desiste sem enviar `WM_CLOSE`.
    Smoke tests precisam postar `WM_CLOSE` direto no HWND principal
    (`PostMessage(hwnd, 0x0010, ...)`).
11. **`Avalonia.Headless.XUnit` 12.2.2 depende de `xunit.v3.extensibility.core`
    `[3.2.2, 4.0.0)`** — o projeto de testes usa `xunit.v3` **3.2.2** (não 4.x) +
    `Microsoft.NET.Test.Sdk` 18.13.0 + `xunit.runner.visualstudio` 4.0.2;
    `[AvaloniaFact]`/`[AvaloniaTheory]` vêm de `Avalonia.Headless.XUnit`.
    Em headless, setas pulam a quebra de linha como um único índice (contagem
    de `ArrowRight` no teste Ln/Col leva isso em conta).

## Como compilar e executar

```bash
# Build (0 warnings, 0 erros)
dotnet build SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj -c Release

# Executar (Windows)
.\SlinkyNotes.Avalonia\bin\Release\net10.0\SlinkyNotes.exe

# Testes headless (Core + políticas, não dependem de UI)
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release

# Testes headless de UI do app Avalonia (Avalonia.Headless.XUnit 12.2.2)
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release
```

## Testes headless de UI (Avalonia)

O projeto `Tests/SlinkyNotes.Avalonia.Tests` (xUnit v3 + `Avalonia.Headless.XUnit`
12.2.2) inicializa o `App` real em plataforma headless (`TestAppBuilder` +
`[assembly: AvaloniaTestApplication]`), carregando os estilos/temas do app. Cada teste
usa um `AppServices` isolado em pasta temporária (`AvaloniaUiTest`) e `DisableTestParallelization`
porque o headless compartilha `Application`/Dispatcher e o singleton `ThemeService`.
`ThemeService.Apply` grava `settings.json` real — os testes de tema guardam o tema
original e restauram no `Dispose`.

Linux (X11/Wayland via Avalonia.Desktop): mesmo código; o app usa as decorações
do WM (sem title bar customizado). Empacotamento Linux (AppImage/deb/flatpak)
ainda não existe — ver Pendências.

## Evidência da verificação (26/12/2026, Windows 10 19045)

- Build Avalonia Release: **0 warnings, 0 erros**; build da solução
  (`-p:Platform=x64`): 0 erros (avisos pré-existentes do UITests/NETSDK1198).
- `dotnet test Tests/SlinkyNotes.Tests.csproj -c Release`: **416/416**.
- `dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release`:
  **45/45** (headless UI: `NotePage` zoom 14/16/12/10–40, status Ln/Col + 2M,
  digitação/dirty, Tab/Shift+Tab, colar/copiar/cortar, delete/select all, undo/redo,
  salvar; busca/substituição com MatchCase/Enter/Esc; `MessageDialog` info/3 botões/
  resultados; `ThemeService` pincéis estáveis + `ThemeWindow`).
- WinUI x64 + IntegrationTests + UITests (`-p:Platform=x64`): buildam sem erro
  após a extração do Core (caminhos dos fontes linkados do IntegrationTests
  atualizados; pacotes WindowsAppSDK do UITests realinhados ao conjunto 1.8.12 —
  o NU1605 era pré-existente desde o bump de 18/12).
- Smoke UIA do app Avalonia (medições via UIA + SendKeys):
  - Métricas idênticas ao WinUI: title bar 33 px desde 27/12 (antes 32 — conteúdo
    1 px acima do WinUI; ver item 8; ícone 16×16, margem `0,0,16,0`), menu 32 px
    (itens), strip 36 px, pill 32 px visível (margem `2,0,2,4`), "x"/"+" 32×24,
    status FontSize 11 com margem `0,0,14,4`.
  - Menu Arquivo: 12 itens + 4 separadores na ordem/exato texto do WinUI
    (incl. "Abrir recente" com "(nenhum arquivo recente)" desabilitado).
  - Digitação → status `Ln 1, Col 4 · UTF-8 · CRLF · 3 caracteres`; bullet `•`
    de não salvo no pill e no título da janela (`Sem título • - Slinky Notes`).
  - Tema: janela "Configurar tema" abre (owned), 5 rádios nos grupos certo,
    seleção aplica + grava `settings.json` (verificado DarkDracula → LightDefault),
    fechar a janela de tema não afeta a principal.
  - Fechamento com nota suja: diálogo "Alterações não salvas" com
    Salvar/Não salvar/Cancelar; "Não salvar" → app sai e **consome os snapshots
    de recovery** (0 arquivos após a saída).
  - Aceleradores: Ctrl+N (substitui a aba atual, como no WinUI), Ctrl+T (nova
    aba), Ctrl+F (barra de busca; Esc fecha), Ctrl+W; Tab no editor insere `\t`
    mantendo o foco (status foi a 3 caracteres com `a<TAB>b`).
  - Autosave → snapshot de recovery escrito; saída limpa sem diálogo quando não
    há alterações (`CloseMainWindow` → processo sai).
  - Snapshot de recovery sobrando no startup → diálogo "Notas não salvas
    encontradas" (owner desabilitado); `WM_CLOSE` no HWND principal encerra o
    processo mesmo com o diálogo aberto e **preserva** o snapshot (sem decisão).
  - "Nova janela" (Arquivo) → segundo processo com janela própria
    (`UseShellExecute=false` + `--new-window`); ambos fecham sem diálogo.

## Limitações conhecidas / próximos passos

1. **`MainWindow`/strip de abas fora dos testes headless**: `MainWindow` lê/grava
   `AppServices.Default` (estado real em `%APPDATA%`/`XDG`), então a cobertura headless
   foca `NotePage`, diálogos e tema com `AppServices` isolado; abas, menus,
   aceleradores e fluxo de fechamento continuam cobertos por smoke UIA. Para levar
   `MainWindow` ao headless seria preciso injetar `AppServices`.
2. **Sem empacotamento/CI Linux** (nem release): definir formato (AppImage?),
   workflow de build/test por plataforma e instalação.
3. **Drag & drop** implementado (`DragDrop.SetAllowDrop` +
   `DataTransferExtensions.TryGetFiles`) mas não verificado com arraste real de
   Explorer nesta sessão.
4. **Zoom (Ctrl++/-/0)** implementado espelhando o WinUI (10–40, passo 2), com
   cobertura headless dos métodos e sem verificação visual de fonte em uso real.
5. Impressão reduzida ao diálogo informativo (sem equivalente nativo no
   Avalonia 12); se impressão voltar a ser requisito, avaliar
   `Avalonia.Fonts`/geração de PDF ou manter no app Windows.
6. No ambiente de testes, janelas do app foram observadas minimizadas por causas
   externas ao app (não reproduzido dentro do app em 12 s de idled + ciclos de
   tema/janela); se reaparecer em uso real, investigar `RestoreAndActivate`.
7. `RELEASE-NOTES.md`/README ainda descrevem apenas o produto WinUI; atualizar
   quando a versão Avalonia for publicada.
8. **Polimento visual fino — em andamento (conferência lado a lado com o WinUI
   instalado, 26–27/12; UIA + amostragem de pixel como evidência)**: já equalizados
   — fonte Segoe UI (override `ContentControlThemeFontFamily` **via código** em
   `OnFrameworkInitializationCompleted`: os recursos do FluentTheme têm precedência
   sobre o XAML — mesmo mecanismo do `MenuFlyoutItemForeground`); glifos vetoriais
   "x"/"+" (Paths stroke 1.5; "x" em 8×8 para não pesar mais que o "+"); largura das
   abas `TabWidthMode=Equal` (`UpdateTabWidths`, clamp 100–240); menu bar 40 px
   (itens 32, recuo 4, gap 8, larguras 69/56) + hover arredondado (CornerRadius 4);
   gap menu→tira 8 px via **padding** do `TabStripHost` (o Surface preenche o gap;
   margin mostraria o Background da janela); **title bar 33 px** — a `TitleBar` auto
   do WinUI ocupa 33 (caption 0..32, menu 33..73); com 32 todo o conteúdo do Avalonia
   ficava 1 px acima do WinUI (o usuário percebeu o "+" 1 px mais alto); com 33 os
   dois apps batem em posição absoluta (menu 33..73, pill 81..113, glifo do "+"
   91..102, editor 125 — medido nos dois); card do flyout com raio 8 (override
   `OverlayCornerRadius` via código; default do tema = 5) e separadores de ponta a
   ponta (`MenuFlyoutSeparatorThemePadding=0,4,0,4`; default do tema = 12 em cada
   lado); **hover dos itens do flyout recuado das bordas do card** (medido no WinUI:
   item a 4 px da borda esq / 3 px da dir; no Avalonia o item preenchia o card e o
   hover ficava "colado na parede") via `Margin=4,0,4,0` no `Style Selector="MenuItem"`
   — os itens da barra de menu têm Margin local e não são afetados (Arquivo/Editar
   seguem 69×56×32 com recuo 4/8, reverificado) — compensado com padding horizontal
   11→7 (`MenuFlyoutItemThemePaddingNarrow`): 4+7 = 11 mantém o texto e a largura no
   lugar (troca neutra); **largura dos cards ≈ WinUI** (WinUI 189 px; Avalonia estava
   207): `MenuInputGestureTextMargin` 24→12 e `MenuFlyoutItemChevronMargin` 12→6 —
   descoberta mediada: a largura do card principal era determinada pelo item do
   submenu "Abrir recente" (cujo item reserva 24+20 px de colunas de gesto/chevron
   **vazias**, SharedSizeGroup do template) — 188+1 = 207; depois: card principal
   **189 = WinUI** (exato), item do flyout a 17..198 no card 13..201 (recuo 4/3 =
   WinUI), submenu 206→**194**. **Texto do gesto a 13 px da borda do card = WinUI**: a borda direita da coluna de
   gesto (IGT) fica recuada pela coluna do chevron (14 px, SharedSizeGroup reservada
   em todos os itens), empurrando o gesto para ~24 px; corrigido com
   `MenuInputGestureTextMargin=(29,0,-17,0)` — a margem direita negativa projeta o
   gesto sobre o espaço vazio do chevron (relações medidas por pixel em dois pontos:
   overflow = |dir|-5 e card = 177+esq+dir, logo esq+dir=12 mantém o card em 189
   enquanto dir=-17 dá inset 13); nenhum item do app tem gesto+chevron juntos, não há
   sobreposição. **Separadores sutis** (o tema Fluent pinta 128,128,128 no dark;
   tentativa em 160,160,160 ainda ficou "forte" na conferência do usuário): um
   `Style Selector="Separator"` em `Application.Styles` (precede o setter do
   ControlTheme) usa o pincel estável `ThemeService.Separator`, mutado por tema em
   `Apply` (dark **96,96,96** / light 180,180,180) — os únicos Separators do app estão
   nos menus; medido 96,96,96 no dark. **Fonte mais clara na Avalonia** (impressão do
   usuário confirmada por medição: mesmo texto "Abrir recente", 79 px nos dois, tinha
   ink médio 171 / pico 212 na Avalonia vs 218 / pico 255 no WinUI): o ClearType do
   WinUI faz overshoot além da cor nominal (212), o rasterizador da Avalonia fica no
   foreground sem o boost. Ajuste **só da Avalonia** (o `ThemePalette` compartilhado
   com o WinUI fica intacto): `ThemeService.ForegroundFor` eleva o foreground de temas
   escuros a um piso de pico 240 (preservando o matiz — DarkDefault 212→**240,240,240**;
   DarkBluish 241 e DarkDracula 248 já passam; temas claros inalterados); coberto por
   `Apply_DarkForegroundIsLiftedToPeak240_AndLightIsUntouched` (46/46 testes). Medido
   após o ajuste: pico 240, ink médio 197 (era 171); ainda abaixo do WinUI (218/255),
   mas sem o aspecto apagado. **Diferenças restantes**: o submenu "Abrir recente"
   (194 px) ainda reserva ~26 px de colunas vazias de gesto/chevron (estrutural — as
   colunas SharedSizeGroup do template do MenuItem ficam no layout sem conteúdo;
   colapsá-las exigiria retheme do MenuItem, evitado para não refazer o design).
