using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using NSubstitute;
using Shouldly;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

public class MainWindowViewModelTests
{
    private readonly IFolderPicker _picker = Substitute.For<IFolderPicker>();
    private readonly IAudioFileScanner _scanner = Substitute.For<IAudioFileScanner>();

    private MainWindowViewModel Create() => new(_picker, _scanner, Substitute.For<IRenameExecutor>(), Substitute.For<IDialogService>(), new InMemorySettingsStore());

    private static ScanResult ResultWith(string root, int files)
    {
        var tags = new AudioTags { Artist = "A", Title = "T", Album = "Al", AlbumArtist = "A", Year = 2020, TrackNumber = 1 };
        var audio = Enumerable.Range(1, files)
            .Select(i => new AudioFile(Path.Combine(root, $"f{i}.mp3"), $"f{i}.mp3", tags with { TrackNumber = i }))
            .ToList();
        return new ScanResult(root, [new ScannedFolder(root, audio, [])], []);
    }

    private void ScanReturns(ScanResult result) =>
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(result));

    private async Task<MainWindowViewModel> ScannedAsync(int files = 2)
    {
        ScanReturns(ResultWith(@"C:\Music", files));
        var vm = Create();
        vm.WorkingFolder = @"C:\Music";
        await ExecuteAsync(vm.ScanCommand);
        return vm;
    }

    private static async Task ExecuteAsync(ICommand command)
    {
        if (command is IAsyncRelayCommand async)
        {
            await async.ExecuteAsync(null);
            return;
        }

        command.Execute(null);
    }

    [Fact]
    public void Starts_idle_with_no_pattern_section()
    {
        var vm = Create();

        vm.State.ShouldBe(MainWindowState.Idle);
        vm.IsPatternSectionVisible.ShouldBeFalse();
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Scan_is_disabled_until_a_path_is_entered(string path)
    {
        var vm = Create();

        vm.WorkingFolder = path;

        vm.ScanCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public void Scan_is_enabled_once_a_path_is_entered()
    {
        var vm = Create();

        vm.WorkingFolder = @"C:\Music";

        vm.ScanCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task A_missing_folder_shows_an_error_and_nothing_is_scanned()
    {
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns<Task<ScanResult>>(_ => throw new DirectoryNotFoundException());
        var vm = Create();
        vm.WorkingFolder = @"C:\Nowhere";

        await ExecuteAsync(vm.ScanCommand);

        vm.ErrorMessage.ShouldNotBeNullOrEmpty();
        vm.ErrorMessage.ShouldContain(@"C:\Nowhere");
        vm.State.ShouldBe(MainWindowState.Idle);
        vm.IsPatternSectionVisible.ShouldBeFalse();
        vm.IsNoFilesBarOpen.ShouldBeFalse();
    }

    [Fact]
    public async Task Zero_results_move_to_no_files_with_a_message()
    {
        ScanReturns(ResultWith(@"C:\Empty", 0));
        var vm = Create();
        vm.WorkingFolder = @"C:\Empty";

        await ExecuteAsync(vm.ScanCommand);

        vm.State.ShouldBe(MainWindowState.NoFiles);
        vm.IsNoFilesBarOpen.ShouldBeTrue();
        vm.NoFilesMessage.ShouldNotBeNullOrEmpty();
        vm.NoFilesMessage.ShouldContain(@"C:\Empty");
        vm.IsPatternSectionVisible.ShouldBeFalse();
    }

    [Fact]
    public async Task The_no_files_bar_can_be_closed_and_returns_after_the_next_scan()
    {
        ScanReturns(ResultWith(@"C:\Empty", 0));
        var vm = Create();
        vm.WorkingFolder = @"C:\Empty";
        await ExecuteAsync(vm.ScanCommand);

        vm.IsNoFilesBarOpen = false;
        await ExecuteAsync(vm.ScanCommand);

        vm.IsNoFilesBarOpen.ShouldBeTrue();
    }

    [Fact]
    public async Task Files_found_move_to_scanned_and_show_a_summary_and_the_patterns()
    {
        var vm = await ScannedAsync(files: 2);

        vm.State.ShouldBe(MainWindowState.Scanned);
        vm.StatusMessage.ShouldNotBeNullOrEmpty();
        vm.StatusMessage.ShouldContain("2");
        vm.IsPatternSectionVisible.ShouldBeTrue();
        vm.ErrorMessage.ShouldBeNullOrEmpty();
    }

    [Fact]
    public async Task Scanning_state_disables_scan_and_progress_is_shown()
    {
        var gate = new TaskCompletionSource<ScanResult>();
        IProgress<ScanProgress>? progress = null;
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                progress = call.ArgAt<IProgress<ScanProgress>?>(1);
                return gate.Task;
            });
        var vm = Create();
        vm.WorkingFolder = @"C:\Music";

        var scan = ((IAsyncRelayCommand)vm.ScanCommand).ExecuteAsync(null);
        vm.State.ShouldBe(MainWindowState.Scanning);
        vm.ScanCommand.CanExecute(null).ShouldBeFalse();
        vm.ScanCancelCommand.CanExecute(null).ShouldBeTrue();
        progress.ShouldNotBeNull().Report(new ScanProgress(@"C:\Music", 7));
        await WaitUntilAsync(() => vm.ScanProgressText?.Contains('7') == true);
        gate.SetResult(ResultWith(@"C:\Music", 1));
        await scan;

        vm.State.ShouldBe(MainWindowState.Scanned);
        vm.ScanCommand.CanExecute(null).ShouldBeTrue();
    }

    [Fact]
    public async Task Cancelling_a_scan_returns_to_idle_with_a_message()
    {
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.Delay(Timeout.Infinite, call.ArgAt<CancellationToken>(2)).ContinueWith(_ => ResultWith("x", 0), TaskContinuationOptions.NotOnCanceled));
        var vm = Create();
        vm.WorkingFolder = @"C:\Music";

        var scan = ((IAsyncRelayCommand)vm.ScanCommand).ExecuteAsync(null);
        vm.ScanCancelCommand.Execute(null);
        await scan;

        vm.State.ShouldBe(MainWindowState.Idle);
        vm.StatusMessage.ShouldNotBeNullOrEmpty();
        vm.ErrorMessage.ShouldBeNullOrEmpty();
    }

    [Fact]
    public async Task Browse_puts_the_chosen_folder_in_the_box()
    {
        _picker.PickFolderAsync(Arg.Any<CancellationToken>()).Returns(@"D:\Chosen");
        var vm = Create();

        await ExecuteAsync(vm.BrowseCommand);

        vm.WorkingFolder.ShouldBe(@"D:\Chosen");
    }

    [Fact]
    public async Task Cancelling_the_picker_keeps_the_current_folder()
    {
        _picker.PickFolderAsync(Arg.Any<CancellationToken>()).Returns((string?)null);
        var vm = Create();
        vm.WorkingFolder = @"C:\Keep";

        await ExecuteAsync(vm.BrowseCommand);

        vm.WorkingFolder.ShouldBe(@"C:\Keep");
    }

    [Fact]
    public async Task Both_pattern_editors_start_with_a_pattern_and_are_separate()
    {
        var vm = await ScannedAsync();

        vm.FileTemplate.ShouldNotBeSameAs(vm.FolderTemplate);
        vm.FileTemplate.Template.Fields.ShouldBe([TagField.TrackNumber, TagField.Title]);
        vm.FolderTemplate.Template.Fields.ShouldBe([TagField.AlbumArtist, TagField.Album, TagField.Year]);
    }

    [Fact]
    public void Preview_is_disabled_before_a_scan()
    {
        Create().PreviewCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Preview_builds_a_plan_and_moves_to_previewed()
    {
        var vm = await ScannedAsync(files: 2);

        await ExecuteAsync(vm.PreviewCommand);

        vm.State.ShouldBe(MainWindowState.Previewed);
        vm.Plan.ShouldNotBeNull();
        vm.Plan.Items.Count(i => i.Kind == RenameItemKind.File).ShouldBe(2);
        vm.IsPreviewOutOfDate.ShouldBeFalse();
    }

    [Fact]
    public async Task Preview_plans_no_folder_when_change_folder_name_is_off()
    {
        var vm = await ScannedAsync();
        vm.RenameFolders = false;

        await ExecuteAsync(vm.PreviewCommand);

        vm.Plan!.Items.ShouldAllBe(i => i.Kind == RenameItemKind.File);
    }

    [Fact]
    public async Task Preview_plans_the_folder_when_change_folder_name_is_on()
    {
        var vm = await ScannedAsync();
        vm.RenameFolders = true;

        await ExecuteAsync(vm.PreviewCommand);

        vm.Plan!.Items.ShouldContain(i => i.Kind == RenameItemKind.Folder);
    }

    [Fact]
    public async Task Preview_with_an_empty_file_pattern_shows_an_error_and_stays_scanned()
    {
        var vm = await ScannedAsync();
        vm.FileTemplate.SetTemplate(new NameTemplate([]));

        await ExecuteAsync(vm.PreviewCommand);

        vm.PatternError.ShouldNotBeNullOrEmpty();
        vm.State.ShouldBe(MainWindowState.Scanned);
        vm.Plan.ShouldBeNull();
    }

    [Fact]
    public async Task Preview_with_an_empty_folder_pattern_is_an_error_only_when_folders_are_renamed()
    {
        var vm = await ScannedAsync();
        vm.FolderTemplate.SetTemplate(new NameTemplate([]));

        vm.RenameFolders = false;
        await ExecuteAsync(vm.PreviewCommand);
        vm.State.ShouldBe(MainWindowState.Previewed);

        vm.RenameFolders = true;
        await ExecuteAsync(vm.PreviewCommand);
        vm.PatternError.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Editing_a_pattern_after_preview_marks_it_out_of_date()
    {
        var vm = await ScannedAsync();
        await ExecuteAsync(vm.PreviewCommand);

        vm.FileTemplate.InsertTag(TagField.Artist);

        vm.IsPreviewOutOfDate.ShouldBeTrue();
        vm.IsOutOfDateBarOpen.ShouldBeTrue();
        vm.State.ShouldBe(MainWindowState.Scanned);
    }

    [Fact]
    public async Task Editing_the_folder_pattern_or_its_checkbox_after_preview_also_marks_it_out_of_date()
    {
        var vm = await ScannedAsync();
        await ExecuteAsync(vm.PreviewCommand);
        vm.FolderTemplate.InsertTag(TagField.Artist);
        vm.IsPreviewOutOfDate.ShouldBeTrue();

        await ExecuteAsync(vm.PreviewCommand);
        vm.RenameFolders = !vm.RenameFolders;

        vm.IsPreviewOutOfDate.ShouldBeTrue();
    }

    [Fact]
    public async Task Previewing_again_clears_out_of_date()
    {
        var vm = await ScannedAsync();
        await ExecuteAsync(vm.PreviewCommand);
        vm.FileTemplate.InsertTag(TagField.Artist);

        await ExecuteAsync(vm.PreviewCommand);

        vm.IsPreviewOutOfDate.ShouldBeFalse();
        vm.IsOutOfDateBarOpen.ShouldBeFalse();
        vm.State.ShouldBe(MainWindowState.Previewed);
    }

    [Fact]
    public async Task Editing_a_pattern_before_any_preview_is_not_out_of_date()
    {
        var vm = await ScannedAsync();

        vm.FileTemplate.InsertTag(TagField.Artist);

        vm.IsPreviewOutOfDate.ShouldBeFalse();
    }

    [Fact]
    public async Task Scanning_again_throws_the_preview_away()
    {
        var vm = await ScannedAsync();
        await ExecuteAsync(vm.PreviewCommand);

        await ExecuteAsync(vm.ScanCommand);

        vm.Plan.ShouldBeNull();
        vm.State.ShouldBe(MainWindowState.Scanned);
        vm.IsPreviewOutOfDate.ShouldBeFalse();
    }

    [Fact]
    public async Task Guidance_follows_the_state()
    {
        var vm = Create();
        vm.GuidanceText.ShouldNotBeNullOrEmpty();
        var idle = vm.GuidanceText;

        vm = await ScannedAsync(files: 2);
        var scanned = vm.GuidanceText;
        await ExecuteAsync(vm.PreviewCommand);

        scanned.ShouldNotBe(idle);
        vm.GuidanceText.ShouldNotBe(scanned);
        vm.GuidanceText.ShouldNotBeNull().ShouldContain("2");
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition() && DateTime.UtcNow < deadline)
        {
            await Task.Delay(10);
        }

        condition().ShouldBeTrue();
    }
}
