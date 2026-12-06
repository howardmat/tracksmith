using System.Text.RegularExpressions;

namespace Tracksmith.Core;

/// <summary>One cross-platform rule set that makes text safe as a file or folder name.</summary>
public static partial class NameSanitizer
{
    /// <summary>Returns the safe form of a name. The result is empty when nothing usable remains.</summary>
    public static string Sanitize(string name)
    {
        var text = InvalidCharacters().Replace(name, "_");
        text = WhitespaceRuns().Replace(text, " ").Trim();
        text = text.TrimEnd('.', ' ');
        return IsReservedOnWindows(text) ? text + "_" : text;
    }

    // Windows rules apply on every OS so a library stays portable between machines (Q9).
    [GeneratedRegex(@"[<>:""/\\|?*\x00-\x1f]")]
    private static partial Regex InvalidCharacters();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRuns();

    // Windows reserves a device name even when text follows a dot, as in "CON.live.mp3".
    [GeneratedRegex(@"^(con|prn|aux|nul|com[1-9]|lpt[1-9])(\..*)?$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ReservedName();

    private static bool IsReservedOnWindows(string text) => ReservedName().IsMatch(text);
}
