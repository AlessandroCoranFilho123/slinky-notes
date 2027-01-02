#!/usr/bin/env bash
# E2E de impressão do Slinky Notes contra um spooler CUPS REAL, sem impressora
# física e sem root: sobe um cupsd privado (rootless, socket de domínio no
# diretório temporário), uma fila raw com backend socket apontando para um
# sink Python que grava os bytes recebidos, e roda o teste opt-in
# PrintE2ECupsTests (que executa o lp de verdade via UnixPrintJob).
#
# Uso:
#   bash scripts/print-e2e-cups.sh
#
# O teste C# só roda quando SLINKY_PRINT_E2E=1 e SLINKY_PRINT_E2E_CAPTURE estão
# definidos; sem este harness ele é Skip no suite normal.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

if [ -d "$HOME/.dotnet" ]; then
  export PATH="$HOME/.dotnet:$PATH"
  export DOTNET_ROOT="$HOME/.dotnet"
fi

CUPSD="${CUPSD:-/usr/sbin/cupsd}"
[ -x "$CUPSD" ] || { echo "ERRO: cupsd não encontrado em $CUPSD (instale cups-daemon)." >&2; exit 2; }
command -v lpadmin >/dev/null || { echo "ERRO: lpadmin/lp do CUPS não estão no PATH." >&2; exit 2; }
command -v python3 >/dev/null || { echo "ERRO: python3 não encontrado." >&2; exit 2; }

E2E_DIR="$(mktemp -d /tmp/opencode/slinky-cups-e2e.XXXXXX)"
SOCK="$E2E_DIR/run/cups.sock"
CAPTURE="$E2E_DIR/capture.bin"
QUEUE="slinky_e2e_$$"

# Porta livre para o sink socket (race mínimo; só o backend local conecta).
SINK_PORT="$(python3 -c 'import socket; s=socket.socket(); s.bind(("127.0.0.1",0)); print(s.getsockname()[1]); s.close()')"

CUPSD_PID=""
SINK_PID=""
QUEUE_CREATED=0

cleanup() {
  set +e
  if [ "$QUEUE_CREATED" = "1" ]; then
    CUPS_SERVER="$SOCK" lpadmin -x "$QUEUE" >/dev/null 2>&1
  fi
  [ -n "$CUPSD_PID" ] && kill "$CUPSD_PID" 2>/dev/null
  [ -n "$SINK_PID" ] && kill "$SINK_PID" 2>/dev/null
  wait 2>/dev/null
  echo "Artefatos do E2E mantidos em: $E2E_DIR"
}
trap cleanup EXIT

mkdir -p "$E2E_DIR"/{run,spool,temp,log,cache,ppd}

# O cupsd precisa das tabelas MIME; as do sistema são referenciadas por link.
MIME_DIR=/usr/share/cups/mime
for f in mime.types mime.convs; do
  [ -f "$MIME_DIR/$f" ] && ln -s "$MIME_DIR/$f" "$E2E_DIR/$f"
done
for f in raw.types raw.convs; do
  [ -f "/etc/cups/$f" ] && ln -s "/etc/cups/$f" "$E2E_DIR/$f"
done

cat > "$E2E_DIR/cups-files.conf" <<EOF
FileDevice Yes
User $USER
Group $(id -gn)
SystemGroup $(id -gn)
RequestRoot $E2E_DIR/spool
TempDir $E2E_DIR/temp
CacheDir $E2E_DIR/cache
StateDir $E2E_DIR/run
EOF

cat > "$E2E_DIR/cupsd.conf" <<EOF
ServerRoot $E2E_DIR
Listen $SOCK
Listen 127.0.0.1:1631
AuthType None
<Location />
  Order allow,deny
  Allow all
</Location>
<Location /admin>
  AuthType None
  Order allow,deny
  Allow all
</Location>
ErrorLog $E2E_DIR/log/error_log
AccessLog $E2E_DIR/log/access_log
PageLog $E2E_DIR/log/page_log
LogLevel info
EOF

# Sink do backend socket: grava em CAPTURE tudo o que a fila raw enviar.
python3 - "$CAPTURE" "$SINK_PORT" <<'PY' &
import socket, sys
path, port = sys.argv[1], int(sys.argv[2])
srv = socket.socket()
srv.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
srv.bind(("127.0.0.1", port))
srv.listen(8)
with open(path, "ab") as out:
    while True:
        try:
            conn, _ = srv.accept()
        except OSError:
            break
        with conn:
            while True:
                data = conn.recv(65536)
                if not data:
                    break
                out.write(data)
                out.flush()
PY
SINK_PID=$!

"$CUPSD" -f -c "$E2E_DIR/cupsd.conf" >"$E2E_DIR/log/stdout" 2>&1 &
CUPSD_PID=$!

for _ in $(seq 1 50); do
  [ -S "$SOCK" ] && break
  sleep 0.2
done
[ -S "$SOCK" ] || { echo "ERRO: cupsd não criou o socket; veja $E2E_DIR/log/error_log" >&2; exit 1; }

export CUPS_SERVER="$SOCK"
lpstat -r >/dev/null

# Fila raw: o arquivo do trabalho segue intacto até o sink (sem filtro).
lpadmin -p "$QUEUE" -v "socket://127.0.0.1:$SINK_PORT" -m raw -E
QUEUE_CREATED=1
cupsenable "$QUEUE" >/dev/null 2>&1 || true
cupsaccept "$QUEUE" >/dev/null 2>&1 || true

echo "== Fila CUPS rootless: $QUEUE (socket sink 127.0.0.1:$SINK_PORT)"
lpstat -p "$QUEUE"

export LPDEST="$QUEUE"
export SLINKY_PRINT_E2E=1
export SLINKY_PRINT_E2E_CAPTURE="$CAPTURE"

set +e
dotnet test "$ROOT/Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj" \
  -c Release \
  --filter "FullyQualifiedName~PrintE2ECups" \
  --logger "console;verbosity=normal"
TEST_RC=$?
set -e

echo "== Bytes capturados pelo sink: $(wc -c < "$CAPTURE" 2>/dev/null || echo 0)"
if [ -f "$CAPTURE" ]; then
  echo "--- conteúdo recebido (texto paginado do trabalho):"
  cat "$CAPTURE"
  echo "---"
fi

exit "$TEST_RC"
