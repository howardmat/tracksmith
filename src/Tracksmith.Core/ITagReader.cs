namespace Tracksmith.Core;

/// <summary>Reads the tags of one audio file.</summary>
public interface ITagReader
{
    /// <summary>Reads the tags of the file at <paramref name="path"/>.</summary>
    /// <exception cref="TagReadException">The file is unreadable or not a supported audio file.</exception>
    AudioTags Read(string path);
}
