using System.IO.Abstractions;
using Shouldly;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

public class RealScanTests
{
    [Fact]
    public async Task Scanning_the_fixture_folder_reads_every_format_and_reports_the_corrupt_file()
    {
        var scanner = new AudioFileScanner(new FileSystem(), new AtlTagReader());

        var result = await scanner.ScanAsync(Fixtures.Directory, null, TestContext.Current.CancellationToken);

        result.AudioFileCount.ShouldBe(12);
        result.Issues.ShouldHaveSingleItem().Path.ShouldEndWith("corrupt.mp3");
        result.Folders.Single().Files.Where(f => f.Name.StartsWith("tagged.", StringComparison.Ordinal))
            .ShouldAllBe(f => f.Tags.Title == "Harbour Lights");
    }
}
