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
3. Rename planning: planner, duplicate resolver, alerts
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
