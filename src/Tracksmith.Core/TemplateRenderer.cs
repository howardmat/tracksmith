namespace Tracksmith.Core;

/// <summary>Turns a template and one file's tags into a safe name, without extension.</summary>
public static class TemplateRenderer
{
    /// <summary>Renders the template, or reports why it cannot.</summary>
    public static RenderResult Render(NameTemplate template, AudioTags tags)
    {
        var missing = template.Fields.Where(f => tags.ValueOf(f) is null).ToArray();
        if (missing.Length > 0)
        {
            return new RenderResult(RenderStatus.MissingTags, null, missing);
        }

        var name = NameSanitizer.Sanitize(string.Concat(template.Segments.Select(s => Text(s, tags))));
        return name.Length == 0
            ? new RenderResult(RenderStatus.EmptyName, null, [])
            : new RenderResult(RenderStatus.Rendered, name, []);
    }

    private static string Text(TemplateSegment segment, AudioTags tags) => segment switch
    {
        LiteralSegment literal => literal.Text,
        PlaceholderSegment placeholder => tags.ValueOf(placeholder.Field) ?? string.Empty,
        _ => throw new ArgumentOutOfRangeException(nameof(segment)),
    };
}
