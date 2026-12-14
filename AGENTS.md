# AGENTS.md

Instructions for AI coding agents working in this repository.
Humans: start with README.md. The phased plan is in docs/PLAN.md.

## What Tracksmith is
A cross-platform desktop app that renames audio files, and optionally
their folders, from tag data (ID3, Vorbis comments, MP4 and others).
One main window. Windows first; macOS and Linux from the same code.

## Fixed stack
- .NET: always the latest released version. The SDK is pinned in
  global.json and the target framework in Directory.Build.props.
  Upgrading .NET is its own pull request.
- C#: latest language version. Use modern features where they make
  code clearer: file-scoped namespaces, primary constructors,
  collection expressions, records, required members, pattern matching.
- UI: Avalonia with the MVVM pattern. Controls and theme come from
  FluentAvalonia. Do not add other control libraries.
- MVVM helpers: CommunityToolkit.Mvvm source generators
  ([ObservableProperty], [RelayCommand]).
- Tags: ATL .NET (z440.atl.core), used only inside
  Tracksmith.Infrastructure behind ITagReader.
- Package versions live only in Directory.Packages.props.
- Avalonia and FluentAvalonia versions move together. Never upgrade
  Avalonia past the version FluentAvalonia supports.

## Architecture
- Tracksmith.Core: pure domain logic. No Avalonia, no ATL, no direct
  file system access. References nothing else in the solution.
- Tracksmith.Infrastructure: ATL, file system (System.IO.Abstractions),
  settings. Implements interfaces declared in Core.
- Tracksmith.App: views (.axaml), view models, DI composition root.
- Dependencies point inward: App -> Infrastructure -> Core.
- View models never touch the disk or ATL; they call interfaces.
- Code-behind (.axaml.cs) holds view-only code, never logic.
- Long work is async, takes a CancellationToken, reports progress
  through IProgress<T>, and never blocks the UI thread.

## Workflow: tests first
1. Write a failing test that states the behaviour you want.
2. Run it and confirm it fails for the expected reason.
3. Write the least code that makes it pass.
4. Refactor with all tests green.
- A bug fix starts with a test that reproduces the bug.
- Never change, weaken, skip or delete a test to make it pass unless
  you are certain the test itself is wrong. If you do, explain why in
  the pull request description.

## Branches and pull requests
- Always create a feature branch from the latest main: run
  `git fetch --prune`, then `git checkout -b <branch> origin/main`.
  Never branch from another feature branch, even one that looks
  finished: it may be squash-merged and deleted, which breaks the
  pull request.
- Open the pull request against main.
- If main moves on while you work, rebase onto origin/main before
  you push; do not merge main into the branch.
- Never force-push a branch that others may use. Force-pushing your
  own feature branch after a rebase is fine, with --force-with-lease.

## Reuse before you write
- Before adding a method, type or package, search the solution for
  one that already does the job, and use it.
- To add or change behaviour, prefer refactoring existing code over
  adding new code beside it.
- Naming and formatting rules live in Core only. Never duplicate
  them in view models or views.

## Code quality
- Clean, DRY, SOLID and readable. Small classes with one reason to
  change. Short methods. Names that say what things are.
- Nullable reference types are on and warnings are errors. Fix
  warnings; do not suppress them without a comment saying why.
- Follow .editorconfig. Run dotnet format before committing.
- Prefer immutable records for domain data. No static mutable state.
- No magic strings for placeholders: use the TagField enum.
  User-facing text lives in resource files.
- Comments explain why, not what. Public APIs have XML docs.

## Commands
dotnet restore
dotnet build -c Release
dotnet test
dotnet format --verify-no-changes
dotnet run --project src/Tracksmith.App

## Done means
- Tests were written first and pass.
- dotnet format --verify-no-changes passes; zero build warnings.
- Existing code was reused; no duplicated logic was added.
- README.md and docs/PLAN.md are updated if behaviour, commands or
  structure changed.
- The pull request is small and covers one task from one phase.

## Never
- Touch real user files in tests. Use the in-memory file system or a
  temporary folder that the test deletes.
- Commit publish output, binaries other than test fixtures, or secrets.
- Add a second MVVM, DI, test or assertion library.
