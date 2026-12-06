namespace Tracksmith.Infrastructure;

/// <summary>Where Tracksmith keeps its own small files: the settings and the crash log.</summary>
public static class AppDataFolder
{
    /// <summary>Gets the folder: <c>%AppData%/Tracksmith</c> on Windows, the matching per-user folder elsewhere.</summary>
    public static string Path { get; } =
        System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Tracksmith");
}
