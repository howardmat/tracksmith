namespace Tracksmith.App.Services;

/// <summary>The text of a yes-or-no question put to the user.</summary>
/// <param name="Title">The dialog title.</param>
/// <param name="Message">The main sentence.</param>
/// <param name="Detail">A second, quieter line.</param>
/// <param name="ConfirmText">The label of the button that says yes.</param>
/// <param name="CancelText">The label of the button that says no.</param>
public sealed record ConfirmationRequest(string Title, string Message, string Detail, string ConfirmText, string CancelText);

/// <summary>Asks the user questions. An abstraction so view models never touch the UI toolkit.</summary>
public interface IDialogService
{
    /// <summary>Shows a modal confirmation.</summary>
    /// <returns>True when the user confirmed; false when they cancelled or closed the dialog.</returns>
    Task<bool> ConfirmAsync(ConfirmationRequest request, CancellationToken cancellationToken);
}
