namespace Tracksmith.Infrastructure;

/// <summary>Turns the exceptions a move can throw into readable reasons.</summary>
internal static class RenameFailureReason
{
    /// <summary>Gets whether <paramref name="exception"/> is a failure of one move, as opposed to a bug.</summary>
    public static bool IsMoveFailure(Exception exception) =>
        exception is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException;

    public static string For(Exception exception) => exception switch
    {
        PathTooLongException => RenameMessages.TooLong,
        FileNotFoundException or DirectoryNotFoundException => RenameMessages.SourceMissing,
        UnauthorizedAccessException => RenameMessages.Denied,
        IOException => RenameMessages.Locked,
        _ => RenameMessages.InvalidName,
    };
}
