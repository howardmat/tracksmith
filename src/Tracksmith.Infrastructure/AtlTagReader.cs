using ATL;
using Tracksmith.Core;

namespace Tracksmith.Infrastructure;

/// <summary>Reads tags with ATL .NET. ATL types never leave this class.</summary>
public sealed class AtlTagReader : ITagReader
{
    private static readonly Lock Gate = new();

    static AtlTagReader() =>
        // ATL would otherwise report the file name as the title of an untitled file, which would hide a missing title tag (T2).
        Settings.UseFileNameWhenNoTitle = false;

    /// <inheritdoc />
    public AudioTags Read(string path)
    {
        try
        {
            var track = LoadTrack(path);
            return IsRecognised(track) ? ToAudioTags(track) : throw new TagReadException(TagReadMessages.NotAudio);
        }
        catch (Exception ex) when (ex is not TagReadException)
        {
            // ATL throws many unrelated exception types for bad input; callers only need one.
            throw new TagReadException(ex.Message, ex);
        }
    }

    // ATL is not documented as thread-safe, and concurrent reads of WMA files intermittently lost tags.
    private static Track LoadTrack(string path)
    {
        lock (Gate)
        {
            return new Track(path);
        }
    }

    // ATL does not throw for a file it cannot parse; it returns a track whose format is unknown.
    private static bool IsRecognised(Track track) => track.AudioFormat.MainID != Format.UNKNOWN_FORMAT.MainID;

    private static AudioTags ToAudioTags(Track track) => new()
    {
        Artist = track.Artist,
        Title = track.Title,
        Album = track.Album,
        AlbumArtist = track.AlbumArtist,
        Year = track.Year ?? track.Date?.Year,
        TrackNumber = track.TrackNumber,
        DiscNumber = track.DiscNumber,
    };
}
