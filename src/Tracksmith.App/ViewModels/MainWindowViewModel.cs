using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tracksmith.App.Resources;
using Tracksmith.App.Services;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>
/// The main screen. <see cref="State"/> is the single source of truth for what is showing and which commands
/// are enabled; Phase 6 adds the preview list, approval and the rename on top of it.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly IFolderPicker _folderPicker;
    private readonly IAudioFileScanner _scanner;
    private ScanResult? _scan;

    [ObservableProperty]
    private string _title = "Tracksmith";

    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [ObservableProperty]
    private string _workingFolder = string.Empty;

    [NotifyPropertyChangedFor(nameof(IsPatternSectionVisible), nameof(GuidanceText), nameof(IsScanning))]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand), nameof(PreviewCommand), nameof(BrowseCommand))]
    [ObservableProperty]
    private MainWindowState _state = MainWindowState.Idle;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private string? _statusMessage;

    [ObservableProperty]
    private string? _scanProgressText;

    [ObservableProperty]
    private string? _noFilesMessage;

    [ObservableProperty]
    private bool _isNoFilesBarOpen;

    [ObservableProperty]
    private bool _renameFolders;

    [ObservableProperty]
    private string? _patternError;

    [ObservableProperty]
    private bool _isPreviewOutOfDate;

    [ObservableProperty]
    private bool _isOutOfDateBarOpen;

    [NotifyPropertyChangedFor(nameof(GuidanceText))]
    [ObservableProperty]
    private RenamePlan? _plan;

    /// <summary>Initializes the screen with the file and folder patterns set to useful defaults.</summary>
    public MainWindowViewModel(IFolderPicker folderPicker, IAudioFileScanner scanner)
    {
        _folderPicker = folderPicker;
        _scanner = scanner;
        FileTemplate = new TemplateEditorViewModel(Strings.FileName);
        FolderTemplate = new TemplateEditorViewModel(Strings.FolderName);
        FileTemplate.SetTemplate(new NameTemplate([new PlaceholderSegment(TagField.TrackNumber), new LiteralSegment(" "), new PlaceholderSegment(TagField.Title)]));
        FolderTemplate.SetTemplate(new NameTemplate(
            [new PlaceholderSegment(TagField.AlbumArtist), new LiteralSegment(" - "), new PlaceholderSegment(TagField.Album), new LiteralSegment(" ("), new PlaceholderSegment(TagField.Year), new LiteralSegment(")")]));
        FileTemplate.TemplateChanged += (_, _) => OnPatternChanged();
        FolderTemplate.TemplateChanged += (_, _) => OnPatternChanged();
    }

    /// <summary>Gets the editor for the file name pattern.</summary>
    public TemplateEditorViewModel FileTemplate { get; }

    /// <summary>Gets the editor for the folder name pattern; used only when <see cref="RenameFolders"/> is on.</summary>
    public TemplateEditorViewModel FolderTemplate { get; }

    /// <summary>Gets whether the pattern editors and the Preview button show: from the first successful scan on.</summary>
    public bool IsPatternSectionVisible => State is not (MainWindowState.Idle or MainWindowState.Scanning or MainWindowState.NoFiles);

    /// <summary>Gets whether a scan is running.</summary>
    public bool IsScanning => State == MainWindowState.Scanning;

    /// <summary>Gets the line of guidance or summary that belongs to the current state, shown where the list will go.</summary>
    public string? GuidanceText => State switch
    {
        MainWindowState.Idle => Strings.GuidanceIdle,
        MainWindowState.NoFiles => Strings.GuidanceNoFiles,
        MainWindowState.Scanned => Strings.GuidanceScanned,
        MainWindowState.Previewed when Plan is not null => PreviewSummary(Plan),
        _ => null,
    };

    private bool CanScan() => !string.IsNullOrWhiteSpace(WorkingFolder)
        && State is not (MainWindowState.Scanning or MainWindowState.Confirming or MainWindowState.Renaming);

    private bool CanBrowse() => State is not MainWindowState.Scanning;

    private bool CanPreview() => State is MainWindowState.Scanned or MainWindowState.Previewed;

    [RelayCommand(CanExecute = nameof(CanBrowse))]
    private async Task BrowseAsync(CancellationToken cancellationToken)
    {
        var folder = await _folderPicker.PickFolderAsync(cancellationToken);
        if (folder is not null)
        {
            WorkingFolder = folder;
        }
    }

    [RelayCommand(CanExecute = nameof(CanScan), IncludeCancelCommand = true)]
    private async Task ScanAsync(CancellationToken cancellationToken)
    {
        // Paths pasted from Explorer or a shell often carry quotes.
        var path = WorkingFolder.Trim().Trim('"');
        BeginScan();
        try
        {
            var progress = new Progress<ScanProgress>(report =>
            {
                if (State == MainWindowState.Scanning)
                {
                    ScanProgressText = Strings.ScanningProgress(report.AudioFilesRead);
                }
            });
            EndScan(path, await _scanner.ScanAsync(path, progress, cancellationToken));
        }
        catch (OperationCanceledException)
        {
            Stop(status: Strings.ScanCancelled);
        }
        catch (DirectoryNotFoundException)
        {
            Stop(error: Strings.FolderNotFound(path));
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            Stop(error: Strings.FolderNotReadable(path));
        }
    }

    [RelayCommand(CanExecute = nameof(CanPreview))]
    private void Preview()
    {
        PatternError = ValidatePatterns();
        if (PatternError is not null || _scan is null)
        {
            return;
        }

        Plan = RenamePlanner.Plan(_scan, FileTemplate.Template, RenameFolders ? FolderTemplate.Template : null);
        IsPreviewOutOfDate = false;
        IsOutOfDateBarOpen = false;
        State = MainWindowState.Previewed;
    }

    partial void OnRenameFoldersChanged(bool value) => OnPatternChanged();

    private void BeginScan()
    {
        _scan = null;
        Plan = null;
        ErrorMessage = null;
        StatusMessage = null;
        ScanProgressText = null;
        PatternError = null;
        IsNoFilesBarOpen = false;
        IsPreviewOutOfDate = false;
        IsOutOfDateBarOpen = false;
        State = MainWindowState.Scanning;
    }

    private void EndScan(string path, ScanResult result)
    {
        ScanProgressText = null;
        if (result.AudioFileCount == 0)
        {
            NoFilesMessage = Strings.NoAudioMessage(path);
            IsNoFilesBarOpen = true;
            State = MainWindowState.NoFiles;
            return;
        }

        _scan = result;
        StatusMessage = Strings.ScanSummary(result.AudioFileCount, result.Folders.Count(folder => folder.Files.Count > 0));
        State = MainWindowState.Scanned;
    }

    private void Stop(string? status = null, string? error = null)
    {
        ScanProgressText = null;
        StatusMessage = status;
        ErrorMessage = error;
        State = MainWindowState.Idle;
    }

    private void OnPatternChanged()
    {
        PatternError = null;
        if (State == MainWindowState.Previewed)
        {
            // The stale plan is kept so Phase 6 can still show it greyed out until the next Preview.
            IsPreviewOutOfDate = true;
            IsOutOfDateBarOpen = true;
            State = MainWindowState.Scanned;
        }
    }

    private string? ValidatePatterns()
    {
        if (FileTemplate.IsEmpty)
        {
            return Strings.PatternRequiredFile;
        }

        return RenameFolders && FolderTemplate.IsEmpty ? Strings.PatternRequiredFolder : null;
    }

    private static string PreviewSummary(RenamePlan plan)
    {
        var changes = plan.Changes.ToList();
        var files = changes.Count(item => item.Kind == RenameItemKind.File);
        var folders = changes.Count(item => item.Kind == RenameItemKind.Folder);
        return (files, folders) switch
        {
            (0, 0) => Strings.NothingWillBeRenamed,
            (_, 0) => Strings.WillBeRenamed(Strings.AudioFiles(files)),
            (0, _) => Strings.WillBeRenamed(Strings.Folders(folders)),
            _ => Strings.WillBeRenamed(Strings.ListAnd(Strings.AudioFiles(files), Strings.Folders(folders))),
        };
    }
}
