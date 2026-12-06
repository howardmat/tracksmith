using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class TagFieldTests
{
    [Fact]
    public void Q10_there_are_seven_placeholders_including_disc_number() =>
        Enum.GetValues<TagField>().Length.ShouldBe(7);

    [Theory]
    [InlineData(TagField.Artist, "artist")]
    [InlineData(TagField.Title, "title")]
    [InlineData(TagField.Year, "year")]
    [InlineData(TagField.Album, "album")]
    [InlineData(TagField.TrackNumber, "track number")]
    [InlineData(TagField.AlbumArtist, "album artist")]
    [InlineData(TagField.DiscNumber, "disc number")]
    public void Display_names_match_the_placeholder_names(TagField field, string expected) =>
        field.DisplayName().ShouldBe(expected);

    [Fact]
    public void Every_field_has_a_display_name() =>
        Enum.GetValues<TagField>().ShouldAllBe(f => !string.IsNullOrWhiteSpace(f.DisplayName()));
}
