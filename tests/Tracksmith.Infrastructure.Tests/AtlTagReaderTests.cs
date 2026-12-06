using Shouldly;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.Infrastructure.Tests;

public class AtlTagReaderTests
{
    private readonly AtlTagReader _reader = new();

    public static TheoryData<string> Formats =>
        ["mp3", "flac", "m4a", "aac", "ogg", "opus", "wma", "wav", "aiff", "ape", "wv"];

    [Theory]
    [MemberData(nameof(Formats))]
    public void Fixture_in_each_format_returns_the_expected_tags(string extension)
    {
        var tags = _reader.Read(Fixtures.Path($"tagged.{extension}"));

        tags.Artist.ShouldBe("Halden Moor");
        tags.Title.ShouldBe("Harbour Lights");
        tags.Album.ShouldBe("Low Tide Atlas");
        tags.AlbumArtist.ShouldBe("Halden Moor");
        tags.Year.ShouldBe(2019);
        tags.TrackNumber.ShouldBe(3);
        tags.DiscNumber.ShouldBe(1);
    }

    [Fact]
    public void A_valid_file_without_tags_has_no_value_for_any_field_not_even_the_file_name_as_title()
    {
        var tags = _reader.Read(Fixtures.Path("untagged.wav"));

        Enum.GetValues<TagField>().ShouldAllBe(field => tags.ValueOf(field) == null);
    }

    [Fact]
    public void Concurrent_reads_of_every_format_all_return_complete_tags()
    {
        var failures = new System.Collections.Concurrent.ConcurrentBag<string>();
        string[] extensions = ["mp3", "flac", "m4a", "aac", "ogg", "opus", "wma", "wav", "aiff", "ape", "wv"];

        Parallel.For(0, 1100, new ParallelOptions { MaxDegreeOfParallelism = 16 }, i =>
        {
            var extension = extensions[i % extensions.Length];
            var tags = _reader.Read(Fixtures.Path($"tagged.{extension}"));
            if (tags.Title != "Harbour Lights" || tags.DiscNumber != 1 || tags.TrackNumber != 3 || tags.Year != 2019)
            {
                failures.Add(extension);
            }
        });

        failures.ShouldBeEmpty();
    }

    [Fact]
    public void A_corrupt_file_throws_a_tag_read_exception() =>
        Should.Throw<TagReadException>(() => _reader.Read(Fixtures.Path("corrupt.mp3")));

    [Fact]
    public void A_missing_file_throws_a_tag_read_exception() =>
        Should.Throw<TagReadException>(() => _reader.Read(Fixtures.Path("missing.mp3")));
}
