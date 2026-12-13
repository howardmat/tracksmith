using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using NSubstitute;
using Shouldly;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

public class PreviewResultsViewModelTests
{
    private static readonly string Root = Path.Combine(Path.GetTempPath(), "Music");

    private readonly IFolderPicker _picker = Substitute.For<IFolderPicker>();
    private readonly IAudioFileScanner _scanner = Substitute.For<IAudioFileScanner>();
    private readonly IRenameExecutor _executor = Substitute.For<IRenameExecutor>();
    private readonly IDialogService _dialogs = Substitute.For<IDialogService>();

    public PreviewResultsViewModelTests()
    {
        _dialogs.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>()).Returns(true);
        _executor.ExecuteAsync(Arg.Any<RenamePlan>(), Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(AllRenamed(call.Arg<RenamePlan>())));
    }

    private static RenameResult AllRenamed(RenamePlan plan) =>
        new([.. plan.Items.Select(i => new RenameOutcome(i, i.IsUnchanged ? RenameStatus.Unchanged : RenameStatus.Renamed))]);

    private static AudioTags Tags(string album, int track, string? title = "T") =>
        new() { Artist = "A", AlbumArtist = "A", Album = album, Title = title, Year = 2020, TrackNumber = track };

    private static AudioFile File(string folder, string name, AudioTags tags) => new(Path.Combine(folder, name), name, tags);

    private MainWindowViewModel Create() => new(_picker, _scanner, _executor, _dialogs, new InMemorySettingsStore());

    private async Task<MainWindowViewModel> PreviewedAsync(ScanResult scan, bool folders = false, Action<MainWindowViewModel>? configure = null)
    {
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>()).Returns(Task.FromResult(scan));
        var vm = Create();
        vm.WorkingFolder = Root;
        await ExecuteAsync(vm.ScanCommand);
        vm.RenameFolders = folders;
        configure?.Invoke(vm);
        vm.PreviewCommand.Execute(null);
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

    private static ScanResult TwoAlbums()
    {
        var one = Path.Combine(Root, "one");
        var two = Path.Combine(Root, "two");
        return new ScanResult(Root,
        [
            new ScannedFolder(one, [File(one, "a.mp3", Tags("Al1", 1)), File(one, "b.mp3", Tags("Al1", 2))], []),
            new ScannedFolder(two, [File(two, "c.mp3", Tags("Al2", 1))], []),
        ], []);
    }

    [Fact]
    public async Task Rows_appear_in_plan_order_with_each_folder_before_its_files()
    {
        var vm = await PreviewedAsync(TwoAlbums(), folders: true);

        vm.Rows.Select(r => r.CurrentName).ShouldBe(vm.Plan!.Items.Select(i => i.CurrentName));
        vm.Rows.Select(r => r.IsFolder).ShouldBe([true, false, false, true, false]);
        vm.Rows.Where(r => !r.IsFolder).ShouldAllBe(r => r.ProposedName.Length > 0);
    }

    [Fact]
    public async Task Rows_without_folder_renaming_hold_only_files()
    {
        var vm = await PreviewedAsync(TwoAlbums());

        vm.Rows.ShouldAllBe(r => !r.IsFolder);
        vm.Rows.Count.ShouldBe(3);
    }

    [Fact]
    public async Task Each_alert_kind_maps_to_one_bar_with_its_count()
    {
        var a = Path.Combine(Root, "a");
        var b = Path.Combine(Root, "b");
        var c = Path.Combine(Root, "c");
        var scan = new ScanResult(Root,
        [
            new ScannedFolder(a, [File(a, "1.mp3", Tags("Same", 1)), File(a, "2.mp3", Tags("Same", 1)), File(a, "3.mp3", Tags("Same", 2, title: null))], []),
            new ScannedFolder(b, [File(b, "1.mp3", Tags("Same", 1))], []),
            new ScannedFolder(c, [File(c, "1.mp3", new AudioTags())], []),
        ], []);

        var vm = await PreviewedAsync(scan, folders: true);

        var kinds = vm.Plan!.Alerts.Select(x => x.Kind).ToList();
        kinds.ShouldBe([RenameAlertKind.DuplicateFileNames, RenameAlertKind.MissingTags, RenameAlertKind.DuplicateFolderNames, RenameAlertKind.FoldersWithoutTags]);
        vm.AlertBars.Select(x => x.Kind).ShouldBe(kinds);
        vm.AlertBars.ShouldAllBe(x => x.IsOpen && x.Title.Length > 0 && x.Message.Length > 0);
        vm.AlertBars[0].Message.ShouldContain("1");
    }

    [Fact]
    public async Task An_empty_name_alert_gets_its_own_bar()
    {
        var vm = await PreviewedAsync(TwoAlbums(), configure: m => m.FileTemplate.SetTemplate(new NameTemplate([new LiteralSegment(".")])));

        vm.AlertBars.Select(x => x.Kind).ShouldContain(RenameAlertKind.EmptyNames);
    }

    [Fact]
    public async Task Closing_a_bar_closes_only_that_bar_and_leaves_rows_and_approve_unchanged()
    {
        var scan = TwoAlbums();
        var one = Path.Combine(Root, "one");
        scan = scan with { Folders = [scan.Folders[0] with { Files = [.. scan.Folders[0].Files, File(one, "z.mp3", Tags("Al1", 3, title: null))] }, scan.Folders[1]] };
        var vm = await PreviewedAsync(scan);
        vm.AlertBars.Count.ShouldBe(1);
        var reasons = vm.Rows.Select(r => r.Reason).ToList();
        var canApprove = vm.ApproveCommand.CanExecute(null);

        vm.AlertBars[0].IsOpen = false;

        vm.AlertBars[0].IsOpen.ShouldBeFalse();
        vm.Rows.Select(r => r.Reason).ShouldBe(reasons);
        reasons.ShouldContain(r => !string.IsNullOrEmpty(r));
        vm.ApproveCommand.CanExecute(null).ShouldBe(canApprove);
        canApprove.ShouldBeTrue();
    }

    [Fact]
    public async Task Closing_one_bar_leaves_the_others_open()
    {
        var a = Path.Combine(Root, "a");
        var scan = new ScanResult(Root,
            [new ScannedFolder(a, [File(a, "1.mp3", Tags("Al", 1)), File(a, "2.mp3", Tags("Al", 1)), File(a, "3.mp3", Tags("Al", 2, title: null))], [])], []);
        var vm = await PreviewedAsync(scan);
        vm.AlertBars.Count.ShouldBe(2);

        vm.AlertBars[0].IsOpen = false;

        vm.AlertBars[1].IsOpen.ShouldBeTrue();
    }

    [Fact]
    public async Task The_next_preview_shows_a_closed_alert_again_only_if_it_still_applies()
    {
        var a = Path.Combine(Root, "a");
        var scan = new ScanResult(Root,
            [new ScannedFolder(a, [File(a, "1.mp3", Tags("Al", 1)), File(a, "2.mp3", Tags("Al", 2, title: null))], [])], []);
        var vm = await PreviewedAsync(scan);
        vm.AlertBars.Single().Kind.ShouldBe(RenameAlertKind.MissingTags);
        vm.AlertBars[0].IsOpen = false;

        vm.PreviewCommand.Execute(null);
        vm.AlertBars.Single().IsOpen.ShouldBeTrue();

        // A pattern that needs no title no longer has missing tags, so the alert is gone.
        vm.FileTemplate.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.TrackNumber)]));
        vm.PreviewCommand.Execute(null);
        vm.AlertBars.ShouldBeEmpty();
    }

    [Fact]
    public async Task Cancel_in_the_dialog_renames_nothing()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        _dialogs.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>()).Returns(false);

        await ExecuteAsync(vm.ApproveCommand);

        await _executor.DidNotReceive().ExecuteAsync(Arg.Any<RenamePlan>(), Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>());
        vm.State.ShouldBe(MainWindowState.Previewed);
        vm.Result.ShouldBeNull();
    }

    [Fact]
    public async Task The_dialog_warns_that_renaming_cannot_be_undone_and_names_the_items()
    {
        ConfirmationRequest? request = null;
        var vm = await PreviewedAsync(TwoAlbums());
        _dialogs.ConfirmAsync(Arg.Do<ConfirmationRequest>(r => request = r), Arg.Any<CancellationToken>()).Returns(false);

        await ExecuteAsync(vm.ApproveCommand);

        request.ShouldNotBeNull();
        request.Title.ShouldContain("3");
        request.Message.ShouldContain("undone");
        request.ConfirmText.ShouldNotBeNullOrEmpty();
        request.CancelText.ShouldNotBeNullOrEmpty();
    }

    [Fact]
    public async Task Confirm_calls_the_executor_exactly_once_with_the_plan()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        var plan = vm.Plan;

        await ExecuteAsync(vm.ApproveCommand);

        await _executor.Received(1).ExecuteAsync(plan!, Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>());
        vm.State.ShouldBe(MainWindowState.Completed);
    }

    [Fact]
    public async Task The_state_is_confirming_while_the_dialog_is_open_and_renaming_while_the_executor_runs()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        var states = new List<MainWindowState>();
        var release = new TaskCompletionSource<RenameResult>();
        _dialogs.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>())
            .Returns(_ => { states.Add(vm.State); return Task.FromResult(true); });
        _executor.ExecuteAsync(Arg.Any<RenamePlan>(), Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(_ => { states.Add(vm.State); return release.Task; });

        var running = ((IAsyncRelayCommand)vm.ApproveCommand).ExecuteAsync(null);

        states.ShouldBe([MainWindowState.Confirming, MainWindowState.Renaming]);
        vm.ScanCommand.CanExecute(null).ShouldBeFalse();
        vm.ApproveCommand.CanExecute(null).ShouldBeFalse();
        release.SetResult(AllRenamed(vm.Plan!));
        await running;
        vm.State.ShouldBe(MainWindowState.Completed);
    }

    [Fact]
    public async Task Progress_from_the_executor_is_exposed_while_renaming()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        var release = new TaskCompletionSource<RenameResult>();
        IProgress<RenameProgress>? progress = null;
        _executor.ExecuteAsync(Arg.Any<RenamePlan>(), Arg.Do<IProgress<RenameProgress>?>(p => progress = p), Arg.Any<CancellationToken>())
            .Returns(release.Task);

        var running = ((IAsyncRelayCommand)vm.ApproveCommand).ExecuteAsync(null);
        progress!.Report(new RenameProgress(2, 3));
        await WaitUntilAsync(() => vm.RenameProgressValue == 2);

        vm.RenameProgressMaximum.ShouldBe(3);
        release.SetResult(AllRenamed(vm.Plan!));
        await running;
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 100 && !condition(); i++)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task Failed_outcomes_show_the_failed_status_and_the_reason()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        _executor.ExecuteAsync(Arg.Any<RenamePlan>(), Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new RenameResult(
            [
                .. call.Arg<RenamePlan>().Items.Select((item, i) => i == 1
                    ? new RenameOutcome(item, RenameStatus.Failed, "The file is open in another program.")
                    : new RenameOutcome(item, RenameStatus.Renamed)),
            ])));

        await ExecuteAsync(vm.ApproveCommand);

        vm.Rows[1].Status.ShouldBe(RowStatus.Failed);
        vm.Rows[1].Reason.ShouldBe("The file is open in another program.");
        vm.Rows[1].HasReason.ShouldBeTrue();
        vm.Rows[0].Status.ShouldBe(RowStatus.Renamed);
        vm.Rows[0].HasReason.ShouldBeFalse();
    }

    [Fact]
    public async Task Summary_counts_equal_the_outcomes()
    {
        var vm = await PreviewedAsync(TwoAlbums(), folders: true);
        _executor.ExecuteAsync(Arg.Any<RenamePlan>(), Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new RenameResult(
            [
                .. call.Arg<RenamePlan>().Items.Select((item, i) => i switch
                {
                    0 => new RenameOutcome(item, RenameStatus.Failed, "denied"),
                    1 => new RenameOutcome(item, RenameStatus.Unchanged),
                    _ => new RenameOutcome(item, RenameStatus.Renamed),
                }),
            ])));

        await ExecuteAsync(vm.ApproveCommand);

        var summary = vm.Result!.Summary;
        (summary.Renamed, summary.Failed, summary.Unchanged).ShouldBe((3, 1, 1));
        vm.IsSummaryBarOpen.ShouldBeTrue();
        vm.SummaryHasFailures.ShouldBeTrue();
        vm.SummaryMessage.ShouldNotBeNull().ShouldContain("3");
        vm.SummaryMessage.ShouldNotBeNull().ShouldContain("1 failed");
        vm.Rows.Count(r => r.Status == RowStatus.Renamed).ShouldBe(summary.Renamed);
        vm.Rows.Count(r => r.Status == RowStatus.Failed).ShouldBe(summary.Failed);
        vm.Rows.Count(r => r.Status == RowStatus.Unchanged).ShouldBe(summary.Unchanged);
    }

    [Fact]
    public async Task A_clean_run_is_not_a_failure_and_the_summary_bar_can_be_closed()
    {
        var vm = await PreviewedAsync(TwoAlbums());

        await ExecuteAsync(vm.ApproveCommand);

        vm.SummaryHasFailures.ShouldBeFalse();
        vm.IsSummaryBarOpen = false;
        vm.IsSummaryBarOpen.ShouldBeFalse();
    }

    [Fact]
    public async Task The_working_folder_follows_a_renamed_folder()
    {
        var scan = new ScanResult(Root, [new ScannedFolder(Root, [File(Root, "a.mp3", Tags("Al1", 1))], [])], []);
        var vm = await PreviewedAsync(scan, folders: true);
        var root = vm.Plan!.Items.First(i => i.Path == Root);
        root.IsUnchanged.ShouldBeFalse();

        await ExecuteAsync(vm.ApproveCommand);

        vm.WorkingFolder.ShouldBe(Path.Combine(Path.GetDirectoryName(Root)!, root.ProposedName));
    }
    [Fact]
    public async Task Approve_is_disabled_when_nothing_would_change()
    {
        var one = Path.Combine(Root, "one");
        var vm = await PreviewedAsync(new ScanResult(Root, [new ScannedFolder(one, [File(one, "01 T.mp3", Tags("Al1", 1))], [])], []));

        vm.Plan!.Changes.ShouldBeEmpty();
        vm.ApproveCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public void Approve_is_disabled_before_a_preview()
    {
        Create().ApproveCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task An_out_of_date_preview_keeps_its_rows_but_cannot_be_approved()
    {
        var vm = await PreviewedAsync(TwoAlbums());

        vm.FileTemplate.InsertTag(TagField.Artist);

        vm.State.ShouldBe(MainWindowState.Scanned);
        vm.Rows.Count.ShouldBe(3);
        vm.ApproveCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Scan_again_from_completed_starts_over()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        await ExecuteAsync(vm.ApproveCommand);
        vm.State.ShouldBe(MainWindowState.Completed);
        vm.ScanCommand.CanExecute(null).ShouldBeTrue();

        await ExecuteAsync(vm.ScanCommand);

        vm.State.ShouldBe(MainWindowState.Scanned);
        vm.Rows.ShouldBeEmpty();
        vm.AlertBars.ShouldBeEmpty();
        vm.Result.ShouldBeNull();
        vm.IsSummaryBarOpen.ShouldBeFalse();
    }

    [Fact]
    public async Task Rows_carry_a_reason_for_numbered_and_kept_names()
    {
        var a = Path.Combine(Root, "a");
        var scan = new ScanResult(Root,
            [new ScannedFolder(a, [File(a, "1.mp3", Tags("Al", 1)), File(a, "2.mp3", Tags("Al", 1)), File(a, "3.mp3", Tags("Al", 2, title: null))], [])], []);

        var vm = await PreviewedAsync(scan);

        vm.Rows.Select(r => r.Status).ShouldBe([RowStatus.None, RowStatus.Numbered, RowStatus.Kept]);
        vm.Rows[1].Reason.ShouldNotBeNullOrEmpty();
        vm.Rows[2].Reason.ShouldNotBeNullOrEmpty();
        vm.Rows[2].Reason.ShouldNotBeNull().ShouldContain("title");
    }

    private static void Edit(RenameRowViewModel row, string text)
    {
        row.BeginEditCommand.Execute(null);
        row.EditText = text;
        row.AcceptEditCommand.Execute(null);
    }

    [Fact]
    public async Task Beginning_an_edit_offers_the_new_name_without_its_extension()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        var row = vm.Rows[0];

        row.BeginEditCommand.Execute(null);

        row.IsEditing.ShouldBeTrue();
        row.EditText.ShouldBe(Path.GetFileNameWithoutExtension(vm.Plan!.Items[0].ProposedName));
        row.EditExtension.ShouldBe(".mp3");
    }

    [Fact]
    public async Task Accepting_an_edit_plans_again_with_the_typed_name()
    {
        var vm = await PreviewedAsync(TwoAlbums());

        Edit(vm.Rows[0], "My own name");

        vm.Plan!.Items[0].ProposedName.ShouldBe("My own name.mp3");
        vm.Rows[0].ProposedName.ShouldBe("My own name.mp3");
        vm.Rows[0].IsEditing.ShouldBeFalse();
        vm.State.ShouldBe(MainWindowState.Previewed);
    }

    [Fact]
    public async Task An_edited_name_that_clashes_shows_the_numbered_warning_and_an_alert()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        var first = Path.GetFileNameWithoutExtension(vm.Plan!.Items[0].ProposedName);

        Edit(vm.Rows[1], first);

        vm.Rows[1].Status.ShouldBe(RowStatus.Numbered);
        vm.Rows[1].ProposedName.ShouldBe($"{first} (2).mp3");
        vm.AlertBars.Select(x => x.Kind).ShouldContain(RenameAlertKind.DuplicateFileNames);
    }

    [Fact]
    public async Task Edits_to_different_rows_add_up()
    {
        var vm = await PreviewedAsync(TwoAlbums());

        Edit(vm.Rows[0], "One");
        Edit(vm.Rows[1], "Two");

        vm.Rows.Take(2).Select(r => r.ProposedName).ShouldBe(["One.mp3", "Two.mp3"]);
    }

    [Fact]
    public async Task Cancelling_an_edit_changes_nothing()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        var rows = vm.Rows;
        var before = vm.Rows[0].ProposedName;
        vm.Rows[0].BeginEditCommand.Execute(null);
        vm.Rows[0].EditText = "Never kept";

        vm.Rows[0].CancelEditCommand.Execute(null);

        vm.Rows[0].IsEditing.ShouldBeFalse();
        vm.Rows.ShouldBeSameAs(rows);
        vm.Rows[0].ProposedName.ShouldBe(before);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(" . ")]
    public async Task A_name_with_nothing_usable_cannot_be_accepted(string text)
    {
        var vm = await PreviewedAsync(TwoAlbums());
        vm.Rows[0].BeginEditCommand.Execute(null);

        vm.Rows[0].EditText = text;

        vm.Rows[0].AcceptEditCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Only_one_row_is_edited_at_a_time()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        vm.Rows[0].BeginEditCommand.Execute(null);

        vm.Rows[1].BeginEditCommand.Execute(null);

        vm.Rows[0].IsEditing.ShouldBeFalse();
        vm.Rows[1].IsEditing.ShouldBeTrue();
    }

    [Fact]
    public async Task A_folder_row_can_be_edited_too()
    {
        var vm = await PreviewedAsync(TwoAlbums(), folders: true);

        Edit(vm.Rows[0], "Best of");

        vm.Rows[0].IsFolder.ShouldBeTrue();
        vm.Rows[0].ProposedName.ShouldBe("Best of");
        vm.Rows[0].EditExtension.ShouldBeEmpty();
    }

    [Fact]
    public async Task Approving_renames_with_the_edited_names()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        Edit(vm.Rows[0], "My own name");

        await ExecuteAsync(vm.ApproveCommand);

        await _executor.Received().ExecuteAsync(
            Arg.Is<RenamePlan>(p => p.Items[0].ProposedName == "My own name.mp3"), Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Changing_a_pattern_and_previewing_again_drops_the_edits()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        Edit(vm.Rows[0], "My own name");

        vm.FileTemplate.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.Title)]));
        vm.PreviewCommand.Execute(null);

        vm.Rows.ShouldNotContain(r => r.ProposedName == "My own name.mp3");
    }

    [Fact]
    public async Task Changing_the_folder_option_and_previewing_again_drops_the_edits()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        Edit(vm.Rows[0], "My own name");

        vm.RenameFolders = true;
        vm.PreviewCommand.Execute(null);

        vm.Rows.ShouldNotContain(r => r.ProposedName == "My own name.mp3");
    }

    [Fact]
    public async Task Scanning_again_drops_the_edits()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        Edit(vm.Rows[0], "My own name");

        await ExecuteAsync(vm.ScanCommand);
        vm.PreviewCommand.Execute(null);

        vm.Rows.ShouldNotContain(r => r.ProposedName == "My own name.mp3");
    }

    [Fact]
    public async Task Rows_cannot_be_edited_once_the_preview_is_out_of_date()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        vm.Rows[0].IsEditable.ShouldBeTrue();
        vm.Rows[0].BeginEditCommand.Execute(null);

        vm.RenameFolders = true;

        vm.Rows[0].IsEditing.ShouldBeFalse();
        vm.Rows[0].IsEditable.ShouldBeFalse();
        vm.Rows[0].BeginEditCommand.CanExecute(null).ShouldBeFalse();
    }

    [Fact]
    public async Task Result_rows_cannot_be_edited()
    {
        var vm = await PreviewedAsync(TwoAlbums());
        await ExecuteAsync(vm.ApproveCommand);

        vm.Rows.ShouldAllBe(r => !r.IsEditable);
    }
}
