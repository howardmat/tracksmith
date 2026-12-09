using Avalonia.Styling;
using NSubstitute;
using Shouldly;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

/// <summary>The screen is a progression: each finished step folds into a one-line summary that can be reopened.</summary>
public class ProgressiveFlowViewModelTests
{
    private const string Root = @"C:\Music";

    private readonly IAudioFileScanner _scanner = Substitute.For<IAudioFileScanner>();

    private MainWindowViewModel Create(InMemorySettingsStore? store = null) =>
        new(Substitute.For<IFolderPicker>(), _scanner, Substitute.For<IRenameExecutor>(), Substitute.For<IDialogService>(), store ?? new InMemorySettingsStore());

    private void ScanFinds(int files)
    {
        var tags = new AudioTags { Artist = "A", Title = "T", Album = "Al", AlbumArtist = "A", Year = 2020 };
        var audio = Enumerable.Range(1, files)
            .Select(i => new AudioFile(Path.Combine(Root, $"{i}.mp3"), $"{i}.mp3", tags with { TrackNumber = i }))
            .ToList();
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ScanResult(Root, [new ScannedFolder(Root, audio, [])], [])));
    }

    private async Task<MainWindowViewModel> ScannedAsync(InMemorySettingsStore? store = null)
    {
        ScanFinds(2);
        var vm = Create(store);
        vm.WorkingFolder = Root;
        await vm.ScanCommand.ExecuteAsync(null);
        return vm;
    }

    [Fact]
    public void Before_a_scan_the_folder_step_is_open()
    {
        Create().IsScanCollapsed.ShouldBeFalse();
    }

    [Fact]
    public async Task A_scan_that_finds_files_folds_into_its_summary()
    {
        var vm = await ScannedAsync();

        vm.IsScanCollapsed.ShouldBeTrue();
        vm.StatusMessage.ShouldBe("2 audio files in 1 folder found");
    }

    [Fact]
    public async Task A_scan_that_finds_nothing_leaves_the_folder_step_open()
    {
        ScanFinds(0);
        var vm = Create();
        vm.WorkingFolder = Root;

        await vm.ScanCommand.ExecuteAsync(null);

        vm.IsScanCollapsed.ShouldBeFalse();
    }

    [Fact]
    public async Task Editing_the_folder_step_reopens_it_and_the_next_scan_folds_it_again()
    {
        var vm = await ScannedAsync();

        vm.EditFolderCommand.Execute(null);

        vm.IsScanCollapsed.ShouldBeFalse();
        await vm.ScanCommand.ExecuteAsync(null);
        vm.IsScanCollapsed.ShouldBeTrue();
    }

    [Fact]
    public void The_folder_step_cannot_be_edited_before_there_is_a_scan()
    {
        Create().EditFolderCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task The_patterns_step_is_open_until_Preview()
    {
        var vm = await ScannedAsync();

        vm.IsPatternsCollapsed.ShouldBeFalse();
        vm.EditPatternsCommand.CanExecute(null).ShouldBeFalse();

        vm.PreviewCommand.Execute(null);

        vm.IsPatternsCollapsed.ShouldBeTrue();
        vm.EditPatternsCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task Editing_the_patterns_reopens_them_and_Preview_folds_them_again()
    {
        var vm = await ScannedAsync();
        vm.PreviewCommand.Execute(null);

        vm.EditPatternsCommand.Execute(null);

        vm.IsPatternsCollapsed.ShouldBeFalse();
        vm.PreviewCommand.Execute(null);
        vm.IsPatternsCollapsed.ShouldBeTrue();
    }

    [Fact]
    public async Task Changing_a_pattern_after_Preview_opens_the_step_without_the_edit_button()
    {
        var vm = await ScannedAsync();
        vm.PreviewCommand.Execute(null);

        vm.FileTemplate.InsertTag(TagField.Artist);

        vm.IsPatternsCollapsed.ShouldBeFalse();
    }

    [Fact]
    public async Task The_format_summary_shows_the_file_pattern_and_the_folder_pattern_only_when_folders_are_renamed()
    {
        var vm = await ScannedAsync();
        vm.PreviewCommand.Execute(null);

        vm.FileFormatSummary.ShouldBe("{track number} {title}");
        vm.HasFolderFormatSummary.ShouldBeFalse();

        vm.RenameFolders = true;
        vm.PreviewCommand.Execute(null);

        vm.HasFolderFormatSummary.ShouldBeTrue();
        vm.FolderFormatSummary.ShouldBe("{album artist} - {album} ({year})");
    }

    [Fact]
    public void The_theme_follows_the_system_until_the_user_chooses()
    {
        var vm = Create();

        vm.RequestedTheme.ShouldBe(ThemeVariant.Default);
    }

    [Fact]
    public void Toggling_the_theme_switches_to_the_opposite_of_what_is_showing_and_remembers_it()
    {
        var store = new InMemorySettingsStore();
        var vm = Create(store);

        vm.ToggleThemeCommand.Execute(ThemeVariant.Light);

        vm.RequestedTheme.ShouldBe(ThemeVariant.Dark);
        store.Current.DarkMode.ShouldBe(true);

        vm.ToggleThemeCommand.Execute(ThemeVariant.Dark);

        vm.RequestedTheme.ShouldBe(ThemeVariant.Light);
        store.Current.DarkMode.ShouldBe(false);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_remembered_theme_is_restored_at_start(bool dark)
    {
        var vm = Create(new InMemorySettingsStore(AppSettings.Default with { DarkMode = dark }));

        vm.RequestedTheme.ShouldBe(dark ? ThemeVariant.Dark : ThemeVariant.Light);
    }

    [Fact]
    public async Task A_remembered_theme_survives_the_next_scan_save()
    {
        var store = new InMemorySettingsStore(AppSettings.Default with { DarkMode = true });

        await ScannedAsync(store);

        store.Current.DarkMode.ShouldBe(true);
    }

    [Fact]
    public async Task Changing_the_folder_hides_the_pattern_panel_and_the_list_until_the_next_scan()
    {
        var vm = await ScannedAsync();
        vm.PreviewCommand.Execute(null);
        vm.IsPatternCardVisible.ShouldBeTrue();
        vm.IsListVisible.ShouldBeTrue();

        vm.EditFolderCommand.Execute(null);

        vm.IsPatternCardVisible.ShouldBeFalse();
        vm.IsListVisible.ShouldBeFalse();
        vm.IsApproveVisible.ShouldBeFalse();
        vm.GuidanceText.ShouldBe(Resources.Strings.GuidanceIdle);

        await vm.ScanCommand.ExecuteAsync(null);

        vm.IsPatternCardVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task Changing_the_patterns_hides_the_list_but_keeps_the_folder_summary_until_Preview()
    {
        var vm = await ScannedAsync();
        vm.PreviewCommand.Execute(null);

        vm.EditPatternsCommand.Execute(null);

        vm.IsListVisible.ShouldBeFalse();
        vm.IsApproveVisible.ShouldBeFalse();
        vm.IsPatternCardVisible.ShouldBeTrue();
        vm.IsScanCollapsed.ShouldBeTrue();
        vm.GuidanceText.ShouldBe(Resources.Strings.GuidanceScanned);

        vm.PreviewCommand.Execute(null);

        vm.IsListVisible.ShouldBeTrue();
    }

    [Fact]
    public async Task The_status_line_under_the_folder_box_shows_only_while_no_scan_is_summarised()
    {
        var vm = await ScannedAsync();
        vm.IsStatusHintVisible.ShouldBeFalse();

        vm.EditFolderCommand.Execute(null);

        vm.IsStatusHintVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task A_cancelled_scan_still_explains_itself_under_the_folder_box()
    {
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns<Task<ScanResult>>(_ => throw new OperationCanceledException());
        var vm = Create();
        vm.WorkingFolder = Root;

        await vm.ScanCommand.ExecuteAsync(null);

        vm.IsStatusHintVisible.ShouldBeTrue();
    }
}
