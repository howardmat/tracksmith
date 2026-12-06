using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tracksmith.App.Resources;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>One part of a pattern as the editor shows it: a text box or a tag chip.</summary>
public abstract class TemplatePartViewModel : ObservableObject;

/// <summary>Editable text between chips. Line breaks cannot be part of a file name, so they become spaces.</summary>
public sealed class LiteralPartViewModel(string accessibleName) : TemplatePartViewModel
{
    private string _text = string.Empty;

    /// <summary>Gets the name a screen reader announces for this text box.</summary>
    public string AccessibleName { get; } = accessibleName;

    /// <summary>Gets or sets the text, used exactly as typed (N1): braces are ordinary characters.</summary>
    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, Normalize(value));
    }

    private static string Normalize(string? text) =>
        (text ?? string.Empty).ReplaceLineEndings(" ");
}

/// <summary>An atomic tag chip: removed as a whole, never edited as text.</summary>
public sealed class ChipPartViewModel : TemplatePartViewModel
{
    /// <summary>Initializes a chip.</summary>
    /// <param name="field">The tag the chip stands for.</param>
    /// <param name="remove">Called with this chip when its remove button is used.</param>
    public ChipPartViewModel(TagField field, Action<ChipPartViewModel> remove)
    {
        Field = field;
        DisplayName = field.DisplayName();
        RemoveText = Strings.RemoveChip(DisplayName);
        Remove = new RelayCommand(() => remove(this));
    }

    /// <summary>Gets the tag the chip stands for.</summary>
    public TagField Field { get; }

    /// <summary>Gets the chip's user-facing label.</summary>
    public string DisplayName { get; }

    /// <summary>Gets the accessible name of the remove button.</summary>
    public string RemoveText { get; }

    /// <summary>Gets the command behind the chip's remove button.</summary>
    public ICommand Remove { get; }
}
