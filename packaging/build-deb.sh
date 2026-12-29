#!/usr/bin/env bash
#
# Builds a Debian package (.deb) for the NZART quiz application.
#
# Usage:
#   packaging/build-deb.sh <version> [rid]
#
#   version  Version string without a leading "v" (e.g. 1.2.3).
#   rid      Runtime identifier. Default: linux-x64. Use linux-arm64 for ARM.
#
# The script publishes a self-contained single-file build, lays it out in an
# FHS-compliant staging directory, and runs dpkg-deb. No root is required.
#
set -euo pipefail

VERSION="${1:?usage: build-deb.sh <version> [rid]}"
RID="${2:-linux-x64}"

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

# Validate the version as SemVer (exits non-zero if it is not valid).
VERSION="$( "$REPO_ROOT/packaging/version.sh" "$VERSION" )"

case "$RID" in
  linux-x64)   ARCH="amd64" ;;
  linux-arm64) ARCH="arm64" ;;
  *)           ARCH="$RID" ;;
esac

APP_NAME="nzart-quiz"
DISPLAY_NAME="NZART Amateur Radio Quiz"
PUBLISH_DIR="$REPO_ROOT/artifacts/publish-$RID"
STAGE="$REPO_ROOT/artifacts/deb-$RID"
PKG_ROOT="$STAGE/${APP_NAME}_${VERSION}_${ARCH}"

echo ">> Publishing $RID (version $VERSION)"
# Publish into a clean directory. A second publish into a directory that already
# holds a previous single-file build drops the loose native libraries (such as
# libSkiaSharp.so) instead of copying them, which yields a package that cannot
# start. Removing the directory first keeps the output correct on every build.
rm -rf "$PUBLISH_DIR"
dotnet publish "$REPO_ROOT/nzart-quiz.csproj" \
  -c Release \
  -r "$RID" \
  --self-contained true \
  -p:PublishSingleFile=true \
  -p:EnableCompressionInSingleFile=true \
  -p:DebugType=none \
  -p:Version="$VERSION" \
  -o "$PUBLISH_DIR"

echo ">> Staging package tree"
rm -rf "$STAGE"
mkdir -p "$PKG_ROOT/DEBIAN"
mkdir -p "$PKG_ROOT/usr/lib/$APP_NAME"
mkdir -p "$PKG_ROOT/usr/bin"
mkdir -p "$PKG_ROOT/usr/share/applications"
mkdir -p "$PKG_ROOT/usr/share/icons/hicolor"

# Program files.
cp -a "$PUBLISH_DIR/." "$PKG_ROOT/usr/lib/$APP_NAME/"
chmod +x "$PKG_ROOT/usr/lib/$APP_NAME/$APP_NAME"

# Debug symbols are not useful in an installed package.
rm -f "$PKG_ROOT/usr/lib/$APP_NAME/$APP_NAME.pdb"

# Icons.
for size in 16 24 32 48 64 128 256 512; do
  src="$REPO_ROOT/Assets/icon-$size.png"
  [ -f "$src" ] || continue
  dir="$PKG_ROOT/usr/share/icons/hicolor/${size}x${size}/apps"
  mkdir -p "$dir"
  cp "$src" "$dir/$APP_NAME.png"
done

# Launcher on PATH.
cat > "$PKG_ROOT/usr/bin/$APP_NAME" <<EOF
#!/bin/sh
exec /usr/lib/$APP_NAME/$APP_NAME "\$@"
EOF
chmod +x "$PKG_ROOT/usr/bin/$APP_NAME"

# Desktop entry.
cat > "$PKG_ROOT/usr/share/applications/$APP_NAME.desktop" <<EOF
[Desktop Entry]
Type=Application
Name=$DISPLAY_NAME
Comment=Practise NZART amateur radio exam questions with progress statistics
Exec=$APP_NAME
Icon=$APP_NAME
Terminal=false
Categories=Education;HamRadio;
Keywords=radio;amateur;exam;quiz;nzart;ham;
StartupNotify=true
EOF

# Control file. Installed-Size is in kilobytes.
INSTALLED_KB=$(du -sk "$PKG_ROOT/usr" | cut -f1)
cat > "$PKG_ROOT/DEBIAN/control" <<EOF
Package: $APP_NAME
Version: $VERSION
Section: education
Priority: optional
Architecture: $ARCH
Installed-Size: $INSTALLED_KB
Maintainer: tfg.nzham-quiz
Description: $DISPLAY_NAME
 A desktop application for practising the NZART amateur radio operator
 certificate of competency exam. It shows random questions with instant
 feedback and keeps per-question and per-topic statistics.
EOF

echo ">> Building .deb"
mkdir -p "$REPO_ROOT/artifacts"
DEB="$REPO_ROOT/artifacts/${APP_NAME}_${VERSION}_${ARCH}.deb"
# --root-owner-group makes files owned by root:root without needing fakeroot.
dpkg-deb --root-owner-group --build "$PKG_ROOT" "$DEB"

echo ">> Done: $DEB"
