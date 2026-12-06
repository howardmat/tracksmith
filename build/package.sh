#!/usr/bin/env bash
# Zips (win, osx) or tars (linux) one publish folder into dist/.
set -euo pipefail
rid="$1"
src="publish/$rid"
mkdir -p dist
case "$rid" in
  linux-*) tar -czf "dist/tracksmith-$rid.tar.gz" -C "$src" . ;;
  win-*)   (cd "$src" && 7z a -tzip "../../dist/tracksmith-$rid.zip" . >/dev/null) ;;
  *)       (cd "$src" && zip -qr "../../dist/tracksmith-$rid.zip" .) ;;
esac
