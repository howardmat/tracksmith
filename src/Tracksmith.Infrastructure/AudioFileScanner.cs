using System.IO.Abstractions;
using Tracksmith.Core;

namespace Tracksmith.Infrastructure;

/// <summary>Scans a folder tree through <see cref="IFileSystem"/>, so tests can use an in-memory file system.</summary>
public sealed class AudioFileScanner(IFileSystem fileSystem, ITagReader tagReader) : IAudioFileScanner
{
    /// <inheritdoc />
    public Task<ScanResult> ScanAsync(string rootPath, IProgress<ScanProgress>? progress, CancellationToken cancellationToken) =>
        // Tag reading is synchronous and slow, so it runs off the caller's thread.
        Task.Run(() => new Walk(fileSystem, tagReader, progress, cancellationToken).Run(rootPath), cancellationToken);

    private sealed class Walk(IFileSystem fileSystem, ITagReader tagReader, IProgress<ScanProgress>? progress, CancellationToken cancellationToken)
    {
        private readonly List<ScannedFolder> _folders = [];
        private readonly List<ScanIssue> _issues = [];
        private int _filesRead;

        public ScanResult Run(string rootPath)
        {
            var root = fileSystem.DirectoryInfo.New(rootPath);
            if (!root.Exists)
            {
                throw new DirectoryNotFoundException($"The folder '{rootPath}' does not exist.");
            }

            VisitFolder(root);
            return new ScanResult(rootPath, _folders, _issues);
        }

        private void VisitFolder(IDirectoryInfo folder)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TryList(folder, out var entries))
            {
                return;
            }

            var files = new List<AudioFile>();
            var otherNames = new List<string>();
            var subfolders = new List<IDirectoryInfo>();
            foreach (var entry in entries)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (IsSkipped(entry) || (entry is IFileInfo file && !AudioFileTypes.IsAudioFile(file.Name)))
                {
                    otherNames.Add(entry.Name);
                }
                else if (entry is IDirectoryInfo directory)
                {
                    otherNames.Add(entry.Name);
                    subfolders.Add(directory);
                }
                else if (TryRead((IFileInfo)entry) is { } audioFile)
                {
                    files.Add(audioFile);
                }
                else
                {
                    otherNames.Add(entry.Name);
                }
            }

            _folders.Add(new ScannedFolder(folder.FullName, SortFiles(files), otherNames));
            foreach (var subfolder in subfolders.OrderBy(d => d.Name, NaturalStringComparer.Instance))
            {
                VisitFolder(subfolder);
            }
        }

        private bool TryList(IDirectoryInfo folder, out List<IFileSystemInfo> entries)
        {
            try
            {
                entries = [.. folder.EnumerateFileSystemInfos()];
                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _issues.Add(new ScanIssue(folder.FullName, ex.Message));
                entries = [];
                return false;
            }
        }

        private AudioFile? TryRead(IFileInfo file)
        {
            try
            {
                var tags = tagReader.Read(file.FullName);
                progress?.Report(new ScanProgress(file.DirectoryName ?? string.Empty, ++_filesRead));
                return new AudioFile(file.FullName, file.Name, tags);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // One bad file must not stop the scan; the caller shows it as an issue.
                _issues.Add(new ScanIssue(file.FullName, ex.Message));
                return null;
            }
        }

        private static bool IsSkipped(IFileSystemInfo entry) =>
            entry.Name.StartsWith('.') || entry.Attributes.HasFlag(FileAttributes.Hidden) || entry.Attributes.HasFlag(FileAttributes.ReparsePoint);

        // Extensions are left out so "01 Song.flac" and "01 Song.mp3" stay next to each other (D3).
        private static List<AudioFile> SortFiles(List<AudioFile> files) =>
            [.. files.OrderBy(file => Path.GetFileNameWithoutExtension(file.Name), NaturalStringComparer.Instance).ThenBy(file => file.Name, StringComparer.Ordinal)];
    }
}
