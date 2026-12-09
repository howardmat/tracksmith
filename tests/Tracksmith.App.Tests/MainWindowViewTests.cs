using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using FluentAvalonia.UI.Controls;
using NSubstitute;
using Shouldly;
using Tracksmith.App.Controls;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

public class MainWindowViewTests
{
    private const string Root = @"C:M";

    private readonly IAudioFileScanner _scanner = Substitute.For<IAudioFileScanner>();

    private (Window Window, MainWindowViewModel Vm) Open(int files)
    {
        var audio = Enumerable.Range(1, files)
            .Select(i => new AudioFile(Path.Combine(Root, $"{i}.mp3"), $"{i}.mp3", new AudioTags { Title = "T" }))
            .ToList();
        var result = new ScanResult(Root, [new ScannedFolder(Root, audio, [])], []);
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(result));
        var vm = new MainWindowViewModel(Substitute.For<IFolderPicker>(), _scanner, Substitute.For<IRenameExecutor>(), Substitute.For<IDialogService>(), new InMemorySettingsStore());
        var window = new Views.MainWindow { DataContext = vm };
        window.Show();
        return (window, vm);
    }

    private static void Layout(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
    }

    private static T Find<T>(Window window, Func<T, bool>? where = null)
        where T : Visual => window.GetVisualDescendants().OfType<T>().First(c => where?.Invoke(c) ?? true);

    [AvaloniaFact]
    public void Before_a_scan_the_pattern_editors_are_hidden()
    {
        var (window, _) = Open(files: 1);

        window.GetVisualDescendants().OfType<TemplateEditorView>().Count(v => v.IsEffectivelyVisible).ShouldBe(0);
    }

    [AvaloniaFact]
    public async Task After_a_scan_the_file_editor_shows_and_the_folder_editor_follows_the_checkbox()
    {
        var (window, vm) = Open(files: 1);
        vm.WorkingFolder = Root;
        await vm.ScanCommand.ExecuteAsync(null);
        Layout(window);

        var editors = window.GetVisualDescendants().OfType<TemplateEditorView>().ToList();
        editors.Count.ShouldBe(2);
        editors[0].IsEffectivelyVisible.ShouldBeTrue();
        editors[1].IsEffectivelyVisible.ShouldBeFalse();

        vm.RenameFolders = true;
        Layout(window);
        editors[1].IsEffectivelyVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task Zero_files_open_the_closable_no_audio_bar()
    {
        var (window, vm) = Open(files: 0);
        vm.WorkingFolder = Root;
        await vm.ScanCommand.ExecuteAsync(null);
        Layout(window);

        var bar = Find<FAInfoBar>(window, b => b.Title == Resources.Strings.NoAudioTitle);

        bar.IsOpen.ShouldBeTrue();
        bar.IsClosable.ShouldBeTrue();
        bar.IsEffectivelyVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void Enter_in_the_folder_box_starts_the_scan()
    {
        var (window, vm) = Open(files: 1);
        vm.WorkingFolder = Root;
        Layout(window);
        Find<TextBox>(window, t => t.Name == "FolderBox").Focus();

        window.KeyPress(Key.Enter, RawInputModifiers.None, PhysicalKey.Enter, null);

        _scanner.Received(1).ScanAsync(Root, Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>());
    }

    [AvaloniaFact]
    public async Task Scan_folds_the_folder_step_into_its_summary_and_Change_opens_it_again()
    {
        var (window, vm) = Open(files: 2);
        vm.WorkingFolder = Root;
        await vm.ScanCommand.ExecuteAsync(null);
        Layout(window);

        Find<TextBox>(window, t => t.Name == "FolderBox").IsEffectivelyVisible.ShouldBeFalse();
        window.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "2 audio files in 1 folder found" && t.IsEffectivelyVisible).ShouldBeTrue();

        vm.EditFolderCommand.Execute(null);
        Layout(window);

        Find<TextBox>(window, t => t.Name == "FolderBox").IsEffectivelyVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public async Task Preview_folds_the_patterns_into_a_summary_of_the_formats()
    {
        var (window, vm) = Open(files: 2);
        vm.WorkingFolder = Root;
        await vm.ScanCommand.ExecuteAsync(null);
        Layout(window);
        Find<TemplateEditorView>(window).IsEffectivelyVisible.ShouldBeTrue();

        vm.PreviewCommand.Execute(null);
        Layout(window);

        window.GetVisualDescendants().OfType<TemplateEditorView>().ShouldAllBe(v => !v.IsEffectivelyVisible);
        Find<TextBlock>(window, t => t.Text == "{track number} {title}").IsEffectivelyVisible.ShouldBeTrue();
    }

    [AvaloniaFact]
    public void The_theme_button_switches_the_window_between_light_and_dark()
    {
        var (window, vm) = Open(files: 1);
        window.RequestedThemeVariant = null;
        Layout(window);
        var showing = window.ActualThemeVariant;

        Find<Button>(window, b => b.Name == "ThemeToggle").Command!.Execute(showing);
        Layout(window);

        window.ActualThemeVariant.ShouldNotBe(showing);
        vm.RequestedTheme.ShouldBe(window.ActualThemeVariant);
    }
}
