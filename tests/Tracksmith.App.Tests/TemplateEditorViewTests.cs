using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Shouldly;
using Tracksmith.App.Controls;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;

namespace Tracksmith.App.Tests;

public class TemplateEditorViewTests
{
    private static (Window Window, TemplateEditorViewModel Editor, TemplateEditorView View) Open()
    {
        var editor = new TemplateEditorViewModel("File name");
        var view = new TemplateEditorView { DataContext = editor };
        var window = new Window { Content = view, Width = 600, Height = 200 };
        window.Show();
        return (window, editor, view);
    }

    // Controls for new parts appear on the next layout pass.
    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static List<TextBox> TextBoxes(Visual root) => [.. root.GetVisualDescendants().OfType<TextBox>()];

    private static List<Border> Chips(Visual root) => [.. root.GetVisualDescendants().OfType<Border>().Where(b => b.Classes.Contains("chip"))];

    [AvaloniaFact]
    public void Insert_tag_menu_has_one_item_per_tag_field()
    {
        var (_, _, view) = Open();

        var button = view.GetVisualDescendants().OfType<Button>().Single(b => b.Flyout is MenuFlyout);

        var flyout = button.Flyout.ShouldBeOfType<MenuFlyout>();
        flyout.Items.Count.ShouldBe(Enum.GetValues<TagField>().Length);
    }

    [AvaloniaFact]
    public void Inserted_tag_is_shown_as_a_chip_between_two_text_boxes()
    {
        var (window, editor, view) = Open();

        editor.InsertTag(TagField.Title);
        Layout(window);

        Chips(view).Count.ShouldBe(1);
        TextBoxes(view).Count.ShouldBe(2);
    }

    [AvaloniaFact]
    public void Backspace_at_the_start_of_text_removes_the_chip_before_it()
    {
        var (window, editor, view) = Open();
        editor.InsertTag(TagField.Title);
        Layout(window);
        var after = TextBoxes(view)[1];
        after.Focus();
        after.CaretIndex = 0;

        window.KeyPress(Key.Back, RawInputModifiers.None, PhysicalKey.Backspace, null);

        editor.Template.HasPlaceholders.ShouldBeFalse();
        Chips(view).ShouldBeEmpty();
    }

    [AvaloniaFact]
    public void Backspace_inside_text_only_deletes_a_character()
    {
        var (window, editor, view) = Open();
        editor.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.Title), new LiteralSegment("ab")]));
        Layout(window);
        var after = TextBoxes(view)[1];
        after.Focus();
        after.CaretIndex = 2;

        window.KeyPress(Key.Back, RawInputModifiers.None, PhysicalKey.Backspace, null);

        editor.Template.Segments.ShouldBe([new PlaceholderSegment(TagField.Title), new LiteralSegment("a")]);
    }

    [AvaloniaFact]
    public void Typing_braces_keeps_them_as_literal_text()
    {
        var (window, editor, view) = Open();
        var box = TextBoxes(view)[0];
        box.Focus();

        window.KeyTextInput("{title}");

        editor.Template.Segments.ShouldBe([new LiteralSegment("{title}")]);
    }

    [AvaloniaFact]
    public void Choosing_a_menu_item_inserts_the_chip_where_the_caret_was()
    {
        var (window, editor, view) = Open();
        editor.SetTemplate(new NameTemplate([new LiteralSegment("ab")]));
        Layout(window);
        var box = TextBoxes(view)[0];
        box.Focus();
        box.CaretIndex = 1;
        view.GetVisualDescendants().OfType<Button>().Single(b => b.Flyout is MenuFlyout).Focus();

        editor.Tags.First(t => t.Field == TagField.Year).Insert.Execute(null);

        editor.Template.Segments.ShouldBe([new LiteralSegment("a"), new PlaceholderSegment(TagField.Year), new LiteralSegment("b")]);
    }
}
