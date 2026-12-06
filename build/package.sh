#!/usr/bin/env bash
# Packages the publish folder of one runtime into dist/, using the fixed asset names the README links to:
#   win-x64    tracksmith-win-x64.zip        the files, flat
#   osx-*      tracksmith-<rid>.zip          Tracksmith.app (Info.plist, icon, the published files)
#   linux-x64  tracksmith-linux-x64.tar.gz   a Tracksmith/ folder with the files, icon, .desktop template and install.sh
# Usage: build/package.sh <rid> [version]      (expects publish/<rid>, made by dotnet publish -o publish/<rid>)
set -euo pipefail

rid="${1:?usage: package.sh <rid> [version]}"
version="${2:-0.0.0}"
here="$(cd "$(dirname "$0")" && pwd)"
src="publish/$rid"
[ -d "$src" ] || { echo "missing $src" >&2; exit 1; }
mkdir -p dist
dist="$(cd dist && pwd)"
stage="$(mktemp -d)"
trap 'rm -rf "$stage"' EXIT

# The native Skia and HarfBuzz symbol files are about 100 MB and useless to users.
rm -f "$src"/*.pdb

zip_folder() { # <folder> <zip>: the folder's contents at the zip's root
  rm -f "$2"
  if command -v 7z >/dev/null 2>&1; then
    (cd "$1" && 7z a -tzip "$2" . >/dev/null)
  else
    (cd "$1" && zip -qry "$2" .)
  fi
}

case "$rid" in
  win-*)
    zip_folder "$src" "$dist/tracksmith-$rid.zip"
    ;;
  osx-*)
    app="$stage/Tracksmith.app/Contents"
    mkdir -p "$app/MacOS" "$app/Resources"
    cp -R "$src"/. "$app/MacOS/"
    chmod +x "$app/MacOS/Tracksmith"
    cp "$here/macos/Tracksmith.icns" "$app/Resources/Tracksmith.icns"
    sed "s/@VERSION@/$version/g" "$here/macos/Info.plist" > "$app/Info.plist"
    zip_folder "$stage" "$dist/tracksmith-$rid.zip"
    ;;
  linux-*)
    dir="$stage/Tracksmith"
    mkdir -p "$dir"
    cp -R "$src"/. "$dir/"
    chmod +x "$dir/Tracksmith"
    cp "$here/../src/Tracksmith.App/Assets/tracksmith.png" "$dir/tracksmith.png"
    cp "$here/linux/tracksmith.desktop" "$here/linux/install.sh" "$dir/"
    chmod +x "$dir/install.sh"
    tar -czf "$dist/tracksmith-$rid.tar.gz" -C "$stage" Tracksmith
    ;;
  *)
    echo "unsupported runtime: $rid" >&2
    exit 1
    ;;
esac
echo "dist/ now holds: $(ls "$dist" | tr '\n' ' ')"
