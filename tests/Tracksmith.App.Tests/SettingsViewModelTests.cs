using NSubstitute;
using Shouldly;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

public class SettingsViewModelTests
{
    private const string Root = @"C:\Music";

    private readonly IAudioFileScanner _scanner = Substitute.For<IAudioFileScanner>();

    private MainWindowViewModel Create(InMemorySettingsStore store) =>
        new(Substitute.For<IFolderPicker>(), _scanner, Substitute.For<IRenameExecutor>(), Substitute.For<IDialogService>(), store);

    private void ScanFinds(int files)
    {
        var audio = Enumerable.Range(1, files)
            .Select(i => new AudioFile(Path.Combine(Root, $"{i}.mp3"), $"{i}.mp3", new AudioTags { Title = "T", TrackNumber = i }))
            .ToList();
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ScanResult(Root, [new ScannedFolder(Root, audio, [])], [])));
    }

    private static NameTemplate Template(params TemplateSegment[] segments) => new(segments);

    [Fact]
    public void First_run_uses_the_default_patterns_and_an_empty_folder()
    {
        var vm = Create(new InMemorySettingsStore());

        vm.WorkingFolder.ShouldBe(string.Empty);
        vm.RenameFolders.ShouldBeFalse();
        vm.FileTemplate.Template.Segments.ShouldBe([new PlaceholderSegment(TagField.TrackNumber), new LiteralSegment(" "), new PlaceholderSegment(TagField.Title)]);
    }

    [Fact]
    public void Remembered_folder_and_patterns_are_restored_at_start()
    {
        var file = Template(new PlaceholderSegment(TagField.Artist), new LiteralSegment(" - "), new PlaceholderSegment(TagField.Title));
        var folder = Template(new PlaceholderSegment(TagField.Album));

        var vm = Create(new InMemorySettingsStore(new AppSettings(Root, file, folder, RenameFolders: true)));

        vm.WorkingFolder.ShouldBe(Root);
        vm.RenameFolders.ShouldBeTrue();
        vm.FileTemplate.Template.Segments.ShouldBe(file.Segments);
        vm.FolderTemplate.Template.Segments.ShouldBe(folder.Segments);
    }

    [Fact]
    public void Restoring_settings_does_not_save_them_again()
    {
        var store = new InMemorySettingsStore(new AppSettings(Root, null, null, RenameFolders: true));

        Create(store);

        store.SaveCount.ShouldBe(0);
    }

    [Fact]
    public async Task A_successful_scan_remembers_the_folder_and_both_patterns()
    {
        var store = new InMemorySettingsStore();
        ScanFinds(2);
        var vm = Create(store);
        vm.WorkingFolder = Root;

        await vm.ScanCommand.ExecuteAsync(null);

        store.Current.LastFolder.ShouldBe(Root);
        store.Current.FileTemplate!.Segments.ShouldBe(vm.FileTemplate.Template.Segments);
        store.Current.FolderTemplate!.Segments.ShouldBe(vm.FolderTemplate.Template.Segments);
    }

    [Fact]
    public async Task A_scan_that_finds_nothing_does_not_replace_the_remembered_folder()
    {
        var store = new InMemorySettingsStore(new AppSettings(Root, null, null, false));
        ScanFinds(0);
        var vm = Create(store);
        vm.WorkingFolder = @"C:\Empty";

        await vm.ScanCommand.ExecuteAsync(null);

        store.Current.LastFolder.ShouldBe(Root);
    }

    [Fact]
    public async Task Preview_remembers_edited_patterns_and_the_folder_checkbox()
    {
        var store = new InMemorySettingsStore();
        ScanFinds(2);
        var vm = Create(store);
        vm.WorkingFolder = Root;
        await vm.ScanCommand.ExecuteAsync(null);
        vm.FileTemplate.SetTemplate(Template(new LiteralSegment("x")));
        vm.RenameFolders = true;

        vm.PreviewCommand.Execute(null);

        store.Current.FileTemplate!.Segments.ShouldBe([new LiteralSegment("x")]);
        store.Current.RenameFolders.ShouldBeTrue();
    }

    [Fact]
    public void SaveSettings_writes_the_current_state()
    {
        var store = new InMemorySettingsStore();
        var vm = Create(store);
        vm.WorkingFolder = Root;

        vm.SaveSettings();

        store.Current.LastFolder.ShouldBe(Root);
    }

    [Fact]
    public void An_empty_folder_box_is_remembered_as_nothing()
    {
        var store = new InMemorySettingsStore(new AppSettings(Root, null, null, false));
        var vm = Create(store);
        vm.WorkingFolder = "  ";

        vm.SaveSettings();

        store.Current.LastFolder.ShouldBeNull();
    }
}
