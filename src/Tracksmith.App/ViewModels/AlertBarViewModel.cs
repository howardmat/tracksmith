using CommunityToolkit.Mvvm.ComponentModel;
using Tracksmith.App.Resources;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>One closable alert bar above the list. Closing it hides that bar only (A1).</summary>
public sealed partial class AlertBarViewModel(RenameAlert alert) : ObservableObject
{
    /// <summary>Gets the kind of problem the bar reports.</summary>
    public RenameAlertKind Kind { get; } = alert.Kind;

    /// <summary>Gets the bar's short title.</summary>
    public string Title { get; } = Strings.AlertTitle(alert.Kind);

    /// <summary>Gets the sentence with the count.</summary>
    public string Message { get; } = Strings.AlertMessage(alert.Kind, alert.Count);

    /// <summary>Gets or sets whether the bar is showing.</summary>
    [ObservableProperty]
    private bool _isOpen = true;
}
