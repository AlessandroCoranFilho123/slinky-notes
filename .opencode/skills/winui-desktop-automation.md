# Skill: winui-desktop-automation

> **Escopo (29/12/2026):** legado WinUI 3. O produto atual é o app Avalonia
> (`SlinkyNotes.Avalonia/`), coberto por testes headless; o pacote MSIX
> (`46cebc95-b2f1-4e6a-819f-0227204d1c62_1xsa4dc8b90qj`) foi desinstalado e não
> é mais publicado. Esta skill só se aplica se o pacote WinUI for gerado e
> instalado manualmente.

Automação de desktop real para regressão de UI do Slinky Notes (WinUI 3 / WindowsAppSDK). Roda contra o pacote de desenvolvimento instalado (`46cebc95-b2f1-4e6a-819f-0227204d1c62_1xsa4dc8b90qj`).

## Quando usar

- Validar comportamento de janela que testes headless não alcançam: arrasto pela barra de título, Aero Snap (topo/esquerda/direita), maximizar/restaurar, foco ao trocar de aba, hover de tema, tooltip de acelerador.
- Reproduzir bugs de UI antes de afirmar que estão corrigidos.
- Gerar evidência executável (capturas + JSON de geometria UIA) para documentar correções em `docs/correcoes/`.

## Pré-requisitos

1. Pacote de desenvolvimento instalado:
   ```powershell
   Add-AppxPackage -Path <bundle> -ForceUpdateFromAnyVersion -ForceApplicationShutdown
   Start-Process 'shell:AppsFolder\46cebc95-b2f1-4e6a-819f-0227204d1c62_1xsa4dc8b90qj!App'
   ```
2. PowerShell 5.1 (`powershell.exe`) — nativo do Windows. Não usar `pwsh`.
3. Janela visível na tela (resolução com a janela visível).
4. Nenhum documento do usuário sem salvar no app (os scripts fecham abas e limpam estado derivado).

## Regras de ouro (do repo)

1. **Nunca usar `SetCursorPos`** para mover o mouse no WinUI 3: o framework consome WM_POINTER e `SetCursorPos` não dispara estados de hover. Usar `mouse_event` com `MOUSEEVENTF_ABSOLUTE` em passos pequenos (~35–40 ms por segmento).
2. **Sempre garantir que a janela esteja em foreground** antes de medir (`ActivateWindow` com `ShowWindow(SW_SHOW)` + `SetForegroundWindow` + soltar lock Alt se necessário).
3. Geometria sempre via UIA `BoundingRectangle`, nunca coordenadas fixas (a janela se move entre rodadas).
4. Cada leitura de UIA após `Stop-Process` deve ser feita em um **PowerShell filho novo**; o client UIA do processo que mata a janela fica amarrado à janela morta.
5. Arquivo 100% ASCII (PowerShell 5.1 + UTF-8 sem BOM quebram acentos).

## Estrutura padrão de um script

1. Limpar estado derivado (`Recovery\*`, `session-*.json`) sem tocar em documentos do usuário.
2. Abrir o app via `shell:AppsFolder\<AUMID>!App`.
3. Medir estado normal (frame via `GetWindowRect`/`IsZoomed`, conteúdo via UIA maior `TabView`/`Document`/`Edit`).
4. Executar a ação (arrasto real, clique, digitação).
5. Medir pós-ação e comparar conteúdo vs frame (o conteúdo deve acompanhar a janela; não basta `IsZoomed`).
6. Salvar foto e JSON de resultado em `docs/smoke-fotos/<data>/` ou `%TEMP%`.
7. Encerrar o processo limpo.

## Script existente

- `Tests/automation/window-snap.ps1` — arrasto real para topo/esquerda/direita; valida `IsZoomed`, meia tela e conteúdo acompanhando o frame.

## Exemplo de saída esperada (sucesso)

```
normal: janela=1200x624 conteudo=1184x543 tela=1600x900
== arrasto para o topo (maximizar) ==
  maximizar: janela=1616x876 conteudo=1600x788 zoomed=True
restaurado: janela=1200x624 conteudo=1184x543
== arrasto para a borda esquerda ==
  snap-esquerda: janela=814x867 conteudo=798x786 zoomed=False
== arrasto para a borda direita ==
  snap-direita: janela=814x867 conteudo=798x786 zoomed=False
WINDOW SNAP: TODAS PASS
```

## Exemplo de saída de erro (falha)

```
FAIL: maximizar: janela nao ficou maximizada (IsZoomed=false)
FAIL: maximizar: conteudo nao cresceu (antes=1184 depois=1184)
FALHAS:
 - maximizar: janela nao ficou maximizada (IsZoomed=false)
 - maximizar: conteudo nao cresceu (antes=1184 depois=1184)
Exit code: 1
```

## Quando considerar corrigido

- `IsZoomed=true` (topo) ou meia tela (esquerda/direita) **E** o conteúdo UIA acompanha largura/altura da janela (±40 px largura, ±140 px altura).
- Conteúdo não transborda (`content.W <= window.W + 2` e `content.H <= window.H + 2`).
- Não há faixa preta ao redor (pixel de canto não é `0,0,0` exceto borda do sistema).
