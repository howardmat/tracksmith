namespace Tracksmith.Core;

/// <summary>Finds audio files under a folder and reads their tags.</summary>
public interface IAudioFileScanner
{
    /// <summary>
    /// Scans <paramref name="rootPath"/> and every subfolder, skipping hidden items and never following links (Q12).
    /// Unreadable items are reported in the result rather than thrown.
    /// </summary>
    /// <param name="rootPath">The folder to scan; it is scanned even when it is hidden itself.</param>
    /// <param name="progress">Receives a report after each audio file is read.</param>
    /// <param name="cancellationToken">Stops the scan with an <see cref="OperationCanceledException"/>.</param>
    /// <exception cref="DirectoryNotFoundException"><paramref name="rootPath"/> does not exist.</exception>
    Task<ScanResult> ScanAsync(string rootPath, IProgress<ScanProgress>? progress, CancellationToken cancellationToken);
}
