# Teste E2E de impressão contra CUPS real sem impressora (fila fake rootless) — 01/01/2027

Item 3 original de `docs/PENDENCIAS.MD` (impressão sem teste de ponta a ponta
contra spooler real). O caminho Unix (`UnixPrintJob` dentro de
`SlinkyNotes.Avalonia/Printing/PrintService.cs`) antes só tinha sido validado
com um stub de `lp`; este registro fecha a ponta **`lp` real → cupsd real →
fila → backend** sem impressora física e sem root.

## Por que não usar a fila do sistema

A máquina (Zorin OS 18.2, CUPS 2.4.7) tem `cupsd` rodando e o usuário está no
grupo `lpadmin`, mas `lpadmin` no cupsd do sistema responde **"Não
autorizado"** (o cupsd exige autenticação Basic do grupo administrativo; o
shell não-interativo não tem senha). Em vez de pedir senha ou alterar o CUPS
do sistema, o harness sobe um **cupsd privado, rootless**, com socket de
domínio dentro de `/tmp` — nenhuma mudança no sistema, nenhuma fila
persistente.

## Desenho

- `scripts/print-e2e-cups.sh` (novo, executável):
  1. Cria diretório temporário `/tmp/opencode/slinky-cups-e2e.XXXXXX` com
     `run/ spool/ temp/ log/ cache/ ppd/` e links para as tabelas MIME de
     `/usr/share/cups/mime` e `/etc/cups/raw.{types,convs}`.
  2. Escreve `cups-files.conf` (`User`/`Group` do usuário, `RequestRoot`,
     `TempDir`, `StateDir` no diretório temporário) e `cupsd.conf`
     (`Listen <dir>/run/cups.sock` + `127.0.0.1:1631`, `AuthType None`,
     `<Location /admin> Allow all`).
  3. Sobe um **sink Python** em `127.0.0.1:<porta livre>` que grava em
     `capture.bin` tudo o que o backend socket receber.
  4. Inicia `/usr/sbin/cupsd -f -c <dir>/cupsd.conf`, espera o socket e cria
     a fila **raw** `slinky_e2e_<pid>` com
     `lpadmin -p ... -v socket://127.0.0.1:<porta> -m raw -E` (fila raw
     preserva o arquivo do trabalho byte a byte).
  5. Exporta `CUPS_SERVER=<socket>` (os clientes CUPS e o `lp` filho do
     processo de teste usam esse servidor), `LPDEST=<fila>` (o
     `UnixPrintJob` chama `lp -t <título> <arquivo>` sem `-d`, então o
     destino vem do ambiente), `SLINKY_PRINT_E2E=1` e
     `SLINKY_PRINT_E2E_CAPTURE=<capture.bin>`.
  6. Roda `dotnet test --filter FullyQualifiedName~PrintE2ECups` no projeto
     Avalonia.Tests e, no `trap` de saída, remove a fila, mata cupsd/sink e
     imprime o diretório de artefatos.
- `Tests/SlinkyNotes.Avalonia.Tests/PrintE2ECupsTests.cs` (novo):
  - `[Fact]` + `[Trait("Category","PrintE2E")]`; sem as variáveis do harness
    faz `Assert.SkipUnless(...)` — o teste **não roda no suite padrão**
    (fica Ignorado com motivo explícito), mantendo `dotnet test` verde e sem
    depender de CUPS no CI comum.
  - Com o harness: chama `PrintService.Print(null!, titulo, texto,
    PrintSettings)` (caminho Unix real; `owner` não é usado no Linux), exige
    `PrintOutcome.Printed` e faz polling (até 40 s, `FileShare.ReadWrite`)
    do arquivo de captura até aparecer o marcador
    `SLINKY_PRINT_E2E_MARKER_<guid>` exclusivo da execução.

## Evidência (01/01/2027, árvore final)

- Suite Avalonia padrão após adicionar o teste:
  **91 aprovados, 1 ignorado (PrintE2E), 0 falhas, total 92** — o skip é o
  comportamento esperado fora do harness.
- `bash scripts/print-e2e-cups.sh` (duas execuções, a segunda no tree final):
  - fila `slinky_e2e_211026` → sink `127.0.0.1:49355`;
  - `Aprovado ...PrintE2ECupsTests... [27 ms]`, **1/1**;
  - `Bytes capturados pelo sink: 148`; conteúdo recebido:
    ```
    Slinky Notes - E2E de impressao
    Linha 2 do documento de teste do spooler CUPS.
    SLINKY_PRINT_E2E_MARKER_48afa05c9d194209b24434ca7307ccfe
    Linha final.
    ```
  - O GUID do marcador no `capture.bin` é o mesmo gerado dentro do teste
    (prova de que o trabalho impresso pelo app atravessou `lp` → cupsd →
    backend socket).
- O diretório da última execução permanece em
  `/tmp/opencode/slinky-cups-e2e.Ji0DMO/` (logs do cupsd e `capture.bin`).

## Como rodar de novo

```bash
bash scripts/print-e2e-cups.sh
```

Pré-requisitos já presentes na máquina: `cups-daemon` (`/usr/sbin/cupsd`),
`cups-client` (`lp`/`lpadmin`), `python3`, .NET 10 em `~/.dotnet`. O harness
não usa sudo e não altera o CUPS do sistema.

## Resíduo

O caminho **Windows** (`PrintDlgExW` + GDI → "Microsoft Print to PDF") segue
validado apenas no smoke manual de 28/12 (PDF de 42 KB); não há harness
automatizado equivalente no CI. O E2E Linux também não foi adicionado ao
workflow do GitHub Actions (o runner ubuntu tem CUPS, mas exigiria instalar
/ativar cupsd no job); o script é o ponto de partida se isso for pedido.
