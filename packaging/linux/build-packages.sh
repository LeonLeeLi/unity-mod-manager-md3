#!/usr/bin/env bash
set -euo pipefail

VERSION="${1:?Usage: build-packages.sh <version> <publish_dir> <out_dir>}"
PUBLISH_DIR="$(cd "${2:?Missing publish_dir}" && pwd)"
OUT_DIR="$(mkdir -p "${3:?Missing out_dir}" && cd "$3" && pwd)"

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
REPO_ROOT="$(cd "$SCRIPT_DIR/../.." && pwd)"
WORK_DIR="$(mktemp -d)"
trap 'rm -rf "$WORK_DIR"' EXIT

# Sanitize version for deb/rpm/arch (strip leading 'v')
CLEAN_VER="${VERSION#v}"
RPM_VER="${CLEAN_VER%%-*}"
DEB_VER="${CLEAN_VER}"
ARCH_VER="${CLEAN_VER//-/.}"

ICON_SVG="$REPO_ROOT/assets/logo.svg"
ICON_PNG="$WORK_DIR/unity-mod-manager-md3.png"
if [[ -f "$REPO_ROOT/assets/logo-256.png" ]]; then
  cp -f "$REPO_ROOT/assets/logo-256.png" "$ICON_PNG"
elif command -v rsvg-convert >/dev/null 2>&1 && [[ -f "$ICON_SVG" ]]; then
  rsvg-convert -w 256 -h 256 "$ICON_SVG" -o "$ICON_PNG"
elif command -v convert >/dev/null 2>&1 && [[ -f "$ICON_SVG" ]]; then
  convert -background none "$ICON_SVG" -resize 256x256 "$ICON_PNG"
else
  python3 - "$ICON_PNG" <<'PY'
import base64, sys
from pathlib import Path
Path(sys.argv[1]).write_bytes(base64.b64decode(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="
))
PY
fi

echo "==> [1/4] Building .deb package..."
DEB_ROOT="$WORK_DIR/deb_root"
mkdir -p "$DEB_ROOT/DEBIAN" \
         "$DEB_ROOT/opt/unity-mod-manager-md3/Payload" \
         "$DEB_ROOT/usr/bin" \
         "$DEB_ROOT/usr/share/applications" \
         "$DEB_ROOT/usr/share/icons/hicolor/256x256/apps" \
         "$DEB_ROOT/usr/share/icons/hicolor/scalable/apps"

install -m 0755 "$PUBLISH_DIR/UnityModManagerInstaller" "$DEB_ROOT/opt/unity-mod-manager-md3/UnityModManagerInstaller"
install -m 0644 "$PUBLISH_DIR/Payload/UnityModManager.dll" "$DEB_ROOT/opt/unity-mod-manager-md3/Payload/UnityModManager.dll"
ln -sf /opt/unity-mod-manager-md3/UnityModManagerInstaller "$DEB_ROOT/usr/bin/unity-mod-manager-md3"
install -m 0644 "$SCRIPT_DIR/unity-mod-manager-md3.desktop" "$DEB_ROOT/usr/share/applications/unity-mod-manager-md3.desktop"
install -m 0644 "$ICON_PNG" "$DEB_ROOT/usr/share/icons/hicolor/256x256/apps/unity-mod-manager-md3.png"
[[ -f "$ICON_SVG" ]] && install -m 0644 "$ICON_SVG" "$DEB_ROOT/usr/share/icons/hicolor/scalable/apps/unity-mod-manager-md3.svg"

INSTALLED_SIZE="$(du -sk "$DEB_ROOT/opt" | awk '{print $1}')"
cat >"$DEB_ROOT/DEBIAN/control" <<EOF
Package: unity-mod-manager-md3
Version: ${DEB_VER}
Section: games
Priority: optional
Architecture: amd64
Installed-Size: ${INSTALLED_SIZE}
Maintainer: LeonLeeLi <LeonLeeLi@users.noreply.github.com>
Description: Unity Mod Manager (Material Design 3) Installer for Linux
 Material Design 3 desktop installer and mod manager for Unity games,
 bundled with the MD3 in-game UnityModManager.dll payload.
EOF
dpkg-deb --build --root-owner-group "$DEB_ROOT" "$OUT_DIR/unity-mod-manager-md3_${DEB_VER}_amd64.deb"

echo "==> [2/4] Building .rpm package..."
RPM_TOP="$WORK_DIR/rpmbuild"
mkdir -p "$RPM_TOP"/{BUILD,RPMS,SOURCES,SPECS,SRPMS}
rpmbuild -bb "$SCRIPT_DIR/unity-mod-manager-md3.spec" \
  --define "_topdir $RPM_TOP" \
  --define "pkg_version $RPM_VER" \
  --define "src_dir $PUBLISH_DIR" \
  --define "packaging_dir $SCRIPT_DIR" \
  --define "icon_png $ICON_PNG" \
  --define "icon_svg $ICON_SVG"
cp -f "$RPM_TOP"/RPMS/x86_64/*.rpm "$OUT_DIR/unity-mod-manager-md3-${CLEAN_VER}-1.x86_64.rpm"

echo "==> [3/4] Building AppImage..."
APPDIR="$WORK_DIR/AppDir"
mkdir -p "$APPDIR/usr/bin/Payload" \
         "$APPDIR/usr/share/applications" \
         "$APPDIR/usr/share/icons/hicolor/256x256/apps"

install -m 0755 "$PUBLISH_DIR/UnityModManagerInstaller" "$APPDIR/usr/bin/UnityModManagerInstaller"
install -m 0644 "$PUBLISH_DIR/Payload/UnityModManager.dll" "$APPDIR/usr/bin/Payload/UnityModManager.dll"
install -m 0644 "$SCRIPT_DIR/unity-mod-manager-md3.desktop" "$APPDIR/unity-mod-manager-md3.desktop"
install -m 0644 "$SCRIPT_DIR/unity-mod-manager-md3.desktop" "$APPDIR/usr/share/applications/unity-mod-manager-md3.desktop"
install -m 0644 "$ICON_PNG" "$APPDIR/unity-mod-manager-md3.png"
install -m 0644 "$ICON_PNG" "$APPDIR/usr/share/icons/hicolor/256x256/apps/unity-mod-manager-md3.png"

cat >"$APPDIR/AppRun" <<'EOF'
#!/usr/bin/env bash
HERE="$(dirname "$(readlink -f "${0}")")"
exec "$HERE/usr/bin/UnityModManagerInstaller" "$@"
EOF
chmod +x "$APPDIR/AppRun"

APPIMAGETOOL="${APPIMAGETOOL:-appimagetool}"
ARCH=x86_64 APPIMAGE_EXTRACT_AND_RUN=1 "$APPIMAGETOOL" "$APPDIR" "$OUT_DIR/UnityModManager-MD3-${CLEAN_VER}-x86_64.AppImage"

echo "==> [4/4] Building Arch Linux .pkg.tar.zst package..."
ARCH_ROOT="$WORK_DIR/arch_root"
mkdir -p "$ARCH_ROOT/opt/unity-mod-manager-md3/Payload" \
         "$ARCH_ROOT/usr/bin" \
         "$ARCH_ROOT/usr/share/applications" \
         "$ARCH_ROOT/usr/share/icons/hicolor/256x256/apps" \
         "$ARCH_ROOT/usr/share/icons/hicolor/scalable/apps"

install -m 0755 "$PUBLISH_DIR/UnityModManagerInstaller" "$ARCH_ROOT/opt/unity-mod-manager-md3/UnityModManagerInstaller"
install -m 0644 "$PUBLISH_DIR/Payload/UnityModManager.dll" "$ARCH_ROOT/opt/unity-mod-manager-md3/Payload/UnityModManager.dll"
ln -sf /opt/unity-mod-manager-md3/UnityModManagerInstaller "$ARCH_ROOT/usr/bin/unity-mod-manager-md3"
install -m 0644 "$SCRIPT_DIR/unity-mod-manager-md3.desktop" "$ARCH_ROOT/usr/share/applications/unity-mod-manager-md3.desktop"
install -m 0644 "$ICON_PNG" "$ARCH_ROOT/usr/share/icons/hicolor/256x256/apps/unity-mod-manager-md3.png"
[[ -f "$ICON_SVG" ]] && install -m 0644 "$ICON_SVG" "$ARCH_ROOT/usr/share/icons/hicolor/scalable/apps/unity-mod-manager-md3.svg"

PKG_SIZE="$(du -sb "$ARCH_ROOT" | awk '{print $1}')"
BUILD_DATE="$(date +%s)"
cat >"$ARCH_ROOT/.PKGINFO" <<EOF
pkgname = unity-mod-manager-md3
pkgbase = unity-mod-manager-md3
pkgver = ${ARCH_VER}-1
pkgdesc = Unity Mod Manager (Material Design 3) Installer for Linux
url = https://github.com/LeonLeeLi/unity-mod-manager-md3
builddate = ${BUILD_DATE}
packager = LeonLeeLi <LeonLeeLi@users.noreply.github.com>
size = ${PKG_SIZE}
arch = x86_64
license = MIT
EOF

tar --owner=0 --group=0 -C "$ARCH_ROOT" -cf - .PKGINFO opt usr \
  | zstd -19 -T0 -o "$OUT_DIR/unity-mod-manager-md3-${ARCH_VER}-1-x86_64.pkg.tar.zst"

echo "==> All Linux packages generated in $OUT_DIR:"
ls -lh "$OUT_DIR"
