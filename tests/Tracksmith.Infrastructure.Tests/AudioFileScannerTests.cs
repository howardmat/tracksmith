using System.IO.Abstractions;
using System.IO.Abstractions.TestingHelpers;
using NSubstitute;
using Shouldly;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

public class AudioFileScannerTests
{
    private static readonly string Root = MockUnixSupport.Path(@"C:\music");

    private readonly MockFileSystem _fs = new();
    private readonly ITagReader _tags = Substitute.For<ITagReader>();

    public AudioFileScannerTests() =>
        _tags.Read(Arg.Any<string>()).Returns(call => new AudioTags { Title = _fs.Path.GetFileNameWithoutExtension(call.Arg<string>()) });

    private AudioFileScanner Scanner() => new(_fs, _tags);

    private string P(params string[] parts) => _fs.Path.Combine([Root, .. parts]);

    private void File(params string[] parts) => _fs.AddFile(P(parts), new MockFileData("x"));

    private Task<ScanResult> ScanAsync(IProgress<ScanProgress>? progress = null, CancellationToken? cancellationToken = null) =>
        Scanner().ScanAsync(Root, progress, cancellationToken ?? TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_three_level_tree_returns_folders_and_files_in_natural_order()
    {
        File("b", "2 b.mp3");
        File("b", "10 a.flac");
        File("b", "c", "1.ogg");
        File("a", "x.wav");
        File("root 2.mp3");
        File("root 10.mp3");

        var result = await ScanAsync();

        result.Folders.Select(f => f.Path).ShouldBe([P(), P("a"), P("b"), P("b", "c")]);
        result.Folders[0].Files.Select(f => f.Name).ShouldBe(["root 2.mp3", "root 10.mp3"]);
        result.Folders[2].Files.Select(f => f.Name).ShouldBe(["2 b.mp3", "10 a.flac"]);
        result.AudioFileCount.ShouldBe(6);
    }

    [Fact]
    public async Task Files_carry_their_path_and_tags()
    {
        File("a", "song.mp3");

        var file = (await ScanAsync()).Folders.SelectMany(f => f.Files).Single();

        file.Path.ShouldBe(P("a", "song.mp3"));
        file.Tags.Title.ShouldBe("song");
    }

    [Fact]
    public async Task An_empty_folder_returns_an_empty_result_not_an_error()
    {
        _fs.AddDirectory(Root);

        var result = await ScanAsync();

        result.AudioFileCount.ShouldBe(0);
        result.Issues.ShouldBeEmpty();
    }

    [Fact]
    public async Task A_missing_root_throws_directory_not_found() =>
        await Should.ThrowAsync<DirectoryNotFoundException>(() => ScanAsync());

    [Fact]
    public async Task Q11_non_audio_files_are_not_returned_but_stay_listed_as_taken_names()
    {
        File("song.mp3");
        File("cover.jpg");
        File("notes.txt");

        var folder = (await ScanAsync()).Folders.Single();

        folder.Files.Select(f => f.Name).ShouldBe(["song.mp3"]);
        folder.OtherNames.ShouldBe(["cover.jpg", "notes.txt"], ignoreOrder: true);
    }

    [Fact]
    public async Task Subfolder_names_are_listed_as_taken_names()
    {
        File("album", "song.mp3");

        var result = await ScanAsync();

        result.Folders[0].OtherNames.ShouldBe(["album"]);
    }

    [Fact]
    public async Task Q12_hidden_files_and_folders_are_skipped_but_stay_taken_names()
    {
        File("shown.mp3");
        File(".dotfile.mp3");
        File("attr.mp3");
        _fs.File.SetAttributes(P("attr.mp3"), FileAttributes.Hidden);
        File(".dotdir", "inside.mp3");
        File("hiddendir", "inside.mp3");
        _fs.File.SetAttributes(P("hiddendir"), FileAttributes.Hidden | FileAttributes.Directory);

        var result = await ScanAsync();

        result.Folders.Select(f => f.Path).ShouldBe([P()]);
        result.Folders[0].Files.Select(f => f.Name).ShouldBe(["shown.mp3"]);
        result.Folders[0].OtherNames.ShouldBe([".dotfile.mp3", "attr.mp3", ".dotdir", "hiddendir"], ignoreOrder: true);
    }

    [Fact]
    public async Task Q12_symbolic_links_and_junctions_are_never_followed()
    {
        File("real", "song.mp3");
        _fs.AddDirectory(P("link"));
        _fs.File.SetAttributes(P("link"), FileAttributes.ReparsePoint | FileAttributes.Directory);
        File("link", "linked.mp3");
        File("linked.mp3");
        _fs.File.SetAttributes(P("linked.mp3"), FileAttributes.ReparsePoint);

        var result = await ScanAsync();

        result.Folders.Select(f => f.Path).ShouldBe([P(), P("real")]);
        result.Folders[0].Files.ShouldBeEmpty();
        result.Folders[0].OtherNames.ShouldContain("link");
        result.Folders[0].OtherNames.ShouldContain("linked.mp3");
    }

    [Fact]
    public async Task A_hidden_root_is_still_scanned()
    {
        var hiddenRoot = MockUnixSupport.Path(@"C:\.music");
        _fs.AddFile(_fs.Path.Combine(hiddenRoot, "song.mp3"), new MockFileData("x"));

        var result = await Scanner().ScanAsync(@"C:\.music", null, TestContext.Current.CancellationToken);

        result.AudioFileCount.ShouldBe(1);
    }

    [Fact]
    public async Task An_unreadable_file_is_reported_not_thrown_and_the_scan_continues()
    {
        File("bad.mp3");
        File("good.mp3");
        _tags.Read(P("bad.mp3")).Returns(_ => throw new TagReadException("Not a valid MP3 file."));

        var result = await ScanAsync();

        result.Folders[0].Files.Select(f => f.Name).ShouldBe(["good.mp3"]);
        result.Folders[0].OtherNames.ShouldContain("bad.mp3");
        var issue = result.Issues.ShouldHaveSingleItem();
        issue.Path.ShouldBe(P("bad.mp3"));
        issue.Reason.ShouldBe("Not a valid MP3 file.");
    }

    [Fact]
    public async Task An_unexpected_reader_failure_is_also_reported_not_thrown()
    {
        File("bad.mp3");
        _tags.Read(Arg.Any<string>()).Returns(_ => throw new IOException("The file is locked."));

        var result = await ScanAsync();

        result.Issues.ShouldHaveSingleItem().Reason.ShouldBe("The file is locked.");
    }

    [Fact]
    public async Task Cancelling_stops_the_scan()
    {
        File("a.mp3");
        using var cts = new CancellationTokenSource();
        _tags.Read(Arg.Any<string>()).Returns(_ =>
        {
            cts.Cancel();
            return new AudioTags();
        });
        File("b.mp3");

        await Should.ThrowAsync<OperationCanceledException>(() => ScanAsync(cancellationToken: cts.Token));

        _tags.ReceivedWithAnyArgs(1).Read(default!);
    }

    [Fact]
    public async Task A_token_cancelled_before_the_scan_starts_throws()
    {
        File("a.mp3");

        await Should.ThrowAsync<OperationCanceledException>(() => ScanAsync(cancellationToken: new CancellationToken(canceled: true)));
    }

    [Fact]
    public async Task Progress_reports_each_audio_file_found()
    {
        File("a.mp3");
        File("sub", "b.mp3");
        File("sub", "c.txt");
        var reports = new List<ScanProgress>();

        await ScanAsync(new SynchronousProgress(reports.Add));

        reports.Select(r => r.AudioFilesRead).ShouldBe([1, 2]);
        reports.Select(r => r.FolderPath).ShouldBe([P(), P("sub")]);
    }

    // Progress<T> posts to the thread pool, which would make assertions race the scan.
    private sealed class SynchronousProgress(Action<ScanProgress> report) : IProgress<ScanProgress>
    {
        public void Report(ScanProgress value) => report(value);
    }
}
