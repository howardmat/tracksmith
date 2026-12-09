namespace Tracksmith.Core;

/// <summary>An immutable pattern: a sequence of literal and placeholder segments.</summary>
public sealed class NameTemplate
{
    /// <summary>Initializes a template from its segments.</summary>
    public NameTemplate(IEnumerable<TemplateSegment> segments)
    {
        Segments = [.. segments];
        Fields = [.. Segments.OfType<PlaceholderSegment>().Select(p => p.Field).Distinct()];
    }

    /// <summary>Gets the segments in order.</summary>
    public IReadOnlyList<TemplateSegment> Segments { get; }

    /// <summary>Gets whether any segment is a placeholder.</summary>
    public bool HasPlaceholders => Fields.Count > 0;

    /// <summary>Gets each tag used by the template once, in order of first use.</summary>
    public IReadOnlyList<TagField> Fields { get; }

    /// <summary>Gets the pattern as one line of readable text, each tag in braces by its display name, for example <c>{track number} - {title}</c>.</summary>
    public string ToDisplayString() => string.Concat(Segments.Select(segment => segment switch
    {
        PlaceholderSegment placeholder => $"{{{placeholder.Field.DisplayName()}}}",
        LiteralSegment literal => literal.Text,
        _ => string.Empty,
    }));
}
