namespace Tracksmith.App.Services;

/// <summary>Lets the user choose a folder. An abstraction so view models never touch the UI toolkit.</summary>
public interface IFolderPicker
{
    /// <summary>Shows the system folder picker.</summary>
    /// <returns>The chosen folder's path, or null when the user cancelled or the folder has no local path.</returns>
    Task<string?> PickFolderAsync(CancellationToken cancellationToken);
}
