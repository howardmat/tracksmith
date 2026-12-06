namespace Tracksmith.Core;

/// <summary>Decides which files count as audio files (Q11).</summary>
public static class AudioFileTypes
{
    private static readonly HashSet<string> Extensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".mp3", ".flac", ".m4a", ".aac", ".ogg", ".opus", ".wma", ".wav", ".aiff", ".ape", ".wv",
    };

    /// <summary>Returns true when the file name has one of the supported audio extensions.</summary>
    public static bool IsAudioFile(string fileName) => Extensions.Contains(Path.GetExtension(fileName));
}
