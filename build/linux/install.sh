#!/usr/bin/env bash
# Adds Tracksmith to the application menu for the current user. Run it from the extracted folder; it points the
# menu entry at that folder, so move the folder first if you want it somewhere else.
set -euo pipefail
dir="$(cd "$(dirname "$0")" && pwd)"
target="${XDG_DATA_HOME:-$HOME/.local/share}/applications"
mkdir -p "$target"
sed "s|@DIR@|$dir|g" "$dir/tracksmith.desktop" > "$target/tracksmith.desktop"
echo "Installed $target/tracksmith.desktop"
