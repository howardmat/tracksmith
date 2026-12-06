using Shouldly;
using Xunit;

namespace Tracksmith.Core.Tests;

public class NaturalStringComparerTests
{
    private static readonly NaturalStringComparer Comparer = NaturalStringComparer.Instance;

    [Fact]
    public void Numbers_compare_by_value_not_by_digit() =>
        Comparer.Compare("2", "10").ShouldBeLessThan(0);

    [Fact]
    public void Numbers_inside_text_compare_by_value() =>
        Comparer.Compare("Track 9", "Track 10").ShouldBeLessThan(0);

    [Fact]
    public void Text_compares_without_regard_to_case() =>
        Comparer.Compare("apple", "Banana").ShouldBeLessThan(0);

    [Fact]
    public void Names_equal_apart_from_case_are_ordered_deterministically()
    {
        var forward = Comparer.Compare("Intro", "intro");
        forward.ShouldNotBe(0);
        Math.Sign(Comparer.Compare("intro", "Intro")).ShouldBe(-Math.Sign(forward));
    }

    [Fact]
    public void Leading_zeros_do_not_change_the_numeric_order() =>
        Comparer.Compare("01 Intro", "2 Outro").ShouldBeLessThan(0);

    [Fact]
    public void Numbers_too_large_for_any_integer_type_still_compare() =>
        Comparer.Compare("99999999999999999999999", "100000000000000000000000").ShouldBeLessThan(0);

    [Fact]
    public void A_shorter_name_sorts_before_a_longer_one_with_the_same_start() =>
        Comparer.Compare("Song", "Song 2").ShouldBeLessThan(0);

    [Fact]
    public void Sorting_a_track_list_gives_the_expected_order()
    {
        string[] names = ["10 Ten", "2 Two", "1 One", "01 Uno"];

        names.Order(Comparer).ShouldBe(["1 One", "01 Uno", "2 Two", "10 Ten"]);
    }

    [Fact]
    public void Identical_names_compare_equal() =>
        Comparer.Compare("Same 1", "Same 1").ShouldBe(0);
}
