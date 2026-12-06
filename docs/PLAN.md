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
6. Preview, approve, results
7. Polish and distribution; first release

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
- `TemplateBox` forwards Backspace and Delete at a text box edge to remove the neighbouring chip, and Left and Right to move across chips. `TemplateEditorView` adds the label and the Insert tag `DropDownButton` with a `MenuFlyout`.
- `MainWindowViewModel(IFolderPicker, IAudioFileScanner)` owns `MainWindowState` (Idle, Scanning, NoFiles, Scanned, Previewed, Confirming, Renaming, Completed; the last three are declared for Phase 6). Commands: `BrowseCommand`, `ScanCommand` (with `ScanCancelCommand`, progress in `ScanProgressText`), `PreviewCommand`. They enable from `State` and `WorkingFolder`.
- Scan: a missing folder (`DirectoryNotFoundException` from the scanner, so the view model never touches the disk) shows `ErrorMessage` and stays Idle; zero audio files go to NoFiles and open the closable `IsNoFilesBarOpen` bar; cancelling returns to Idle with a message.
- Preview runs `RenamePlanner` and keeps the result in `Plan`; folders are planned only when `RenameFolders` is on (off by default). Editing either pattern, or the checkbox, in Previewed returns to Scanned with `IsPreviewOutOfDate` and `IsOutOfDateBarOpen` set; the stale `Plan` is kept for Phase 6. A new Scan clears the plan. An empty pattern is a `PatternError`, not a plan.
- Phase 6 builds on `Plan`, `State`, `GuidanceText` (where the list goes) and `IsPreviewOutOfDate`; `IRenameExecutor` is already registered.
- `IFolderPicker` is implemented by `StorageFolderPicker` over Avalonia's storage provider. The composition root (`App.ConfigureServices`) registers `IFileSystem`, `ITagReader`, `IAudioFileScanner`, `IRenameExecutor`, the picker and the view model.
- User-facing text is in `src/Tracksmith.App/Resources/Strings.resx`, read through the internal `Strings` class (`x:Static` in XAML).
- FluentAvalonia 3 names its info bar `FAInfoBar` (namespace `FluentAvalonia.UI.Controls`).
- The default patterns are `{track number} {title}` and `{album artist} - {album} ({year})` until Phase 7 remembers the last ones (Q18).
