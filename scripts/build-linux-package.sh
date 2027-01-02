#!/usr/bin/env bash
# Empacota o Slinky Notes (Avalonia) para Linux: publica self-contained e gera
# tar.gz com instalador local (install.sh) e, quando dpkg-deb existe, um .deb.
#
# Uso: scripts/build-linux-package.sh [linux-x64|linux-arm64] [diretorio_saida] [versao]
# Saída padrão: dist/SlinkyNotes-<versao>-linux-<arch>.tar.gz (e .deb se possível)
set -euo pipefail

RID="${1:-linux-x64}"
OUT_DIR="${2:-dist}"
VERSION="${3:-0.0.0-dev}"
# A release do GitHub passa a tag completa ("v1.0.24"); os artefatos usam a
# versão numérica ("1.0.24"), igual ao instalador Windows e ao nome do .deb.
VERSION="${VERSION#v}"

case "$RID" in
  linux-x64) ARCH="x64"; DEB_ARCH="amd64" ;;
  linux-arm64) ARCH="arm64"; DEB_ARCH="arm64" ;;
  *) echo "RID não suportado: $RID (use linux-x64 ou linux-arm64)" >&2; exit 1 ;;
esac

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
NAME="SlinkyNotes-${VERSION}-linux-${ARCH}"
DEB_VERSION="${VERSION#v}"
STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT

# Tipos MIME que o editor sabe abrir. Equivalente Linux da lista de extensoes
# do install-file-associations.ps1 (o .desktop associa por MIME, nao por
# extensao). A lista cobre os tipos detectados pelo shared-mime-info do
# Zorin OS 18.2 mais aliases de outras versoes/distros. O placeholder
# __SLINKY_MIME_TYPES__ e substituido nos 3 .desktop gerados.
MIME_TYPES="text/plain;text/markdown;text/x-markdown;text/csv;text/tab-separated-values;text/vtt;text/html;text/css;text/javascript;application/javascript;application/json;application/xml;text/xml;application/xslt+xml;application/yaml;text/yaml;text/x-yaml;application/toml;text/x-toml;application/sql;text/x-sql;application/x-shellscript;text/x-shellscript;application/x-bat;text/x-bat;application/x-powershell;text/x-powershell;text/x-python;application/x-python;text/x-csrc;text/x-c++src;text/x-chdr;text/x-c++hdr;text/x-java;text/x-csharp;text/typescript;text/x-typescript;application/typescript;text/rust;text/x-rust;application/x-ruby;text/x-ruby;application/x-php;application/x-perl;text/x-lua;text/x-go;text/x-kotlin;text/x-gradle;text/x-tex;text/x-rst;text/x-patch;text/x-scss;application/x-subrip;text/x-nfo;text/vnd.trolltech.linguist;application/x-tiled-tsx"

dotnet publish "$ROOT/SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj" \
  --configuration Release \
  --runtime "$RID" \
  --self-contained true \
  --property:PublishReadyToRun=false \
  --property:PublishTrimmed=false \
  --output "$STAGE/publish" \
  --nologo

PKG="$STAGE/$NAME"
mkdir -p "$PKG" "$PKG/icon"
cp -R "$STAGE/publish/." "$PKG/"
cp "$ROOT/SlinkyNotes.Avalonia/Assets/AppIcon.png" "$PKG/icon/slinky-notes.png"
chmod +x "$PKG/SlinkyNotes"

# .desktop de referência (o install.sh reescreve Exec/Icon com caminhos absolutos).
cat > "$PKG/slinky-notes.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=Slinky Notes
Comment=Editor de texto leve
Exec=slinkynotes %F
Icon=slinky-notes
Terminal=false
Categories=Utility;TextEditor;
MimeType=__SLINKY_MIME_TYPES__;
StartupWMClass=SlinkyNotes
EOF

cat > "$PKG/install.sh" <<'EOF'
#!/usr/bin/env bash
# Instala o Slinky Notes no perfil do usuário (sem root):
#   ~/.local/share/SlinkyNotes  (binários)
#   ~/.local/bin/slinky-notes   (atalho)
#   ~/.local/share/applications/slinky-notes.desktop
#   ~/.local/share/icons/hicolor/512x512/apps/slinky-notes.png
# Desinstalar: apague esses caminhos.
set -euo pipefail

SRC="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
DATA_HOME="${XDG_DATA_HOME:-$HOME/.local/share}"
BIN_DIR="${XDG_BIN_HOME:-$HOME/.local/bin}"
DEST="$DATA_HOME/SlinkyNotes"
ICON_DIR="$DATA_HOME/icons/hicolor/512x512/apps"
APPS_DIR="$DATA_HOME/applications"

mkdir -p "$DEST" "$BIN_DIR" "$ICON_DIR" "$APPS_DIR"
cp -R "$SRC/." "$DEST/"
rm -f "$DEST/install.sh" "$DEST/slinky-notes.desktop" "$DEST/icon/slinky-notes.png"
chmod +x "$DEST/SlinkyNotes"

ln -sf "$DEST/SlinkyNotes" "$BIN_DIR/slinky-notes"
cp "$SRC/icon/slinky-notes.png" "$ICON_DIR/slinky-notes.png"

cat > "$APPS_DIR/slinky-notes.desktop" <<DESKTOP
[Desktop Entry]
Type=Application
Name=Slinky Notes
Comment=Editor de texto leve
Exec=$DEST/SlinkyNotes %F
Icon=slinky-notes
Terminal=false
Categories=Utility;TextEditor;
MimeType=__SLINKY_MIME_TYPES__;
StartupWMClass=SlinkyNotes
DESKTOP

if command -v update-desktop-database >/dev/null 2>&1; then
  update-desktop-database "$APPS_DIR" >/dev/null 2>&1 || true
fi

# Template do menu "Novo Documento" dos gerenciadores de arquivos (Nautilus
# le arquivos do diretorio XDG TEMPLATES; um .txt vazio vira o item).
TEMPLATES_DIR="$(xdg-user-dir TEMPLATES 2>/dev/null || true)"
case "$TEMPLATES_DIR" in
  ""|"$HOME") TEMPLATES_DIR="$HOME/Templates" ;;
esac
mkdir -p "$TEMPLATES_DIR"
if [ ! -e "$TEMPLATES_DIR/Documento de texto.txt" ]; then
  : > "$TEMPLATES_DIR/Documento de texto.txt"
  echo "Template Novo Documento: $TEMPLATES_DIR/Documento de texto.txt"
fi

echo "Slinky Notes instalado em $DEST"
echo "Atalho: $BIN_DIR/slinky-notes (garanta ~/.local/bin no PATH)"
EOF
chmod +x "$PKG/install.sh"

# O install.sh foi gerado com o placeholder literal dentro do heredoc do
# .desktop interno; substitui o placeholder nos dois artefatos do tarball.
sed -i "s|__SLINKY_MIME_TYPES__|$MIME_TYPES|g" \
  "$PKG/slinky-notes.desktop" "$PKG/install.sh"

mkdir -p "$OUT_DIR"
OUT_DIR="$(cd "$OUT_DIR" && pwd)"
TARBALL="$OUT_DIR/$NAME.tar.gz"
tar -C "$STAGE" -czf "$TARBALL" "$NAME"
echo "Pacote: $TARBALL"

if command -v dpkg-deb >/dev/null 2>&1; then
  DEB_ROOT="$STAGE/deb"
  mkdir -p "$DEB_ROOT/DEBIAN" "$DEB_ROOT/opt/slinky-notes" \
    "$DEB_ROOT/usr/bin" \
    "$DEB_ROOT/usr/share/applications" \
    "$DEB_ROOT/usr/share/icons/hicolor/512x512/apps"
  cp -R "$STAGE/publish/." "$DEB_ROOT/opt/slinky-notes/"
  chmod +x "$DEB_ROOT/opt/slinky-notes/SlinkyNotes"
  ln -s /opt/slinky-notes/SlinkyNotes "$DEB_ROOT/usr/bin/slinky-notes"
  cp "$ROOT/SlinkyNotes.Avalonia/Assets/AppIcon.png" \
    "$DEB_ROOT/usr/share/icons/hicolor/512x512/apps/slinky-notes.png"
  cat > "$DEB_ROOT/usr/share/applications/slinky-notes.desktop" <<'EOF'
[Desktop Entry]
Type=Application
Name=Slinky Notes
Comment=Editor de texto leve
Exec=/opt/slinky-notes/SlinkyNotes %F
Icon=slinky-notes
Terminal=false
Categories=Utility;TextEditor;
MimeType=__SLINKY_MIME_TYPES__;
StartupWMClass=SlinkyNotes
EOF
  sed -i "s|__SLINKY_MIME_TYPES__|$MIME_TYPES|g" \
    "$DEB_ROOT/usr/share/applications/slinky-notes.desktop"
  INSTALLED_KB="$(du -sk "$DEB_ROOT/opt" | cut -f1)"
  cat > "$DEB_ROOT/DEBIAN/control" <<EOF
Package: slinky-notes
Version: $DEB_VERSION
Section: editors
Priority: optional
Architecture: $DEB_ARCH
Maintainer: Alessandro Coran <alessandro@users.noreply.github.com>
Installed-Size: $INSTALLED_KB
Depends: libc6, libfontconfig1, libx11-6, libice6, libsm6
Description: Editor de texto leve (Avalonia)
 Slinky Notes e um editor de texto com abas, busca/substituicao, temas e
 recuperacao de conteudo nao salvo.
EOF
  DEB_FILE="$OUT_DIR/slinky-notes_${DEB_VERSION}_${DEB_ARCH}.deb"
  dpkg-deb --build --root-owner-group "$DEB_ROOT" "$DEB_FILE" >/dev/null
  echo "Pacote: $DEB_FILE"
else
  echo "dpkg-deb ausente: .deb não gerado"
fi
