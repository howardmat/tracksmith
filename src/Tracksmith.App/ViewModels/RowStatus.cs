namespace Tracksmith.App.ViewModels;

/// <summary>What a list row says about its item: a note from the plan before the rename, an outcome after it.</summary>
public enum RowStatus
{
    /// <summary>Nothing to say.</summary>
    None,

    /// <summary>A number was added to keep the name unique.</summary>
    Numbered,

    /// <summary>The item keeps its current name, for a reason shown as a tooltip.</summary>
    Kept,

    /// <summary>The item was renamed.</summary>
    Renamed,

    /// <summary>The item could not be renamed; the reason is shown as a tooltip.</summary>
    Failed,

    /// <summary>The item already had its proposed name.</summary>
    Unchanged,
}
