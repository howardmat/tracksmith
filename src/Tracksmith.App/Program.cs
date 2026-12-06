using System.IO.Abstractions;
using Avalonia;
using Tracksmith.Infrastructure;

namespace Tracksmith.App;

internal static class Program
{
    [STAThread]
    public static void Main(string[] args)
    {
        InstallCrashLog();
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UsePlatformDetect();

    private static void InstallCrashLog()
    {
        var log = new CrashLog(new FileSystem(), Path.Combine(AppDataFolder.Path, "crash.log"));
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
            {
                log.Write(exception);
            }
        };
        TaskScheduler.UnobservedTaskException += (_, e) => log.Write(e.Exception);
    }
}
