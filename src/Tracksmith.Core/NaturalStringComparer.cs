namespace Tracksmith.Core;

/// <summary>Orders text the way people count: digit runs compare by value and letters ignore case.</summary>
public sealed class NaturalStringComparer : IComparer<string>
{
    /// <summary>Gets the shared instance; the comparer holds no state.</summary>
    public static NaturalStringComparer Instance { get; } = new();

    private NaturalStringComparer()
    {
    }

    /// <inheritdoc />
    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
        {
            return 0;
        }

        if (x is null || y is null)
        {
            return x is null ? -1 : 1;
        }

        var natural = CompareNaturally(x, y);
        // The tie-break keeps the order stable for names that differ only in case or leading zeros.
        return natural != 0 ? natural : string.CompareOrdinal(x, y);
    }

    private static int CompareNaturally(string x, string y)
    {
        int i = 0, j = 0;
        while (i < x.Length && j < y.Length)
        {
            var result = char.IsAsciiDigit(x[i]) && char.IsAsciiDigit(y[j])
                ? CompareDigitRuns(x, ref i, y, ref j)
                : char.ToUpperInvariant(x[i++]).CompareTo(char.ToUpperInvariant(y[j++]));
            if (result != 0)
            {
                return result;
            }
        }

        return (x.Length - i).CompareTo(y.Length - j);
    }

    // Compares by length after trimming zeros, so numbers of any size work without parsing.
    private static int CompareDigitRuns(string x, ref int i, string y, ref int j)
    {
        var xRun = TakeDigits(x, ref i);
        var yRun = TakeDigits(y, ref j);
        var xDigits = xRun.TrimStart('0');
        var yDigits = yRun.TrimStart('0');
        var byLength = xDigits.Length.CompareTo(yDigits.Length);
        return byLength != 0 ? byLength : xDigits.CompareTo(yDigits, StringComparison.Ordinal);
    }

    private static ReadOnlySpan<char> TakeDigits(string text, ref int index)
    {
        var start = index;
        while (index < text.Length && char.IsAsciiDigit(text[index]))
        {
            index++;
        }

        return text.AsSpan(start, index - start);
    }
}
