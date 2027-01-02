# AGENTS.md — Guia de trabalho para agentes de IA

Este arquivo é o ponto de entrada para qualquer agente (Codex, Claude, Kimi, GLM/ZCode)
trabalhando neste repositório. Ele resume o essencial e aponta para a documentação
completa. Mantenha-o atualizado ao mudar o ambiente, os comandos ou o estado do projeto.

## O que é o projeto

Slinky Notes é um editor de texto leve para **Windows e Linux** em **Avalonia UI
12.2.2** (C#/.NET 10), com abas, cinco temas com contraste WCAG AA,
busca/substituição, impressão nativa e recuperação de conteúdo não salvo. Detalhes:
[`README.md`](README.md) e [`docs/AVALONIA.MD`](docs/AVALONIA.MD).

Em 29/12/2026 o usuário declarou que “Avalonia vai ser a única versão existente de
Slinky Notes”: o pacote WinUI MSIX foi desinstalado da máquina, a instalação local
única é o Avalonia e o CI/release não compilam nem publicam mais o WinUI. O fonte
WinUI 3 foi removido do repositório em 01/01/2027 (histórico no git). A execução
em Linux real foi validada em 01/01/2027 (Zorin OS 18.2; ver `docs/AVALONIA.MD`).
A release **v1.0.24** foi publicada no GitHub em 01/01/2027 com autorização
explícita (tag `v1.0.24`, 4 assets; ver “Estado atual” abaixo).

## Nomes

- GitHub: `slinky-notes` · diretório/projetos: `SlinkyNotes` · aplicação: **Slinky Notes** (com espaço).
- Checklist completo de uniformidade: [`docs/CONVENCAO-NOMES.MD`](docs/CONVENCAO-NOMES.MD).

## Mapa do repositório

- `SlinkyNotes.Core/` — núcleo **multiplataforma sem UI/WinRT** (`net10.0`):
  `NoteDocument`, stores de estado (`SettingsStore`, `RecentFilesStore`, `RecoveryStore`,
  `SessionStore`), políticas puras, `ThemePalette`/`ThemeSync`/`AppTheme`,
  `SingleInstanceCoordinator`, `LaunchArgs`, `AppPaths`/`AppServices`. Usado pelo
  app Avalonia e pelos testes.
- `SlinkyNotes.Avalonia/` — app **Avalonia 12.2.2** multiplataforma — único produto
  (desde a v1.0.24; o legado WinUI 3 foi removido do repo em 01/01/2027)
  (`AssemblyName`/exe `SlinkyNotes`): `ThemeService` (pincéis estáveis), title bar
  customizada, strip de pills próprio, `NotePage`, `DialogHost` +
  `MessageDialog`/`PrintSettingsDialog` (modais in-window, sem title bar própria) +
  `DialogCoordinator`, single-instancing por lock/pipe, `Printing/PrintService` +
  `WindowsPrintJob` (impressão nativa Win32/GDI e CUPS `lp`/`lpr`) e
  `PrintSettingsDialog`; `MainWindow` aceita `AppServices` injetado para testes.
  Detalhes: [`docs/AVALONIA.MD`](docs/AVALONIA.MD).
- `Tests/SlinkyNotes.Tests.csproj` — xUnit headless (`net10.0`, sem WinUI): persistência,
  busca, contraste, paginação, estado de aba, temas. Zero dependência de XAML/WinRT;
  roda em qualquer ambiente.
- `Tests/SlinkyNotes.Avalonia.Tests/` — xUnit v3 + `Avalonia.Headless.XUnit` 12.2.2
  (`net10.0`): **92 testes** no total — 91 headless de UI do app Avalonia com `AppServices`
  isolado + 1 E2E de impressão CUPS opt-in (`PrintE2ECupsTests`, faz skip sem o
  harness `scripts/print-e2e-cups.sh`); cobertura headless de
  `NotePage` zoom/status/Tab/clipboard/undo/salvar, busca/substituição,
  `DialogHost`/`MessageDialog` (modais in-window: resultados, Enter/Esc, light
  dismiss, swallow de teclas), `ThemeService`/`ThemeDialog`, `PrintSettingsDialog`,
  `MainWindow` com `AppServices` injetado — startup/abas/menus/atalhos/sessão/
  fechamento/drag & drop de arquivo pelo editor, diálogo no host da janela,
  título do SO sem marcador de sujo).
- `scripts/` — `run-tests.ps1` (roda as 2 suítes automatizáveis — Core e Avalonia
  headless — num comando único; é o comando de teste do CI nas duas plataformas),
  `build-windows-package.ps1` (publish self-contained + zip do Avalonia),
  `build-windows-installer.ps1` (publish + compila `installer/slinkynotes.iss` com
  o Inno Setup 6 e gera `SlinkyNotes-Setup-<versão>.exe`; instala via
  Chocolatey se o ISCC não existir) e
  `build-linux-package.sh` (publish self-contained + tar.gz com `install.sh` + `.deb`
  se houver `dpkg-deb`), `print-e2e-cups.sh` (harness de E2E de impressão: cupsd
  privado rootless + fila raw socket + sink Python; roda o teste opt-in
  `PrintE2ECupsTests`) e `install-file-associations.ps1` (registro reversível, em
  HKCU, de **75 extensões** de texto/código: ProgId `SlinkyNotes<ext>` com ícone,
  `shell\open` e `shell\edit`, recomendação em “Abrir com” e ShellNew só de `.txt`;
  `.bat`/`.cmd` são edit-only via override de `batfile`/`cmdfile` sem trocar o
  duplo clique; `-Uninstall` reverte tudo — é o script que o instalador `.exe`
  empacota e roda na tarefa de associação (o registro inicial de `.txt` em
  29/12 está descrito em `docs/correcoes/ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD`).
- `scripts/installer/slinkynotes.iss` — script Inno Setup 6 do instalador Windows
  (instalador por usuário em `%LOCALAPPDATA%\Programs\SlinkyNotes`, sem UAC; AppId
  próprio `{8FEB6BAB-…}`, distinto do GUID MSIX legado; tarefas de área de trabalho
  e associação dos tipos de texto/código; `[Run]`/`[UninstallRun]` chamam o ps1
  sem `-Extensions`, usando a lista padrão do script).
- `.github/workflows/tests.yml` — CI: job `test` (windows-latest) e job
  `avalonia-linux` (ubuntu-latest) rodam as 2 suítes via `scripts/run-tests.ps1`
  e empacotam suas plataformas (`slinkynotes-windows-x64` zip /
  `slinkynotes-linux-x64` tar.gz+`.deb`). Sem jobs WinUI/MSIX/trimming.
- `.github/workflows/release.yml` — job `avalonia` (matriz `win-x64` e `linux-x64`)
  gera os pacotes zip/**instalador `.exe` (Inno Setup)**/tar.gz/`.deb` e a release
  publica apenas esses assets (sem MSIXbundle do WinUI).

## Ambiente (máquina do Alessandro, verificado em 22/12/2026)

- Windows 10 19045 x64; shell Git Bash.
- Instalação local **única** (29/12/2026): o pacote WinUI MSIX (`…_1.0.23.0_x64__1xsa4dc8b90qj`)
  foi **desinstalado** da máquina e o **Avalonia é a única versão** do Slinky Notes instalada —
  `%LOCALAPPDATA%\Programs\SlinkyNotes` (framework-dependent win-x64, ~128 MB) + atalho
  **“Slinky Notes”** (sem sufixo) no menu Iniciar. Estado compartilhado em `%APPDATA%\SlinkyNotes`
  (tema/settings persistem); recentes do WinUI migrados (`recent-files.json`, 10 entradas; o
  sandbox do pacote foi desinstalado, backup em `%TEMP%\opencode\winui-sandbox-backup-2026-12-29`).
  **Associação de `.txt` registrada localmente em 29/12** via
  `scripts/install-file-associations.ps1` (ícone do Slinky, ProgId `SlinkyNotes.txt`,
  menu “Novo” e recomendação em “Abrir com”; reversível com `-Uninstall`). O app
  **padrão** ainda exige uma confirmação do usuário (“Abrir com > Sempre”): o
  `UserChoice` é protegido pelo Windows (ACE `Deny SetValue`) e apontava para um AppX
  desinstalado — ver `docs/correcoes/ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD`.
  Em 01/01/2027 o script/instalador foram expandidos para 75 tipos + verbo Editar
  (incluindo `.bat`/`.cmd` edit-only) e o Linux ganhou MimeType completo + template
  Novo; falta apenas o smoke Windows do instalador — item 1 do `PENDENCIAS`.
- Direção de produto declarada pelo usuário (29/12): “Avalonia vai ser a única versão existente
  de Slinky Notes”. O fonte WinUI 3 foi **removido do repositório em 01/01/2027**
  (projeto `SlinkyNotes/`, IntegrationTests WinRT, E2E UIA de `Tests/automation/`,
  scripts/bat MSIX e docs de MSIX; histórico preservado no git).
- .NET SDKs locais (Windows): `10.0.401` (alvo), `11.0.101`, `10.0.301` e `8.0.428`;
  app Avalonia/Core em `net10.0`.
- Apenas Windows PowerShell 5.1 (`powershell.exe`). **Não há `pwsh` instalado.**
  `gh` está disponível em `C:\Program Files\GitHub CLI\gh.exe`.

### Máquina Linux (validada em 01/01/2027)

- Zorin OS 18.2 (base Ubuntu 24.04/noble), x86_64; sessão GNOME **Wayland** —
  as janelas X11 do app rodam via XWayland (`DISPLAY=:0`) e são decoradas por
  `mutter-x11-frames` (o `TitleBarRow` próprio fica oculto no Linux).
- .NET SDK `10.0.405` instalado em `~/.dotnet` (não há `/usr/share/dotnet`).
  Fora de um shell que já tenha o PATH, usar:
  `export PATH="$HOME/.dotnet:$PATH" DOTNET_ROOT="$HOME/.dotnet"`.
  **Não há `pwsh`** nesta máquina: `scripts/run-tests.ps1` não roda localmente
  (é o caminho do CI); rodar `dotnet test` direto.
- App Avalonia instalado via `scripts/build-linux-package.sh` + `install.sh`:
  `~/.local/share/SlinkyNotes` (self-contained ~103 MB), `~/.local/bin/slinky-notes`
  e `~/.local/share/applications/slinky-notes.desktop` (com `MimeType`).
  CUPS está ativo mas **sem destinos configurados** (`lpstat` vazio).
- Smoke interativo de 01/01/2027: teclas/eventos via X11 XTest + `XSetInputFocus`
  (helper descartável em `/tmp/opencode/xctl.py`, fora do repo), capturas por
  `import` e comparação por `compare -metric AE`. Evidência em `docs/AVALONIA.MD`
  (seção “Validação em Linux real”).

## Comandos essenciais

```bash
# Testes (devem passar antes de qualquer commit) — ou as 2 suítes num comando:
#   Windows: powershell -ExecutionPolicy Bypass -File scripts\run-tests.ps1
#   Linux: não há pwsh; rodar as duas suítes abaixo
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release

# Build + execução do app Avalonia (multiplataforma; 0 warnings)
dotnet build SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj -c Release
.\SlinkyNotes.Avalonia\bin\Release\net10.0\SlinkyNotes.exe          # Windows
./SlinkyNotes.Avalonia/bin/Release/net10.0/SlinkyNotes              # Linux (DOTNET_ROOT ou self-contained)

# Pacotes do app Avalonia
powershell -File scripts\build-windows-package.ps1 -OutputDir dist
bash scripts/build-linux-package.sh linux-x64 dist 0.0.0-dev

# Associação de .txt (ícone + "Abrir com") no Windows — reversível com -Uninstall
powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1
```

**Armadilha do Avalonia**: o build incremental pode manter binário obsoleto e
mascarar mudanças (inclusive C#); antes de smoke ou medição, use
`dotnet build SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj -c Release --no-incremental`.

## Estado atual (01/01/2027)

- **Linux real validado (01/01/2027)**: primeira execução do Avalonia num Linux
  real (Zorin OS 18.2, GNOME/Wayland + XWayland). Partida por argv, sessão/recentes,
  instância única (segunda execução sai em ~0,07 s e a primária abre o arquivo),
  diálogo “Alterações não salvas” (Esc/Cancelar cancelam; “Não salvar” descarta),
  zoom (`Ctrl+=`/`Ctrl+0`) e impressão via `UnixPrintJob` com `lp` stub. Suítes no
  Linux: Core 468/468, Avalonia 91/91 headless (+1 E2E CUPS opt-in). Pacotes `tar.gz` (43 MB) e `.deb` (35 MB)
  gerados e instalados via `install.sh` em `~/.local`. Dois defeitos corrigidos no
  caminho (ver `docs/correcoes/CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD`):
  (1) “Cancelar”/Esc no diálogo de alterações não salvas descartavam o texto
  (`DialogResult.Close` não era tratado como cancelamento); (2) o marcador `•`
  ficava preso no título após salvar (`PropertyChanged` do Core chega na thread
  pool; handlers de UI agora fazem marshal para a UI thread). Evidência completa em
  `docs/AVALONIA.MD` (seção “Validação em Linux real”).
- **Título do SO sem `•` e acentos no Linux (01/01/2027, noite)**: (1) o marcador
  de não salvo saiu do título da janela (no Linux o frame `mutter-x11-frames`
  renderizava o `•` como glifo errado, ex.: `Sem título ܁ - Slinky Notes`); o
  `•` fica só no pill da aba e o título usa `NoteTitle` (nome limpo) — ver
  `docs/correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD`; teste novo
  `DirtyUntitledNote_...` e `SaveViaPage_..._TabPill_...`, suíte Avalonia 91/91
  headless (+1 E2E CUPS opt-in `PrintE2ECupsTests`).
  (2) A queixa de `ã/~ /^/´/`` no Linux era layout/engine ibus da sessão em `us`
  apesar de `br` no gsettings; `ibus engine xkb:br::por` restaurou a composição
  (matriz ABNT2 verificada via XTest). Sem mudança de código do app; diagnóstico em
  `docs/correcoes/TECLAS-ACENTO-LINUX-LAYOUT-IBUS-2027-01-01.MD`.
- **Legado WinUI 3 removido do repo (01/01/2027)**: projeto `SlinkyNotes/`
  (WinUI 3/MSIX), `Tests/SlinkyNotes.IntegrationTests/` (WinRT dos serviços
  legados), `Tests/automation/` (E2E UIA), `instalar-slinkynotes.bat`, scripts
  MSIX (`Install-SlinkyNotes.ps1`, `Prepare-DevelopmentCertificate.ps1`,
  `Remove-StaleSlinkyNotesOpenWith.ps1`), docs `INSTALACAO-MSIX.MD`/`SMOKE-UI.MD`
  e skills WinUI de `.opencode/skills/`. `SlinkyNotes.slnx`, `run-tests.ps1` e
  `tests.yml` ajustados (2 suítes nas duas plataformas). O produto é só o
  Avalonia; histórico preservado no git e em `docs/arquivados/`/`.test-audit/`.
- **Avalonia com paridade (`docs/AVALONIA.MD`)**: `SlinkyNotes.Core` extraído
  (468/468), app Avalonia 12.2.2 com métricas de layout idênticas ao WinUI
  (title bar 33, menu 40/itens 32, strip 36, pill 32, card de flyout 189 px,
  separadores sutis, foreground escuro elevado a 240, diálogos como modais
  in-window sem chrome com accent da paleta do tema e botão X no cartão). Testes headless
  **91/91 headless + 1 E2E CUPS opt-in** (`Tests/SlinkyNotes.Avalonia.Tests`): `NotePage`, busca,
  `DialogHost`/`MessageDialog`, `ThemeService`/`ThemeDialog`, `PrintSettingsDialog`
  e `MainWindow` com `AppServices` injetado (abas, menus, atalhos, sessão/recentes,
  fechamento, drag & drop de arquivo pelo editor, diálogo no host da janela).
- **CI corrigido (29/12)**: `StatusBar_OmitsLineAndColumnForLargeDocuments`
  falhava nos runners en-US/invariant porque `NotePage` formatava a contagem de
  caracteres com a cultura atual; corrigido para separador pt-BR próprio
  (`NumberFormatInfo`), validado com `DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=1`;
  `scripts/run-tests.ps1` passou a usar console logger `minimal` (mostra detalhe
  de falha); `tests.yml`/`release.yml` alinhados ao produto Avalonia-only.
- **Auditoria de testes concluída (28/12, skill `auditoria-testes`, ciclo completo)**:
  nota oficial final **9,7/10** (5 → 8 → 8,6 → 9,0 → 9,7), zero travas e zero
  mutantes sobreviventes não-equivalentes (31 mutantes acumulados). Estado,
  relatórios por rodada e decisão de aposentadoria das UITests WinUI (rota B,
  testhost não empacotado não ativa WinRT) em `.test-audit/` (`estado.md`,
  `relatorio-rodada5.md`, `decisoes.md`). Cobertura Core 85,8% linhas; seams de
  escrita `IFileIo` em `NoteDocument`/`SettingsStore` (produção intocada);
  suítes na época: Core 468/468, Avalonia 90/90, Integration 8/8 via
  `scripts/run-tests.ps1` (a Integration WinRT foi removida com o WinUI em
  01/01; a suíte Avalonia headless está em 91/91, mais 1 E2E CUPS opt-in).
  Resíduos aceitos (decisão de produto, não de teste): E2E automatizado no CI e
  superfície WinUI (retirada do CI em 29/12).
- **Diálogos corrigidos (28/12, `docs/correcoes/DIALOGOS-ACENTRO-E-FECHO-2026-12-28.MD`)**:
  botão default usava o accent da paleta do tema (o cinza `#6A6A6A` vinha de divisão
  inteira na math HSL: `1 / 6` == 0 calava as branches de `HueToRgb`); o seletor de
  tema é card in-window (`ThemeDialog`; a janela `ThemeWindow` foi removida — ela
  flutuava sobre os modais); cada cartão tem botão X (`DialogCloseButton`). Evidência:
  pixel probe `Salvar` = `#4FC1FF` e UIA probe com 1 janela top-level.
- **Impressão nativa** (Avalonia 12 não tem API de impressão):
  `Printing/PrintService` + `WindowsPrintJob` (`PrintDlgExW` + GDI/Consolas,
  orientação via `ResetDCW`), `UnixPrintJob` (CUPS `lp`/`lpr`), paginação
  compartilhada `PrintPagination`; diálogo replica o WinUI (orientação, margens
  0–3 passo 0,25, escala 25–200% passo 5). Caminho Windows validado em smoke UIA
  com "Microsoft Print to PDF" (PDF de 42 KB); `nStartPage`/`nMaxPage` do
  `PRINTDLGEX` precisam ser `START_PAGE_GENERAL`/`0xFFFF` (senão `E_INVALIDARG`).
  Caminho Linux validado de ponta a ponta em 01/01/2027 com CUPS real via
  `scripts/print-e2e-cups.sh` (cupsd privado rootless + fila raw socket + sink;
  teste opt-in `PrintE2ECupsTests`, 148 bytes com marcador GUID) — ver
  `docs/correcoes/IMPRESSAO-E2E-CUPS-2027-01-01.MD`.
- **Empacotamento/CI (29/12; instalador Windows em 01/01/2027)**:
  `scripts/build-windows-package.ps1` (zip), `scripts/build-windows-installer.ps1`
  + `scripts/installer/slinkynotes.iss` (instalador `.exe` Inno Setup por usuário,
  com tarefa opcional de associação dos tipos de texto/código via
  `install-file-associations.ps1` — lista padrão de 75 extensões, Editar e
  ShellNew de `.txt`)
  e `scripts/build-linux-package.sh` (tar.gz + `install.sh` + `.deb`). `tests.yml`:
  job `test` (Windows, 2 suítes via `run-tests.ps1`, artefato zip) e
  `avalonia-linux` (Linux, mesmas 2 suítes, artefato tar.gz/`.deb`);
  `release.yml`: só o job `avalonia` (matriz win-x64/linux-x64), sem MSIXbundle do
  WinUI. Tamanhos locais: publish Linux 101,6 MB, publish Windows 204,4 MB,
  zip Windows 70,1 MB. O script Linux foi executado localmente em 01/01/2027 na
  máquina Zorin (`tar.gz` 43 MB, `.deb` 35 MB, 227 arquivos) e instalado via
  `install.sh`; o job `avalonia-linux` do CI continua gerando os mesmos artefatos.
- **Smoke real (28/12, build `--no-incremental`)**: drag & drop de
  `arrastado.txt` do Explorer sobre o editor abriu a aba com o conteúdo
  (685 caracteres); zoom `Ctrl+=` 2× pitch 16,23 → 20,92 px (razão 1,289) e
  `Ctrl+0` de volta a 16,23.
- **Memória (medida controlada, 2 rodadas)**: Avalonia publish win-x64 WS
  ~158 MB / Private ~133 MB vs WinUI instalado WS ~152 MB / Private ~91 MB —
  mesma ordem de grandeza; sem mitigação pendente.
- **v1.0.24 publicada em 01/01/2027** (push + release com autorização explícita):
  tag `v1.0.24` no commit `35a27ba`; `release.yml` verde após dois fixes no
  empacotamento Windows (AppId do Inno com escape `{{GUID}}` e ISCC `/O`+`/F`
  em vez de caminho completo no `/F` — ver
  `docs/correcoes/INSTALLER-RELEASE-CI-2027-01-01.MD`). Release:
  <https://github.com/AlessandroCoranFilho123/slinky-notes/releases/tag/v1.0.24>,
  assets conferidos: `SlinkyNotes-Setup-1.0.24.exe` (52 MB),
  `SlinkyNotes-1.0.24-win-x64.zip` (72 MB),
  `SlinkyNotes-1.0.24-linux-x64.tar.gz` (42 MB),
  `slinky-notes_1.0.24_amd64.deb` (33 MB); corpo = seção `## v1.0.24` do
  `RELEASE-NOTES.md`. O instalador **compila no CI**, mas ainda não foi
  executado/instalado no Windows — o smoke interativo de associações segue no
  item 1 do `PENDENCIAS`. A reauditoria de testes foi executada em 01/01/2027
  (rodada 6, skill `auditoria-testes`): **9,8/10**, sem travas; resíduos
  estruturais = E2E de UI no CI (critério 4) e cheiros cosméticos (critério 7);
  impressão ganhou E2E CUPS opt-in em 01/01 (ver
  `docs/correcoes/IMPRESSAO-E2E-CUPS-2027-01-01.MD`). Ver
  `.test-audit/relatorio-rodada6.md`.

## Estado anterior (26/12/2026)

- Reescrita Avalonia iniciada: `SlinkyNotes.Core` extraído (16 arquivos via
  `git mv`), primeira versão funcional do app Avalonia 12.2.2 verificada por
  smoke UIA e 45/45 testes headless. O app WinUI seguia intacto como produto
  publicado até 29/12.
- Correção de build pré-existente achada no caminho: pacotes WindowsAppSDK do
  `Tests/SlinkyNotes.UITests` estavam desalinhados do conjunto 1.8.12 do app
  (NU1605 desde o bump de 18/12) — realinhados; fontes linkadas do
  IntegrationTests atualizadas para os novos caminhos do Core.

## Estado anterior (24/12/2026)

- Plano de correções (`docs/arquivados/PLANO-CORRECOES-E-CHECKLIST.MD`): **100% concluído**,
  incluindo o smoke UI completo (automação UIA/SendInput) e a correção de dois
  defeitos encontrados por ele (diálogo duplo `Ctrl+W`, indicador de foco).
- Versão atual: **1.0.23.0** (dev, instalada na máquina). A release `v1.0.15`
  foi publicada no GitHub em 08/12 com assets x86/x64/ARM64,
  `SlinkyNotes-Release.cer` e `Install-SlinkyNotes.ps1`; `v1.0.14` foi um build
  intermediário não publicado; `v1.0.16`–`v1.0.21` ainda sem release —
  atualizar RELEASE-NOTES.md antes de criar a tag. A tag `v1.0.6` ficou fixada no commit
  `6207625`, anterior às melhorias de 10/11; mover tag publicada não é opção, por
  isso as versões avançam sem mover tags.
- **Leak de memória CORRIGIDO (11/12, `docs/correcoes/FIX-LEAK-MEMORIA-2026-12-11.MD`)**:
  abrir/fechar aba com arquivo retinha ~105–123 MB para sempre (x:Bind inscrevia
  cada `NotePage` no singleton `ThemeService` + 2 lambdas de `PropertyChanged` no
  MainWindow sem unsubscribe). Fix: `NotePage.ReleaseForClose()` (StopTracking +
  limpar editor), handlers nomeados com `-=` no `RemoveTab`, `Note.StopAutosave()`,
  `GC.Collect` não-bloqueante para docs >5 MB. Gerenciado ocioso pós-ciclos:
  62–82 MB → **1,4 MB**; residual nativo é platô (não linear). **Armadilha de
  build**: pacote gerado após XamlCompiler falhar crasha no startup
  (`0xc000027b`, offset `0x39dce5`) — sempre rebuild `--no-incremental` depois de
  qualquer falha do XamlCompiler. Dumps do WER em `%LOCALAPPDATA%\CrashDumps`
  (inclui o crash do usuário das 12:54; analisar com WinDbg na Fase 4).
- **Snap/maximizar pela barra de título (24/12, `docs/correcoes/JANELA-SNAP-MAXIMIZAR-2026-12-24.MD`)**:
  arrastar a janela ao topo/bordas deixava o frame maximizado/snapado mas o conteúdo
  XAML no tamanho antigo (faixa preta ao redor, texto cortado). Causa: bug do
  Windows App SDK 1.8.1 com `TitleBar.IconSource` (#10374; `CompositionIsland.StateChanged`
  não disparava no Aero Snap), corrigido no 1.8.5. Pacotes granulares subiram para o
  conjunto alinhado 1.8.12 (`WinUI 1.8.260803003`, `Runtime 1.8.260921001`,
  `DWrite 1.8.25122902`, `Foundation 1.8.260803002` na projeção AppLifecycle);
  não rebaixar para <1.8.5. Regressão em `Tests/automation/window-snap.ps1`
  (topo/esquerda/direita via arrasto real; o conteúdo precisa acompanhar o frame);
  `tab-hover.ps1` 25/25 PASS pós-bump.
- **Correções de uso (08/12, `docs/correcoes/FIXES-2026-12-08.MD`)**: (a) Tab no editor
  insere `\t` (antes movia o foco; Shift+Tab continua saindo); (b) ativação
  externa com a janela minimizada usa `RestoreAndActivate` (presenter + Win32
  `IsIconic`/`SW_RESTORE`/`SetForegroundWindow`); (c) a associação de arquivos foi
  ampliada para os principais tipos de texto/configuração/código (`.json`, `.md`,
  `.xml`, `.yaml`, `.ps1`, `.js`, `.cs`, `.sql`, etc.). Limitações registradas:
  o MakeAppx rejeita `.bat`/`.cmd` e o verbo **Editar** do Windows continua
  apontando para o Notepad; `UserChoice` não pode ser automatizado.
- **Plano de otimização (`docs/TODO.MD`, 11/12)**: Fases 1–3 concluídas —
  baseline/profiling (`DESEMPENHO-PROFILING-2026-12-10.MD`), análise estática
  (`ANALISE-ESTATICA-2026-12-11.MD`: 0 warnings, 0 pacotes vulneráveis, 386/386
  testes) e profiling de memória (`PROFILING-MEMORIA-2026-12-11.MD`).
  **Leak confirmado** (Fase 3): cada abrir/fechar de aba com arquivo retém
  ~105–123 MB (string UTF-16 + visual tree WinRT) porque `Note.PropertyChanged`
  nunca é removido (`MainWindow.xaml.cs:529/555` + x:Bind em `NotePage.g.cs`);
  abas em branco não disparam. Correção aplicada na Fase 5 (F1–F3,
  `docs/correcoes/FIX-LEAK-MEMORIA-2026-12-11.MD`): `NotePage.ReleaseForClose()`,
  handlers nomeados com `-=` no `RemoveTab`, `Note.StopAutosave()`,
  `GC.Collect` não-bloqueante para docs >5 MB. Gerenciado ocioso pós-ciclos:
  62–82 MB → **1,4 MB**; residual nativo é platô (não linear). Harness de ciclos
  em `%TEMP%\opencode\slinkynotes-mem\scripts\` (ativação por arquivo + UIA Invoke,
  sem foco; reusar na Fase 5 como critério de aceite).
  Achados de estática para a Fase 5: A1 `Paste()` async void (crash via
  clipboard), A2 49 violações de formatação em 2 arquivos, A3 `.editorconfig`
  ausente — **todos corrigidos na Fase 5** (commit `af9d62a`): `Paste()` virou
  `async Task` com `try/catch`, 49 violações zeradas via `dotnet format`,
  `.editorconfig` adicionado. Crash 0xc000027b observado às 12:54 sem crash.log
  (não reproduzido — fuzz na Fase 4).
- **Tema: pincéis estáveis (20/11, `docs/correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD`)**:
  causa raiz dos bugs de cor (hover do "X" preso, "+" com paleta velha, transições
  no mesmo grupo claro/escuro) era `ThemeService.Apply` criar pincéis novos a cada
  troca — os `{ThemeResource}` dos templates ficam órfãos sem mudança de
  `ActualTheme`. Agora 4 pincéis estáveis apenas mutam `Color`. Removidos:
  re-aplicação dos 117 recursos por troca, truque `RequestedTheme` (TabView/tabItems),
  `ThemeTabStateHub`/`ThemeTabState`. **O "x" da aba selecionada** usa
  `TabViewItemHeaderSelectedCloseButtonBackground` → papel Selection (ver bullet
  do redesenho das abas, 18/12).
  Validação = **matriz 5×5 de transições** em `Tests/automation/tab-hover.ps1`
  (25/25 PASS com hovers reais, pós-leave do "X", resíduo do tema anterior e
  azul-sistema) — os testes headless de paleta/contraste NÃO cobrem este risco;
  rodar a matriz após qualquer bump do WindowsAppSDK. **Armadilha de automação**:
  WinUI 3 consome WM_POINTER — `SetCursorPos` NÃO dispara hover (usar
  `mouse_event`/SendInput ABSOLUTE em passos); estados de hover com janela inativa
  pintam cores erradas; geometria sempre via UIA `BoundingRectangle` (a janela se
  move entre rodadas e coordenadas fixas medem lugar errado).
- **Abas redesenhadas: seleção × hover × "x" × foco (18/12, `docs/correcoes/TEMA-ABAS-SELECAO-2026-12-18.MD`)**:
  pill de 4 cantos (`CornerRadius=8`, margem `2,0,2,4`, `MinHeight=36`) e título
  centralizado; **hierarquia de cores ControlHover > Hover > Selection** (papéis
  separados; hover não é mais `Background`), com o hover do "x" e do "+" no papel
  mais claro; "+" com `TabViewItemAddButtonContainerPadding=3,0,0,8` alinhado ao
  centro do "x"; trocar de aba foca o editor (o TabView reanexa o conteúdo,
  `Loaded` dispara de novo + foco agendado no `SelectionChanged`). O strip tem
  `ItemContainerTransitions` zeradas (sem animação de entrada de aba; latência
  em `docs/desempenho/LATENCIA-ABA-2026-12-18.MD`). Evidência:
  416 testes headless, diagonais + sweep da matriz em `tab-hover.ps1` e
  `tab-focus.ps1`.
- **Auditoria da single-instancing (17/11, `docs/auditorias/QA-2026-11-17.MD`)**: 7 achados
  corrigidos (redirect com timeout+fallback, fila drenada no startup, GUID na
  chave, seleção múltipla, token exato, mutex na fila, **arquivo de 0 bytes
  abre**). Bateria: smoke-e2e reescrito como **orquestrador + powershell filho**
  (`e2e-child.ps1`) — o client UIA do processo que executa `Stop-Process` fica
  amarrado à janela morta e nunca mais lê as janelas recriadas (valor vazio,
  0 edits) — leituras de UIA pós-kill SEMPRE em powershell filho novo; asserts
  de recovery por DISCO (snapshot contém o texto) + foto visual.
- **Dependabot major bump do DWrite REJEITADO (18/11)**: `Microsoft.WindowsAppSDK.DWrite`
  2.6.5 é incompatível com o Runtime 1.8 — a CI bloqueia (`Runtime expected
  version 1.8.25090401`). Os pacotes granulares devem ficar na MESMA linha
  (WinUI/Runtime/DWrite 1.8.x); recusar major bumps isolados de componentes
  (o bump do DWrite só se reconsidera com a linha 2.x do Runtime adotada).
- **Single-instancing (17/11)**: arquivos abertos pelo shell concentram em abas
  na janela principal viva (`AppInstance.GetInstances()` + chave `principal-{pid}`
  + fila em LocalSettings); **Nova janela** usa `--new-window` (argv —
  `args.Arguments` da WinUI vem VAZIO em launches por Process.Start do exe).
  Chave fixa órfã fazia o app sair sem abrir (0 processos, sem crash.log).
  `docs/correcoes/JANELA-UNICA-ABAS-2026-11-17.MD`; E2E `Tests/automation/single-instance.ps1`.
- **Tooltip de acelerador suprimida (11/11)**: os aceleradores globais vivem no
  Grid raiz; com `KeyboardAcceleratorPlacementMode` padrão, o hover sobre áreas
  nuas (barra de título) exibia "Ctrl+N" flutuando. Fix = `Hidden` no RootGrid;
  E2E em `Tests/automation/accelerators.ps1` (detalhe: a tooltip NÃO é elemento
  UIA ToolTip e sai quase toda acima do topo da janela — detectar por pixel-diff
  de captura com margem). `docs/correcoes/ATALHOS-TOOLTIP-2026-11-11.MD`.
- **Associação de arquivos `.txt` FUNCIONANDO** (10/11): causa raiz do bloqueio
  anterior não era o empacotador — o contêiner sob `<Application>` precisa ser
  `<Extensions>` do namespace foundation (`uap:Extensions` não existe nesse nível,
  C00CE014) e o arquivo chega via `FileActivatedEventArgs` (AppLifecycle), não via
  argv. Correção + evidência E2E: `docs/correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD`. Os
  pacotes granulares não projetam o AppLifecycle — há uma `<Reference>` direta a
  `Microsoft.Windows.AppLifecycle.Projection.dll` no csproj (sincronizar versão
  com os pacotes ao atualizar).
- **Tema sincroniza entre instâncias** (10/11): `LocalSettings` é compartilhado por
  pacote; cada janela re-lê no `Activated` (`ThemeSync.Resolve`, puro e testado).
- **Release notes**: fonte única em [`RELEASE-NOTES.md`](RELEASE-NOTES.md) — atualize a
  seção da nova release ANTES de criar a tag (`release.yml` monta o `body` via
  `GITHUB_OUTPUT` — o `body_path` da action v3 é ignorado). Para editar o corpo de uma release já publicada é preciso token com
  escopo `repo` (a credencial do git local não tem — tentativa de 29/10 falhou com 404).
- Decisões de comportamento fechadas no §15 da auditoria (undo/`IsDirty`, arquivo
  alterado externamente, Windows-1252, janelas/processos) e **recuperação
  reconectada ao arquivo original** (tokens FAL nos snapshots).
- O `.csproj` usa **referências granulares do Windows App SDK** (WinUI + Runtime +
  DWrite), sem AI/ML/Widgets — não voltar ao metapacote (~40 MB de payload não
  usado). Fundamento e números: `docs/desempenho/DESEMPENHO-E-TAMANHO.MD`.
- Linha de base de desempenho (máquina local): CPU ociosa 0%, Private Working Set
  ~51–67 MB conforme sessão (piso do WinUI 3 medido: 44,7 MB com app vazio),
  partida aquecida ~0,4 s até janela / ~0,65 s até editor; 204 MB instalados
  (self-contained).
- Pacote instalado nesta máquina:
  `46cebc95-b2f1-4e6a-819f-0227204d1c62_1.0.23.0_x64__1xsa4dc8b90qj`
  (publisher `CN=Alessandro`, assinatura Developer). O AUMID da seção anterior
  corresponde a essa família.
- Histórico e causas raiz dos erros de instalação: `docs/INSTALACAO-MSIX.MD`
  (removido em 01/01/2027 junto com o WinUI; conteúdo preservado no git).

## Regras e convenções

- **COMMIT SEMPRE, SEM PEDIR (regra permanente do Alessandro, 12/12/2026)**:
  ao concluir qualquer tarefa/alteração, commitar todo o trabalho imediatamente,
  sem perguntar antes — mesmo que o pedido não tenha mencionado commit.
  **Push é a única exceção**: nunca fazer `git push` sem autorização explícita.
- Commits em inglês no formato conventional (`fix:`, `test:`, `chore:`, `docs:`,
  `ci:`), um grupo funcional por commit.
- Documentação em PT-BR. Um item do checklist só é marcado com evidência (código,
  teste aprovado ou registro de smoke com data).
- Produção permanece **sem trimming** (sessão/recovery usam `System.Text.Json`
  reflexivo); o build trimmed diagnóstico do CI foi removido em 29/12/2026.
- Nunca commitar `.cer`/`.pfx` (cobertos pelo `.gitignore`); com o WinUI fora do
  CI/release, a CI não gera mais certificado de assinatura MSIX.
- Ao trocar de tema/paleta, rodar os testes de contraste — AA é requisito.
- **Regra global de documentação**: a cada vez que mexer no código (csproj, XAML, cs, manifesto, scripts, workflows), verificar se alguma documentação precisa ser atualizada (AGENTS.md, docs/correcoes/, docs/desempenho/, docs/auditorias/, docs/README.MD, RELEASE-NOTES.md, docs/PENDENCIAS.MD, docs/TODO.MD). Não marcar item como concluído sem evidência (código, teste aprovado ou registro de smoke com data). Nunca deixar versões, contagens de testes ou números de pacote desatualizados na documentação.
- **Critérios globais de qualidade de skill (0–10)**:
  1. **Propósito claro (20%)**: o que faz, quando usar, para quem é.
  2. **Especificidade e acionabilidade (20%)**: comandos exatos, caminhos, exemplos copiáveis.
  3. **Regras e restrições (20%)**: o que NÃO fazer, armadilhas conhecidas, pré-requisitos.
  4. **Evidência e validação (15%)**: como provar que funciona, testes, saídas esperadas, fotos/JSON.
  5. **Manutenibilidade (10%)**: quando revisar, o que muda com versões, dependências externas.
  6. **Integração com o projeto (10%)**: referências a arquivos reais do repo, comandos que existem.
  7. **Clareza e linguagem (5%)**: sem ambiguidade, PT-BR, bem escrito.
  Qualquer skill <10 deve ser melhorada até 10, sem afrouxar o teste.

## Documentação de referência

A documentação vive em `docs/` organizada por categoria: ativos na raiz
(`TODO.MD`, `PENDENCIAS.MD`, `AVALONIA.MD`, `CONVENCAO-NOMES.MD`), `desempenho/`,
`auditorias/`, `correcoes/` e registros históricos em `arquivados/` — índice
completo em [`docs/README.MD`](docs/README.MD). Os documentos do legado WinUI/MSIX
(`INSTALACAO-MSIX.MD`, `SMOKE-UI.MD`) saíram do repo em 01/01/2027 junto com o
fonte; o histórico ficou nos `arquivados/` e no git. Evidências visuais ficam em
`docs/smoke-fotos/` (paths estáveis, não mover).

| Arquivo | Conteúdo |
|---|---|
| [`docs/auditorias/AUDITORIA-ARQUITETURA-E-PLANO.MD`](docs/auditorias/AUDITORIA-ARQUITETURA-E-PLANO.MD) | Auditoria completa da arquitetura e plano original |
| [`docs/arquivados/PLANO-CORRECOES-E-CHECKLIST.MD`](docs/arquivados/PLANO-CORRECOES-E-CHECKLIST.MD) | Checklist de execução com evidências por item |
| [`docs/AVALONIA.MD`](docs/AVALONIA.MD) | App atual em Avalonia: mapeamento WinUI→Avalonia, armadilhas do Avalonia 12.2.2, evidência da verificação e limitações |
| [`docs/CONVENCAO-NOMES.MD`](docs/CONVENCAO-NOMES.MD) | Checklist completo de uniformidade para renomeação/rebranding de projetos |
| [`docs/arquivados/SMOKE-TESTES-2026-10-22.MD`](docs/arquivados/SMOKE-TESTES-2026-10-22.MD) | Registro da tentativa de 22/10 e dos bloqueios da época |
| [`docs/arquivados/SMOKE-TESTES-2026-10-28.MD`](docs/arquivados/SMOKE-TESTES-2026-10-28.MD) | Registro de 28–29/10: testes, build, MSIX, instalação e lançamento |
| [`docs/arquivados/VISTORIA-2026-11-19.MD`](docs/arquivados/VISTORIA-2026-11-19.MD) | Vistoria técnica da janela Codex → GLM (19–20/11) |
| [`docs/arquivados/PLANO-OTIMIZACAO-2026-12.MD`](docs/arquivados/PLANO-OTIMIZACAO-2026-12.MD) | Plano completo da auditoria de otimizações (10 análises + Fases 1–6 concluídas) e progresso por fase |
| [`docs/arquivados/SMOKE-UI-RODADAS.MD`](docs/arquivados/SMOKE-UI-RODADAS.MD) | Registro de rodadas do roteiro de smoke (datas, versões e evidências) |
| [`docs/desempenho/DESEMPENHO-E-TAMANHO.MD`](docs/desempenho/DESEMPENHO-E-TAMANHO.MD) | Medições de CPU/RAM/partida/tamanho, experimentos (FDD, GC) e decisões |
| [`docs/desempenho/DESEMPENHO-PROFILING-2026-12-10.MD`](docs/desempenho/DESEMPENHO-PROFILING-2026-12-10.MD) | Profiling em runtime: abertura/digitação/busca/autosave, evidências (traces, counters) e recomendações P0–P3 |
| [`docs/desempenho/ANALISE-ESTATICA-2026-12-11.MD`](docs/desempenho/ANALISE-ESTATICA-2026-12-11.MD) | Análise estática (Fase 2 do TODO): 0 warnings, 0 pacotes vulneráveis; `Paste()` async void e 49 violações de formatação |
| [`docs/desempenho/PROFILING-MEMORIA-2026-12-11.MD`](docs/desempenho/PROFILING-MEMORIA-2026-12-11.MD) | Profiling de memória (Fase 3 do TODO): **leak confirmado** (~105–123 MB por abrir/fechar aba de 10 MB; raiz = `PropertyChanged` sem unsubscribe; crash 0xc000027b sem crash.log) |
| [`docs/desempenho/TESTES-AVANCADOS-2026-12-12.MD`](docs/desempenho/TESTES-AVANCADOS-2026-12-12.MD) | Fase 4 do TODO: fuzz headless 252 casos + fuzz E2E 11 cenários |
| [`docs/desempenho/VALIDACAO-POS-OTIMIZACAO-2026-12-12.MD`](docs/desempenho/VALIDACAO-POS-OTIMIZACAO-2026-12-12.MD) | Fase 6 do TODO: validação pós-otimização, sem regressão de desempenho |
| [`docs/desempenho/LATENCIA-ABA-2026-12-18.MD`](docs/desempenho/LATENCIA-ABA-2026-12-18.MD) | Criação de aba: transições do strip removidas e latência medida (UIA, seleção lógica, quadros) |
| [`docs/desempenho/DESEMPENHO-AVALONIA-2026-12-30.MD`](docs/desempenho/DESEMPENHO-AVALONIA-2026-12-30.MD) | App Avalonia: cold start (~913 ms até a janela), timing por operação (microbenchmarks do núcleo) e otimizações P0–P3 (digitação O(n)/tecla é o P0) |
| [`docs/TODO.MD`](docs/TODO.MD) | Itens abertos da auditoria de otimizações (heap com depurador, observabilidade, mutation testing) |
| [`docs/auditorias/QA-2026-10-30.MD`](docs/auditorias/QA-2026-10-30.MD) | QA profundo: codificações, arquivos grandes (limites), stress, integridade de dados, segurança |
| [`docs/correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD`](docs/correcoes/ASSOCIACAO-ARQUIVOS-2026-11-10.MD) | Associação `.txt`: causa raiz do C00CE014, rota de ativação por arquivo e evidência E2E |
| [`docs/correcoes/FIXES-2026-12-08.MD`](docs/correcoes/FIXES-2026-12-08.MD) | Correções de uso: Tab, restauração de janela minimizada e associação de tipos de texto; limitações de `.bat`/`.cmd` e do verbo Editar |
| [`docs/correcoes/FIX-LEAK-MEMORIA-2026-12-11.MD`](docs/correcoes/FIX-LEAK-MEMORIA-2026-12-11.MD) | Correção do vazamento de memória: causa raiz (x:Bind no singleton + handlers sem unsubscribe), antes/depois do harness e armadilha de build do XamlCompiler |
| [`docs/correcoes/CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD`](docs/correcoes/CANCELAR-ESQUERDA-E-THREAD-UI-2027-01-01.MD) | Correções achadas no smoke Linux real: “Cancelar”/Esc no diálogo de alterações não salvas descartavam o texto (`DialogResult.Close`) e o marcador `•` ficava preso após salvar (`PropertyChanged` fora da UI thread) |
| [`docs/correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD`](docs/correcoes/TITULO-JANELA-SEM-BULLET-2027-01-01.MD) | Marcador `•` removido do título do SO (glifo errado no frame `mutter-x11-frames`); sujo fica só no pill; título usa `NoteTitle` |
| [`docs/correcoes/TECLAS-ACENTO-LINUX-LAYOUT-IBUS-2027-01-01.MD`](docs/correcoes/TECLAS-ACENTO-LINUX-LAYOUT-IBUS-2027-01-01.MD) | Acentos/dead keys no Linux: engine ibus/XWayland em `us` apesar de `br`; `ibus engine xkb:br::por`; matriz ABNT2 e comandos de diagnóstico |
| [`docs/correcoes/ASSOCIACOES-TIPOS-E-EDITAR-2027-01-01.MD`](docs/correcoes/ASSOCIACOES-TIPOS-E-EDITAR-2027-01-01.MD) | Associações expandidas: 75 extensões no ps1, verbo Editar (`.bat`/`.cmd` edit-only), ShellNew só `.txt`, `.iss` alinhado; Linux com 56 MIME types e template XDG |
| [`docs/correcoes/IMPRESSAO-E2E-CUPS-2027-01-01.MD`](docs/correcoes/IMPRESSAO-E2E-CUPS-2027-01-01.MD) | E2E de impressão contra CUPS real sem impressora: cupsd privado rootless, fila raw socket, sink Python, `scripts/print-e2e-cups.sh` + `PrintE2ECupsTests` opt-in |
| [`docs/correcoes/INSTALLER-RELEASE-CI-2027-01-01.MD`](docs/correcoes/INSTALLER-RELEASE-CI-2027-01-01.MD) | Release v1.0.24: correções do ISCC no CI (AppId `{{GUID}}`, `/O`+`/F`), versionamento dos artefatos e release publicada |
| [`docs/PENDENCIAS.MD`](docs/PENDENCIAS.MD) | Pendência ativa única: smoke Windows do instalador com as associações expandidas/Editar/ShellNew/uninstall (o E2E CUPS Linux foi concluído em 01/01) |
| [`docs/correcoes/JANELA-UNICA-ABAS-2026-11-17.MD`](docs/correcoes/JANELA-UNICA-ABAS-2026-11-17.MD) | Single-instancing com abas: design, armadilhas (argv vazio, chave órfã) e evidência E2E |
| [`docs/correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD`](docs/correcoes/TEMA-PINCEIS-ESTAVEIS-2026-11-20.MD) | Tema: causa raiz (pincéis trocados vs `{ThemeResource}`), pincéis estáveis, matriz 5×5 de transições e limitações |
| [`docs/correcoes/TEMA-ABAS-SELECAO-2026-12-18.MD`](docs/correcoes/TEMA-ABAS-SELECAO-2026-12-18.MD) | Abas: pill de 4 cantos, Selection mais escura que Hover, hover do "x" visível, "+" alinhado, foco ao trocar de aba |
| [`docs/auditorias/QA-2026-11-17.MD`](docs/auditorias/QA-2026-11-17.MD) | Auditoria da single-instancing: 7 achados corrigidos + bateria completa (byte a byte) |
| [`docs/auditorias/RACE-AUDIT-2026-10-30.MD`](docs/auditorias/RACE-AUDIT-2026-10-30.MD) | Auditoria de corridas: R1/R2 (snapshot ressuscitado), R5 (tmp órfão) |
| [`docs/auditorias/REVISAO-AUDITORIA-CLAUDE-2026-10-30.MD`](docs/auditorias/REVISAO-AUDITORIA-CLAUDE-2026-10-30.MD) | Revisão cruzada de auditoria externa: achados M/H corrigidos |
| [`docs/auditorias/AUDITORIA-CERTIFICADOS-2026-11-02.MD`](docs/auditorias/AUDITORIA-CERTIFICADOS-2026-11-02.MD) | Certificados: decisões, stores, rejeição de major bump isolado |
| [`docs/correcoes/ATALHOS-TOOLTIP-2026-11-11.MD`](docs/correcoes/ATALHOS-TOOLTIP-2026-11-11.MD) | Tooltip "Ctrl+N" flutuante: causa raiz e correção |
| [`docs/correcoes/DIALOGOS-ACENTRO-E-FECHO-2026-12-28.MD`](docs/correcoes/DIALOGOS-ACENTRO-E-FECHO-2026-12-28.MD) | Botão default cinza (divisão inteira na math HSL) → accent da paleta; `ThemeWindow` → card in-window `ThemeDialog`; botão X nos cartões |
| [`docs/correcoes/NOVO-ARQUIVO-TEXTO-2026-12-29.MD`](docs/correcoes/NOVO-ARQUIVO-TEXTO-2026-12-29.MD) | “Novo > Arquivo de texto”: ProgId órfão (`ZCode Text`) em `.txt` + falta de `txtfile\ShellNew`; correção + limpeza de 22 valores padrão pendurados + armadilhas de script |
| [`docs/correcoes/ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD`](docs/correcoes/ASSOCIACAO-ARQUIVOS-AVALONIA-2026-12-29.MD) | Associação de `.txt` + ícone do Slinky (Avalonia, exe não empacotado): ProgId `SlinkyNotes.txt`, ícone, menu Novo e “Abrir com”; `UserChoice` protegido pelo Windows exige “Sempre” uma vez; script reversível |
