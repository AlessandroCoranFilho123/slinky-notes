# Skill: winui-desktop-automation

Automação de desktop real para regressão de UI do Slinky Notes (WinUI 3 / WindowsAppSDK). Roda contra o pacote de desenvolvimento instalado (`46cebc95-b2f1-4e6a-819f-0227204d1c62_1xsa4dc8b90qj`).

## Quando usar
- Validar comportamento de janela que testes headless não alcançam: arrasto pela barra de título, Aero Snap (topo/esquerda/direita), maximizar/restaurar, foco ao trocar de aba, hover de tema, tooltip de acelerador.
- Reproduzir bugs de UI antes de afirmar que estão corrigidos.
- Gerar evidência executável (capturas + JSON de geometria UIA) para documentar correções em `docs/correcoes/`.

## Regras de ouro (do repo)
- **Nunca** usar `SetCursorPos` para mover o mouse no WinUI 3: o WinUI consome WM_POINTER e `SetCursorPos` não dispara estados de hover. Use `mouse_event` com `MOUSEEVENTF_ABSOLUTE` em passos pequenos (~35–40 ms por segmento).
- **Sempre** garantir que a janela esteja em foreground antes de medir (`ActivateWindow` com `ShowWindow(SW_SHOW)` + `SetForegroundWindow` + soltar lock Alt se necessário).
- Geometria sempre via UIA `BoundingRectangle`, nunca coordenadas fixas (a janela se move entre rodadas).
- Cada leitura de UIA após `Stop-Process` deve ser feita em um **PowerShell filho novo**; o client UIA do processo que mata a janela fica amarrado à janela morta.
- Arquivo 100% ASCII (PowerShell 5.1 + UTF-8 sem BOM quebram acentos).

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

## Exemplo de evidência
```
normal: janela=1200x624 conteudo=1184x543
maximizado: janela=1616x876 conteudo=1600x788 zoomed=True
snap-esquerda: janela=814x867 conteudo=798x786
snap-direita: janela=814x867 conteudo=798x786
WINDOW SNAP: TODAS PASS
```
