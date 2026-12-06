using System.Globalization;
using System.Resources;

namespace Tracksmith.Infrastructure;

/// <summary>User-facing reasons for items that could not be renamed, read from resources.</summary>
internal static class RenameMessages
{
    private static readonly ResourceManager Resources =
        new("Tracksmith.Infrastructure.Resources.RenameMessages", typeof(RenameMessages).Assembly);

    public static string SourceMissing => Get(nameof(SourceMissing));

    public static string TargetExists(string name) => string.Format(CultureInfo.CurrentCulture, Get(nameof(TargetExists)), name);

    public static string Locked => Get(nameof(Locked));

    public static string Denied => Get(nameof(Denied));

    public static string TooLong => Get(nameof(TooLong));

    public static string InvalidName => Get(nameof(InvalidName));

    public static string Cancelled => Get(nameof(Cancelled));

    public static string RollbackFailed(string reason, string leftName) =>
        string.Format(CultureInfo.CurrentCulture, Get(nameof(RollbackFailed)), reason, leftName);

    private static string Get(string name) => Resources.GetString(name, CultureInfo.CurrentUICulture)
        ?? throw new InvalidOperationException($"No message named {name}.");
}
