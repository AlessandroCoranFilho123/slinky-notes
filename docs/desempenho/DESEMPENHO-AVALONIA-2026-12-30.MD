# Desempenho do app Avalonia — cold start, timing geral e otimizações (30/12/2026)

Medição do **app Avalonia** (produto atual), não do legado WinUI. Nada no código de
produção foi alterado nesta sessão — só harness de medição em
`%TEMP%\opencode\slinkynotes-perf-avalonia\` (`bench/` console net10.0 + `cold-start.ps1`).
O estado do usuário foi preservado: a instância primária em execução (PID 26192) não
foi tocada e nenhum `session-<pid>` de medição ficou para trás.

Ambiente: Windows 10 19045 x64, AMD Ryzen 7 5700X (16 threads lógicas), .NET
10.0.16, app instalado em `%LOCALAPPDATA%\Programs\SlinkyNotes`
(framework-dependent win-x64). Cultura invariante nos microbenchmarks.

---

## 1. Resumo executivo

| Área | Resultado | Veredito |
|---|---|---|
| **Cold start** (processo → janela visível) | **mediana 913 ms** (897–938) | Aceitável; baixa variância |
| **Digitação** em doc grande (custo por tecla) | **18,94 ms @ 10 MB, 80,50 ms @ 50 MB** | **Ruim — O(n) por tecla** (P0) |
| Digitação com fast-path proposto | 2,29 ms @ 10 MB, 15,53 ms @ 50 MB | ~5–8× mais barato |
| Abrir arquivo (decode só CPU) | 25,51 ms @ 10 MB, 149,99 ms @ 50 MB | Ótimo (não é gargalo) |
| Autosave (serializa snapshot) | 33,10 ms @ 10 MB, 180,93 ms @ 50 MB | Custo real em doc grande (P1) |
| Busca (por tecla da find bar) | 2,10 ms @ 10 MB, 10,24 ms @ 50 MB | Aceitável (P2) |
| Substituir tudo | 13,11 ms @ 10 MB, 69,37 ms @ 50 MB | One-shot, aceitável |

Causa-raiz do principal problema (digitação): o setter de `NoteDocument.Text` chama
`NormalizeLineEndings` — que **aloca um `StringBuilder` do tamanho total e copia
caractere a caractere mesmo quando o texto já é só LF** — e compara a string inteira,
**a cada tecla**. É O(n) de alocação+cópia por tecla.

---

## 2. Cold start

Método: `cold-start.ps1` lança o exe com `--new-window` (pula o lock
single-instance, para não conflitar com a instância primária do usuário) e mede do
`Start-Process` até `Process.MainWindowHandle != 0` (janela principal visível). 5
partidas; cada instância é encerrada em seguida e o `session-<pid>.json` que cria é
removido.

| Métrica | min | mediana | máx | média |
|---|---:|---:|---:|---:|
| Janela visível | 897 ms | **913 ms** | 938 ms | 918 ms |

Leituras:

- **Baixa variância** (±20 ms) — partida estável.
- O valor inclui partida do processo + JIT + init de plataforma Avalonia + carga de
  XAML (`App.axaml` recursos/temas + `MainWindow.axaml`) + criação/show da janela.
- **Não inclui** o restore de sessão/recovery/recentes: ele roda **depois** do show
  (no `MainWindow_Opened`) e lê arquivos minúsculos (recovery 156 B, sessão vazia,
  recentes 1 KB, settings 30 B) — custo desprezível (<1 ms).
- `--new-window` pula a aquisição do lock (~poucos ms); a partida **primária** real fica
  ≈ 913–920 ms.
- Estas são partidas de **processo novo com cache de arquivos do SO aquecido** (o app
  já estava em execução). A primeira partida após o boot (cache frio, lendo ~128 MB de
  DLLs do disco) tende a ser mais lenta.
- Há um **snapshot de recovery pendente** (`Recovery\7428ae37….json`): a próxima
  abertura real exibe o diálogo "Notas não salvas encontradas" — é uma interrupção de
  UX no startup, não de timing.
- Comparação histórica (não direta): o app WinUI 1.0.23 media 447 ms até a janela
  (`DESEMPENHO-PROFILING-2026-12-10.MD`), mas em MSIX self-contained e como instância
  primária — metodologias/empacotamento diferentes.
- Para decompor os 913 ms por fase seria necessário trace (`dotnet-trace`);
  contribuintes prováveis: JIT/CLR, init Avalonia, FluentTheme + recursos do
  `App.axaml`, construção do `MainWindow.axaml`, ícone da janela.

---

## 3. Timing geral das operações (microbenchmarks)

Método: `bench/` (console net10.0 Release) referencia o `SlinkyNotes.Core` real e mede
`TextFileCodec`, `TextSearch` e `RecoverySnapshotCodec` sobre corpus de 100 KB a 50 MB
(linhas com a palavra `needle`). Mediana de 3–7 amostras por operação/tamanho (menos
amostras nos tamanhos grandes). "Digitar" mede o que o setter de `NoteDocument.Text`
faz por tecla (`NoteEditor_TextChanged` → `noteModel.Text = EditorText`).

Valores em **ms** (mediana):

| Operação | 100 KB | 1 MB | 10 MB | 50 MB |
|---|---:|---:|---:|---:|
| Abrir: `Decode(bytes)` (só CPU) | 0,39 | 2,93 | 25,51 | 149,99 |
| **Digitar: setter `Text` hoje** (normalize+cópia+compara) | 0,25 | 2,54 | **18,94** | **80,50** |
| Digitar: fast-path proposto (sem cópia) | 0,01 | 0,13 | 2,29 | 15,53 |
| Buscar: `FindNext`+`Count` por tecla da find bar | 0,04 | 0,43 | 2,10 | 10,24 |
| Substituir tudo: `ReplaceAll` | 0,14 | 1,88 | 13,11 | 69,37 |
| Autosave: `Serialize` snapshot JSON | 0,37 | 4,66 | 33,10 | 180,93 |

Observações:

- Variância entre execuções do "hoje": ±15–25% (pressão de GC/alocação); o padrão
  (O(n) por tecla) se mantém.
- `Decode` é rápido — o gargalo "abrir 10 MB = 9–17 s" do WinUI era específico de
  WinRT/marshal, não do decode. **Ponto cego**: a abertura de arquivo grande na UI
  (render do `TextBox` Avalonia com 10 MB+) não foi medida aqui.
- O fast-path medido = `IndexOf('\r')` + `string.Equals` contra instância distinta
  (memcmp O(n) completo, pior caso). Ainda é O(n), mas **sem alocação/cópia**.

---

## 4. Achados e otimizações (priorizadas)

### P0 — Digitação em documentos grandes (O(n) por tecla)

**Evidência:** `NoteDocument.Text` (setter) executa, a cada tecla:

```csharp
value = TextFileCodec.NormalizeLineEndings(value ?? string.Empty, out _); // aloca StringBuilder(total) + copia
if (string.Equals(text, value, StringComparison.Ordinal)) return;          // compara o texto inteiro
```

`NormalizeLineEndings` **sempre** reconstrói a string num `StringBuilder(text.Length)`
e faz `ToString()`, mesmo quando o texto já é só LF — que é o caso do editor durante a
digitação (o `TextBox` mantém LF internamente; ver comentário no próprio setter). Ou
seja, aloca e copia o documento inteiro por tecla à toa.

**Custo medido:** 18,94 ms/tecla @ 10 MB e 80,50 ms/tecla @ 50 MB (≈ 12 teclas/s —
digitação travada). Em doc ≤ 1 MB é imperceptível (≤ 2,54 ms).

**Correção proposta (fast-path, pequena e segura):** pular a normalização quando o
valor não contém `\r` (já está em LF):

```csharp
set
{
    value ??= string.Empty;
    if (value.IndexOf('\r') >= 0)
    {
        value = TextFileCodec.NormalizeLineEndings(value, out _); // colou CRLF/CR: normaliza
    }
    if (string.Equals(text, value, StringComparison.Ordinal)) return;
    text = value;
    IsDirty = true;
    OnPropertyChanged();
    ScheduleAutosave();
}
```

`IndexOf('\r')` é O(n) mas **sem alocação**; a igualdade continua O(n) (memcmp barato).
Ganho medido: **~8× @ 10 MB (18,94 → 2,29 ms) e ~5× @ 50 MB (80,50 → 15,53 ms)**.
Comportamento preservado: colar CRLF ainda normaliza (entra no ramo `IndexOf >= 0`).
Requer teste (paste com CRLF normaliza; digitação LF não aloca cópia).

**Arquivo:** `SlinkyNotes.Core/NoteDocument.cs` (setter `Text`).

### P1 — Autosave serializa o texto inteiro a cada debounce

`RunAutosaveTickAsync` serializa o snapshot JSON completo (texto incluído) a cada
debounce (~2 s) enquanto dirty: **33,10 ms @ 10 MB, 180,93 ms @ 50 MB**. Roda em
background (`Task.Run`), então não trava a UI, mas é CPU/I/O real em doc grande e
gera lixo (string JSON do tamanho do doc). Possibilidades: reduzir a frequência, pular
when o texto não mudou desde o último snapshot (já há comparação `Text`), ou serializar
de forma mais enxuta. **Arquivo:** `SlinkyNotes.Core/NoteDocument.cs`
(`RunAutosaveTickAsync`) + `RecoverySnapshotCodec`.

### P2 — Busca conta ocorrências O(n) a cada tecla da find bar

`UpdateFindStatus` chama `TextSearch.CountOccurrences` (varre o texto todo) a cada
tecla digitada na caixa de localizar: 2,10 ms @ 10 MB, 10,24 ms @ 50 MB. Aceitável, mas
pode ser feito com debounce do count (ou contar só no Enter/ao abrir), mantendo o
`FindNext` (que para no primeiro resultado) responsivo. **Arquivo:**
`SlinkyNotes.Avalonia/Views/NotePage.axaml.cs` (`UpdateFindStatus`).

### P3 — `UpdateEditorStatus` conta linhas O(caret) por tecla (docs ≤ 2 MB)

Para documentos até 2 MB, cada tecla conta as quebras de linha até o caret
(`for` em `UpdateEditorStatus`); acima de 2 MB omite Ln/Col e fica O(1). Em doc
próximo de 2 MB isso é mais um varredura O(n) por tecla (soma ao P0). Possível:
contagem incremental de linhas ou lowering do limiar. **Arquivo:**
`SlinkyNotes.Avalonia/Views/NotePage.axaml.cs` (`UpdateEditorStatus`).

### Não-gargalos (confirmados por medição)

- **Decode/abrir** (CPU): rápido (25,51 ms @ 10 MB). Não é o alvo.
- **ReplaceAll**: one-shot, aceitável.
- **Restore de startup** (sessão/recovery/recentes): arquivos minúsculos, custo < 1 ms.

---

## 5. Observações de empacotamento/tamanho (não-startup)

Instalado framework-dependent ~128 MB; publish self-contained 204,4 MB (zip 70,1 MB).
Trima **desabilitado** de propósito (sessão/recovery usam `System.Text.Json` reflexivo).
Habilitar trimming reduziria o tamanho, mas exige auditoria de *roots* (reflexão) — é
otimização de tamanho, não de cold start; não tratado aqui.

---

## 6. Recomendação

1. **Implementar o P0** (fast-path no setter de `NoteDocument.Text`) — maior impacto
   percebido (digitação em doc grande), mudança pequena e segura, coberta por teste que
   falharia antes (alocação por tecla) e verifica a preservação do comportamento (colar
   CRLF normaliza).
2. P1/P2/P3 são incrementais e podem entrar depois, conforme a necessidade real de
   uso de documentos grandes.
3. Se o cold start de ~913 ms virar prioridade, rodar `dotnet-trace` numa partida para
   decompor por fase antes de otimizar.

## 7. Como reproduzir

```powershell
# Cold start (5 partidas, --new-window; não toca a instância primária)
powershell -ExecutionPolicy Bypass -File %TEMP%\opencode\slinkynotes-perf-avalonia\cold-start.ps1

# Microbenchmarks do núcleo (build + run)
dotnet run -c Release --project %TEMP%\opencode\slinkynotes-perf-avalonia\bench\bench.csproj
```

O harness referencia `SlinkyNotes.Core` por caminho absoluto; em outra máquina, ajuste
o `ProjectReference` em `bench.csproj`.