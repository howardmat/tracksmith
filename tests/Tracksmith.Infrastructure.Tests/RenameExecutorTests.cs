using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using Shouldly;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

public class RenameExecutorTests
{
    private static readonly string Root = MockUnixSupport.Path(@"C:\music");

    private readonly MockFileSystem _fs = new();

    private string P(params string[] parts) => _fs.Path.Combine([Root, .. parts]);

    private void File(params string[] parts) => _fs.AddFile(P(parts), new MockFileData(string.Join("/", parts)));

    private RenameItem FileItem(string folderRelative, string from, string to) =>
        new(RenameItemKind.File, P(folderRelative, from), from, to, RenameNote.None, []);

    private RenameItem FolderItem(string from, string to, string parentRelative = "") =>
        new(RenameItemKind.Folder, string.IsNullOrEmpty(parentRelative) ? P(from) : P(parentRelative, from), from, to, RenameNote.None, []);

    private Task<RenameResult> RunAsync(IProgress<RenameProgress>? progress = null, CancellationToken? token = null, params RenameItem[] items) =>
        new RenameExecutor(_fs).ExecuteAsync(new RenamePlan(items, []), progress, token ?? TestContext.Current.CancellationToken);

    private Task<RenameResult> RunAsync(params RenameItem[] items) => RunAsync(null, null, items);

    private string[] Names(string folderRelative = "") =>
        [.. _fs.Directory.EnumerateFileSystemEntries(folderRelative.Length == 0 ? Root : P(folderRelative)).Select(_fs.Path.GetFileName).Order(StringComparer.Ordinal)!];

    [Fact]
    public async Task Swapping_the_names_of_two_files_succeeds()
    {
        File("a.mp3");
        File("b.mp3");

        var result = await RunAsync(FileItem("", "a.mp3", "b.mp3"), FileItem("", "b.mp3", "a.mp3"));

        result.Summary.ShouldBe(new RenameSummary(2, 0, 0));
        _fs.File.ReadAllText(P("a.mp3")).ShouldBe("b.mp3");
        _fs.File.ReadAllText(P("b.mp3")).ShouldBe("a.mp3");
        Names().ShouldBe(["a.mp3", "b.mp3"]);
    }

    [Fact]
    public async Task A_target_created_after_preview_fails_that_item_only()
    {
        File("a.mp3");
        File("b.mp3");
        File("taken.mp3");

        var result = await RunAsync(FileItem("", "a.mp3", "taken.mp3"), FileItem("", "b.mp3", "c.mp3"));

        result.Outcomes[0].Status.ShouldBe(RenameStatus.Failed);
        result.Outcomes[0].Reason.ShouldNotBeNullOrWhiteSpace();
        result.Outcomes[0].Reason!.ShouldContain("taken.mp3");
        result.Outcomes[1].Status.ShouldBe(RenameStatus.Renamed);
        Names().ShouldBe(["a.mp3", "c.mp3", "taken.mp3"]);
    }

    [Fact]
    public async Task A_source_deleted_after_preview_fails_that_item_only()
    {
        File("b.mp3");

        var result = await RunAsync(FileItem("", "gone.mp3", "x.mp3"), FileItem("", "b.mp3", "c.mp3"));

        result.Outcomes[0].Status.ShouldBe(RenameStatus.Failed);
        result.Outcomes[0].Reason.ShouldNotBeNullOrWhiteSpace();
        result.Outcomes[1].Status.ShouldBe(RenameStatus.Renamed);
    }

    [Fact]
    public async Task A_second_pass_failure_puts_the_item_back_under_its_original_name()
    {
        File("a.mp3");
        File("b.mp3");
        File("c.mp3");

        // b cannot become c (taken), so it stays at "b.mp3" and a's move onto that name must roll back.
        var result = await RunAsync(FileItem("", "a.mp3", "b.mp3"), FileItem("", "b.mp3", "c.mp3"));

        result.Outcomes.ShouldAllBe(o => o.Status == RenameStatus.Failed);
        Names().ShouldBe(["a.mp3", "b.mp3", "c.mp3"]);
        _fs.File.ReadAllText(P("a.mp3")).ShouldBe("a.mp3");
        _fs.File.ReadAllText(P("b.mp3")).ShouldBe("b.mp3");
    }

    [Fact]
    public async Task Folders_rename_after_their_files_and_deepest_first()
    {
        File("album", "disc", "1.mp3");
        File("album", "2.mp3");

        var result = await RunAsync(
            FolderItem("album", "Album"),
            FolderItem("disc", "CD1", "album"),
            FileItem("album", "2.mp3", "02.mp3"),
            FileItem(_fs.Path.Combine("album", "disc"), "1.mp3", "01.mp3"));

        result.Summary.ShouldBe(new RenameSummary(4, 0, 0));
        _fs.File.Exists(P("Album", "CD1", "01.mp3")).ShouldBeTrue();
        _fs.File.Exists(P("Album", "02.mp3")).ShouldBeTrue();
        Names().ShouldBe(["Album"]);
        Names("Album").ShouldBe(["02.mp3", "CD1"]);
        result.CurrentPathOf(P("album", "disc")).ShouldBe(P("Album", "CD1"));
    }

    [Fact]
    public async Task A_folder_that_fails_does_not_stop_its_parent_or_the_files()
    {
        File("album", "disc", "1.mp3");
        _fs.AddDirectory(P("album", "taken"));

        var result = await RunAsync(
            FolderItem("album", "Album"),
            FolderItem("disc", "taken", "album"),
            FileItem(_fs.Path.Combine("album", "disc"), "1.mp3", "01.mp3"));

        result.Outcomes.Select(o => o.Status).ShouldBe([RenameStatus.Renamed, RenameStatus.Failed, RenameStatus.Renamed]);
        _fs.File.Exists(P("Album", "disc", "01.mp3")).ShouldBeTrue();
    }

    [Fact]
    public async Task Unchanged_items_are_reported_but_not_counted_or_touched()
    {
        File("a.mp3");
        File("b.mp3");
        var reports = new List<RenameProgress>();

        var result = await RunAsync(new SyncProgress(reports), null, FileItem("", "a.mp3", "a.mp3"), FileItem("", "b.mp3", "c.mp3"));

        result.Outcomes.Select(o => o.Status).ShouldBe([RenameStatus.Unchanged, RenameStatus.Renamed]);
        result.Summary.ShouldBe(new RenameSummary(1, 0, 1));
        reports.ShouldBe([new RenameProgress(1, 1)]);
    }

    [Fact]
    public async Task Progress_reports_every_item_that_needed_a_rename_including_failures()
    {
        File("a.mp3");
        var reports = new List<RenameProgress>();

        await RunAsync(new SyncProgress(reports), null, FileItem("", "a.mp3", "b.mp3"), FileItem("", "gone.mp3", "x.mp3"));

        reports.ShouldBe([new RenameProgress(1, 2), new RenameProgress(2, 2)], ignoreOrder: false);
    }

    [Fact]
    public async Task Cancelling_before_the_run_renames_nothing_and_fails_each_item_as_cancelled()
    {
        File("a.mp3");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        var result = await RunAsync(null, cts.Token, FileItem("", "a.mp3", "b.mp3"));

        result.Outcomes[0].Status.ShouldBe(RenameStatus.Failed);
        result.Outcomes[0].Reason.ShouldNotBeNullOrWhiteSpace();
        Names().ShouldBe(["a.mp3"]);
    }

    [Fact]
    public void Missing_denied_locked_and_too_long_each_have_a_distinct_readable_reason()
    {
        Exception[] failures = [new PathTooLongException(), new FileNotFoundException(), new UnauthorizedAccessException(), new IOException()];

        var reasons = failures.Select(RenameFailureReason.For).ToList();

        reasons.ShouldAllBe(r => !string.IsNullOrWhiteSpace(r));
        reasons.Distinct().Count().ShouldBe(4);
        RenameFailureReason.For(new DirectoryNotFoundException()).ShouldBe(RenameFailureReason.For(new FileNotFoundException()));
    }

    private sealed class SyncProgress(List<RenameProgress> reports) : IProgress<RenameProgress>
    {
        public void Report(RenameProgress value) => reports.Add(value);
    }
}
