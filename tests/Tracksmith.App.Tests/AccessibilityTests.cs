using Avalonia;
using Avalonia.Automation;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using NSubstitute;
using Shouldly;
using Tracksmith.App.Services;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;
using Xunit;

namespace Tracksmith.App.Tests;

public class AccessibilityTests
{
    private const string Root = @"C:\M";

    private readonly IAudioFileScanner _scanner = Substitute.For<IAudioFileScanner>();
    private readonly IRenameExecutor _executor = Substitute.For<IRenameExecutor>();

    private static AudioFile File(string name, AudioTags tags) => new(Path.Combine(Root, name), name, tags);

    private async Task<(Views.MainWindow Window, MainWindowViewModel Vm)> OpenAsync(MainWindowState upTo)
    {
        var good = new AudioTags { Artist = "A", AlbumArtist = "A", Album = "Al", Title = "T", Year = 2020, TrackNumber = 1 };
        var files = new[] { File("a.mp3", good), File("b.mp3", good), File("c.mp3", good with { Title = null }) };
        _scanner.ScanAsync(Arg.Any<string>(), Arg.Any<IProgress<ScanProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ScanResult(Root, [new ScannedFolder(Root, files, [])], [])));
        var dialogs = Substitute.For<IDialogService>();
        dialogs.ConfirmAsync(Arg.Any<ConfirmationRequest>(), Arg.Any<CancellationToken>()).Returns(true);
        _executor.ExecuteAsync(Arg.Any<RenamePlan>(), Arg.Any<IProgress<RenameProgress>?>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult(new RenameResult([.. call.Arg<RenamePlan>().Items.Select((item, i) =>
                new RenameOutcome(item, i == 1 ? RenameStatus.Failed : item.IsUnchanged ? RenameStatus.Unchanged : RenameStatus.Renamed, i == 1 ? "In use." : null))])));
        var vm = new MainWindowViewModel(Substitute.For<IFolderPicker>(), _scanner, _executor, dialogs, new InMemorySettingsStore());
        var window = new Views.MainWindow { DataContext = vm };
        window.Show();
        vm.WorkingFolder = Root;
        if (upTo >= MainWindowState.Scanned)
        {
            await vm.ScanCommand.ExecuteAsync(null);
            vm.RenameFolders = true;
        }

        if (upTo >= MainWindowState.Previewed)
        {
            vm.PreviewCommand.Execute(null);
        }

        if (upTo >= MainWindowState.Completed)
        {
            await vm.ApproveCommand.ExecuteAsync(null);
        }

        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();
        return (window, vm);
    }

    private static string? NameOf(Control control) => ControlAutomationPeer.CreatePeerForElement(control).GetName();

    private static bool IsInteractive(Control c) =>
        c is Button or TextBox or CheckBox or ListBoxItem or MenuItem or ComboBox or Slider or ToggleButton
        || (c.Focusable && c.IsTabStop);

    private static IEnumerable<Control> InteractiveElements(Visual root) =>
        root.GetVisualDescendants().OfType<Control>().Where(c => c.IsEffectivelyVisible && c.IsEffectivelyEnabled && IsInteractive(c));

    [AvaloniaTheory]
    [InlineData(MainWindowState.Idle)]
    [InlineData(MainWindowState.Scanned)]
    [InlineData(MainWindowState.Previewed)]
    [InlineData(MainWindowState.Completed)]
    public async Task Every_interactive_element_has_an_automation_name(MainWindowState state)
    {
        var (window, _) = await OpenAsync(state);

        var elements = InteractiveElements(window).ToList();
        elements.ShouldNotBeEmpty();
        var unnamed = elements.Where(c => string.IsNullOrWhiteSpace(NameOf(c))).Select(c => $"{c.GetType().Name}#{c.Name}").ToList();
        unnamed.ShouldBeEmpty();
    }

    [AvaloniaFact]
    public async Task Row_status_icons_are_hidden_from_assistive_technology_and_the_row_reads_in_full()
    {
        var (window, _) = await OpenAsync(MainWindowState.Completed);

        var rows = window.GetVisualDescendants().OfType<ListBoxItem>().ToList();
        rows.Count.ShouldBeGreaterThan(2);
        foreach (var row in rows)
        {
            var name = NameOf(row)!;
            name.ShouldContain(((RenameRowViewModel)row.DataContext!).CurrentName);
            name.ShouldContain(((RenameRowViewModel)row.DataContext!).StatusText);
        }

        NameOf(rows.First(r => ((RenameRowViewModel)r.DataContext!).IsFailed))!.ShouldContain("In use.");
    }

    private static List<string> TabOrder(Views.MainWindow window, string firstName, int steps)
    {
        var order = new List<string>();
        window.GetVisualDescendants().OfType<Control>().First(c => c.Name == firstName).Focus();
        for (var i = 0; i < steps; i++)
        {
            order.Add(NameOf((Control)window.FocusManager!.GetFocusedElement()!)!);
            window.KeyPress(Key.Tab, RawInputModifiers.None, PhysicalKey.Tab, null);
        }

        return order;
    }

    [AvaloniaFact]
    public async Task Tab_moves_through_the_first_step_in_reading_order()
    {
        var (window, _) = await OpenAsync(MainWindowState.Idle);

        TabOrder(window, "ThemeToggle", 5).ShouldBe([
            Resources.Strings.ToggleTheme,
            Resources.Strings.WorkingFolder, Resources.Strings.Browse, Resources.Strings.Scan,
            Resources.Strings.ToggleTheme,
        ]);
    }

    [AvaloniaFact]
    public async Task Tab_moves_through_the_second_step_in_reading_order()
    {
        var (window, vm) = await OpenAsync(MainWindowState.Scanned);
        vm.FileTemplate.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.TrackNumber), new LiteralSegment(" "), new PlaceholderSegment(TagField.Title)]));
        vm.FolderTemplate.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.Album)]));
        Dispatcher.UIThread.RunJobs();
        window.UpdateLayout();

        var fileText = Resources.Strings.TemplateTextPart(Resources.Strings.FileName);
        var folderText = Resources.Strings.TemplateTextPart(Resources.Strings.FolderName);
        TabOrder(window, "ThemeToggle", 13).ShouldBe([
            Resources.Strings.ToggleTheme, Resources.Strings.ChangeFolder,
            fileText, fileText, fileText, Resources.Strings.InsertTag,
            Resources.Strings.ChangeFolderName,
            folderText, folderText, Resources.Strings.InsertTag,
            Resources.Strings.Preview,
            Resources.Strings.ToggleTheme, Resources.Strings.ChangeFolder,
        ]);
    }
}
