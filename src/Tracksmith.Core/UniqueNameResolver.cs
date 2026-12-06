namespace Tracksmith.Core;

/// <summary>A name picked by <see cref="UniqueNameResolver"/>.</summary>
/// <param name="Name">The full name including any extension.</param>
/// <param name="WasNumbered">True when " (2)" or a higher number had to be added.</param>
public readonly record struct UniqueName(string Name, bool WasNumbered);

/// <summary>Hands out names that do not clash with names already taken in one folder, for files and folders alike (D1 to D4).</summary>
public sealed class UniqueNameResolver
{
    private readonly HashSet<string> _taken;

    /// <summary>Initializes a resolver whose taken names include the given ones.</summary>
    public UniqueNameResolver(IEnumerable<string> takenNames) =>
        // Case is ignored because Windows and macOS file systems ignore it (D1).
        _taken = new HashSet<string>(takenNames, StringComparer.OrdinalIgnoreCase);

    /// <summary>Marks a name as taken without checking it.</summary>
    public void Reserve(string name) => _taken.Add(name);

    /// <summary>Takes <paramref name="baseName"/> plus <paramref name="extension"/>, adding " (2)", " (3)" and so on before the extension while it is taken.</summary>
    public UniqueName Take(string baseName, string extension = "")
    {
        var name = baseName + extension;
        var number = 1;
        while (!_taken.Add(name))
        {
            number++;
            name = $"{baseName} ({number}){extension}";
        }

        return new UniqueName(name, number > 1);
    }
}
