namespace Tracksmith.Infrastructure.Tests;

/// <summary>Locates the tiny audio fixtures that are copied next to the test assembly.</summary>
internal static class Fixtures
{
    public static string Directory => System.IO.Path.Combine(AppContext.BaseDirectory, "Fixtures");

    public static string Path(string fileName) => System.IO.Path.Combine(Directory, fileName);
}
