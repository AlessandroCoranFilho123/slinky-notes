# Skill: contrast-theme-matrix

> **Escopo (29/12/2026):** legado WinUI 3 (pacote MSIX desinstalado). Para o app
> Avalonia atual, trocas de tema são cobertas por testes headless de contraste e
> de `ThemeService`; os scripts `Tests/automation/tab-hover.ps1` exigem o pacote
> WinUI instalado.

Validação da matriz 5×5 de transições de tema do Slinky Notes (claro/escuro × 5 temas) e detecção de resíduo de paleta anterior.

## Quando usar

- Após qualquer bump do WindowsAppSDK (os testes headless de paleta/contraste NÃO cobrem este risco).
- Após alterar `ThemeService`, `RecursosDeCorAba`, `ThemePalette` ou estilos do TabView.
- Antes de afirmar que uma troca de tema está "limpa" (sem flash azul, sem resíduo, sem "x" preso).

## O que valida (25 combinações)

Para cada transição (origem → destino), com cursor real:

| # | Verificação | Critério de passe |
|---|---|---|
| 1 | Hover na aba não selecionada | header = `Hover` (mais clara que Selection), tol ±5 |
| 2 | Hover no "x" da não selecionada | overlay visível, delta ≥ 8 sobre o header |
| 3 | Hover na aba selecionada | header NÃO muda (fica sempre em Selection), tol ±5 |
| 4 | Hover no "x" da selecionada | overlay visível sobre o header |
| 5 | Pós-leave | "x" volta ao fundo da aba (Selection/Surface, tol ±5) |
| 6 | Azul-sistema | 0 px de #0078D4 vizinhos |
| 7 | Resíduo do tema anterior | ≤ 300 px de pixels da paleta antiga |
| 8 | "+" alinhado ao "x" | |centroY(+) − centroY(aba)| ≤ 2 |
| 9 | Cantos arredondados | mostram o strip (cor de Surface) |
| 10 | Gap entre abas | ≥ 2 px, mostra o strip |

## Regras de automação (do repo)

1. `SetCursorPos` NÃO dispara hover no WinUI 3 (WM_POINTER). Usar `mouse_event` ABSOLUTE em passos (~40 ms).
2. Estados de hover exigem janela ativa: `ShowWindow(SW_SHOW)` + `SetForegroundWindow` + soltar lock Alt.
3. Geometria sempre via UIA `BoundingRectangle` (janela se move entre rodadas).
4. Garantir 3 abas via UIA (contagem + retry de `Ctrl+T`) antes de medir.
5. Arquivo 100% ASCII (PowerShell 5.1 + UTF-8 sem BOM quebram acentos).

## Script existente

- `Tests/automation/tab-hover.ps1` — matriz 5×5, fotos por transição, resultado `MATRIZ DE TRANSICOES: TODAS PASS`.

## Exemplo de saída esperada (sucesso)

```
== LightDefault -> LightDefault ==
  hover nao-sel: header=[232,232,232] x=[232,232,232] azul=0
  hover x nao-sel: [255,255,255] header=[232,232,232] delta=23 azul=0
  hover sel: header=[200,200,200] x=[200,200,200] azul=0
  hover x sel: [255,255,255] header=[200,200,200] delta=55 azul=0
  pos-leave: headerSel=[200,200,200] strip=[243,243,243] azul=0 residuo=0
  + hover: [255,255,255] azul=0
...
MATRIZ DE TRANSICOES: TODAS PASS
```

## Exemplo de saída de falha (não passar)

```
pos-leave: headerSel=[200,200,200] strip=[243,243,243] azul=12 residuo=450
FALHAS:
 - LightDefault->DarkDefault: pos-leave: 12 px azul-sistema
 - LightDefault->DarkDefault: pos-leave: 450 px residuos do tema anterior LightDefault
Exit code: 1
```

## Quando considerar a skill cumprida

- 25/25 transições PASS.
- 0 px de azul-sistema em todas as medições.
- Resíduo ≤ 300 px em todas as transições.
- `tab-hover.ps1` executado após qualquer bump do WindowsAppSDK.
