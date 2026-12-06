using System.Globalization;

namespace Tracksmith.Core;

/// <summary>The tag values read from one audio file. Null means the tag is absent.</summary>
public sealed record AudioTags
{
    /// <summary>Gets the artist.</summary>
    public string? Artist { get; init; }

    /// <summary>Gets the title.</summary>
    public string? Title { get; init; }

    /// <summary>Gets the album.</summary>
    public string? Album { get; init; }

    /// <summary>Gets the album artist.</summary>
    public string? AlbumArtist { get; init; }

    /// <summary>Gets the release year.</summary>
    public int? Year { get; init; }

    /// <summary>Gets the track number.</summary>
    public int? TrackNumber { get; init; }

    /// <summary>Gets the disc number.</summary>
    public int? DiscNumber { get; init; }

    /// <summary>Gets the text a placeholder inserts, or null when the tag has no usable value.</summary>
    public string? ValueOf(TagField field) => field switch
    {
        TagField.Artist => NonBlank(Artist),
        TagField.Title => NonBlank(Title),
        TagField.Album => NonBlank(Album),
        TagField.AlbumArtist => NonBlank(AlbumArtist) ?? NonBlank(Artist),
        TagField.Year => Number(Year, minDigits: 1),
        TagField.TrackNumber => Number(TrackNumber, minDigits: 2),
        TagField.DiscNumber => Number(DiscNumber, minDigits: 1),
        _ => throw new ArgumentOutOfRangeException(nameof(field), field, null),
    };

    private static string? NonBlank(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;

    // Zero is what many taggers write for "not set", so it counts as missing.
    private static string? Number(int? value, int minDigits) =>
        value is > 0 ? value.Value.ToString(CultureInfo.InvariantCulture).PadLeft(minDigits, '0') : null;
}
