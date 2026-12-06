# Tracksmith

Rename a whole folder of audio files, and the folders they live in,
from their tags. See every new name before anything changes.

## Download

No release yet. The first build is published when version 1 is complete.

## What it does

1. Choose a folder and select **Scan**. Tracksmith finds audio files in it
   and in every subfolder.
2. Build a file name pattern from your own text plus tags such as
   artist, title and track number. Optionally do the same for folders.
3. Select **Preview** to see every current and new name side by side,
   with warnings for duplicates and missing tags.
4. Approve, confirm, and get a result for every file and folder.

Status: steps 1 and 2 work in the app today (choose and scan a folder, build the file and
folder patterns with tag chips). Preview currently checks the patterns and counts what would
change; the side-by-side list, approval and the rename itself arrive in the next phase.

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

## Contributing

Read [AGENTS.md](AGENTS.md) for the architecture and coding rules; they
apply to people as well as AI agents. Open a pull request against `main`.
CI must pass on Windows, macOS and Linux before it can merge.

## License

GNU General Public License v3.0. See [LICENSE](LICENSE).
