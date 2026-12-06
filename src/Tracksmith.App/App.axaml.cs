using System.IO.Abstractions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Platform.Storage;
using Microsoft.Extensions.DependencyInjection;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.App.Views;
using Tracksmith.Core;
using Tracksmith.Infrastructure;

namespace Tracksmith.App;

public class App : Application
{
    public IServiceProvider Services { get; } = ConfigureServices(AppDataFolder.Path);

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = Services.GetRequiredService<MainWindowViewModel>();
            desktop.MainWindow = new MainWindow { DataContext = viewModel };
            desktop.Exit += (_, _) => viewModel.SaveSettings();
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>The composition root: registers Infrastructure's implementations of the Core interfaces and the view models.</summary>
    /// <param name="appDataFolder">The folder for settings; tests pass a temporary one.</param>
    public static ServiceProvider ConfigureServices(string appDataFolder)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IFileSystem, FileSystem>();
        services.AddSingleton<ISettingsStore>(provider =>
            new JsonSettingsStore(provider.GetRequiredService<IFileSystem>(), Path.Combine(appDataFolder, "settings.json")));
        services.AddSingleton<ITagReader, AtlTagReader>();
        services.AddSingleton<IAudioFileScanner, AudioFileScanner>();
        services.AddSingleton<IRenameExecutor, RenameExecutor>();
        services.AddSingleton<IFolderPicker>(_ => new StorageFolderPicker(MainWindowStorageProvider));
        services.AddSingleton<IDialogService>(_ => new ContentDialogService(CurrentMainWindow));
        services.AddSingleton<MainWindowViewModel>();
        return services.BuildServiceProvider();
    }

    private static IStorageProvider? MainWindowStorageProvider() => CurrentMainWindow()?.StorageProvider;

    private static Window? CurrentMainWindow() =>
        (Current?.ApplicationLifetime as IClassicDesktopStyleApplicationLifetime)?.MainWindow;
}
