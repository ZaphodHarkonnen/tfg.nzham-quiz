#!/usr/bin/env bash
#
# Shared constants and helpers for the nzart-quiz packaging scripts.
#
# Source this from a packaging script after setting REPO_ROOT:
#
#   REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
#   source "$(dirname "${BASH_SOURCE[0]}")/lib/common.sh"

APP_NAME="nzart-quiz"
DISPLAY_NAME="NZART Amateur Radio Quiz"
APP_ID="nz.tfg.nzart-quiz"
APP_COMMENT="Practise NZART amateur radio exam questions with progress statistics"
APP_CATEGORIES="Education;HamRadio;"
APP_KEYWORDS="radio;amateur;exam;quiz;nzart;ham;"
ICON_SIZES="16 24 32 48 64 128 256 512"

# publish_app <repo_root> <version> <rid> <output_dir>
#
# Publishes a self-contained single-file build. The output directory is removed
# first: a second publish into a directory that already holds a previous
# single-file build drops the loose native libraries (such as libSkiaSharp.so)
# instead of copying them, which yields a package that cannot start.
publish_app() {
  local repo_root="$1" version="$2" rid="$3" out="$4"
  rm -rf "$out"
  dotnet publish "$repo_root/nzart-quiz.csproj" \
    -c Release \
    -r "$rid" \
    --self-contained true \
    -p:PublishSingleFile=true \
    -p:EnableCompressionInSingleFile=true \
    -p:DebugType=none \
    -p:Version="$version" \
    -o "$out"
}

# write_desktop_entry <file> <exec> <icon>
write_desktop_entry() {
  local file="$1" exec="$2" icon="$3"
  cat > "$file" <<EOF
[Desktop Entry]
Type=Application
Name=$DISPLAY_NAME
Comment=$APP_COMMENT
Exec=$exec
Icon=$icon
Terminal=false
Categories=$APP_CATEGORIES
Keywords=$APP_KEYWORDS
StartupNotify=true
EOF
}
