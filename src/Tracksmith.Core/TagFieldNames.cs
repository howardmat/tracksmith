using System.Globalization;
using System.Resources;

namespace Tracksmith.Core;

/// <summary>Display names for <see cref="TagField"/> values, read from resources.</summary>
public static class TagFieldNames
{
    private static readonly ResourceManager Resources =
        new("Tracksmith.Core.Resources.TagFieldNames", typeof(TagFieldNames).Assembly);

    /// <summary>Gets the user-facing name of a tag, such as "track number".</summary>
    public static string DisplayName(this TagField field) =>
        Resources.GetString(field.ToString(), CultureInfo.CurrentUICulture) ?? throw new InvalidOperationException($"No display name for {field}.");
}
