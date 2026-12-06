namespace Tracksmith.Core;

/// <summary>One part of a <see cref="NameTemplate"/>: literal text or a tag placeholder.</summary>
public abstract record TemplateSegment
{
    // Closes the hierarchy: only the two segment kinds below exist.
    private protected TemplateSegment()
    {
    }
}

/// <summary>Text used exactly as typed. Braces in it are ordinary characters.</summary>
public sealed record LiteralSegment(string Text) : TemplateSegment;

/// <summary>A tag whose value is inserted when the template is rendered.</summary>
public sealed record PlaceholderSegment(TagField Field) : TemplateSegment;
