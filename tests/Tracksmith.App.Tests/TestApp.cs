using Avalonia;
using Avalonia.Headless;
using Tracksmith.App;

[assembly: AvaloniaTestApplication(typeof(Tracksmith.App.Tests.TestApp))]

namespace Tracksmith.App.Tests;

public static class TestApp
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<Tracksmith.App.App>().UseHeadless(new AvaloniaHeadlessPlatformOptions());
}
