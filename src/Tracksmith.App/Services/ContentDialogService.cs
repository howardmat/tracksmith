using Avalonia.Controls;
using FluentAvalonia.UI.Controls;

namespace Tracksmith.App.Services;

/// <summary>Shows confirmations as FluentAvalonia content dialogs over the main window.</summary>
/// <param name="owner">Gets the window the dialog belongs to; looked up on use because the window is created after the container.</param>
public sealed class ContentDialogService(Func<Window?> owner) : IDialogService
{
    /// <inheritdoc />
    public async Task<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken)
    {
        if (owner() is not { } window)
        {
            return false;
        }

        var dialog = new FAContentDialog
        {
            Title = request.Title,
            Content = new StackPanel
            {
                Spacing = 8,
                Children =
                {
                    new TextBlock { Text = request.Message, TextWrapping = Avalonia.Media.TextWrapping.Wrap },
                    new TextBlock { Text = request.Detail, TextWrapping = Avalonia.Media.TextWrapping.Wrap, Opacity = 0.7 },
                },
            },
            PrimaryButtonText = request.ConfirmText,
            CloseButtonText = request.CancelText,
            // Cancel is the default so Enter never starts an irreversible rename.
            DefaultButton = FAContentDialogButton.Close,
        };

        await using var registration = cancellationToken.Register(() => Avalonia.Threading.Dispatcher.UIThread.Post(dialog.Hide));
        return await dialog.ShowAsync(window) == FAContentDialogResult.Primary;
    }
}
