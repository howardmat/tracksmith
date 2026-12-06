using System.IO.Abstractions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAvalonia.UI.Controls;
using NSubstitute;
using Shouldly;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Tracksmith.Infrastructure;
using Xunit;

namespace Tracksmith.App.Tests;

/// <summary>Drives the real window with the real scanner and executor over a temporary copy of the fixture files.</summary>
public sealed class PreviewResultsViewTests : IDisposable
{
    private readonly string _temp = Path.Combine(Path.GetTempPath(), "tracksmith-e2e-" + Guid.NewGuid().ToString("N"));
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    public PreviewResultsViewTests()
    {
        _dialogs.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>()).Returns(true);
        var incoming = Path.Combine(_temp, "Incoming");
        Directory.CreateDirectory(incoming);
        foreach (var file in Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, "Fixtures")))
        {
            File.Copy(file, Path.Combine(incoming, Path.GetFileName(file)));
        }
    }

    private string Incoming => Path.Combine(_temp, "Incoming");

    public void Dispose() => Directory.Delete(_temp, recursive: true);

    private (Views.MainWindow Window, MainWindowViewModel Vm) Open()
    {
        var fileSystem = new FileSystem();
        var vm = new MainWindowViewModel(
            Substitute.For<IFolderPicker>(), new AudioFileScanner(fileSystem, new AtlTagReader()), new RenameExecutor(fileSystem), _dialogs, new InMemorySettingsStore());
        var window = new Views.MainWindow { DataContext = vm };
        window.Show();
        return (window, vm);
    }

    private static T Find<T>(Window window, Func<T, bool>? where = null)
        where T : Visual => window.GetVisualDescendants().OfType<T>().First(c => where?.Invoke(c) ?? true);

    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    [AvaloniaFact]
    public async Task Scan_preview_approve_renames_the_files_and_the_folder_on_disk()
    {
        var (window, vm) = Open();
        vm.WorkingFolder = Incoming;
        vm.RenameFolders = true;

        await vm.ScanCommand.ExecuteAsync(null);
        vm.PreviewCommand.Execute(null);
        Layout(window);

        vm.State.ShouldBe(MainWindowState.Previewed);
        var plan = vm.Plan!;
        Find<ListBox>(window, l => l.Name == "RowList").ItemCount.ShouldBe(plan.Items.Count);
        Find<Button>(window, b => b.Name == "ApproveButton").IsEnabled.ShouldBeTrue();
        window.GetVisualDescendants().OfType<FAInfoBar>().Count(b => b.Title == Resources.Strings.AlertTitle(RenameAlertKind.MissingTags) && b.IsOpen).ShouldBe(1);

        await vm.ApproveCommand.ExecuteAsync(null);
        Layout(window);

        vm.State.ShouldBe(MainWindowState.Completed);
        var newFolder = Path.Combine(_temp, plan.Items.Single(i => i.Kind == RenameItemKind.Folder).ProposedName);
        vm.WorkingFolder.ShouldBe(newFolder);
        Directory.Exists(Incoming).ShouldBeFalse();
        foreach (var item in plan.Items.Where(i => i.Kind == RenameItemKind.File))
        {
            File.Exists(Path.Combine(newFolder, item.ProposedName)).ShouldBeTrue(item.ProposedName);
        }

        Directory.GetFiles(newFolder).Select(Path.GetFileName).ShouldContain("03 Harbour Lights.flac");
        vm.Result!.Summary.Failed.ShouldBe(0);
        Find<FAInfoBar>(window, b => b.Name == "SummaryBar").IsOpen.ShouldBeTrue();
        Find<Button>(window, b => b.Name == "ScanAgainButton").IsEffectivelyVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task Closing_an_alert_bar_in_the_window_closes_only_that_bar()
    {
        var (window, vm) = Open();
        vm.WorkingFolder = Incoming;
        await vm.ScanCommand.ExecuteAsync(null);
        vm.PreviewCommand.Execute(null);
        Layout(window);
        var bars = window.GetVisualDescendants().OfType<FAInfoBar>().Where(b => vm.AlertBars.Any(a => a.Title == b.Title)).ToList();
        bars.Count.ShouldBe(vm.AlertBars.Count);
        bars.ShouldNotBeEmpty();

        bars[0].IsOpen = false;

        vm.AlertBars[0].IsOpen.ShouldBeFalse();
        vm.AlertBars.Skip(1).ShouldAllBe(a => a.IsOpen);
        vm.ApproveCommand.CanExecute(null).ShouldBeTrue();
    }
}
