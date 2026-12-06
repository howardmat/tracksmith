namespace Tracksmith.Core;

/// <summary>How rendering a template for one file ended.</summary>
public enum RenderStatus
{
    /// <summary>A usable name was produced.</summary>
    Rendered,

    /// <summary>The file lacks tags the template uses.</summary>
    MissingTags,

    /// <summary>Every tag was present but the name came out empty.</summary>
    EmptyName,
}

/// <summary>The outcome of rendering a template against one file's tags.</summary>
public sealed record RenderResult(RenderStatus Status, string? Name, IReadOnlyList<TagField> MissingFields);
