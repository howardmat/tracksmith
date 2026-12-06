using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class NameSanitizerTests
{
    [Fact]
    public void N5_invalid_characters_become_underscores() =>
        NameSanitizer.Sanitize("AC/DC: Live?").ShouldBe("AC_DC_ Live_");

    [Theory]
    [InlineData("a/b", "a_b")]
    [InlineData("a\\b", "a_b")]
    [InlineData("a:b", "a_b")]
    [InlineData("a*b", "a_b")]
    [InlineData("a?b", "a_b")]
    [InlineData("a\"b", "a_b")]
    [InlineData("a<b", "a_b")]
    [InlineData("a>b", "a_b")]
    [InlineData("a|b", "a_b")]
    [InlineData("a\u0000b", "a_b")]
    [InlineData("a\u001fb", "a_b")]
    public void N5_each_forbidden_character_is_replaced(string input, string expected) =>
        NameSanitizer.Sanitize(input).ShouldBe(expected);

    [Fact]
    public void N5_each_forbidden_character_gets_its_own_underscore() =>
        NameSanitizer.Sanitize("a//b").ShouldBe("a__b");

    [Fact]
    public void N5_runs_of_spaces_collapse() =>
        NameSanitizer.Sanitize("a   b   c").ShouldBe("a b c");

    [Fact]
    public void N5_ends_are_trimmed() =>
        NameSanitizer.Sanitize("  name  ").ShouldBe("name");

    [Theory]
    [InlineData("name.", "name")]
    [InlineData("name...", "name")]
    [InlineData("name. .", "name")]
    public void N5_trailing_dots_are_removed(string input, string expected) =>
        NameSanitizer.Sanitize(input).ShouldBe(expected);

    [Fact]
    public void N5_inner_and_leading_dots_are_kept() =>
        NameSanitizer.Sanitize("Vol. 2 .mix").ShouldBe("Vol. 2 .mix");

    [Theory]
    [InlineData("CON", "CON_")]
    [InlineData("con", "con_")]
    [InlineData("Prn", "Prn_")]
    [InlineData("AUX", "AUX_")]
    [InlineData("NUL", "NUL_")]
    [InlineData("COM1", "COM1_")]
    [InlineData("com9", "com9_")]
    [InlineData("LPT1", "LPT1_")]
    [InlineData("lpt9", "lpt9_")]
    [InlineData("CON.live", "CON.live_")]
    public void N5_windows_reserved_names_get_an_underscore_appended(string input, string expected) =>
        NameSanitizer.Sanitize(input).ShouldBe(expected);

    [Theory]
    [InlineData("CONCERT")]
    [InlineData("COM10")]
    [InlineData("COM0")]
    [InlineData("Icon")]
    public void N5_names_that_only_start_like_reserved_names_are_unchanged(string input) =>
        NameSanitizer.Sanitize(input).ShouldBe(input);

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(".")]
    [InlineData("..")]
    [InlineData(" . ")]
    public void N6_nothing_usable_gives_an_empty_result(string input) =>
        NameSanitizer.Sanitize(input).ShouldBeEmpty();

    [Fact]
    public void Ordinary_names_are_unchanged() =>
        NameSanitizer.Sanitize("01 Harbour Lights").ShouldBe("01 Harbour Lights");
}
