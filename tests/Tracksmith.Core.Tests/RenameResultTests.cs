using Shouldly;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.Core.Tests;

public class RenameResultTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "music");

    private static RenameItem Item(RenameItemKind kind, string path, string proposed) =>
        new(kind, path, Path.GetFileName(path), proposed, RenameNote.None, []);

    [Fact]
    public void Summary_counts_each_status_and_unchanged_items_are_not_renames()
    {
        var item = Item(RenameItemKind.File, Path.Combine(Root, "a.mp3"), "b.mp3");
        var result = new RenameResult(
        [
            new RenameOutcome(item, RenameStatus.Renamed),
            new RenameOutcome(item, RenameStatus.Renamed),
            new RenameOutcome(item, RenameStatus.Failed, "locked"),
            new RenameOutcome(item, RenameStatus.Unchanged),
        ]);

        result.Summary.ShouldBe(new RenameSummary(Renamed: 2, Failed: 1, Unchanged: 1));
    }

    [Fact]
    public void CurrentPathOf_follows_every_renamed_folder_above_the_path()
    {
        var album = Path.Combine(Root, "album");
        var disc = Path.Combine(album, "disc");
        var result = new RenameResult(
        [
            new RenameOutcome(Item(RenameItemKind.Folder, album, "Album (2019)"), RenameStatus.Renamed),
            new RenameOutcome(Item(RenameItemKind.Folder, disc, "CD1"), RenameStatus.Renamed),
        ]);

        result.CurrentPathOf(Path.Combine(disc, "x.mp3")).ShouldBe(Path.Combine(Root, "Album (2019)", "CD1", "x.mp3"));
        result.CurrentPathOf(album).ShouldBe(Path.Combine(Root, "Album (2019)"));
    }

    [Fact]
    public void CurrentPathOf_ignores_folders_that_failed_to_rename()
    {
        var album = Path.Combine(Root, "album");
        var result = new RenameResult([new RenameOutcome(Item(RenameItemKind.Folder, album, "New"), RenameStatus.Failed, "denied")]);

        result.CurrentPathOf(album).ShouldBe(album);
    }
}
