using Shouldly;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

public class TemplateEditorViewModelTests
{
    private static LiteralPartViewModel Literal(TemplateEditorViewModel editor, int partIndex) =>
        (LiteralPartViewModel)editor.Parts[partIndex];

    [Fact]
    public void New_editor_is_empty_with_one_empty_literal()
    {
        var editor = new TemplateEditorViewModel("File name");

        editor.IsEmpty.ShouldBeTrue();
        editor.Template.Segments.ShouldBeEmpty();
        editor.Parts.Count.ShouldBe(1);
        Literal(editor, 0).Text.ShouldBe(string.Empty);
    }

    [Fact]
    public void Offers_one_tag_option_per_tag_field()
    {
        var editor = new TemplateEditorViewModel("File name");

        editor.Tags.Select(t => t.Field).ShouldBe(Enum.GetValues<TagField>());
        editor.Tags.Select(t => t.DisplayName).ShouldBe(Enum.GetValues<TagField>().Select(f => f.DisplayName()));
    }

    [Fact]
    public void Choosing_a_tag_adds_a_placeholder_segment()
    {
        var editor = new TemplateEditorViewModel("File name");

        editor.Tags.First(t => t.Field == TagField.Title).Insert.Execute(null);

        editor.Template.Segments.ShouldBe([new PlaceholderSegment(TagField.Title)]);
        editor.IsEmpty.ShouldBeFalse();
    }

    [Fact]
    public void A_tag_is_inserted_at_the_remembered_caret_and_splits_the_text()
    {
        var editor = new TemplateEditorViewModel("File name");
        Literal(editor, 0).Text = "ab - cd";
        editor.RememberCaret(Literal(editor, 0), 2);

        editor.InsertTag(TagField.Artist);

        editor.Template.Segments.ShouldBe([new LiteralSegment("ab"), new PlaceholderSegment(TagField.Artist), new LiteralSegment(" - cd")]);
    }

    [Fact]
    public void Without_a_caret_a_tag_is_appended_at_the_end()
    {
        var editor = new TemplateEditorViewModel("File name");
        Literal(editor, 0).Text = "x ";

        editor.InsertTag(TagField.Title);

        editor.Template.Segments.ShouldBe([new LiteralSegment("x "), new PlaceholderSegment(TagField.Title)]);
    }

    [Fact]
    public void Inserting_a_tag_asks_for_focus_after_the_new_chip()
    {
        var editor = new TemplateEditorViewModel("File name");
        TemplateFocusRequest? request = null;
        editor.FocusRequested += (_, r) => request = r;

        editor.InsertTag(TagField.Title);

        request.ShouldNotBeNull();
        request.Part.ShouldBeSameAs(editor.Parts[^1]);
        request.Offset.ShouldBe(0);
    }

    [Fact]
    public void Typed_braces_stay_literal_text()
    {
        var editor = new TemplateEditorViewModel("File name");

        Literal(editor, 0).Text = "{title}";

        editor.Template.Segments.ShouldBe([new LiteralSegment("{title}")]);
        editor.Template.HasPlaceholders.ShouldBeFalse();
    }

    [Fact]
    public void Line_breaks_in_text_become_spaces()
    {
        var editor = new TemplateEditorViewModel("File name");

        Literal(editor, 0).Text = "a\r\nb\nc";

        Literal(editor, 0).Text.ShouldBe("a b c");
    }

    [Fact]
    public void Removing_a_chip_joins_the_text_around_it()
    {
        var editor = new TemplateEditorViewModel("File name");
        editor.SetTemplate(new NameTemplate([new LiteralSegment("a"), new PlaceholderSegment(TagField.Title), new LiteralSegment("b")]));

        editor.RemoveChipBefore(Literal(editor, 2));

        editor.Template.Segments.ShouldBe([new LiteralSegment("ab")]);
        editor.Parts.Count.ShouldBe(1);
    }

    [Fact]
    public void Removing_a_chip_puts_the_caret_at_the_join()
    {
        var editor = new TemplateEditorViewModel("File name");
        editor.SetTemplate(new NameTemplate([new LiteralSegment("ab"), new PlaceholderSegment(TagField.Title), new LiteralSegment("cd")]));
        TemplateFocusRequest? request = null;
        editor.FocusRequested += (_, r) => request = r;

        editor.RemoveChipBefore(Literal(editor, 2));

        request.ShouldNotBeNull();
        request.Part.ShouldBeSameAs(editor.Parts[0]);
        request.Offset.ShouldBe(2);
    }

    [Fact]
    public void Remove_chip_after_a_literal_removes_the_next_chip()
    {
        var editor = new TemplateEditorViewModel("File name");
        editor.SetTemplate(new NameTemplate([new LiteralSegment("a"), new PlaceholderSegment(TagField.Title), new LiteralSegment("b")]));

        editor.RemoveChipAfter(Literal(editor, 0));

        editor.Template.Segments.ShouldBe([new LiteralSegment("ab")]);
    }

    [Fact]
    public void Removing_a_chip_before_the_first_literal_does_nothing()
    {
        var editor = new TemplateEditorViewModel("File name");
        editor.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.Title)]));

        editor.RemoveChipBefore(Literal(editor, 0));

        editor.Template.Segments.ShouldBe([new PlaceholderSegment(TagField.Title)]);
    }

    [Fact]
    public void Removing_a_chip_by_its_close_button_works()
    {
        var editor = new TemplateEditorViewModel("File name");
        editor.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.Artist), new PlaceholderSegment(TagField.Title)]));

        editor.RemoveChip((ChipPartViewModel)editor.Parts[1]);

        editor.Template.Segments.ShouldBe([new PlaceholderSegment(TagField.Title)]);
    }

    [Fact]
    public void Set_template_round_trips_adjacent_chips_and_text()
    {
        var segments = new TemplateSegment[]
        {
            new PlaceholderSegment(TagField.TrackNumber),
            new PlaceholderSegment(TagField.Title),
            new LiteralSegment(" - "),
            new PlaceholderSegment(TagField.Artist),
        };
        var editor = new TemplateEditorViewModel("File name");

        editor.SetTemplate(new NameTemplate(segments));

        editor.Template.Segments.ShouldBe(segments);
    }

    [Fact]
    public void Editing_text_or_chips_raises_template_changed()
    {
        var editor = new TemplateEditorViewModel("File name");
        var raised = 0;
        editor.TemplateChanged += (_, _) => raised++;

        Literal(editor, 0).Text = "a";
        editor.InsertTag(TagField.Title);
        editor.RemoveChip((ChipPartViewModel)editor.Parts[1]);

        raised.ShouldBe(3);
    }

    [Fact]
    public void Set_template_does_not_raise_template_changed()
    {
        var editor = new TemplateEditorViewModel("File name");
        var raised = 0;
        editor.TemplateChanged += (_, _) => raised++;

        editor.SetTemplate(new NameTemplate([new LiteralSegment("a")]));

        raised.ShouldBe(0);
    }
}
