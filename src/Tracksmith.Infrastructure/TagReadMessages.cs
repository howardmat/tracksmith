using System.Globalization;
using System.Resources;

namespace Tracksmith.Infrastructure;

/// <summary>User-facing reasons for unreadable files, read from resources.</summary>
internal static class TagReadMessages
{
    private static readonly ResourceManager Resources =
        new("Tracksmith.Infrastructure.Resources.TagReadMessages", typeof(TagReadMessages).Assembly);

    public static string NotAudio => Resources.GetString(nameof(NotAudio), CultureInfo.CurrentUICulture)
        ?? throw new InvalidOperationException($"No message named {nameof(NotAudio)}.");
}
