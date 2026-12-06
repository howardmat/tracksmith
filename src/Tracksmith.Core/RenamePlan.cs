namespace Tracksmith.Core;

/// <summary>Whether a <see cref="RenameItem"/> is a file or a folder.</summary>
public enum RenameItemKind
{
    /// <summary>An audio file.</summary>
    File,

    /// <summary>A folder holding audio files.</summary>
    Folder,
}

/// <summary>Why an item's proposed name is not simply the rendered pattern.</summary>
public enum RenameNote
{
    /// <summary>The proposed name is the rendered pattern.</summary>
    None,

    /// <summary>A number was added because the name was already taken (D3).</summary>
    Numbered,

    /// <summary>The item lacks tags the pattern uses and keeps its current name (T2).</summary>
    MissingTags,

    /// <summary>The pattern came out empty and the item keeps its current name (N6).</summary>
    EmptyName,

    /// <summary>No file in the folder has the tags the folder pattern uses, so it keeps its name (F2).</summary>
    NoTaggedFiles,
}

/// <summary>One proposed rename of a file or a folder.</summary>
/// <param name="Kind">Whether this is a file or a folder.</param>
/// <param name="Path">The current full path.</param>
/// <param name="CurrentName">The current name, including the extension for files.</param>
/// <param name="ProposedName">The new name, including the extension for files; equal to <see cref="CurrentName"/> when the item stays as it is.</param>
/// <param name="Note">Why the proposal differs from the plain pattern, if it does.</param>
/// <param name="MissingFields">The tags the item lacks; empty unless <see cref="Note"/> is <see cref="RenameNote.MissingTags"/> or <see cref="RenameNote.NoTaggedFiles"/>.</param>
public sealed record RenameItem(
    RenameItemKind Kind,
    string Path,
    string CurrentName,
    string ProposedName,
    RenameNote Note,
    IReadOnlyList<TagField> MissingFields)
{
    /// <summary>Gets whether the proposed name equals the current one, so nothing is renamed (E5). Case-only changes count as changes.</summary>
    public bool IsUnchanged => string.Equals(CurrentName, ProposedName, StringComparison.Ordinal);

    /// <summary>Gets the folder that holds this item.</summary>
    public string ParentPath => System.IO.Path.GetDirectoryName(Path) ?? string.Empty;
}

/// <summary>The kinds of problem a plan reports.</summary>
public enum RenameAlertKind
{
    /// <summary>File names were numbered to keep them apart (D4).</summary>
    DuplicateFileNames,

    /// <summary>Files lack tags the file pattern uses (T2).</summary>
    MissingTags,

    /// <summary>Folder names were numbered to keep them apart (D4).</summary>
    DuplicateFolderNames,

    /// <summary>Folders have no file with the tags the folder pattern uses (F2).</summary>
    FoldersWithoutTags,

    /// <summary>A pattern produced an empty name for some items (N6).</summary>
    EmptyNames,
}

/// <summary>One kind of problem and how many items it affects.</summary>
public sealed record RenameAlert(RenameAlertKind Kind, int Count);

/// <summary>
/// Every proposed rename for a scan, plus the alerts about it. Items list each folder before its files,
/// in scan order; the executor decides the order of the actual renames (E1).
/// </summary>
/// <param name="Items">All items, including those that stay unchanged.</param>
/// <param name="Alerts">One entry per kind of problem that applies, never with a zero count.</param>
public sealed record RenamePlan(IReadOnlyList<RenameItem> Items, IReadOnlyList<RenameAlert> Alerts)
{
    /// <summary>Gets the items whose name will actually change.</summary>
    public IEnumerable<RenameItem> Changes => Items.Where(item => !item.IsUnchanged);
}
