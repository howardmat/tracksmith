# Tracksmith build plan

The full plan (open-question decisions, UI mockup, rename rules N/T/A/D/F/E, architecture,
CI and release design) is the Claude artifact: https://claude.ai/artifact/QB8n7oNTGbyi6r2yJBDxgQ

Update this file when behaviour, commands or structure change.

## Decisions that differ from the defaults
- License: GPL-3.0 (Q5).
- No log of old and new names is written (Q16).
- Alert bars are closable (rules A1 to A3).
- No release build until Phase 7 is complete: release.yml is gated on repo variable `RELEASES_ENABLED`.

## Phases
0. Repository foundation (this scaffold)
1. Naming core: templates, renderer, sanitizer (pure C#). Done, PR #2
2. Scanning and tags: ATL reader, recursive scanner. Done, PRs #3 and #4
3. Rename planning: planner, duplicate resolver, alerts. Done, PR #5
4. Rename execution: two-pass safe renames, per-item outcomes. Done, PR #6
5. Main screen: folder, scan, pattern editors (TemplateBox). Done, PRs #7 and #8
6. Preview, approve, results: list, alert bars, confirmation, progress, summary. Done, PR #9
7. Polish and distribution. Done except the last step (first release): PRs #10, #11, #12. The release step is at the end of this file.

Each phase is written test first and merges on its own. See the artifact for deliverables,
tests to write first, and done-when criteria per phase.

## Phase 1 notes
- A tag number of zero or less counts as missing (taggers write 0 for "not set").
- The extension (N2) is attached in Phase 3; `TemplateRenderer` returns names without one.
- Tags are only ever read through `AudioTags.ValueOf`, which applies N3 and N4.

## Phase 2 notes
- `IAudioFileScanner` and `ITagReader` live in Core; `AudioFileScanner` (Infrastructure) walks the tree through `IFileSystem`.
- A scan result lists every visited folder, parents first, each level in natural order (`NaturalStringComparer`, names compared without extensions for files).
- `ScannedFolder.OtherNames` holds every other entry in the folder (non-audio files, hidden and linked items, unreadable audio files, subfolders) so Phase 3 can treat them as taken names (D2).
- Unreadable files and folders become `ScanIssue` entries; the scan carries on. A missing root throws `DirectoryNotFoundException`; cancelling throws `OperationCanceledException`.
- `AtlTagReader` is the only place ATL types appear. It sets ATL's `UseFileNameWhenNoTitle` to false, otherwise an untitled file would look as if it had a title (T2). ATL returns empty strings and zeros for absent tags; `AudioTags.ValueOf` already treats both as missing.
- A file ATL cannot recognise (unknown format) is an unreadable file, reported with a message from `Resources/TagReadMessages.resx`.
- Fixtures in `tests/Tracksmith.Infrastructure.Tests/Fixtures` are a few hundred bytes each, assembled from silence by `tools/FixtureGenerator` (not part of the solution; run it by hand to regenerate them). No recorded audio is used.
- `AtlTagReader` serialises ATL parsing behind a lock: concurrent reads of different formats intermittently returned missing tags in Release builds (a regression test covers it). The scanner reads files one at a time, so this costs nothing today.

## Phase 3 notes
- `RenamePlanner.Plan(scan, fileTemplate, folderTemplate)` is pure Core code. A null folder template plans no folder items. It relies on the scan's natural order for D3 and F2.
- A `RenamePlan` is a flat list of `RenameItem` (folder first, then its files, in scan order) plus `RenameAlert` entries (kind and count, never zero). Each item has `Kind`, `Path`, `CurrentName`, `ProposedName` (with extension for files, N2), `Note` and `MissingFields`. `IsUnchanged` (E5) compares ordinally, so a case-only change is a rename. `plan.Changes` lists what really changes. Phase 4 derives rename order (E1) from `Kind` and path depth.
- `RenameNote` says why a proposal is not the plain pattern: `Numbered`, `MissingTags`, `EmptyName` (N6), `NoTaggedFiles` (F2). Items with the last three keep their current name. `EmptyNames` is an alert kind beyond A1 to A3, so N6 is not silent.
- `UniqueNameResolver` is shared by files and folders. Items that keep their name (flagged, or already correct) claim it first, so a correctly named file is never renumbered because another file wants its name. Items being renamed free their old names, so swaps are not clashes (E2 resolves the order).
- Folders are resolved per parent folder. The parent's `OtherNames` supply the taken names, minus the subfolders that are planned. A folder with no audio file is not planned and keeps its name taken. The working folder's own siblings are unknown to the scan, so only E3 at execution time can catch a clash there. A drive root cannot be renamed and is skipped.
- Benchmark: planning 10,100 items (100 folders of 100 files) takes about 26 ms in a Release build, including JIT. A test guards against quadratic behaviour with a 2 second bound.

## Phase 4 notes
- `IRenameExecutor.ExecuteAsync(plan, progress, cancellationToken)` lives in Core; `RenameExecutor` (Infrastructure) moves files through `IFileSystem` on a background thread. It returns a `RenameResult` with one `RenameOutcome(Item, Status, Reason)` per plan item, in plan order. `Status` is `Renamed`, `Failed` (with a readable `Reason`) or `Unchanged` (E5).
- `RenameResult.Summary` gives `RenameSummary(Renamed, Failed, Unchanged)`. `RenameResult.CurrentPathOf(originalPath)` maps a scanned path through the renamed folders (for example to update the working folder box, Q15).
- `IProgress<RenameProgress(Completed, Total)>` counts only items that needed a rename; each one is reported when it ends, renamed or failed.
- Order (E1): files first, then folders deepest first. Because ancestors are renamed last, every item path from the plan is still valid when its turn comes, so no path tracking is needed.
- Two passes (E2) per parent folder: each item moves to a hidden temporary name (`.<guid>.tmp`) in its own folder, then to its final name. Before pass one and again before pass two (E3) the source must exist and the target must be free; a target held by another item of the same group is allowed in pass one because that item is moving away. If pass two fails, the item is moved back; if even that fails the reason names the temporary name it was left under (the only way an item can stay under one).
- Cancelling is checked between groups, never mid-group, so nothing is left under a temporary name. Items not reached come back as `Failed` with a cancelled reason; the call does not throw.
- Failure reasons (missing, target exists, locked, denied, too long, invalid name, cancelled) come from `Resources/RenameMessages.resx`; `RenameFailureReason` maps exceptions to them. A plain `IOException` is reported as "in use".
- Real temp-folder tests cover swap, case-only file and folder renames, nested folders, clashes and (Windows only) a locked file.

## Phase 5 notes
- TemplateBox approach: a wrap panel of text boxes and chips, not one TextBox with overlays; see `docs/decisions/0002-templatebox-approach.md`.
- `TemplateEditorViewModel` (one class, used for the file and the folder pattern) keeps `Parts` as text, chip, text, ..., text, so every caret lies in a text box and removing a chip joins its neighbours. API: `Template` (a Core `NameTemplate`), `IsEmpty`, `SetTemplate`, `InsertTag(TagField)` (at the caret remembered by the view, else at the end), `RemoveChip*`, `Tags` (one `TagOption` with an `Insert` command per `TagField`), events `TemplateChanged` (user edits only) and `FocusRequested`. Typed `{title}` stays a `LiteralSegment` (N1); line breaks become spaces.
- `TemplateBox` forwards Backspace and Delete at a text box edge to remove the neighbouring chip, and Left and Right to move across chips. `TemplateEditorView` adds the label and the Insert tag icon button (a `Button` with a `MenuFlyout`, since the modern UI pass inside the box).
- `MainWindowViewModel(IFolderPicker, IAudioFileScanner)` owns `MainWindowState` (Idle, Scanning, NoFiles, Scanned, Previewed, Confirming, Renaming, Completed). Commands: `BrowseCommand`, `ScanCommand` (with `ScanCancelCommand`, progress in `ScanProgressText`), `PreviewCommand`. They enable from `State` and `WorkingFolder`.
- Scan: a missing folder (`DirectoryNotFoundException` from the scanner, so the view model never touches the disk) shows `ErrorMessage` and stays Idle; zero audio files go to NoFiles and open the closable `IsNoFilesBarOpen` bar; cancelling returns to Idle with a message.
- Preview runs `RenamePlanner` and keeps the result in `Plan`; folders are planned only when `RenameFolders` is on (off by default). Editing either pattern, or the checkbox, in Previewed returns to Scanned with `IsPreviewOutOfDate` and `IsOutOfDateBarOpen` set; the stale `Plan` is kept for Phase 6. A new Scan clears the plan. An empty pattern is a `PatternError`, not a plan.
- Phase 6 builds on `Plan`, `State`, `GuidanceText` (where the list goes) and `IsPreviewOutOfDate`; `IRenameExecutor` is already registered.
- `IFolderPicker` is implemented by `StorageFolderPicker` over Avalonia's storage provider. The composition root (`App.ConfigureServices`) registers `IFileSystem`, `ITagReader`, `IAudioFileScanner`, `IRenameExecutor`, the picker and the view model.
- User-facing text is in `src/Tracksmith.App/Resources/Strings.resx`, read through the internal `Strings` class (`x:Static` in XAML).
- FluentAvalonia 3 names its info bar `FAInfoBar` (namespace `FluentAvalonia.UI.Controls`).
- The default patterns are `{track number} {title}` and `{album artist} - {album} ({year})` until Phase 7 remembers the last ones (Q18).

## Phase 6 notes
- `MainWindowViewModel(IFolderPicker, IAudioFileScanner, IRenameExecutor, IDialogService)`. `Rows` (`RenameRowViewModel`, one per plan item in plan order, folder rows before their files; folders appear only when "Change folder name" is on) and `AlertBars` (`AlertBarViewModel`, one per `RenameAlertKind` in `plan.Alerts`) are rebuilt on every Preview, which is how a closed alert returns only if it still applies (A3). `AlertBarViewModel.IsOpen` is two-way with the `FAInfoBar`, so closing a bar touches nothing else (A1, A2).
- A stale plan (pattern edited after Preview) keeps its rows, shown dimmed, with Approve visible but disabled; Preview refreshes them.
- `ApproveCommand` (enabled only in Previewed with at least one change): state Confirming while the dialog is open (Cancel goes back to Previewed and calls nothing), Renaming while `IRenameExecutor.ExecuteAsync` runs (progress in `RenameProgressValue` and `RenameProgressMaximum`), then Completed. On completion `Result` is set, the rows are rebuilt from the outcomes (green check, red X, grey for unchanged; the reason is a tooltip on an info icon), `SummaryMessage` and `SummaryHasFailures` fill the closable summary bar, and `WorkingFolder` follows renamed folders via `RenameResult.CurrentPathOf` (Q15). Scan again from Completed (the `ScanCommand`) starts over.
- `IDialogService.ConfirmAsync(ConfirmationRequest, CancellationToken)` keeps dialogs out of view models. `ContentDialogService` implements it with `FAContentDialog` (FluentAvalonia 3 prefix `FA`) over the main window; Cancel is the default button so Enter never renames.
- The list is a `ListBox` (virtualizing); status glyphs are plain `Path` shapes, so no icon font or symbol enum is needed. The window is taller by default (820) so the list has room under the pattern card; it is not scrollable as a whole, because that would stop the list from virtualizing.
- Tests: `PreviewResultsViewModelTests` (state, alerts, dialog, outcomes, summary), `PreviewResultsViewTests` (headless end-to-end over a temporary copy of the fixture files, linked into the App test output by the csproj, then deleted). Headless drawing is off in `TestApp`, so screenshots need `UseSkia()` temporarily.

## Phase 7 notes
- Settings (Q18): `ISettingsStore` and the `AppSettings` record (last folder, both patterns, "rename the folders too", and from the modern UI pass the light or dark choice) live in Core; `JsonSettingsStore` (Infrastructure, over `IFileSystem`) keeps them in `%AppData%/Tracksmith/settings.json` (`AppDataFolder.Path`; the per-user config folder on macOS and Linux). Load and save never throw: a missing or corrupt file gives `AppSettings.Default`, a template with an unknown tag is dropped on its own, a failed write is ignored. The JSON is read and written through a source-generated `JsonSerializerContext`, so it needs no reflection.
- `MainWindowViewModel` restores the settings in its constructor and calls `SaveSettings()` after a successful scan, on Preview, after a rename (the folder may have moved) and when the app exits. A scan that finds nothing never replaces the remembered folder.
- `App.ConfigureServices(appDataFolder)` takes the settings folder so tests never touch the real one.
- Accessibility: every interactive element has an automation name, checked by `AccessibilityTests` over the window in four states (it asks Avalonia for each control's automation peer name, which is what a screen reader reads). Pattern text boxes are named "<label>, text"; a preview row reads as one sentence (`RenameRowViewModel.AccessibleName`: names, status, reason) and its icons are hidden from assistive technology. Tab order follows reading order (folder, Browse, Scan, file pattern, Insert tag, checkbox, folder pattern, Insert tag, Preview, with the theme button first; see the modern UI pass below), also tested. Chip remove buttons are skipped by Tab because Backspace and Delete remove chips from the keyboard.
- Themes: `RequestedThemeVariant="Default"` follows the OS light or dark setting. `ThemeTests` opens the window in both variants and checks WCAG contrast (4.5:1 text, 3:1 icons) of the theme colours we use, after flattening their transparency.
- Icon: `tools/make-icons.ps1` draws the original note-on-blue artwork and writes `src/Tracksmith.App/Assets/tracksmith.ico` (executable icon), `tracksmith.png` (window icon) and `build/macos/Tracksmith.icns`. These generated images are committed because the build needs them; they are not recorded audio or publish output.
- Crash log: `CrashLog` (Infrastructure) appends an unhandled exception (time, type, message, stack trace) to `crash.log` in the app data folder, restarting the file once it passes 64 KB. `Program` hooks `AppDomain.UnhandledException` and `TaskScheduler.UnobservedTaskException`. Nothing else about the user or machine is recorded and nothing is sent anywhere.
- The executable is now named `Tracksmith` (`AssemblyName`; the root namespace stays `Tracksmith.App`).
- Packaging: `build/package.sh <rid> [version]` turns `publish/<rid>` into the four fixed assets in `dist/`: `tracksmith-win-x64.zip` (flat), `tracksmith-osx-arm64.zip` and `tracksmith-osx-x64.zip` (a `Tracksmith.app` bundle: `Info.plist` from `build/macos`, `Tracksmith.icns`, the published files in `Contents/MacOS`), `tracksmith-linux-x64.tar.gz` (a `Tracksmith/` folder with the files, `tracksmith.png`, `tracksmith.desktop` and `install.sh` from `build/linux`). It deletes the roughly 100 MiB of native `.pdb` files first. Zips use `7z` when present (Windows runners), else `zip`.
- `.github/actions/package` (publish, then package) is the one definition used by both `release.yml` and the `package-smoke` job of `ci.yml`, which publishes and packages win-x64, osx-arm64 and linux-x64 on every pull request, so a broken publish is found before the first release.
- Trimming and Native AOT were measured and not adopted: `docs/decisions/0003-trimming-and-native-aot.md`.
- The builds are unsigned (Q19). The macOS build relies on the ad-hoc signature the .NET SDK gives the executable; no Developer ID signing or notarization is done.

## Modern UI pass (after Phase 7)
- Look: a soft gradient window background and rounded cards with a drop shadow, defined once in `App.axaml` (theme dictionaries `AppBackgroundBrush` and `CardShadow`, the shared `card`, `cta`, `inner`, `question` and `icon` styles, and the icon geometries). Every `TextBox` has inner padding (14,10). Icons are plain `StreamGeometry` paths, so there is still no icon font or extra control library.
- Colours: black, grey and white only. `App.axaml` sets neutral gradients and shadows and overrides the accent brushes per theme (near black with white text in light mode, off-white with black text in dark mode), including the accent button and checked check box brushes, because FluentAvalonia would otherwise derive a dark accent in dark mode. `FluentAvaloniaTheme` is told not to use the system accent. Status colours stay: green check badge and success mark, red errors, yellow folder icon. The app icon artwork is still blue.
- Wording: "Where is your music?", "How do you want to rename the files?", "I want to rename the folders too", "How do you want to rename the folders?" (the resource keys keep their old names).
- The Browse and Insert tag buttons are icon buttons inside their text boxes (`TextBox.InnerRightContent`; `TemplateBox.InnerRightContent` for the pattern boxes). Scan and Preview are large full-width `cta wide` buttons at the bottom of their panels, and the Change buttons on the folded panels use the same `cta` style; Approve uses it too. Text boxes use 16 pt text, and chips and literal text in a pattern box share one vertical centre line.
- Progression: `MainWindowViewModel.IsScanCollapsed` (files found and the user is not editing the folder) and `IsPatternsCollapsed` (Previewed, Confirming, Renaming or Completed and the user is not editing the patterns) switch each panel to its summary. The folder summary is `StatusMessage` ("{n} audio files in {m} folders found"); the patterns summary is `FileFormatSummary` and `FolderFormatSummary`, written by `NameTemplate.ToDisplayString()` in Core (for example `{track number} {title}`). `EditFolderCommand` (Scanned, Previewed, Completed) and `EditPatternsCommand` (Previewed) reopen a panel; a new scan or Preview folds it again. A pattern edit after Preview returns to Scanned, which also shows the full panel. While a panel is reopened, the panels below it hide: changing the folder hides the pattern panel and the list (`IsPatternCardVisible`, `IsListVisible`, which also drives the footer, Approve and the alert bars), changing the patterns hides the list. `GuidanceText` then points at the step being edited. A finished step shows a `CheckBadge` (filled circle with a check), and the status line under the folder box (`IsStatusHintVisible`) is for messages such as "Scan cancelled." only, because the scan summary is already in the folded panel.
- Theme: `AppSettings.DarkMode` (`bool?`, null follows the OS) is remembered in the settings file. `MainWindowViewModel.RequestedTheme` is bound to the window's `RequestedThemeVariant`; `ToggleThemeCommand` receives the variant that is showing (`ActualThemeVariant`) and switches to the other one, so the first press works whatever the OS theme is.
- Tab order now starts at the theme button, then follows reading order; tests cover the first step and the second step separately.
- Editing a new name in the preview: a click on a row's new name (a transparent `editName` button, no code-behind) swaps it for a text box with the file extension shown after it, an accept check and a cancel X to its right; Enter accepts, Escape cancels, and the box takes focus through the `FocusWhenShown` attached property. Accepting stores the typed text in `MainWindowViewModel._nameEdits` (path to text) and plans again with `RenamePlanner.Plan(..., nameEdits)`, so a clash is numbered and alerted like any other, and the typed name goes through `NameSanitizer` in Core (an edit that sanitizes to nothing cannot be accepted, and is ignored by the planner). Only one row is edited at a time. Rows are editable only in the Previewed state: a pattern or folder-option change, Approve, or a rename makes them read-only. Every Preview and every scan clears the edits, so changing either of the other panels drops them.

## Release step (done: first release v0.1.14; README download section applied)
1. Check main is green and `package-smoke` passed on the last merged pull request.
2. `gh variable set RELEASES_ENABLED --body true`, then `gh workflow run release.yml`. This makes the first GitHub Release (0.1.N) with the four assets.
3. Download each asset on a fresh machine of that OS, open it, rename a sample library, and check the README steps below.
4. Replace the Download section of README.md (currently "No release yet") with:

````markdown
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
````
