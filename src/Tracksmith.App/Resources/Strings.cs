using System.Globalization;
using System.Resources;

namespace Tracksmith.App.Resources;

/// <summary>User-facing text of the app, read from <c>Strings.resx</c>. Views bind to these with <c>x:Static</c>.</summary>
public static class Strings
{
    private static readonly ResourceManager Manager = new("Tracksmith.App.Resources.Strings", typeof(Strings).Assembly);

    /// <summary>Gets the text shown in an empty pattern box.</summary>
    public static string TemplatePlaceholder => Get(nameof(TemplatePlaceholder));

    /// <summary>Gets the caption of the Insert tag menu button.</summary>
    public static string InsertTag => Get(nameof(InsertTag));

    /// <summary>Gets the accessible name of a chip's remove button.</summary>
    public static string RemoveChip(string tagName) => string.Format(CultureInfo.CurrentCulture, Get(nameof(RemoveChip)), tagName);

    private static string Get(string name) =>
        Manager.GetString(name, CultureInfo.CurrentUICulture) ?? throw new InvalidOperationException($"No text named {name}.");
}
