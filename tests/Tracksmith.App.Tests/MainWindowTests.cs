using Avalonia.Headless.XUnit;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Tracksmith.App.ViewModels;
using Tracksmith.App.Views;
using Xunit;

namespace Tracksmith.App.Tests;

public class MainWindowTests
{
    private static ServiceProvider Services(string temp) => Tracksmith.App.App.ConfigureServices(temp);

    [Fact]
    public void Container_resolves_main_window_view_model()
    {
        using var services = Services(Path.Combine(Path.GetTempPath(), "tracksmith-no-settings"));

        services.GetRequiredService<MainWindowViewModel>().ShouldNotBeNull();
    }

    [Fact]
    public void Container_resolves_the_infrastructure_services()
    {
        using var services = Services(Path.Combine(Path.GetTempPath(), "tracksmith-no-settings"));
        services.GetRequiredService<Tracksmith.Core.ISettingsStore>().ShouldBeOfType<Tracksmith.Infrastructure.JsonSettingsStore>();

        services.GetRequiredService<Tracksmith.Core.IAudioFileScanner>().ShouldBeOfType<Tracksmith.Infrastructure.AudioFileScanner>();
        services.GetRequiredService<Tracksmith.Core.IRenameExecutor>().ShouldBeOfType<Tracksmith.Infrastructure.RenameExecutor>();
        services.GetRequiredService<Tracksmith.Core.ITagReader>().ShouldBeOfType<Tracksmith.Infrastructure.AtlTagReader>();
        services.GetRequiredService<Tracksmith.App.Services.IFolderPicker>().ShouldBeOfType<Tracksmith.App.Services.StorageFolderPicker>();
    }

    [AvaloniaFact]
    public void Main_window_opens_with_the_app_title()
    {
        var window = new MainWindow { DataContext = new MainWindowViewModel(NSubstitute.Substitute.For<Tracksmith.App.Services.IFolderPicker>(), NSubstitute.Substitute.For<Tracksmith.Core.IAudioFileScanner>(), NSubstitute.Substitute.For<Tracksmith.Core.IRenameExecutor>(), NSubstitute.Substitute.For<Tracksmith.App.Services.IDialogService>(), new InMemorySettingsStore()) };

        window.Show();

        window.Title.ShouldBe("Tracksmith");
    }

    [AvaloniaFact]
    public void Main_window_has_the_app_icon()
    {
        var window = new MainWindow { DataContext = new MainWindowViewModel(NSubstitute.Substitute.For<Tracksmith.App.Services.IFolderPicker>(), NSubstitute.Substitute.For<Tracksmith.Core.IAudioFileScanner>(), NSubstitute.Substitute.For<Tracksmith.Core.IRenameExecutor>(), NSubstitute.Substitute.For<Tracksmith.App.Services.IDialogService>(), new InMemorySettingsStore()) };

        window.Icon.ShouldNotBeNull();
    }
}
