# Slinky Notes em Avalonia (reescrita multiplataforma)

Registro da reescrita do Slinky Notes como app **Avalonia UI 12.2.2** (.NET 10),
com um único código-fonte para **Windows e Linux**, preservando a aparência e o
comportamento do app WinUI 3 existente. Iniciada em 25/12/2026; primeira versão
funcional verificada em **26/12/2026**.

A versão Avalonia é o produto do Slinky Notes: em 29/12/2026 o usuário declarou
que “Avalonia vai ser a única versão existente de Slinky Notes”, desinstalou o
pacote WinUI MSIX da máquina e instalou apenas o Avalonia em
`%LOCALAPPDATA%\Programs\SlinkyNotes` com atalho “Slinky Notes”. O fonte WinUI 3
(`SlinkyNotes/`) foi **removido do repositório em 01/01/2027** (junto com os
IntegrationTests WinRT, os E2E UIA de `Tests/automation/`, os scripts/bat MSIX e
os docs de MSIX; histórico no git). A execução em Linux real foi validada em
**01/01/2027** (Zorin OS 18.2, sessão GNOME/Wayland com XWayland — ver
[Validação em Linux real](#validação-em-linux-real-01012027-zorin-os-182--gnome-wayland--xwayland));
falta publicar a tag `v1.0.24` (que gera os pacotes no workflow de release) —
push e tag somente com autorização explícita (combinado em 29/12).

## Projetos

| Projeto | Alvo | Papel |
|---|---|---|
| `SlinkyNotes.Core/` | `net10.0` (sem UI/WinRT) | Modelo de documento (`NoteDocument`), stores de estado (`SettingsStore`, `RecentFilesStore`, `RecoveryStore`, `SessionStore`), políticas puras, `ThemePalette`/`ThemeSync`/`AppTheme`, `SingleInstanceCoordinator`, `LaunchArgs`, `AppPaths`/`AppServices` |
| `SlinkyNotes/` | `net10.0-windows10.0.19041.0` (WinUI 3) | App WinUI 3 legado (referencia `SlinkyNotes.Core`; fonte mantido no repositório, não compilado nem publicado pelo CI/release) |
| `SlinkyNotes.Avalonia/` | `net10.0` (Avalonia 12.2.2) | App multiplataforma — produto a partir da v1.0.24; `AssemblyName`/exe `SlinkyNotes`, `RootNamespace` `SlinkyNotes` |
| `Tests/SlinkyNotes.Avalonia.Tests/` | `net10.0` (Avalonia.Headless.XUnit 12.2.2) | **92 testes** (91 headless de UI + 1 E2E de impressão CUPS opt-in que faz skip sem `scripts/print-e2e-cups.sh`): `NotePage` (zoom, status Ln/Col, Tab, colar/copiar/cortar, undo/redo, salvar), busca/substituição, `DialogHost`/`MessageDialog` (overlay in-window: resultados, Enter/Esc, swallow de teclas), `ThemeService`/`ThemeDialog`, `PrintSettingsDialog` e `MainWindow` com `AppServices` injetado (startup/restore, abas, menus, atalhos, sessão/recentes, fechamento, drag & drop de arquivo pelo editor, diálogo aberto no host da janela, título do SO sem marcador de sujo); `AppServices` isolado por teste |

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
| `ContentDialog` + `DialogCoordinator` | `DialogHost` (overlay in-window: smoke `#4D000000` + card corner 8/borda 1, min 320×184 max 548×756) hospedando `MessageDialog`/`PrintSettingsDialog` (cards `DialogCard`) + `DialogCoordinator` | Sem janela por diálogo (o design antigo dava title bar com minimizar/maximizar/fechar que o WinUI não tem); mesma guarda por processo (`Interlocked`); `DialogResult` espelha `ContentDialogResult`; Enter/Esc/default/close replicam `DefaultContentDialogStyle` (medido no app publicado: botões `*`/`*` com gap 8, altura 30, OK único na metade direita, card `#202020`/`#F3F3F3` com conteúdo `#2B2B2B`/branco); botões default com o accent da paleta do tema (`ThemePalette.Accent` + shift HSL em `SystemAccent.cs`, foreground preto/branco por contraste AA) via `Button.dialogAccent`/`dialogNeutral` em `App.axaml`; cada card tem botão X (`DialogCloseButton`) que fecha sem efeito colateral; click no smoke = light dismiss (`DialogResult.None`); teclas não consumidas são engolidas pelo host (Tab libera); o seletor de tema é card in-window (`ThemeDialog`), não mais a janela `ThemeWindow` |
| `Page` (`NotePage`) | `UserControl` (`Views/NotePage`) | Mesmas medidas (toolbar de caminho, barra de busca, editor, sublinhado de foco, status); `TextBox` monofspa com recursos locais `TextControl*` transparentes (mesmo truque do WinUI) |
| `Note` (StorageFile) | `NoteDocument` (Core) | `Text` sempre LF internamente; status conta linhas varrendo `\n`; "Salvar" sem arquivo abre o "Salvar como" (`SaveFilePickerAsync` → `SaveToPathAsync`) |
| `KeyboardAccelerator` no Grid raiz | `KeyDown` da janela (fase de bubbling) | Ctrl+Z/X/C/V/A ficam com o `TextBox` (como no WinUI); Ctrl+S/Ctrl+Shift+S/Ctrl+W guardados por `closePromptOpen`/`DialogCoordinator.IsOpen` |
| `AppInstance`/redirect (AppLifecycle) | `SingleInstanceCoordinator` (Core): lock file + named pipe + fila `Pending/` | `--new-window` pula o lock (multi-janela intencional); secundário encaminha os caminhos e sai **antes** de criar UI (`Program.Main`) |
| `AppWindow.Closing` + `OverlappedPresenter` | `Window.Closing` (cancelável) + `RestoreAndActivate` (`WindowState` + `Activate`) | Saída confirmada (`ConfirmAndExitAsync`) chama `IClassicDesktopStyleApplicationLifetime.Shutdown()` (semântica do `Application.Current.Exit()`: fecha janelas forçado e para o loop de UI, mesmo com diálogo modal aberto); `ShutdownMode.OnMainWindowClose` para o fechamento normal |
| PrintManager/PrintDocument | `Printing/PrintService` + `PrintSettingsDialog` | Impressão nativa própria (Avalonia 12 não tem API de impressão): **Windows** `PrintDlgExW` + GDI (Consolas, orientação forçada no DEVMODE com `ResetDCW`); **Linux/Unix** CUPS via `lp`/`lpr` (A4 96 dpi, texto UTF-8 com form feeds); paginação compartilhada `PrintPagination`; diálogo replica Retrato/Paisagem, margens 0–3 (passo 0,25) e escala 25–200% (passo 5); mesmas mensagens de indisponível/falhou do WinUI; o diálogo é card in-window no `DialogHost` (conteúdo 320 px, "Imprimir" default/accent na coluna esquerda, "Cancelar" neutro na direita) |
| `crash.log` + diálogo único | Igual, via `Dispatcher.UIThread.UnhandledException` (+ `AppDomain` para log sem UI) | Rotação >512 KB → `crash-prev.log`, mesmo formato |

### Plataformas

- **Windows**: title bar customizado (cliente estendido na decoração), caption
  buttons próprios, tudo igual ao app WinUI. Impressão nativa Win32/GDI.
- **Linux**: o gerenciador de janelas desenha a title bar; a linha customizada é
  oculta (`TitleBarRow.IsVisible=false`, `ExtendClientAreaToDecorationsHint=false`)
  para não duplicar a decoração do WM. O X11 sem CSD (`EnableDrawnDecorations`)
  ignora a extensão de cliente — evitar o modo experimental por enquanto.
  Impressão via CUPS (`lp`/`lpr`); fontes `Segoe UI`/`Cascadia Mono`/`Consolas`
  caem para fallback do sistema (sem fonte empacotada).
- **Memória (medida controlada em 28/12/2026)**: publish self-contained win-x64
  vs app WinUI 3 instalado, 2 rodadas de cada, 4 s após a partida, 5 amostras a
  cada 500 ms:
  - Avalonia: WS **158,5 / 157,6 MB**; Private **132,9 / 132,9 MB**;
  - WinUI: WS **152,2 / 152,0 MB**; Private **90,9 / 91,7 MB**.
  A diferença de WS é ~6 MB (~4%) e a de Private ~41 MB, explicada pelo runtime
  Avalonia/Skia e pelo publish self-contained (não pelo app): mesma ordem de
  grandeza do WinUI, sem mitigação de memória pendente. A leitura anterior de
  "~180 MB vs ~45 MB" não se reproduziu nessa medição controlada.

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
8. `Window.Show(owner)` ancora janelas auxiliares;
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
12. **Enter é `Key.Return`** — no enum `Key` do Avalonia `Key.Enter` e `Key.Return`
    são o mesmo valor (6) e o Enter físico chega como `Return`; o caso canônico é
    `Key.Return`.
13. **`Button.IsDefault` não dispara Enter fora de foco; `Button.IsCancel` dispara
    janela inteira** (probe headless: IsDefault com foco em outro controle = 0
    clicks; IsCancel + Esc = 1 click via window). Os diálogos usam as propriedades
    próprias `DialogCard.DefaultButton`/`CloseButton` + `OnKeyDown` em vez delas.
14. **`Window.SystemDecorations` está obsoleto no 12.2.2** — usar
    `WindowDecorations = Avalonia.Controls.WindowDecorations.None` (janela sem
    chrome no fallback do `DialogCoordinator`).
15. **Estilos globais vão em `Application.Styles`, não em `Application.Resources`**
    — um `<Style>` solto dentro de Resources falha com AVLN3000 (só
    `ControlTheme`/recursos aceitam lá).
16. **Divisão inteira em C# cala branches silenciosamente** - `1 / 6` vale 0: a math
    HSL dos variantes de accent (`t < 1 / 6` etc.) colapsava todo `HueToRgb` em
    `return p` e pintava o botão default de cinza chapado (`#6A6A6A`). Usar
    literais duplo (`1.0 / 6.0`). Bug corrigido em 28/12 (ver
    `correcoes/DIALOGOS-ACENTRO-E-FECHO-2026-12-28.MD`).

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
`ThemeService` recebe `AppServices` por construtor (produção: `AppServices.Default`) e
carregar tema não persiste; os testes de tema/diálogo trocam a singleton por instância
isolada em pasta temporária e restauram no `Dispose` — o `settings.json` do usuário não
é tocado (verificado por hash/mtime antes/depois das execuções da suíte).

## Empacotamento e CI

- `scripts/build-windows-package.ps1 [-Rid win-x64] [-OutputDir dist] [-Version ...]`:
  publish self-contained (sem trimming) e gera `SlinkyNotes-<versao>-<rid>.zip`.
- `scripts/build-linux-package.sh [linux-x64|linux-arm64] [dir_saida] [versao]`:
  publish self-contained e gera `SlinkyNotes-<versao>-linux-<arch>.tar.gz` com
  `install.sh` (instala em `~/.local/share/SlinkyNotes`, atalho
  `~/.local/bin/slinky-notes`, `.desktop` e ícone hicolor 512×512) e, quando
  `dpkg-deb` existe, `slinky-notes_<versao-sem-v>_<amd64|arm64>.deb`.
- `.github/workflows/tests.yml`: job `test` (windows-latest) roda as três
  suítes via `scripts/run-tests.ps1` e gera o pacote Windows (artefato
  `slinkynotes-windows-x64`); job `avalonia-linux` (ubuntu-latest) roda as
  suítes Core e Avalonia headless (`-SkipIntegration`) e gera o pacote Linux
  (artefato `slinkynotes-linux-x64`). Os jobs WinUI (MSIX, arquiteturas,
  instalação, trimming) foram removidos em 29/12/2026.
- `.github/workflows/release.yml`: job `avalonia` (matriz `win-x64` em
  windows-latest e `linux-x64` em ubuntu-latest) gera os pacotes Avalonia
  (zip; tar.gz/`.deb`) e a release do GitHub publica apenas esses assets — não
  há mais publicação de MSIXbundle do WinUI. `*.sh` usa EOL LF
  (`.gitattributes`).

Medições locais (28/12/2026): Linux x64 publish **101,6 MB** (o script
`build-linux-package.sh` não foi executado no Windows — sem bash/WSL local —,
então o `tar.gz`/`.deb` são gerados no job `avalonia-linux`); Windows x64
publish **204,4 MB** e zip **70,1 MB** (o zip comprime bem o runtime).

## Evidência da verificação (26–28/12/2026, Windows 10 19045)

- Build Avalonia Release: **0 warnings, 0 erros**; build da solução
  (`-p:Platform=x64`): 0 erros (avisos pré-existentes do UITests/NETSDK1198).
- `dotnet test Tests/SlinkyNotes.Tests.csproj -c Release`: **468/468**
  (após a auditoria de testes de 28/12: stores, NoteDocument, ThemeService e
  seam de escrita; contagem histórica da baseline era 416).
- `dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release`:
  **91/91 headless + 1 ignorado (E2E CUPS opt-in)** no suite padrão; o E2E passa
  1/1 pelo `scripts/print-e2e-cups.sh` (01/01/2027). O 91º teste headless
  `DirtyUntitledNote_KeepsWindowTitlePlain_ButShowsBulletOnPill` e o
  `SaveViaPage_..._TabPill_...` renomeado cobrem o título do SO sem `•`;
  antes eram 90) (headless UI: `NotePage` zoom 14/16/12/10–40, status Ln/Col + 2M,
  digitação/dirty, Tab/Shift+Tab, colar/copiar/cortar, delete/select all, undo/redo,
  salvar; busca/substituição com MatchCase/Enter/Esc; `DialogHost` + `MessageDialog`
  (resultados por clique, Esc, Enter com/sem default, light dismiss, swallow de
  teclas, papéis accent/neutro por diálogo); `ThemeService` pincéis estáveis +
  pincéis de diálogo por grupo + contraste AA do accent + `ThemeDialog`;
  `PrintSettingsDialog` padrões/valores/papéis dos botões/Imprimir/Cancelar/
  light dismiss; `MainWindow` com `AppServices` injetado —
  startup com aba em branco/arquivo pendente/sessão restaurada, abas, menus
  Novo/Nova aba/zoom, atalhos Ctrl+T/W/+/-/0, abrir arquivo e recentes/sessão,
  largura igual das abas, fechamento e drag & drop de arquivo roteado pelo editor).
  A contagem de caracteres da barra de status usa separador pt-BR próprio
  (`NumberFormatInfo`), independente da cultura do sistema/runner (corrigido em
  29/12 depois de o CI en-US/invariant falhar em
  `StatusBar_OmitsLineAndColumnForLargeDocuments`).
- WinUI x64 + IntegrationTests + UITests (`-p:Platform=x64`): evidência
  histórica do porto (26–28/12), buildavam sem erro após a extração do Core
  (caminhos dos fontes linkados do IntegrationTests atualizados; pacotes
  WindowsAppSDK do UITests realinhados ao conjunto 1.8.12 — o NU1605 era
  pré-existente desde o bump de 18/12); o WinUI saiu do CI em 29/12.
- Smoke UIA do app Avalonia (medições via UIA + SendKeys):
  - Métricas idênticas ao WinUI: title bar 33 px desde 27/12 (antes 32 — conteúdo
    1 px acima do WinUI; ver item 5; ícone 16×16, margem `0,0,16,0`), menu 32 px
    (itens), strip 36 px, pill 32 px visível (margem `2,0,2,4`), "x"/"+" 32×24,
    status FontSize 11 com margem `0,0,14,4`.
  - Menu Arquivo: 12 itens + 4 separadores na ordem/exato texto do WinUI
    (incl. "Abrir recente" com "(nenhum arquivo recente)" desabilitado).
  - Digitação → status `Ln 1, Col 4 · UTF-8 · CRLF · 3 caracteres`; bullet `•`
    de não salvo **só no pill da aba**. O título do SO fica com o nome limpo
    (`Sem título - Slinky Notes`; antes levava `•`, que o frame
    `mutter-x11-frames` renderizava como glifo errado — ver
    [`correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD`](correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD)).
  - Tema: seletor “Configurar tema” abre como card in-window no `DialogHost`
    (substituiu a janela owned das primeiras rodadas; ver evidência de 28/12),
    5 rádios nos grupos certos, seleção aplica + grava `settings.json`
    (verificado DarkDracula → LightDefault), fechar o seletor não afeta a
    janela principal.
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

## Evidência complementar (28/12/2026)

- **Drag & drop real**: build `--no-incremental` do app Release; smoke UIA com
  `%TEMP%\opencode\av-smoke.ps1` arrastou `arrastado.txt` do Explorer para o
  centro do editor (alvo `windowLeft+width/2, windowTop+height*0.55`): abriu
  `arrastado.txt - Slinky Notes` com o conteúdo do arquivo (685 caracteres,
  14 linhas no editor). Coberto também por 3 testes headless de
  `MainWindow` (DragOver de arquivo → Copy+Handled; Drop de arquivo roteado pelo
  editor abre aba; Drop de texto não abre aba) usando `DataTransfer` +
  `IStorageFile` real.
- **Zoom real**: no mesmo smoke, `Ctrl+=` duas vezes elevou o pitch de linha de
  16,23 → 20,92 px (razão 1,289 ≈ 18/14, fontes 14 → 18) e a altura dos glifos
  de 10,21 → 17 px; `Ctrl+0` restaurou o pitch a 16,23 (razão 1,0).
- **Impressão real no Windows**: smoke UIA (`%TEMP%\opencode\print-smoke.ps1`)
  abriu um arquivo, acionou `Ctrl+P` → diálogo "Configurações de impressão" →
  Imprimir → `PrintDlgEx` nativo (impressora padrão "Microsoft Print to PDF") →
  diálogo "Salvar Saída de Impressão como" → PDF gerado em disco (42.032 bytes,
  cabeçalho `%PDF-`, trailer `%%EOF`). No caminho foi encontrado e corrigido um
  bug real: `nMaxPage = int.MaxValue` e `nStartPage = 0` faziam `PrintDlgExW`
  devolver `E_INVALIDARG` (0x80070057) e o app mostrar "A impressão falhou.";
  corrigido para `nMaxPage = 0xFFFF` e `nStartPage = START_PAGE_GENERAL`
  (0xFFFFFFFF) (commit `36af244`).
- **Diálogos in-window (28/12)**: smoke UIA (`%TEMP%\opencode\av-dialog-smoke.ps1`)
  sobre o build Release com os três modais reais: recovery ("Notas não salvas
  encontradas") → 1 janela top-level apenas ("Slinky Notes"), botões iguais de
  ~147 px com gap 8 e altura 30 (WinUI medido: 146/147/146×30); impressão
  ("Configurações de impressão") → conteúdo 320 px, "Imprimir"/"Cancelar" de 156 px
  com gap 8; erro de recente ("Não foi possível abrir") → OK único de 211 px na
  metade direita do conteúdo de 431 px (idêntico à medição do WinUI). Em nenhum
  caso houve segunda janela nem caption buttons do diálogo; `tops2/tops3` =
  ["Sem título - Slinky Notes"] (uma janela). Cores dos cards confirmadas por
  medição prévia no WinUI (card `#202020`, conteúdo `#2B2B2B`, botão neutro
  `#2D2D2D`) e replicadas nos pincéis estáveis de `ThemeService`; a captura de
  pixel do smoke Avalonia continua destorcida no ambiente (mesma falha já
  registrada no smoke WinUI), então a cor fica coberta pelos testes headless
  (`DialogBrushes_FollowSystemGroups_NotTheAppPalette`,
  `AccentButton_ForegroundKeepsAAContrast_InEveryTheme`).
- **Diálogos pós-correção (28/12)**: pixel probe no app Release: `Salvar` =
  `#4FC1FF` (accent da paleta DarkDefault) e `Cancelar` = `#2D2D2D` (neutro medido
  no WinUI); UIA probe: "Configurar..." abre o card in-window (`Escolha um tema` +
  rádios + X 28×28) com **1 janela top-level** e Esc fecha o card (ver
  `correcoes/DIALOGOS-ACENTRO-E-FECHO-2026-12-28.MD`).
- **Memória**: ver [Plataformas](#plataformas) — WS ~158 MB (Avalonia) vs
  ~152 MB (WinUI); Private ~133 MB vs ~91 MB.
- **Pacotes**: medições locais — Windows publish 204,4 MB / zip 70,1 MB; Linux
  publish 101,6 MB (tar.gz/`.deb` gerados no job `avalonia-linux`); ver
  [Empacotamento e CI](#empacotamento-e-ci).
- **Armadilha do build incremental**: o build incremental do Avalonia pode
  manter binário obsoleto e mascarar mudanças (inclusive C#); antes de smoke ou
  medição, usar `dotnet build SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj -c Release --no-incremental`.

## Validação em Linux real (01/01/2027, Zorin OS 18.2 + GNOME/Wayland com XWayland)

Primeira execução do app Avalonia em um Linux real (máquina do Alessandro,
sessão GNOME Wayland; as janelas X11 do app são decoradas por `mutter-x11-frames`
e o `TitleBarRow` próprio fica oculto, como projetado). Ambiente: .NET SDK
10.0.405 em `~/.dotnet`; build Release `--no-incremental` com **0 warnings,
0 erros**; suítes no Linux: Core **468/468** e Avalonia **91/91 headless** (+1 E2E CUPS opt-in) (`dotnet test`).
Smoke interativo via X11/XWayland
(`DISPLAY=:0`, teclas/eventos por `XTest` + `XSetInputFocus`, capturas por
`import`, comparação por `compare -metric AE`):

- **Partida por argv**: `SlinkyNotes arquivo.txt` abre a aba e o título vira
  `arquivo.txt - Slinky Notes`; digitação marca o `•` de não salvo **no pill
  da aba** (o título do SO permanece `arquivo.txt - Slinky Notes`, sem marcador
  — ver [`correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD`](correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD));
  `Ctrl+S` grava o arquivo e limpa o marcador no pill.
- **Sessão/recentes**: fechar grava `session-<pid>.json` e `recent-files.json`
  em `~/.local/share/SlinkyNotes` / `~/.config/SlinkyNotes`; reabrir sem argv
  restaura a aba do arquivo.
- **Instância única**: segunda execução com arquivo sai em ~0,07 s (`exit 0`)
  e a instância primária abre o arquivo (named pipe + lock file + fila
  `Pending/` do `SingleInstanceCoordinator`).
- **Diálogo “Alterações não salvas”** (ver
  [`correcoes/CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD`](correcoes/CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD)):
  fechar a janela com texto sujo abre o card in-window (pixel diff de 654.580 px
  sobre a captura anterior); `Esc` **cancela** — app segue vivo e a captura fica
  idêntica ao estado anterior ao diálogo (AE=0); `Tab`+`Enter` (“Não salvar”)
  descarta e encerra o app, com o arquivo no disco inalterado e o recovery
  consumido. Antes da correção, “Cancelar”/`Esc` caíam em `DialogResult.Close`,
  que o código não tratava como cancelamento — o app descartava e fechava.
- **Zoom real**: `Ctrl+=` altera os pixels do texto (AE=419 contra a captura
  anterior) e `Ctrl+0` restaura exatamente (AE=0).
- **Impressão CUPS**: com um `lp` stub no `PATH` (registra args e copia o
  arquivo), `Ctrl+P` → diálogo de impressão → `Enter` (“Imprimir”) invoca
  `lp -t <título> <arquivo-temp>`, o conteúdo enviado é o do documento e o
  temporário é apagado após o envio. Mais tarde no mesmo dia o caminho foi
  validado contra um **CUPS real** (cupsd privado rootless + fila raw socket +
  sink Python) via `scripts/print-e2e-cups.sh` e o teste opt-in
  `PrintE2ECupsTests`: o trabalho atravessa `lp` → cupsd → backend e os bytes
  (148 com marcador GUID) chegam ao sink — ver
  [`correcoes/IMPRESSAO-E2E-CUPS-2027-01-01.MD`](correcoes/IMPRESSAO-E2E-CUPS-2027-01-01.MD).
  Impressora física continua sem teste (desnecessária para o contrato).
- **Fontes**: `Segoe UI`/`Cascadia Mono`/`Consolas` não existem no sistema e
  caem para o fallback (`fc-match`: Hindoe UI / Noto Sans / Cousine); a UI
  renderiza sem glifo faltante e o acento/cedilha do PT-BR aparecem corretamente.
- **Threading (correção)**: `NoteDocument` emite `PropertyChanged` após
  `ConfigureAwait(false)` (thread pool); os handlers de UI em `MainWindow`
  (título/aba/arquivo) e `NotePage` (linha de caminho) fazem marshal para a UI
  thread. Sem isso o marcador `•` do pill/título ficava preso depois de salvar
  (observado no smoke Linux de 01/01 e reproduzido por teste). Mais tarde no
  mesmo dia o `•` foi removido do título do SO (glifo errado no frame do
  servidor); o teste virou
  `SaveViaPage_ClearsDirtyMarkerFromTabPill_AndWindowTitleNeverHasMarker`
  e ganhou o `DirtyUntitledNote_...` — ver
  [`correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD`](correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD).
- **Teclado / dead keys (ABNT2)**: acentos (`ã`, `á`, `â`, `à`, `~`, `^`, `` ` ``,
  `´` via AltGr) dependem do layout/engine ibus ativo na sessão. No mesmo dia
  o engine runtime estava `us` apesar de `br` no gsettings, e os acentos
  falhavam em qualquer cliente X11; `ibus engine xkb:br::por` restaurou a
  composição, verificada por matriz XTest. Diagnóstico e comandos em
  [`correcoes/TECLAS-ACENTO-LINUX-LAYOUT-IBUS-2027-01-01.MD`](correcoes/TECLAS-ACENTO-LINUX-LAYOUT-IBUS-2027-01-01.MD).
- **Pacotes**: `scripts/build-linux-package.sh linux-x64 dist 1.0.24` gerou
  `SlinkyNotes-1.0.24-linux-x64.tar.gz` (43 MB, 227 arquivos) e
  `slinky-notes_1.0.24_amd64.deb` (35 MB). `install.sh` testado em pasta
  temporária (XDG isolados) e instalado na máquina:
  `~/.local/share/SlinkyNotes` (103 MB self-contained), `~/.local/bin/slinky-notes`
  e `~/.local/share/applications/slinky-notes.desktop` (com `MimeType` e
  `StartupWMClass=SlinkyNotes`); o binário publicado roda
  (`slinky-notes` → janela “Sem título - Slinky Notes”).

## Limitações conhecidas / próximos passos

1. **Linux em ambiente real — validado em 01/01/2027** (seção própria acima).
   Resta: drag & drop de um gerenciador de arquivos no app real (hoje coberto só
   por testes headless e pelo smoke Windows de 28/12) e a decisão de empacotar
   fontes (hoje `Segoe UI`/`Cascadia Mono`/`Consolas` caem para o fallback do
   sistema).
2. **Impressão**: diálogo de configurações coberto por testes headless;
   caminho Windows (PrintDlgEx + GDI → PDF) validado em smoke UIA com
   "Microsoft Print to PDF" (28/12); caminho Unix (`UnixPrintJob` → `lp`)
   validado de ponta a ponta com `lp` stub e, desde 01/01, contra CUPS real
   via `scripts/print-e2e-cups.sh` (fila fake rootless, sem impressora).
   Resta apenas o smoke manual Windows de impressão; o E2E CUPS ainda não roda
   no workflow do GitHub Actions.
3. No ambiente de testes, janelas do app foram observadas minimizadas por causas
   externas ao app (não reproduzido dentro do app em 12 s de idled + ciclos de
   tema/janela); se reaparecer em uso real, investigar `RestoreAndActivate`.
4. **Publicação pendente (plano acordado em 29/12)**: o app Avalonia é o único
   produto distribuído; CI e release não compilam nem publicam mais o WinUI.
   A validação em Linux real e o registro da evidência foram concluídos em
   01/01/2027 (seção própria acima). Falta: (1) push + tag `v1.0.24` —
   **somente com autorização explícita** (push não autorizado); a tag gera os
   pacotes Windows zip e Linux tar.gz/`.deb`; (2) conferir os assets da release
   no GitHub; (3) reauditoria de testes fecha os resíduos dos critérios 4/7
   (nota esperada ~9,8). A cobertura atual é a Avalonia headless no CI (os E2E
   UIA de `Tests/automation/` saíram do repo em 01/01/2027 junto com o WinUI).
   **Instalação local única
   (29/12, aprovada)**: `%LOCALAPPDATA%\Programs\SlinkyNotes`
   (framework-dependent win-x64, ~128 MB) + atalho “Slinky Notes” no menu
   Iniciar; pacote WinUI MSIX desinstalado; partida validada (janela “Sem
   título - Slinky Notes”, WS 144,1 MB / Private 117,3 MB) e fechamento
   gracioso via `CloseMainWindow`; estado compartilhado em
   `%APPDATA%\SlinkyNotes` com 10 arquivos recentes migrados.
5. **Polimento visual fino — em andamento (conferência lado a lado com o WinUI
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
   `Apply_DarkForegroundIsLiftedToPeak240_AndLightIsUntouched` (então 46/46; hoje 89/89). Medido
   após o ajuste: pico 240, ink médio 197 (era 171); ainda abaixo do WinUI (218/255),
   mas sem o aspecto apagado. **Modais sem chrome + botões com accent (28/12)**: os
diálogos deixaram de ser janelas modais (title bar com minimizar/maximizar/fechar que o
WinUI não tem) e viraram cards dentro do `DialogHost` da própria janela (smoke +
card arredondado, métricas e cores medidas no app WinUI publicado); o botão default
recebe o accent da paleta do tema (fill = accent as-is, shift HSL em hover/pressed,
foreground por contraste AA) e os demais o fill neutro medido (`#2D2D2D` no dark);
cada card ganhou botão X (`DialogCloseButton`) e o seletor de tema virou card
in-window (`ThemeDialog`, a janela `ThemeWindow` foi removida); Enter/Esc/
light dismiss/swallow de teclas replicam o `ContentDialog`. Evidência: ver
[Evidência complementar](#evidência-complementar-28122026). **Diferenças restantes**: o submenu "Abrir recente"
   (194 px) ainda reserva ~26 px de colunas vazias de gesto/chevron (estrutural — as
   colunas SharedSizeGroup do template do MenuItem ficam no layout sem conteúdo;
   colapsá-las exigiria retheme do MenuItem, evitado para não refazer o design).
