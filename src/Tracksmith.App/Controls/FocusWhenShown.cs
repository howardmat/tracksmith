using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;

namespace Tracksmith.App.Controls;

/// <summary>Attached behaviour: a text box takes focus and selects its text each time it becomes visible. View only.</summary>
public static class FocusWhenShown
{
    /// <summary>Whether the text box focuses itself when shown.</summary>
    public static readonly AttachedProperty<bool> IsEnabledProperty =
        AvaloniaProperty.RegisterAttached<TextBox, bool>("IsEnabled", typeof(FocusWhenShown));

    static FocusWhenShown() => IsEnabledProperty.Changed.AddClassHandler<TextBox>(OnEnabledChanged);

    /// <summary>Gets whether the text box focuses itself when shown.</summary>
    public static bool GetIsEnabled(TextBox box) => box.GetValue(IsEnabledProperty);

    /// <summary>Sets whether the text box focuses itself when shown.</summary>
    public static void SetIsEnabled(TextBox box, bool value) => box.SetValue(IsEnabledProperty, value);

    private static void OnEnabledChanged(TextBox box, AvaloniaPropertyChangedEventArgs args)
    {
        box.PropertyChanged -= OnBoxPropertyChanged;
        if (args.GetNewValue<bool>())
        {
            box.PropertyChanged += OnBoxPropertyChanged;
        }
    }

    private static void OnBoxPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs args)
    {
        if (sender is TextBox box && args.Property == Visual.IsVisibleProperty && box.IsVisible)
        {
            // Wait for layout: a box that has just appeared cannot take focus yet.
            Dispatcher.UIThread.Post(() =>
            {
                box.Focus();
                box.SelectAll();
            }, DispatcherPriority.Input);
        }
    }
}
