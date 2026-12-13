using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tracksmith.App.Resources;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>One row of the preview and results list: a folder or file, its names and its status.</summary>
public sealed partial class RenameRowViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AcceptEditCommand))]
    private string _editText = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AcceptEditCommand))]
    private bool _isEditing;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(BeginEditCommand))]
    private bool _isEditable;

    /// <summary>Creates a row for an item, with the outcome once the rename has run.</summary>
    /// <param name="item">The planned item.</param>
    /// <param name="outcome">How the item ended; null while only previewing.</param>
    /// <param name="indentFiles">Whether files sit under folder rows and so are indented.</param>
    /// <param name="isEditable">Whether the user may edit the new name.</param>
    public RenameRowViewModel(RenameItem item, RenameOutcome? outcome, bool indentFiles, bool isEditable = false)
    {
        Path = item.Path;
        IsEditable = isEditable;
        IsFolder = item.Kind == RenameItemKind.Folder;
        // The extension stays fixed; only the part before it is edited.
        EditExtension = IsFolder ? string.Empty : System.IO.Path.GetExtension(item.ProposedName);
        _startText = IsFolder ? item.ProposedName : System.IO.Path.GetFileNameWithoutExtension(item.ProposedName);
        IsIndented = indentFiles && !IsFolder;
        CurrentName = item.CurrentName;
        ChangesName = !item.IsUnchanged;
        ProposedName = ChangesName ? item.ProposedName : Strings.KeepsCurrentName;
        (Status, Reason) = outcome is null ? (PlannedStatus(item), NoteReason(item)) : OutcomeStatus(item, outcome);
        StatusText = Status == RowStatus.None ? string.Empty : Strings.StatusLabel(Status);
        AccessibleName = string.Join(", ", new[] { CurrentName, ChangesName ? Strings.RowNewName(ProposedName) : ProposedName, StatusText, Reason }.Where(part => !string.IsNullOrEmpty(part)));
    }

    private readonly string _startText;

    /// <summary>Raised when the user begins editing this row, so the list can close any other editor.</summary>
    public event EventHandler? EditStarted;

    /// <summary>Raised with the typed text when the user accepts an edit.</summary>
    public event EventHandler<string>? EditAccepted;

    /// <summary>Gets the full path of the item the row stands for.</summary>
    public string Path { get; }

    /// <summary>Gets the extension shown after the edit box; empty for folders.</summary>
    public string EditExtension { get; }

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

    [RelayCommand(CanExecute = nameof(IsEditable))]
    private void BeginEdit()
    {
        EditText = _startText;
        IsEditing = true;
        EditStarted?.Invoke(this, EventArgs.Empty);
    }

    // The sanitizer decides what is usable, so the rule stays in Core.
    private bool CanAcceptEdit() => IsEditing && NameSanitizer.Sanitize(EditText).Length > 0;

    [RelayCommand(CanExecute = nameof(CanAcceptEdit))]
    private void AcceptEdit()
    {
        IsEditing = false;
        EditAccepted?.Invoke(this, EditText);
    }

    /// <summary>Closes the editor and drops what was typed.</summary>
    [RelayCommand]
    public void CancelEdit() => IsEditing = false;

    partial void OnIsEditableChanged(bool value)
    {
        if (!value)
        {
            IsEditing = false;
        }
    }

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
