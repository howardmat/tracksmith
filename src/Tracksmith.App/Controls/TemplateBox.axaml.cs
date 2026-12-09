using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Tracksmith.App.ViewModels;

namespace Tracksmith.App.Controls;

/// <summary>
/// A pattern box: text you type, and tag chips that act as single characters.
/// It is a wrap panel of text boxes and chips (see docs/decisions/0002-templatebox-approach.md).
/// All behaviour lives in <see cref="TemplateEditorViewModel"/>; this class only moves focus and forwards keys.
/// </summary>
public partial class TemplateBox : UserControl
{
    /// <summary>Identifies <see cref="InnerRightContent"/>.</summary>
    public static readonly StyledProperty<object?> InnerRightContentProperty =
        AvaloniaProperty.Register<TemplateBox, object?>(nameof(InnerRightContent));

    private TemplateEditorViewModel? _editor;

    /// <summary>Initializes the control.</summary>
    public TemplateBox()
    {
        InitializeComponent();
        // Tunnelling, because a TextBox handles Backspace and the arrow keys itself before they bubble.
        AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        AddHandler(LostFocusEvent, OnLostFocus, RoutingStrategies.Bubble);
        Frame.PointerPressed += OnFramePressed;
    }

    /// <summary>Gets or sets what sits inside the frame at its right edge, for example an icon button.</summary>
    public object? InnerRightContent
    {
        get => GetValue(InnerRightContentProperty);
        set => SetValue(InnerRightContentProperty, value);
    }

    /// <inheritdoc />
    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (_editor is not null)
        {
            _editor.FocusRequested -= OnFocusRequested;
        }

        _editor = DataContext as TemplateEditorViewModel;
        if (_editor is not null)
        {
            _editor.FocusRequested += OnFocusRequested;
        }
    }

    private void OnFocusRequested(object? sender, TemplateFocusRequest request) =>
        FocusPart(request.Part, request.Offset);

    private void OnLostFocus(object? sender, RoutedEventArgs e)
    {
        // A menu opened from outside this control takes focus away, so the caret is remembered as it leaves.
        if (e.Source is TextBox { DataContext: LiteralPartViewModel part } box)
        {
            _editor?.RememberCaret(part, box.CaretIndex);
        }
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (_editor is null || e.KeyModifiers != KeyModifiers.None
            || e.Source is not TextBox { DataContext: LiteralPartViewModel part } box)
        {
            return;
        }

        var atStart = box.SelectionStart == box.SelectionEnd && box.CaretIndex == 0;
        var atEnd = box.SelectionStart == box.SelectionEnd && box.CaretIndex == (box.Text?.Length ?? 0);
        var parts = _editor.Parts;
        var index = parts.IndexOf(part);
        e.Handled = e.Key switch
        {
            Key.Back when atStart && index > 0 => Do(() => _editor.RemoveChipBefore(part)),
            Key.Delete when atEnd && index < parts.Count - 1 => Do(() => _editor.RemoveChipAfter(part)),
            Key.Left when atStart && index > 0 => Do(() => FocusNeighbour(index - 2, atEnd: true)),
            Key.Right when atEnd && index < parts.Count - 1 => Do(() => FocusNeighbour(index + 2, atEnd: false)),
            _ => false,
        };
    }

    private static bool Do(Action action)
    {
        action();
        return true;
    }

    private void FocusNeighbour(int index, bool atEnd)
    {
        var neighbour = (LiteralPartViewModel)_editor!.Parts[index];
        FocusPart(neighbour, atEnd ? neighbour.Text.Length : 0);
    }

    private void OnFramePressed(object? sender, PointerPressedEventArgs e)
    {
        // Clicking the empty space after the last chip should put the caret at the end, like any text box.
        if (_editor is not null && e.Source is Visual source && source.FindAncestorOfType<TextBox>(includeSelf: true) is null
            && source.FindAncestorOfType<Button>(includeSelf: true) is null)
        {
            var last = (LiteralPartViewModel)_editor.Parts[^1];
            FocusPart(last, last.Text.Length);
            e.Handled = true;
        }
    }

    private void FocusPart(LiteralPartViewModel part, int offset) =>
        // The chip or text box may have just been added, so wait for the container to exist.
        Dispatcher.UIThread.Post(() =>
        {
            var box = PartsHost.GetVisualDescendants().OfType<TextBox>().FirstOrDefault(t => ReferenceEquals(t.DataContext, part));
            if (box is not null)
            {
                box.Focus();
                box.CaretIndex = offset;
            }
        }, DispatcherPriority.Loaded);
}
