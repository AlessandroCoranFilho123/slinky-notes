# Acentos e dead keys no Linux: layout ativo estava US (não é bug do app) — 01/01/2027

## Sintoma

No Linux real (Zorin OS 18.2, GNOME/Wayland, app Avalonia via XWayland), o
usuário relatou que o "bloco de notas" não aceitava `ã`, `~`, `^`, `´` e `` ` ``
(teclas de acento do teclado ABNT2).

## Investigação (evidência coletada na sessão)

O app Avalonia 12.2.2 **não implementa composição de dead keys por conta
própria**: no X11 ele envia as teclas para a pilha do sistema. Quando detecta
`XMODIFIERS=@im=ibus` (ou `QT_IM_MODULE=ibus`), usa o IME DBus do ibus
(`IBusX11TextInputMethod`); se não, cai no XIM/`Xutf8LookupString` (tabela de
Compose do X11). Em ambos os caminhos, quem decide o mapa de teclas e a
composição é o **layout/engine ativo na sessão**.

Estado encontrado na máquina:

- `gsettings get org.gnome.desktop.input-sources sources` → `[('xkb', 'br')]`
  e `localectl status` → `X11 Layout: br` (configuração declarada correta).
- Mas o estado **runtime** estava divergente:
  - `ibus engine` → `xkb:us::eng` (engine ativo = US);
  - `xprop -root _XKB_RULES_NAMES` → `"evdev", "pc105", "us", ...`;
  - `xmodmap -pke` **sem dead keys**: `keycode 48 = apostrophe quotedbl`
    (no ABNT2 essa tecla é `dead_tilde/dead_circumflex`) e
    `keycode 34 = bracketleft braceleft` (no ABNT2 é
    `dead_acute/dead_grave`).

Com o mapa US ativo, as teclas físicas de acento do ABNT2 entregam
apóstrofo/colchetes e não existem dead keys: `ã`, `´`, `^`, `~`, `` ` ``
simplesmente não são geradas — em **qualquer cliente X11** da sessão, não só
no Slinky Notes. O primeiro probe com `XTest` reproduziu o sintoma: a tecla
física do til (keycode 48) inseriu `'` (interpretação US).

## Correção aplicada (ambiente da sessão, sem alteração de código)

Alinhar o engine ativo com o layout declarado:

```bash
ibus engine xkb:br::por
```

Imediatamente:

- `ibus engine` → `xkb:br::por`;
- `_XKB_RULES_NAMES` passou a `br`;
- `xmodmap -pke` voltou a mostrar
  `keycode 48 = dead_tilde dead_circumflex ...` e
  `keycode 34 = dead_acute dead_grave ...`.

Para persistir no próximo login, o `gsettings` já está com `br` (basta
sair e entrar na sessão). Se o engine voltar a US sozinho, reabrir
Configurações → Teclado e garantir "Portuguese (Brazil)" como única fonte,
ou repetir o comando acima.

## Verificação no app (XTest + instância isolada)

Com o layout `br` ativo, eventos `XTestFakeKeyEvent` (mesmo caminho do
teclado físico) numa janela isolada do app, lendo o texto pelo snapshot de
recovery (autosave em 2 s) e por log temporário de `KeyDown`/`TextInput`:

| Sequência (tecla física ABNT2) | Resultado no editor |
|---|---|
| `dead_tilde` + `a` | `ã` |
| `dead_acute` + `a` | `á` |
| Shift + `dead_circumflex` + `a` | `â` |
| Shift + `dead_grave` + `a` | `à` |
| `dead_tilde` + `n` | `ñ` |
| `dead_tilde` + espaço | `~` |
| Shift + `dead_circumflex` + espaço | `^` |
| Shift + `dead_grave` + espaço | `` ` `` |
| AltGr (`ISO_Level3_Shift`) + tecla 34 | `´` (nível 3 do XKB) |

Ressalva do Compose X11: `dead_acute` + espaço produz apóstrofo (`'`), não
`´`, porque a tabela padrão do X11 (`/usr/share/X11/locale/en_US.UTF-8/Compose`,
incluída pela `pt_BR.UTF-8`) define
`<dead_acute> <space> : "'" apostrophe`. O acento agudo avulso no ABNT2 sai
pelo nível 3 (AltGr + tecla do agudo), que funciona. Essa regra é do sistema
X11/Compose, compartilhada por outros clientes, e não do app.

## Diagnóstico rápido (se voltar a acontecer)

```bash
ibus engine                                   # engine real da sessão
xprop -root _XKB_RULES_NAMES                  # layout XKB dos clientes X11
xmodmap -pke | grep -E 'keycode  (34|48)'     # dead keys presentes?
gsettings get org.gnome.desktop.input-sources sources
```

Se `ibus engine`/`_XKB_RULES_NAMES` mostrarem `us` enquanto o teclado é
ABNT2, a sessão está com a fonte errada: `ibus engine xkb:br::por` (ou
reaplicar a fonte em Configurações → Teclado e fazer logout/login).

## Por que o app não emula dead keys

Emular composição ABNT2 dentro do `NotePage` a partir de `PhysicalKey`
seria uma gambiarra específica de layout que quebraria outros layouts
(US International, espanhol etc.) e duplicaria a composição que já existe
no ibus/XKB. A correção correta é o layout da sessão; o app apenas consome
o texto composto pela plataforma.
