# Diálogos: accent do botão default, modal de tema in-window e botão X (28/12/2026)

Correções pedidas pelo usuário sobre a versão Avalonia (avaliação pré-troca oficial):

## 1. Botão default ("Salvar") renderizava cinza

**Sintoma:** no diálogo "Alterações não salvas" (e em todo botão default), o
botão saía `#6A6A6A` (cinza) em vez do accent.

**Causa raiz (duas, somadas):**

1. `SystemAccent.Shift/HueToRgb` usavam divisão inteira: `t < 1 / 6`, `t < 1 / 2`,
   `t < 2 / 3` são `t < 0` em C# — todas as branches caíam em `return p` e cada
   variante HSL virava um cinza chapado (`Light2(#0078D7)` = `#6A6A6A`).
2. A leitura do accent do sistema (`registry Explorer\Accent\AccentColor`) devolvia
   `null` no contexto do app e caía no fallback — ou seja, mesmo sem o bug (1) a
   cor não vinha da fonte planejada.

**Correção:** o botão default usa o **accent da paleta do tema**
(`ThemePalette.Accent`: `#4FC1FF` no DarkDefault, `#0067C0` no LightDefault),
com fill = accent as-is, hover/pressed = shift HSL (literais `1.0 / 6.0` etc.) e
foreground preto/branco por contraste WCAG AA. `SystemAccent` ficou só com a math
de cor (variantes + contraste), sem registry. Decisão de produto: o spec é o
accent da paleta (azul nos temas default), determinístico entre máquinas.

**Regressão:** `AccentButton_FillIsThemePaletteAccent_NotFlatGray` e
`SystemAccent_VariantsShiftLightnessAndKeepHue_NotFlatGray` (falhavam antes:
fill era `#6A6A6A`).

## 2. Janela de tema flutuava sobre os modais

**Sintoma:** "Configurar..." abria o `ThemeWindow` (janela separada); com um
diálogo aberto na janela principal, a janela de tema ficava **por cima** do
cartão do diálogo.

**Correção:** `ThemeWindow` removido; novo `ThemeDialog` (`DialogCard`) hospedado
pelo `DialogHost` da janela principal — card in-window com os mesmos rádios
(aplicam o tema imediatamente) e botão X. Não existe mais janela separada para
trocar de tema; `DialogCoordinator.ShowAsync` virou genérico sobre `DialogCard`.

## 3. Botão X nos modais

Os cartões não têm mais title bar de janela (desde a refactorização in-window),
então cada card ganhou um botão X (`DialogCloseButton`, 28×28, corner 4, hover =
`Hover` da paleta para ficar visível nos dois grupos): fecha com
`DialogResult.None` (message), `null` (print) ou sem tocar o tema (tema). Esc
continua mapeado ao botão de fechar (`DialogCard.CloseButton` = OkButton /
CancelButton / DismissButton).

## Evidência (28/12/2026, Windows 10 19045)

- Pixel probe no app Release: `Salvar` = `#4FC1FF` (accent da paleta DarkDefault),
  `Cancelar` = `#2D2D2D` (neutro medido no WinUI).
- UIA probe: "Configurar..." abre o card in-window (`Escolha um tema` + rádios +
  X 28×28) com **1 janela top-level** do processo; Esc fecha o card.
- Testes: Avalonia headless **84/84**; Core **416/416**.

## Paridade mantida de propósito

- Diálogo de exclusão continua com "Cancelar" como default/accent
  (`DefaultButton = Close` do WinUI).
- `Close` (Cancelar/Esc) em "Alterações não salvas" continua fechando a aba
  descartando (comportamento do app WinUI publicado; asserado em teste).
- Card/neutro/medidas do diálogo seguem o registro anterior
  (`DIALOGOS` in-window, `docs/AVALONIA.MD`).