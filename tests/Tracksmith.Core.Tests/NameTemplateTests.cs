using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class NameTemplateTests
{
    [Fact]
    public void Segments_keep_their_order()
    {
        TemplateSegment[] segments = [new PlaceholderSegment(TagField.Title), new LiteralSegment(" - "), new PlaceholderSegment(TagField.Artist)];

        new NameTemplate(segments).Segments.ShouldBe(segments);
    }

    [Fact]
    public void Segments_are_a_copy_so_the_template_is_immutable()
    {
        List<TemplateSegment> source = [new LiteralSegment("a")];
        var template = new NameTemplate(source);

        source.Add(new LiteralSegment("b"));

        template.Segments.Count.ShouldBe(1);
    }

    [Fact]
    public void Literal_only_template_has_no_placeholders()
    {
        var template = new NameTemplate([new LiteralSegment("file name")]);

        template.HasPlaceholders.ShouldBeFalse();
        template.Fields.ShouldBeEmpty();
    }

    [Fact]
    public void Fields_lists_each_tag_once_in_order_of_first_use()
    {
        var template = new NameTemplate(
        [
            new PlaceholderSegment(TagField.Title),
            new LiteralSegment(" "),
            new PlaceholderSegment(TagField.Artist),
            new PlaceholderSegment(TagField.Title),
        ]);

        template.HasPlaceholders.ShouldBeTrue();
        template.Fields.ShouldBe([TagField.Title, TagField.Artist]);
    }

    [Fact]
    public void Segments_with_equal_content_are_equal()
    {
        new PlaceholderSegment(TagField.Album).ShouldBe(new PlaceholderSegment(TagField.Album));
        new LiteralSegment("x").ShouldBe(new LiteralSegment("x"));
    }

    [Fact]
    public void The_display_text_writes_each_tag_in_braces_by_its_display_name()
    {
        var template = new NameTemplate([new PlaceholderSegment(TagField.TrackNumber), new LiteralSegment(" - "), new PlaceholderSegment(TagField.Title)]);

        template.ToDisplayString().ShouldBe("{track number} - {title}");
    }

    [Fact]
    public void The_display_text_of_an_empty_template_is_empty()
    {
        new NameTemplate([]).ToDisplayString().ShouldBeEmpty();
    }
}
