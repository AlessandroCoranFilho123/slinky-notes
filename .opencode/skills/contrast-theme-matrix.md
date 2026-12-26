# Skill: contrast-theme-matrix

Validação da matriz 5×5 de transições de tema do Slinky Notes (claro/escuro × 5 temas) e detecção de resíduo de paleta anterior.

## Quando usar
- Após qualquer bump do WindowsAppSDK (os testes headless de paleta/contraste NÃO cobrem este risco).
- Após alterar `ThemeService`, `RecursosDeCorAba`, `ThemePalette` ou estilos do TabView.
- Antes de afirmar que uma troca de tema está "limpa" (sem flash azul, sem resíduo, sem "x" preso).

## O que valida (25 combinações)
Para cada transição (origem → destino), com cursor real:
1. Hover na aba não selecionada: header = `Hover` (mais clara que Selection).
2. Hover no "x" da não selecionada: overlay visível (diferente do header).
3. Hover na aba selecionada: header NÃO muda (fica sempre em Selection).
4. Hover no "x" da selecionada: overlay visível sobre o header.
5. Pós-leave: "x" volta ao fundo da aba (Selection na selecionada, Surface na não selecionada, tolerância ±5).
6. Zero pixels de azul-accent do sistema (#0078D4 vizinhos).
7. Zero resíduo de pixels da paleta do tema anterior (limite 300 px).
8. "+" alinhado ao centro do "x" (|centroY(+) − centroY(aba)| ≤ 2).
9. Cantos arredondados mostram o strip; gap entre abas ≥ 2 px.

## Regras de automação (do repo)
- `SetCursorPos` NÃO dispara hover no WinUI 3 (WM_POINTER). Use `mouse_event` ABSOLUTE em passos.
- Estados de hover exigem janela ativa; use `ShowWindow(SW_SHOW)` + `SetForegroundWindow` + soltar lock Alt.
- Geometria sempre via UIA `BoundingRectangle` (janela se move entre rodadas).
- Garantir 3 abas via UIA (contagem + retry de `Ctrl+T`) antes de medir.

## Script existente
- `Tests/automation/tab-hover.ps1` — matriz 5×5, fotos por transição, resultado `MATRIZ DE TRANSICOES: TODAS PASS`.

## Evidência esperada (exemplo)
```
hover nao-sel: header=[232,232,232] x=[232,232,232] azul=0
hover x nao-sel: [255,255,255] header=[232,232,232] delta=23 azul=0
pos-leave: headerSel=[200,200,200] strip=[243,243,243] azul=0 residuo=0
```
