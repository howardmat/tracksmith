namespace Tracksmith.Core;

/// <summary>What the app remembers between sessions: the last folder and both name patterns (Q18).</summary>
/// <param name="LastFolder">The working folder of the last scan, or null when there is none.</param>
/// <param name="FileTemplate">The file name pattern, or null to use the default.</param>
/// <param name="FolderTemplate">The folder name pattern, or null to use the default.</param>
/// <param name="RenameFolders">Whether "I want to rename the folders too" was on.</param>
/// <param name="DarkMode">True for dark, false for light, or null to follow the operating system.</param>
public sealed record AppSettings(string? LastFolder, NameTemplate? FileTemplate, NameTemplate? FolderTemplate, bool RenameFolders, bool? DarkMode = null)
{
    /// <summary>Gets the settings of a first run: nothing remembered.</summary>
    public static AppSettings Default { get; } = new(null, null, null, false);

    /// <summary>Gets the file name pattern used until the user changes it: track number, then title.</summary>
    public static NameTemplate DefaultFileTemplate { get; } = new(
        [new PlaceholderSegment(TagField.TrackNumber), new LiteralSegment(" "), new PlaceholderSegment(TagField.Title)]);

    /// <summary>Gets the folder name pattern used until the user changes it: album artist - album (year).</summary>
    public static NameTemplate DefaultFolderTemplate { get; } = new(
        [new PlaceholderSegment(TagField.AlbumArtist), new LiteralSegment(" - "), new PlaceholderSegment(TagField.Album),
            new LiteralSegment(" ("), new PlaceholderSegment(TagField.Year), new LiteralSegment(")")]);
}
