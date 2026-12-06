# Ship the plain self-contained single file; do not trim or use Native AOT yet

Phase 7 asked whether trimming or Native AOT makes the downloads smaller safely. Measured on Windows
(win-x64, self-contained, `PublishSingleFile`, .NET 11 SDK 11.0.100, Avalonia 12.2.1, FluentAvalonia 3.1.0).
Sizes are MiB; the zip is what a user downloads.

| Build | Folder | Zip |
| --- | --- | --- |
| Plain single file, everything `dotnet publish` writes | 210 | 70.7 |
| Plain single file, `.pdb` files removed by `build/package.sh` (**shipped**) | 110 | 45.4 |
| Plain plus single-file compression (`EnableCompressionInSingleFile`) | 162 with `.pdb` | no gain once zipped |
| `PublishTrimmed`, `.pdb` files removed | 43 | 17.2 |
| Native AOT (`PublishAot`) | not measured | not measured |

Findings:

- The first free saving is dropping the SkiaSharp and HarfBuzz `.pdb` files (about 100 MiB, useless to users):
  `package.sh` deletes every `.pdb` from the publish folder before packaging.
- Compression inside the single file only shrinks the unzipped exe and slows start-up, so it is not used.
- Trimming would cut the download by about 62 percent more. The trimmed Windows build passed a full UI-driven
  check (open, scan, preview, approve and rename of every fixture format through the real window and its
  accessibility tree), so it works there. It is still not adopted:
  - The trimmer warns about Avalonia.Controls.DataGrid (not used by Tracksmith); `TreatWarningsAsErrors` turns that
    into a failed publish, so it would need a suppression.
  - Nothing in CI starts a published build on macOS or Linux, and those platforms use other code paths (the Linux
    folder picker talks D-Bus, macOS uses native backends). A trimming break there would only show after release.
    A smaller download is not worth shipping an app we cannot verify on two of three systems.
- Native AOT could not be built on the development machine (no C++ build tools: `vswhere` finds no VC.Tools). It also
  cannot cross-compile `osx-x64` from the Apple silicon runner with the same settings, and Tracksmith relies on
  reflection in dependency injection, ATL and Avalonia. Rejected for now, unmeasured.

Revisit when CI can drive a published build on Linux and macOS. The recipe is `-p:PublishTrimmed=true` in the
shared publish step (`.github/actions/package`) plus a decision on the DataGrid warning (a `NoWarn` for IL2104, or
`TreatWarningsAsErrors=false` for publish only).
