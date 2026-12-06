using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Tracksmith.App.ViewModels;
using Tracksmith.App.Views;
using Xunit;

namespace Tracksmith.App.Tests;

public class MainWindowTests
{
    [Fact]
    public void Container_resolves_main_window_view_model()
    {
        using var services = Tracksmith.App.App.ConfigureServices();

        services.GetRequiredService<MainWindowViewModel>().ShouldNotBeNull();
    }

    [AvaloniaFact]
    public void Main_window_opens_with_the_app_title()
    {
        var window = new MainWindow { DataContext = new MainWindowViewModel() };

        window.Show();

        window.Title.ShouldBe("Tracksmith");
    }
}
