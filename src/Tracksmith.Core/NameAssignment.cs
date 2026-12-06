namespace Tracksmith.Core;

/// <summary>A wanted name for one item before duplicates are resolved.</summary>
/// <param name="Rendered">The rendered name without extension, or null when the item must keep its current name.</param>
internal sealed record NameProposal(
    RenameItemKind Kind,
    string Path,
    string CurrentName,
    string Extension,
    string? Rendered,
    RenameNote KeepNote,
    IReadOnlyList<TagField> MissingFields)
{
    public static NameProposal From(RenameItemKind kind, string path, string currentName, string extension, RenderResult result) =>
        result.Status switch
        {
            RenderStatus.Rendered => new NameProposal(kind, path, currentName, extension, result.Name, RenameNote.None, []),
            RenderStatus.EmptyName => new NameProposal(kind, path, currentName, extension, null, RenameNote.EmptyName, []),
            _ => new NameProposal(kind, path, currentName, extension, null, MissingNote(kind), result.MissingFields),
        };

    private static RenameNote MissingNote(RenameItemKind kind) =>
        kind == RenameItemKind.File ? RenameNote.MissingTags : RenameNote.NoTaggedFiles;

    /// <summary>Gets whether the item ends up with the name it already has.</summary>
    public bool StaysAsItIs => Rendered is null || string.Equals(Rendered + Extension, CurrentName, StringComparison.Ordinal);
}

/// <summary>Gives every item in one folder a name that is free of clashes, the same way for files and folders (D1 to D4).</summary>
internal static class NameAssignment
{
    public static IEnumerable<RenameItem> Resolve(IReadOnlyList<NameProposal> proposals, IEnumerable<string> takenNames)
    {
        var resolver = new UniqueNameResolver(takenNames);
        // Items that keep their name are not being renamed, so their names count as taken (D2); others free theirs (E2).
        foreach (var proposal in proposals.Where(p => p.StaysAsItIs))
        {
            resolver.Reserve(proposal.CurrentName);
        }

        return proposals.Select(proposal => proposal.StaysAsItIs ? Keep(proposal) : Assign(proposal, resolver)).ToList();
    }

    private static RenameItem Keep(NameProposal p) =>
        new(p.Kind, p.Path, p.CurrentName, p.CurrentName, p.KeepNote, p.MissingFields);

    private static RenameItem Assign(NameProposal p, UniqueNameResolver resolver)
    {
        var name = resolver.Take(p.Rendered!, p.Extension);
        var note = name.WasNumbered && name.Name != p.CurrentName ? RenameNote.Numbered : RenameNote.None;
        return new RenameItem(p.Kind, p.Path, p.CurrentName, name.Name, note, []);
    }
}
