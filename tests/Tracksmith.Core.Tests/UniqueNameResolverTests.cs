using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class UniqueNameResolverTests
{
    [Fact]
    public void A_free_name_is_taken_as_it_is()
    {
        var resolver = new UniqueNameResolver([]);

        var result = resolver.Take("01 Harbour Lights", ".flac");

        result.Name.ShouldBe("01 Harbour Lights.flac");
        result.WasNumbered.ShouldBeFalse();
    }

    [Fact]
    public void D3_the_first_keeps_the_name_and_later_ones_are_numbered_before_the_extension()
    {
        var resolver = new UniqueNameResolver([]);

        resolver.Take("Song", ".flac").Name.ShouldBe("Song.flac");
        resolver.Take("Song", ".flac").Name.ShouldBe("Song (2).flac");
        resolver.Take("Song", ".flac").Name.ShouldBe("Song (3).flac");
    }

    [Fact]
    public void D1_names_differing_only_in_case_collide()
    {
        var resolver = new UniqueNameResolver([]);
        resolver.Take("Intro", ".mp3");

        var result = resolver.Take("intro", ".mp3");

        result.Name.ShouldBe("intro (2).mp3");
        result.WasNumbered.ShouldBeTrue();
    }

    [Fact]
    public void D2_a_name_that_already_exists_is_taken()
    {
        var resolver = new UniqueNameResolver(["cover.jpg"]);

        resolver.Take("cover", ".jpg").Name.ShouldBe("cover (2).jpg");
    }

    [Fact]
    public void The_same_base_name_with_another_extension_does_not_collide()
    {
        var resolver = new UniqueNameResolver(["Song.mp3"]);

        resolver.Take("Song", ".flac").WasNumbered.ShouldBeFalse();
    }

    [Fact]
    public void Folders_use_an_empty_extension()
    {
        var resolver = new UniqueNameResolver(["Album"]);

        resolver.Take("Album").Name.ShouldBe("Album (2)");
    }

    [Fact]
    public void A_numbered_candidate_that_is_taken_is_skipped()
    {
        var resolver = new UniqueNameResolver(["Song.flac", "Song (2).flac"]);

        resolver.Take("Song", ".flac").Name.ShouldBe("Song (3).flac");
    }

    [Fact]
    public void A_reserved_name_blocks_later_requests()
    {
        var resolver = new UniqueNameResolver([]);
        resolver.Reserve("Song.flac");

        resolver.Take("Song", ".flac").Name.ShouldBe("Song (2).flac");
    }
}
