using Avalonia.Platform.Storage;
using Tracksmith.App.Resources;

namespace Tracksmith.App.Services;

/// <summary>Shows Avalonia's system folder picker. The storage provider is looked up per call because it belongs to the window.</summary>
public sealed class StorageFolderPicker(Func<IStorageProvider?> storageProvider) : IFolderPicker
{
    /// <inheritdoc />
    public async Task<string?> PickFolderAsync(CancellationToken cancellationToken)
    {
        if (storageProvider() is not { } provider)
        {
            return null;
        }

        var folders = await provider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            AllowMultiple = false,
            Title = Strings.WorkingFolder,
        });
        return folders.Count == 0 ? null : folders[0].TryGetLocalPath();
    }
}
