# Tracksmith

Rename a whole folder of audio files, and the folders they live in,
from their tags. See every new name before anything changes.

## Download

**[Get the latest release](https://github.com/howardmat/tracksmith/releases/latest).**
A new build is published every time a pull request is merged into `main`.

| Platform | Download |
| --- | --- |
| Windows 10 and 11 (x64) | [tracksmith-win-x64.zip](https://github.com/howardmat/tracksmith/releases/latest/download/tracksmith-win-x64.zip) |
| macOS, Apple silicon | [tracksmith-osx-arm64.zip](https://github.com/howardmat/tracksmith/releases/latest/download/tracksmith-osx-arm64.zip) |
| macOS, Intel | [tracksmith-osx-x64.zip](https://github.com/howardmat/tracksmith/releases/latest/download/tracksmith-osx-x64.zip) |
| Linux (x64) | [tracksmith-linux-x64.tar.gz](https://github.com/howardmat/tracksmith/releases/latest/download/tracksmith-linux-x64.tar.gz) |

No .NET install is needed. Builds are not code-signed yet:

- **Windows:** unzip, then run `Tracksmith.exe`. If SmartScreen appears, choose *More info*, then *Run anyway*.
- **macOS:** unzip and move `Tracksmith.app` to Applications. Open it once, then allow it in
  *System Settings > Privacy & Security > Open Anyway*.
- **Linux:** `tar -xzf tracksmith-linux-x64.tar.gz && ./Tracksmith/Tracksmith`. Run `./Tracksmith/install.sh`
  to add it to your application menu. It needs the usual desktop libraries (X11 or XWayland, fontconfig).

## What it does

1. Choose a folder and select **Scan**. Tracksmith finds audio files in it
   and in every subfolder.
2. Build a file name pattern from your own text plus tags such as
   artist, title and track number. Optionally do the same for folders.
3. Select **Preview** to see every current and new name side by side,
   with warnings for duplicates and missing tags.
4. Approve, confirm, and get a result for every file and folder.

Status: all four steps work in the app. Preview lists every folder with its files, current name
to new name, with one closable alert bar per kind of problem and a tooltip on each row that was
numbered or keeps its name. Click a new name to edit it (check to accept, X to cancel); the preview checks it again, so a clash is numbered and flagged. Changing a pattern or rescanning drops your edits. Approve and rename asks for confirmation (renaming cannot be undone),
shows progress, then marks each row renamed, failed (with the reason) or unchanged and totals them.
No log of the renames is written.

The screen is a progression: once a scan finds files, the folder step folds into a one-line summary
("49 audio files in 5 folders found"), and once you select Preview the pattern step folds into a summary of the
formats you entered. **Change** on either summary reopens that step and hides the steps below it until you scan or preview again.

Tracksmith remembers the last folder, both patterns and your light or dark choice between sessions (the
sun and moon button at the top right; until you press it, it follows the system theme), and names every control for screen readers. If it ever crashes it appends the exception (time, type,
message and stack trace, nothing else) to `crash.log` next to its settings, in `%AppData%\Tracksmith` on Windows,
`~/Library/Application Support/Tracksmith` on macOS and `~/.config/Tracksmith` on Linux. Nothing is sent anywhere.

Supported formats: MP3, FLAC, M4A/AAC, OGG, Opus, WMA, WAV, AIFF, APE
and WavPack. Tags are read with [ATL .NET](https://github.com/Zeugma440/atldotnet).

## Build from source

Requires Git and the .NET SDK version named in `global.json`.

```bash
git clone https://github.com/howardmat/tracksmith.git
cd tracksmith
dotnet build
dotnet test
dotnet run --project src/Tracksmith.App
```

Make a single-file build for one platform (swap `win-x64` for `osx-arm64`, `osx-x64` or `linux-x64`)
and package it the way releases are packaged:

```bash
dotnet publish src/Tracksmith.App -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -o publish/win-x64
./build/package.sh win-x64
```

`build/package.sh` writes the download to `dist/`: a flat zip on Windows, a zip holding `Tracksmith.app` on macOS,
and a tar.gz holding a `Tracksmith` folder (with an `install.sh` that adds a menu entry) on Linux.

## Contributing

Read [AGENTS.md](AGENTS.md) for the architecture and coding rules; they
apply to people as well as AI agents. Open a pull request against `main`.
CI must pass on Windows, macOS and Linux before it can merge.

## License

GNU General Public License v3.0. See [LICENSE](LICENSE).
