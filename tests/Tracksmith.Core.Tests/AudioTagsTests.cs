using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class AudioTagsTests
{
    [Theory]
    [InlineData(3, "03")]
    [InlineData(1, "01")]
    [InlineData(10, "10")]
    [InlineData(103, "103")]
    public void N3_track_number_has_at_least_two_digits(int track, string expected) =>
        new AudioTags { TrackNumber = track }.ValueOf(TagField.TrackNumber).ShouldBe(expected);

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-1)]
    public void N3_absent_or_non_positive_track_number_is_missing(int? track) =>
        new AudioTags { TrackNumber = track }.ValueOf(TagField.TrackNumber).ShouldBeNull();

    [Fact]
    public void N4_album_artist_is_used_when_present() =>
        new AudioTags { AlbumArtist = "Various", Artist = "Halden Moor" }.ValueOf(TagField.AlbumArtist).ShouldBe("Various");

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void N4_album_artist_falls_back_to_artist_when_empty(string? albumArtist) =>
        new AudioTags { AlbumArtist = albumArtist, Artist = "Halden Moor" }.ValueOf(TagField.AlbumArtist).ShouldBe("Halden Moor");

    [Fact]
    public void N4_album_artist_is_missing_when_artist_is_also_missing() =>
        new AudioTags().ValueOf(TagField.AlbumArtist).ShouldBeNull();

    [Fact]
    public void Artist_does_not_fall_back_to_album_artist() =>
        new AudioTags { AlbumArtist = "Various" }.ValueOf(TagField.Artist).ShouldBeNull();

    [Fact]
    public void Text_values_are_returned_as_stored()
    {
        var tags = new AudioTags { Artist = "Halden Moor", Title = "Harbour Lights", Album = "Low Tide Atlas" };

        tags.ValueOf(TagField.Artist).ShouldBe("Halden Moor");
        tags.ValueOf(TagField.Title).ShouldBe("Harbour Lights");
        tags.ValueOf(TagField.Album).ShouldBe("Low Tide Atlas");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Blank_text_is_missing(string? title) =>
        new AudioTags { Title = title }.ValueOf(TagField.Title).ShouldBeNull();

    [Fact]
    public void Year_and_disc_number_are_plain_numbers()
    {
        var tags = new AudioTags { Year = 2019, DiscNumber = 2 };

        tags.ValueOf(TagField.Year).ShouldBe("2019");
        tags.ValueOf(TagField.DiscNumber).ShouldBe("2");
    }

    [Fact]
    public void Absent_year_and_disc_number_are_missing()
    {
        var tags = new AudioTags();

        tags.ValueOf(TagField.Year).ShouldBeNull();
        tags.ValueOf(TagField.DiscNumber).ShouldBeNull();
    }
}
