using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tracksmith.App.Resources;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>
/// Edits one name pattern. Used twice: for the file name and for the folder name.
/// </summary>
/// <remarks>
/// <see cref="Parts"/> always alternates text, chip, text, ... and starts and ends with text (possibly empty),
/// so every caret position lies in some text box and removing a chip just joins its two neighbours.
/// </remarks>
public sealed class TemplateEditorViewModel : ObservableObject
{
    private LiteralPartViewModel? _caretPart;
    private int _caretOffset;
    private int _quiet;

    /// <summary>Initializes an editor with an empty pattern.</summary>
    /// <param name="label">The caption shown above the box, for example "File name".</param>
    public TemplateEditorViewModel(string label)
    {
        Label = label;
        Tags = [.. Enum.GetValues<TagField>().Select(field => new TagOption(field, field.DisplayName(), new RelayCommand(() => InsertTag(field))))];
        Parts.Add(NewLiteral(string.Empty));
    }

    /// <summary>Gets the caption shown above the box.</summary>
    public string Label { get; }

    /// <summary>Gets the parts in order: text, chip, text, ..., text.</summary>
    public ObservableCollection<TemplatePartViewModel> Parts { get; } = [];

    /// <summary>Gets one menu entry per tag.</summary>
    public IReadOnlyList<TagOption> Tags { get; }

    /// <summary>Gets the pattern as the Core type; empty text is left out.</summary>
    public NameTemplate Template => new(Parts.SelectMany(Segments));

    /// <summary>Gets whether the pattern has no text and no tags.</summary>
    public bool IsEmpty => Parts.All(part => part is LiteralPartViewModel { Text.Length: 0 });

    /// <summary>Raised when the user changes the pattern; not raised by <see cref="SetTemplate"/>.</summary>
    public event EventHandler? TemplateChanged;

    /// <summary>Raised when the view should move the caret, for example after a tag is inserted.</summary>
    public event EventHandler<TemplateFocusRequest>? FocusRequested;

    /// <summary>Replaces the pattern, for example with one loaded from settings.</summary>
    public void SetTemplate(NameTemplate template)
    {
        _quiet++;
        try
        {
            Parts.Clear();
            var text = string.Empty;
            foreach (var segment in template.Segments)
            {
                if (segment is LiteralSegment literal)
                {
                    text += literal.Text;
                    continue;
                }

                Parts.Add(NewLiteral(text));
                Parts.Add(new ChipPartViewModel(((PlaceholderSegment)segment).Field, RemoveChip));
                text = string.Empty;
            }

            Parts.Add(NewLiteral(text));
        }
        finally
        {
            _quiet--;
        }

        _caretPart = null;
        OnPropertyChanged(nameof(IsEmpty));
    }

    /// <summary>Remembers where the caret was, so a tag chosen from the menu lands there.</summary>
    public void RememberCaret(LiteralPartViewModel part, int offset)
    {
        _caretPart = part;
        _caretOffset = offset;
    }

    /// <summary>Inserts a chip at the remembered caret, or at the end when there is none.</summary>
    public void InsertTag(TagField field)
    {
        var (literal, offset) = InsertionPoint();
        var index = Parts.IndexOf(literal);
        var after = NewLiteral(literal.Text[offset..]);

        _quiet++;
        try
        {
            literal.Text = literal.Text[..offset];
            Parts.Insert(index + 1, new ChipPartViewModel(field, RemoveChip));
            Parts.Insert(index + 2, after);
        }
        finally
        {
            _quiet--;
        }

        Changed(after, 0);
    }

    /// <summary>Removes the chip just before <paramref name="literal"/>; used by Backspace at the start of its text.</summary>
    public void RemoveChipBefore(LiteralPartViewModel literal)
    {
        var index = Parts.IndexOf(literal);
        if (index > 0)
        {
            RemoveChipAt(index - 1);
        }
    }

    /// <summary>Removes the chip just after <paramref name="literal"/>; used by Delete at the end of its text.</summary>
    public void RemoveChipAfter(LiteralPartViewModel literal)
    {
        var index = Parts.IndexOf(literal);
        if (index >= 0 && index + 1 < Parts.Count)
        {
            RemoveChipAt(index + 1);
        }
    }

    /// <summary>Removes a chip, for example from its close button.</summary>
    public void RemoveChip(ChipPartViewModel chip)
    {
        var index = Parts.IndexOf(chip);
        if (index >= 0)
        {
            RemoveChipAt(index);
        }
    }

    private void RemoveChipAt(int chipIndex)
    {
        var left = (LiteralPartViewModel)Parts[chipIndex - 1];
        var right = (LiteralPartViewModel)Parts[chipIndex + 1];
        var offset = left.Text.Length;

        _quiet++;
        try
        {
            left.Text += right.Text;
            Parts.RemoveAt(chipIndex + 1);
            Parts.RemoveAt(chipIndex);
        }
        finally
        {
            _quiet--;
        }

        Changed(left, offset);
    }

    private (LiteralPartViewModel Literal, int Offset) InsertionPoint()
    {
        if (_caretPart is not null && Parts.Contains(_caretPart))
        {
            return (_caretPart, Math.Min(_caretOffset, _caretPart.Text.Length));
        }

        var last = (LiteralPartViewModel)Parts[^1];
        return (last, last.Text.Length);
    }

    private LiteralPartViewModel NewLiteral(string text)
    {
        var literal = new LiteralPartViewModel(Strings.TemplateTextPart(Label)) { Text = text };
        literal.PropertyChanged += (_, _) => RaiseTemplateChanged();
        return literal;
    }

    private void Changed(LiteralPartViewModel caretPart, int caretOffset)
    {
        RememberCaret(caretPart, caretOffset);
        RaiseTemplateChanged();
        FocusRequested?.Invoke(this, new TemplateFocusRequest(caretPart, caretOffset));
    }

    private void RaiseTemplateChanged()
    {
        if (_quiet > 0)
        {
            return;
        }

        OnPropertyChanged(nameof(IsEmpty));
        TemplateChanged?.Invoke(this, EventArgs.Empty);
    }

    private static IEnumerable<TemplateSegment> Segments(TemplatePartViewModel part) => part switch
    {
        LiteralPartViewModel { Text.Length: > 0 } literal => [new LiteralSegment(literal.Text)],
        ChipPartViewModel chip => [new PlaceholderSegment(chip.Field)],
        _ => [],
    };
}
