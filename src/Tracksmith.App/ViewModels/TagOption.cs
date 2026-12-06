using System.Windows.Input;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>One entry of the Insert tag menu.</summary>
/// <param name="Field">The tag it inserts.</param>
/// <param name="DisplayName">The menu text.</param>
/// <param name="Insert">Inserts the tag into the editor that offers this option.</param>
public sealed record TagOption(TagField Field, string DisplayName, ICommand Insert);

/// <summary>Asks the view to put the caret in <paramref name="Part"/> at <paramref name="Offset"/>.</summary>
public sealed record TemplateFocusRequest(LiteralPartViewModel Part, int Offset);
