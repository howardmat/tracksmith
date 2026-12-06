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
4. Rename execution: two-pass safe renames, per-item outcomes
5. Main screen: folder, scan, pattern editors (TemplateBox)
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
