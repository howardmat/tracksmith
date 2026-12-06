using System.IO.Abstractions;
using Shouldly;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

/// <summary>Runs the executor against a real temporary folder, which is deleted afterwards.</summary>
public sealed class RealRenameTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "tracksmith-rename-" + Guid.NewGuid().ToString("N"));

    public RealRenameTests() => Directory.CreateDirectory(_root);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private string P(params string[] parts) => Path.Combine([_root, .. parts]);

    private void Make(string relative) => File.WriteAllText(P(relative), relative);

    private RenameItem FileItem(string from, string to, string folder = "") =>
        new(RenameItemKind.File, P(folder, from), from, to, RenameNote.None, []);

    private static Task<RenameResult> RunAsync(params RenameItem[] items) =>
        new RenameExecutor(new FileSystem()).ExecuteAsync(new RenamePlan(items, []), null, TestContext.Current.CancellationToken);

    private string[] Names(string folder = "") =>
        [.. Directory.EnumerateFileSystemEntries(P(folder)).Select(Path.GetFileName).Order(StringComparer.Ordinal)!];

    [Fact]
    public async Task Swapping_two_files_works_on_the_real_file_system()
    {
        Make("a.mp3");
        Make("b.mp3");

        var result = await RunAsync(FileItem("a.mp3", "b.mp3"), FileItem("b.mp3", "a.mp3"));

        result.Summary.ShouldBe(new RenameSummary(2, 0, 0));
        File.ReadAllText(P("a.mp3")).ShouldBe("b.mp3");
        File.ReadAllText(P("b.mp3")).ShouldBe("a.mp3");
        Names().ShouldBe(["a.mp3", "b.mp3"]);
    }

    [Fact]
    public async Task A_case_only_rename_works_on_every_file_system()
    {
        Make("song.mp3");

        var result = await RunAsync(FileItem("song.mp3", "Song.mp3"));

        result.Summary.ShouldBe(new RenameSummary(1, 0, 0));
        Names().ShouldBe(["Song.mp3"]);
    }

    [Fact]
    public async Task A_case_only_folder_rename_and_nested_renames_work()
    {
        Directory.CreateDirectory(P("album", "disc"));
        Make(Path.Combine("album", "disc", "1.mp3"));

        var result = await RunAsync(
            new RenameItem(RenameItemKind.Folder, P("album"), "album", "Album", RenameNote.None, []),
            new RenameItem(RenameItemKind.Folder, P("album", "disc"), "disc", "CD1", RenameNote.None, []),
            FileItem("1.mp3", "01.mp3", Path.Combine("album", "disc")));

        result.Summary.ShouldBe(new RenameSummary(3, 0, 0));
        File.Exists(P("Album", "CD1", "01.mp3")).ShouldBeTrue();
        Names().ShouldBe(["Album"]);
        Names(Path.Combine("Album", "CD1")).ShouldBe(["01.mp3"]);
    }

    [Fact]
    public async Task A_rename_onto_an_existing_file_fails_and_leaves_no_temporary_names()
    {
        Make("a.mp3");
        Make("b.mp3");
        Make("c.mp3");

        var result = await RunAsync(FileItem("a.mp3", "b.mp3"), FileItem("b.mp3", "c.mp3"));

        result.Summary.Failed.ShouldBe(2);
        Names().ShouldBe(["a.mp3", "b.mp3", "c.mp3"]);
        File.ReadAllText(P("a.mp3")).ShouldBe("a.mp3");
    }

    [Fact]
    public async Task A_locked_file_fails_with_a_reason_and_the_batch_continues()
    {
        Assert.SkipUnless(OperatingSystem.IsWindows(), "Only Windows refuses to rename an open file.");
        Make("a.mp3");
        Make("b.mp3");

        RenameResult result;
        await using (new FileStream(P("a.mp3"), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            result = await RunAsync(FileItem("a.mp3", "x.mp3"), FileItem("b.mp3", "y.mp3"));
        }

        result.Outcomes[0].Status.ShouldBe(RenameStatus.Failed);
        result.Outcomes[0].Reason.ShouldNotBeNullOrWhiteSpace();
        result.Outcomes[1].Status.ShouldBe(RenameStatus.Renamed);
        Names().ShouldBe(["a.mp3", "y.mp3"]);
    }
}
