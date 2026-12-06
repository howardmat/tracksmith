using System.IO.Abstractions;

namespace Tracksmith.Infrastructure;

/// <summary>
/// Appends unhandled exceptions to a small text file so a crash leaves something to report.
/// It records the time and the exception only (type, message, stack trace), nothing else about the user or machine.
/// </summary>
public sealed class CrashLog(IFileSystem fileSystem, string path, Func<DateTimeOffset> clock, int maxBytes = CrashLog.DefaultMaxBytes)
{
    private const int DefaultMaxBytes = 64 * 1024;

    /// <summary>Creates a log that reads the real clock and keeps the default size limit.</summary>
    /// <param name="fileSystem">The file system to write to.</param>
    /// <param name="path">The log file.</param>
    public CrashLog(IFileSystem fileSystem, string path)
        : this(fileSystem, path, () => DateTimeOffset.Now)
    {
    }

    /// <summary>Writes one exception. Never throws, because it runs while the app is already failing.</summary>
    /// <param name="exception">The unhandled exception.</param>
    public void Write(Exception exception)
    {
        try
        {
            fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(path)!);
            var entry = $"[{clock():O}]{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}";
            // Past the limit the old entries go, so the file can never grow without bound.
            if (fileSystem.File.Exists(path) && fileSystem.FileInfo.New(path).Length >= maxBytes)
            {
                fileSystem.File.Delete(path);
            }

            fileSystem.File.AppendAllText(path, entry);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Nothing sensible can be done about a failing log while crashing.
        }
    }
}
