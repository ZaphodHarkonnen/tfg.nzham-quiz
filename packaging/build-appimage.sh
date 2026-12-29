#!/usr/bin/env bash
#
# Builds a portable AppImage for the NZART quiz application.
#
# An AppImage is a single executable file that runs on most Linux distributions
# without being installed first, so it needs neither root nor administrator
# rights. Double-clicking it, or running it from a terminal, starts the program.
#
# Usage:
#   packaging/build-appimage.sh <version> [rid]
#
#   version  Version string without a leading "v" (e.g. 1.2.3).
#   rid      Runtime identifier. Default: linux-x64. Use linux-arm64 for ARM.
#
# appimagetool is downloaded on first use and cached under artifacts/. Point the
# APPIMAGETOOL environment variable at an existing copy to skip the download.
#
set -euo pipefail

VERSION="${1:?usage: build-appimage.sh <version> [rid]}"
RID="${2:-linux-x64}"

REPO_ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

# Validate the version as SemVer (exits non-zero if it is not valid).
VERSION="$( "$REPO_ROOT/packaging/version.sh" "$VERSION" )"

# AppImage architecture names differ from .NET runtime identifiers.
case "$RID" in
  linux-x64)   APPIMAGE_ARCH="x86_64" ;;
  linux-arm64) APPIMAGE_ARCH="aarch64" ;;
  *)           APPIMAGE_ARCH="$RID" ;;
esac

APP_NAME="nzart-quiz"
APP_ID="nz.tfg.nzart-quiz"
DISPLAY_NAME="NZART Amateur Radio Quiz"
PUBLISH_DIR="$REPO_ROOT/artifacts/publish-$RID"
APPDIR="$REPO_ROOT/artifacts/appimage-$RID/$APP_NAME.AppDir"
OUT="$REPO_ROOT/artifacts/${APP_NAME}_${VERSION}_${APPIMAGE_ARCH}.AppImage"

echo ">> Publishing $RID (version $VERSION)"
# Publish into a clean directory. A second publish into a directory that already
# holds a previous single-file build drops the loose native libraries (such as
# libSkiaSharp.so) instead of copying them, which yields an AppImage that cannot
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

echo ">> Assembling AppDir"
rm -rf "$APPDIR"
mkdir -p "$APPDIR/usr/lib/$APP_NAME" "$APPDIR/usr/bin"

# Program files. Debug symbols are not useful in a distributed package.
cp -a "$PUBLISH_DIR/." "$APPDIR/usr/lib/$APP_NAME/"
rm -f "$APPDIR/usr/lib/$APP_NAME/$APP_NAME.pdb"
chmod +x "$APPDIR/usr/lib/$APP_NAME/$APP_NAME"
# Also make the program discoverable from usr/bin, as is conventional.
ln -sf "../lib/$APP_NAME/$APP_NAME" "$APPDIR/usr/bin/$APP_NAME"

# AppRun is what appimagetool runs as the entry point. The AppImage runtime sets
# APPDIR to the mount directory, but fall back to the script's own location so
# the tree also works when unpacked.
cat > "$APPDIR/AppRun" <<'EOF'
#!/bin/sh
if [ -n "${APPDIR:-}" ] && [ -x "$APPDIR/usr/lib/nzart-quiz/nzart-quiz" ]; then
  exec "$APPDIR/usr/lib/nzart-quiz/nzart-quiz" "$@"
fi
HERE="$(dirname "$(readlink -f "$0")")"
exec "$HERE/usr/lib/nzart-quiz/nzart-quiz" "$@"
EOF
chmod +x "$APPDIR/AppRun"

# The desktop entry. AppStream validation expects the desktop entry and the
# AppStream metadata to share a reverse-DNS id, and appimagetool also wants a
# copy at the AppDir root, so write the real file under usr/share/applications
# and symlink it at the root.
mkdir -p "$APPDIR/usr/share/applications"
cat > "$APPDIR/usr/share/applications/$APP_ID.desktop" <<EOF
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
ln -sf "usr/share/applications/$APP_ID.desktop" "$APPDIR/$APP_ID.desktop"

cp "$REPO_ROOT/Assets/icon-256.png" "$APPDIR/$APP_NAME.png"
# .DirIcon is the thumbnail the desktop may show for the file itself.
ln -sf "$APP_NAME.png" "$APPDIR/.DirIcon"

# AppStream metadata lets software centres describe the AppImage. appimagetool
# validates it, so its file name must match the component id.
mkdir -p "$APPDIR/usr/share/metainfo"
cat > "$APPDIR/usr/share/metainfo/$APP_ID.appdata.xml" <<EOF
<?xml version="1.0" encoding="UTF-8"?>
<component type="desktop-application">
  <id>$APP_ID</id>
  <metadata_license>CC0-1.0</metadata_license>
  <project_license>MIT</project_license>
  <name>$DISPLAY_NAME</name>
  <summary>Practise NZART amateur radio exam questions with progress statistics</summary>
  <description>
    <p>
      Practise the NZART amateur radio operator certificate of competency exam.
      The program shows random questions with instant feedback and keeps
      per-question and per-topic statistics between runs.
    </p>
  </description>
  <launchable type="desktop-id">$APP_ID.desktop</launchable>
  <url type="homepage">https://github.com/ZaphodHarkonnen/tfg.nzham-quiz</url>
  <content_rating type="oars-1.1"/>
  <releases>
    <release version="$VERSION" date="$(date -u +%Y-%m-%d)"/>
  </releases>
</component>
EOF

# Make everything readable and searchable by any user who runs the AppImage;
# appimagetool warns otherwise because the .so files arrive with a restrictive
# mode.
chmod -R a+rX "$APPDIR"

echo ">> Locating appimagetool"
APPIMAGETOOL="${APPIMAGETOOL:-}"
if [ -z "$APPIMAGETOOL" ]; then
  TOOL_DIR="$REPO_ROOT/artifacts/appimagetool"
  mkdir -p "$TOOL_DIR"
  APPIMAGETOOL="$TOOL_DIR/appimagetool-$APPIMAGE_ARCH.AppImage"
  if [ ! -x "$APPIMAGETOOL" ]; then
    URL="https://github.com/AppImage/appimagetool/releases/download/continuous/appimagetool-$APPIMAGE_ARCH.AppImage"
    echo "   downloading $URL"
    curl -fsSL -o "$APPIMAGETOOL" "$URL"
    chmod +x "$APPIMAGETOOL"
  fi
fi

echo ">> Building AppImage"
mkdir -p "$REPO_ROOT/artifacts"
# APPIMAGE_EXTRACT_AND_RUN lets appimagetool start on systems without FUSE,
# such as containers and CI runners.
APPIMAGE_EXTRACT_AND_RUN=1 ARCH="$APPIMAGE_ARCH" "$APPIMAGETOOL" "$APPDIR" "$OUT"

echo ">> Done: $OUT"
