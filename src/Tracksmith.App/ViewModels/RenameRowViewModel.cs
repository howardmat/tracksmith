using Tracksmith.App.Resources;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>One row of the preview and results list: a folder or file, its names and its status.</summary>
public sealed class RenameRowViewModel
{
    /// <summary>Creates a row for an item, with the outcome once the rename has run.</summary>
    /// <param name="item">The planned item.</param>
    /// <param name="outcome">How the item ended; null while only previewing.</param>
    /// <param name="indentFiles">Whether files sit under folder rows and so are indented.</param>
    public RenameRowViewModel(RenameItem item, RenameOutcome? outcome, bool indentFiles)
    {
        IsFolder = item.Kind == RenameItemKind.Folder;
        IsIndented = indentFiles && !IsFolder;
        CurrentName = item.CurrentName;
        ChangesName = !item.IsUnchanged;
        ProposedName = ChangesName ? item.ProposedName : Strings.KeepsCurrentName;
        (Status, Reason) = outcome is null ? (PlannedStatus(item), NoteReason(item)) : OutcomeStatus(item, outcome);
        StatusText = Status == RowStatus.None ? string.Empty : Strings.StatusLabel(Status);
        AccessibleName = string.Join(", ", new[] { CurrentName, ChangesName ? Strings.RowNewName(ProposedName) : ProposedName, StatusText, Reason }.Where(part => !string.IsNullOrEmpty(part)));
    }

    /// <summary>Gets the whole row as one sentence for a screen reader: names, status and reason. The icons are not read separately.</summary>
    public string AccessibleName { get; }

    /// <summary>Gets whether the row is a folder rather than a file.</summary>
    public bool IsFolder { get; }

    /// <summary>Gets whether the row is a file under a folder row.</summary>
    public bool IsIndented { get; }

    /// <summary>Gets the current name.</summary>
    public string CurrentName { get; }

    /// <summary>Gets whether the new name differs from the current one.</summary>
    public bool ChangesName { get; }

    /// <summary>Gets the new name, or a note that the name stays when it does not change.</summary>
    public string ProposedName { get; }

    /// <summary>Gets what the row says about its item.</summary>
    public RowStatus Status { get; }

    /// <summary>Gets the status as text; empty for <see cref="RowStatus.None"/>.</summary>
    public string StatusText { get; }

    /// <summary>Gets the reason behind the status, shown as a tooltip; null when there is none.</summary>
    public string? Reason { get; }

    /// <summary>Gets whether there is a reason to show.</summary>
    public bool HasReason => !string.IsNullOrEmpty(Reason);

    /// <summary>Gets whether the status is a note that deserves a warning icon.</summary>
    public bool IsWarning => Status is RowStatus.Numbered or RowStatus.Kept;

    /// <summary>Gets whether the status is a successful rename.</summary>
    public bool IsRenamed => Status == RowStatus.Renamed;

    /// <summary>Gets whether the status is a failure.</summary>
    public bool IsFailed => Status == RowStatus.Failed;

    /// <summary>Gets whether the status is unchanged.</summary>
    public bool IsUnchanged => Status == RowStatus.Unchanged;

    private static RowStatus PlannedStatus(RenameItem item) => item.Note switch
    {
        RenameNote.None => RowStatus.None,
        RenameNote.Numbered => RowStatus.Numbered,
        _ => RowStatus.Kept,
    };

    private static (RowStatus, string?) OutcomeStatus(RenameItem item, RenameOutcome outcome) => outcome.Status switch
    {
        RenameStatus.Renamed => (RowStatus.Renamed, null),
        RenameStatus.Failed => (RowStatus.Failed, outcome.Reason),
        _ => (RowStatus.Unchanged, NoteReason(item)),
    };

    private static string? NoteReason(RenameItem item) => item.Note switch
    {
        RenameNote.Numbered => Strings.ReasonNumbered(item.Kind == RenameItemKind.Folder),
        RenameNote.MissingTags => Strings.ReasonMissingTags(FieldNames(item)),
        RenameNote.NoTaggedFiles => Strings.ReasonNoTaggedFiles(FieldNames(item)),
        RenameNote.EmptyName => Strings.ReasonEmptyName,
        _ => null,
    };

    private static string FieldNames(RenameItem item) => string.Join(", ", item.MissingFields.Select(TagFieldNames.DisplayName));
}
