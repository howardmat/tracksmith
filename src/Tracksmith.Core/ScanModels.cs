namespace Tracksmith.Core;

/// <summary>One audio file found by a scan, with its tags.</summary>
/// <param name="Path">The full path.</param>
/// <param name="Name">The file name including its extension.</param>
/// <param name="Tags">The tags read from the file.</param>
public sealed record AudioFile(string Path, string Name, AudioTags Tags);

/// <summary>One folder visited by a scan.</summary>
/// <param name="Path">The full path.</param>
/// <param name="Files">The readable audio files directly in the folder, in natural order.</param>
/// <param name="OtherNames">
/// The names of every other entry in the folder, including non-audio files, hidden and linked items,
/// unreadable audio files and subfolders. They stay taken when new names are checked for duplicates (D2).
/// </param>
public sealed record ScannedFolder(string Path, IReadOnlyList<AudioFile> Files, IReadOnlyList<string> OtherNames);

/// <summary>A file or folder the scan could not read, and why.</summary>
/// <param name="Path">The full path.</param>
/// <param name="Reason">A readable explanation.</param>
public sealed record ScanIssue(string Path, string Reason);

/// <summary>Everything a scan found.</summary>
/// <param name="RootPath">The folder that was scanned.</param>
/// <param name="Folders">Every visited folder, parents before their subfolders, each level in natural order.</param>
/// <param name="Issues">Items that could not be read; the scan carried on without them.</param>
public sealed record ScanResult(string RootPath, IReadOnlyList<ScannedFolder> Folders, IReadOnlyList<ScanIssue> Issues)
{
    /// <summary>Gets the number of readable audio files in all folders.</summary>
    public int AudioFileCount => Folders.Sum(folder => folder.Files.Count);
}

/// <summary>Progress of a running scan.</summary>
/// <param name="FolderPath">The folder holding the file that was just read.</param>
/// <param name="AudioFilesRead">How many audio files have been read so far.</param>
public sealed record ScanProgress(string FolderPath, int AudioFilesRead);
