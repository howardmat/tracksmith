using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class TemplateRendererTests
{
    private static readonly AudioTags Harbour = new()
    {
        Artist = "Halden Moor",
        AlbumArtist = "Halden Moor",
        Album = "Low Tide Atlas",
        Title = "Harbour Lights",
        TrackNumber = 1,
        Year = 2019,
        DiscNumber = 1,
    };

    private static LiteralSegment Text(string text) => new(text);

    private static PlaceholderSegment Tag(TagField field) => new(field);

    private static NameTemplate Template(params TemplateSegment[] segments) => new(segments);

    [Fact]
    public void N1_literal_only_template_renders_the_same_for_any_tags()
    {
        var template = Template(Text("file name"));

        TemplateRenderer.Render(template, Harbour).Name.ShouldBe("file name");
        TemplateRenderer.Render(template, new AudioTags()).Name.ShouldBe("file name");
    }

    [Fact]
    public void N1_literal_text_and_placeholders_are_combined_in_order()
    {
        var result = TemplateRenderer.Render(Template(Text("some text "), Tag(TagField.Title)), Harbour);

        result.Status.ShouldBe(RenderStatus.Rendered);
        result.Name.ShouldBe("some text Harbour Lights");
        result.MissingFields.ShouldBeEmpty();
    }

    [Fact]
    public void N1_typed_braces_stay_literal_text() =>
        TemplateRenderer.Render(Template(Text("{title}")), Harbour).Name.ShouldBe("{title}");

    [Fact]
    public void N3_track_number_and_title_render_as_in_the_plan() =>
        TemplateRenderer.Render(Template(Tag(TagField.TrackNumber), Text(" "), Tag(TagField.Title)), Harbour)
            .Name.ShouldBe("01 Harbour Lights");

    [Fact]
    public void N4_album_artist_falls_back_to_artist_when_rendering()
    {
        var tags = new AudioTags { Artist = "Halden Moor" };

        TemplateRenderer.Render(Template(Tag(TagField.AlbumArtist)), tags).Name.ShouldBe("Halden Moor");
    }

    [Fact]
    public void Q10_disc_number_renders()
    {
        var result = TemplateRenderer.Render(Template(Text("CD"), Tag(TagField.DiscNumber)), Harbour);

        result.Name.ShouldBe("CD1");
    }

    [Fact]
    public void T1_T2_a_missing_title_is_reported_never_rendered_blank()
    {
        var tags = Harbour with { Title = null };

        var result = TemplateRenderer.Render(Template(Tag(TagField.TrackNumber), Text(" "), Tag(TagField.Title)), tags);

        result.Status.ShouldBe(RenderStatus.MissingTags);
        result.Name.ShouldBeNull();
        result.MissingFields.ShouldBe([TagField.Title]);
    }

    [Fact]
    public void T2_every_missing_field_is_listed_once_in_template_order()
    {
        var template = Template(Tag(TagField.Year), Tag(TagField.Artist), Tag(TagField.Year), Tag(TagField.Title));

        var result = TemplateRenderer.Render(template, new AudioTags { Artist = "A" });

        result.MissingFields.ShouldBe([TagField.Year, TagField.Title]);
    }

    [Fact]
    public void T3_a_pattern_without_placeholders_never_reports_missing_tags()
    {
        var result = TemplateRenderer.Render(Template(Text("file name")), new AudioTags());

        result.Status.ShouldBe(RenderStatus.Rendered);
        result.MissingFields.ShouldBeEmpty();
    }

    [Fact]
    public void N5_the_whole_name_is_sanitized_including_tag_values()
    {
        var tags = Harbour with { Artist = "AC/DC", Title = "Live?" };

        TemplateRenderer.Render(Template(Tag(TagField.Artist), Text(": "), Tag(TagField.Title)), tags)
            .Name.ShouldBe("AC_DC_ Live_");
    }

    [Fact]
    public void N5_a_reserved_name_gets_an_underscore()
    {
        var tags = new AudioTags { Title = "CON" };

        TemplateRenderer.Render(Template(Tag(TagField.Title)), tags).Name.ShouldBe("CON_");
    }

    [Fact]
    public void N6_whitespace_only_output_is_reported_as_empty()
    {
        var result = TemplateRenderer.Render(Template(Text("   ")), Harbour);

        result.Status.ShouldBe(RenderStatus.EmptyName);
        result.Name.ShouldBeNull();
        result.MissingFields.ShouldBeEmpty();
    }

    [Fact]
    public void N6_an_empty_template_is_reported_as_empty()
    {
        var result = TemplateRenderer.Render(Template(), Harbour);

        result.Status.ShouldBe(RenderStatus.EmptyName);
    }

    [Fact]
    public void N2_the_extension_is_not_part_of_the_rendered_name() =>
        TemplateRenderer.Render(Template(Tag(TagField.Title)), Harbour).Name.ShouldBe("Harbour Lights");

    [Fact]
    public void Missing_tags_take_precedence_over_an_empty_name()
    {
        var result = TemplateRenderer.Render(Template(Tag(TagField.Title)), new AudioTags());

        result.Status.ShouldBe(RenderStatus.MissingTags);
    }
}
