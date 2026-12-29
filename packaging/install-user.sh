#!/usr/bin/env bash
#
# Installs the NZART Amateur Radio Quiz for the current user only.
#
# This is the no-administrator install path. Everything it writes lives under
# the user's home directory, and the application keeps its statistics there too,
# so neither the install nor the running program ever needs root (or sudo).
#
# Usage:
#   packaging/install-user.sh [options] <source>
#
# Options:
#   --prefix DIR   Install under DIR instead of ~/.local.
#   --uninstall    Remove a previous per-user install and exit.
#   -h, --help     Show this help.
#
# <source> is any of:
#   * a .deb package     - read with dpkg-deb, which runs as the user
#   * a .tar.gz archive  - the portable Linux archive
#   * a directory        - a published build holding the nzart-quiz program
#
# Examples:
#   packaging/install-user.sh ~/Downloads/nzart-quiz_1.2.3_amd64.deb
#   packaging/install-user.sh ~/Downloads/nzart-quiz_1.2.3_linux-x64.tar.gz
#   packaging/install-user.sh artifacts/publish-linux-x64
#
set -euo pipefail

APP_NAME="nzart-quiz"
DISPLAY_NAME="NZART Amateur Radio Quiz"
ICON_SIZES="16 24 32 48 64 128 256 512"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

usage() {
  cat <<'EOF'
Installs the NZART Amateur Radio Quiz for the current user only (no root).

Usage:
  packaging/install-user.sh [options] <source>

Options:
  --prefix DIR   Install under DIR instead of ~/.local.
  --uninstall    Remove a previous per-user install and exit.
  -h, --help     Show this help.

<source> is any of:
  * a .deb package     - read with dpkg-deb, which runs as the user
  * a .tar.gz archive  - the portable Linux archive
  * a directory        - a published build holding the nzart-quiz program
EOF
}

PREFIX="${HOME}/.local"
UNINSTALL=0
SOURCE=""

while [ "$#" -gt 0 ]; do
  case "$1" in
    --prefix)     PREFIX="${2:?--prefix needs a directory}"; shift 2 ;;
    --prefix=*)   PREFIX="${1#*=}"; shift ;;
    --uninstall)  UNINSTALL=1; shift ;;
    -h|--help)    usage; exit 0 ;;
    -*)           echo "error: unknown option '$1'" >&2; usage >&2; exit 2 ;;
    *)            SOURCE="$1"; shift ;;
  esac
done

# Allow a literal leading "~", then make the prefix absolute so the launcher we
# write can rely on it.
case "$PREFIX" in
  "~")   PREFIX="$HOME" ;;
  "~/"*) PREFIX="$HOME/${PREFIX#\~/}" ;;
esac
mkdir -p "$PREFIX"
PREFIX="$(cd "$PREFIX" && pwd)"

BIN_DIR="$PREFIX/bin"
LIB_DIR="$PREFIX/lib/$APP_NAME"
APPS_DIR="$PREFIX/share/applications"
ICON_ROOT="$PREFIX/share/icons/hicolor"
DESKTOP_FILE="$APPS_DIR/$APP_NAME.desktop"

# Refresh the desktop and icon caches when the host provides the tools. Failures
# here are harmless, so they never abort the install.
refresh_caches() {
  if command -v update-desktop-database >/dev/null 2>&1 && [ -d "$APPS_DIR" ]; then
    update-desktop-database "$APPS_DIR" >/dev/null 2>&1 || true
  fi
  if command -v gtk-update-icon-cache >/dev/null 2>&1 && [ -d "$ICON_ROOT" ]; then
    gtk-update-icon-cache -qtf "$ICON_ROOT" >/dev/null 2>&1 || true
  fi
}

if [ "$UNINSTALL" -eq 1 ]; then
  echo ">> Removing per-user install under $PREFIX"
  rm -rf "$LIB_DIR" "$BIN_DIR/$APP_NAME" "$DESKTOP_FILE"
  for size in $ICON_SIZES; do
    rm -f "$ICON_ROOT/${size}x${size}/apps/$APP_NAME.png"
  done
  refresh_caches
  echo ">> Done."
  exit 0
fi

if [ -z "$SOURCE" ]; then
  echo "error: no source given" >&2
  usage >&2
  exit 2
fi
if [ ! -e "$SOURCE" ]; then
  echo "error: '$SOURCE' does not exist" >&2
  exit 1
fi

echo ">> Reading files from $SOURCE"
STAGE="$(mktemp -d)"
trap 'rm -rf "$STAGE"' EXIT

# APP_ROOT holds the program files; SRC_ICONS (if set) holds theme icons from a
# .deb. Portable archives carry no icons, so those fall back to the checkout.
APP_ROOT=""
SRC_ICONS=""
case "$SOURCE" in
  *.deb)
    command -v dpkg-deb >/dev/null 2>&1 || {
      echo "error: dpkg-deb is needed to read a .deb package" >&2
      exit 1
    }
    dpkg-deb -x "$SOURCE" "$STAGE"
    APP_ROOT="$STAGE/usr/lib/$APP_NAME"
    [ -d "$STAGE/usr/share/icons" ] && SRC_ICONS="$STAGE/usr/share/icons"
    ;;
  *.tar.gz|*.tgz)
    tar -xzf "$SOURCE" -C "$STAGE"
    APP_ROOT="$STAGE"
    ;;
  *)
    if [ -d "$SOURCE" ]; then
      APP_ROOT="$SOURCE"
    else
      echo "error: '$SOURCE' is not a .deb, .tar.gz or directory" >&2
      exit 1
    fi
    ;;
esac

if [ ! -f "$APP_ROOT/$APP_NAME" ]; then
  echo "error: no '$APP_NAME' program found in $SOURCE" >&2
  exit 1
fi

echo ">> Installing program files to $LIB_DIR"
rm -rf "$LIB_DIR"
mkdir -p "$LIB_DIR" "$BIN_DIR" "$APPS_DIR"
cp -a "$APP_ROOT/." "$LIB_DIR/"
rm -f "$LIB_DIR/$APP_NAME.pdb"
chmod +x "$LIB_DIR/$APP_NAME"

echo ">> Installing icons"
have_icon=0
for size in $ICON_SIZES; do
  if [ -n "$SRC_ICONS" ]; then
    src="$SRC_ICONS/hicolor/${size}x${size}/apps/$APP_NAME.png"
  else
    src="$REPO_ROOT/Assets/icon-$size.png"
  fi
  [ -f "$src" ] || continue
  dest_dir="$ICON_ROOT/${size}x${size}/apps"
  mkdir -p "$dest_dir"
  cp "$src" "$dest_dir/$APP_NAME.png"
  have_icon=1
done

echo ">> Writing launcher $BIN_DIR/$APP_NAME"
cat > "$BIN_DIR/$APP_NAME" <<EOF
#!/bin/sh
# Per-user launcher written by packaging/install-user.sh.
exec "$LIB_DIR/$APP_NAME" "\$@"
EOF
chmod +x "$BIN_DIR/$APP_NAME"

echo ">> Writing desktop entry $DESKTOP_FILE"
icon_line="Icon=utilities-terminal"
[ "$have_icon" -eq 1 ] && icon_line="Icon=$APP_NAME"

cat > "$DESKTOP_FILE" <<EOF
[Desktop Entry]
Type=Application
Name=$DISPLAY_NAME
Comment=Practise NZART amateur radio exam questions with progress statistics
Exec=$BIN_DIR/$APP_NAME
$icon_line
Terminal=false
Categories=Education;HamRadio;
Keywords=radio;amateur;exam;quiz;nzart;ham;
StartupNotify=true
EOF

if command -v desktop-file-validate >/dev/null 2>&1; then
  desktop-file-validate "$DESKTOP_FILE" || true
fi

refresh_caches

case ":$PATH:" in
  *":$BIN_DIR:"*) ;;
  *)
    echo
    echo "note: $BIN_DIR is not on your PATH, so '$APP_NAME' will not run by name."
    echo "      Add this line to ~/.profile and sign in again:"
    echo "        export PATH=\"\$HOME/.local/bin:\$PATH\""
    ;;
esac

echo
echo ">> Done. $DISPLAY_NAME is installed for your user only; no root was used."
echo "   Start it from your applications menu, or run: $BIN_DIR/$APP_NAME"
echo "   Remove it later with: $SCRIPT_DIR/install-user.sh --uninstall"
