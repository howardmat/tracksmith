using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Tracksmith.App.Resources;
using Tracksmith.App.Services;
using Tracksmith.Core;

namespace Tracksmith.App.ViewModels;

/// <summary>
/// The main screen. <see cref="State"/> is the single source of truth for what is showing and which commands
/// are enabled: the scan, the preview list, the approval dialog, the rename and its results all hang off it.
/// </summary>
public partial class MainWindowViewModel : ObservableObject
{
    private readonly IFolderPicker _folderPicker;
    private readonly IAudioFileScanner _scanner;
    private readonly IRenameExecutor _executor;
    private readonly IDialogService _dialogs;
    private readonly ISettingsStore _settings;
    private ScanResult? _scan;
    private readonly Dictionary<string, string> _nameEdits = new(StringComparer.OrdinalIgnoreCase);

    [ObservableProperty]
    private string _title = "Tracksmith";

    [NotifyCanExecuteChangedFor(nameof(ScanCommand))]
    [ObservableProperty]
    private string _workingFolder = string.Empty;

    [NotifyPropertyChangedFor(nameof(IsPatternSectionVisible), nameof(IsStatusHintVisible), nameof(IsPatternCardVisible), nameof(IsScanCollapsed), nameof(IsPatternsCollapsed), nameof(GuidanceText), nameof(IsScanning), nameof(IsApproveVisible), nameof(IsRenaming), nameof(IsCompleted))]
    [NotifyCanExecuteChangedFor(nameof(ScanCommand), nameof(PreviewCommand), nameof(BrowseCommand), nameof(ApproveCommand), nameof(EditFolderCommand), nameof(EditPatternsCommand))]
    [ObservableProperty]
    private MainWindowState _state = MainWindowState.Idle;

    [NotifyPropertyChangedFor(nameof(IsScanCollapsed), nameof(IsPatternCardVisible), nameof(IsListVisible), nameof(IsApproveVisible), nameof(HasAlertBars), nameof(GuidanceText))]
    [ObservableProperty]
    private bool _isEditingFolder;

    [NotifyPropertyChangedFor(nameof(IsPatternsCollapsed), nameof(IsListVisible), nameof(IsApproveVisible), nameof(HasAlertBars), nameof(GuidanceText))]
    [ObservableProperty]
    private bool _isEditingPatterns;

    [ObservableProperty]
    private ThemeVariant _requestedTheme = ThemeVariant.Default;

    [ObservableProperty]
    private string _fileFormatSummary = string.Empty;

    [NotifyPropertyChangedFor(nameof(HasFolderFormatSummary))]
    [ObservableProperty]
    private string _folderFormatSummary = string.Empty;

    [ObservableProperty]
    private string? _errorMessage;

    [NotifyPropertyChangedFor(nameof(IsStatusHintVisible))]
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
    [NotifyCanExecuteChangedFor(nameof(ApproveCommand))]
    [ObservableProperty]
    private RenamePlan? _plan;

    [NotifyPropertyChangedFor(nameof(IsListVisible), nameof(IsApproveVisible), nameof(HasAlertBars))]
    [ObservableProperty]
    private IReadOnlyList<RenameRowViewModel> _rows = [];

    [NotifyPropertyChangedFor(nameof(HasAlertBars))]
    [ObservableProperty]
    private IReadOnlyList<AlertBarViewModel> _alertBars = [];

    [ObservableProperty]
    private RenameResult? _result;

    [ObservableProperty]
    private bool _isSummaryBarOpen;

    [ObservableProperty]
    private bool _summaryHasFailures;

    [ObservableProperty]
    private string? _summaryMessage;

    [ObservableProperty]
    private int _renameProgressValue;

    [ObservableProperty]
    private int _renameProgressMaximum = 1;

    /// <summary>Initializes the screen with the folder and patterns remembered from last time, or useful defaults on a first run.</summary>
    public MainWindowViewModel(IFolderPicker folderPicker, IAudioFileScanner scanner, IRenameExecutor executor, IDialogService dialogs, ISettingsStore settings)
    {
        _folderPicker = folderPicker;
        _scanner = scanner;
        _executor = executor;
        _dialogs = dialogs;
        _settings = settings;
        FileTemplate = new TemplateEditorViewModel(Strings.FileName);
        FolderTemplate = new TemplateEditorViewModel(Strings.FolderName);
        var saved = settings.Load();
        FileTemplate.SetTemplate(saved.FileTemplate ?? AppSettings.DefaultFileTemplate);
        FolderTemplate.SetTemplate(saved.FolderTemplate ?? AppSettings.DefaultFolderTemplate);
        WorkingFolder = saved.LastFolder ?? string.Empty;
        RenameFolders = saved.RenameFolders;
        RequestedTheme = saved.DarkMode switch { true => ThemeVariant.Dark, false => ThemeVariant.Light, null => ThemeVariant.Default };
        FileTemplate.TemplateChanged += (_, _) => OnPatternChanged();
        FolderTemplate.TemplateChanged += (_, _) => OnPatternChanged();
    }

    /// <summary>Gets the editor for the file name pattern.</summary>
    public TemplateEditorViewModel FileTemplate { get; }

    /// <summary>Gets the editor for the folder name pattern; used only when <see cref="RenameFolders"/> is on.</summary>
    public TemplateEditorViewModel FolderTemplate { get; }

    /// <summary>Gets whether the pattern editors and the Preview button show: from the first successful scan on.</summary>
    public bool IsPatternSectionVisible => State is not (MainWindowState.Idle or MainWindowState.Scanning or MainWindowState.NoFiles);

    /// <summary>Gets whether the folder step shows only its summary: once files are found, until the user chooses to change the folder.</summary>
    public bool IsScanCollapsed => IsPatternSectionVisible && !IsEditingFolder;

    /// <summary>Gets whether the patterns step shows only a summary of the formats: once previewed, until the user chooses to edit them.</summary>
    public bool IsPatternsCollapsed => State is MainWindowState.Previewed or MainWindowState.Confirming or MainWindowState.Renaming or MainWindowState.Completed && !IsEditingPatterns;

    /// <summary>Gets whether the summary has a line for the folder pattern: only when folders are being renamed.</summary>
    public bool HasFolderFormatSummary => FolderFormatSummary.Length > 0;

    /// <summary>Gets whether the status line shows under the folder box: only when it is not the scan summary, which the folded panel already shows.</summary>
    public bool IsStatusHintVisible => !string.IsNullOrEmpty(StatusMessage) && !IsPatternSectionVisible;

    /// <summary>Gets whether the pattern panel shows: from the first scan on, except while the folder is being changed.</summary>
    public bool IsPatternCardVisible => IsPatternSectionVisible && !IsEditingFolder;

    /// <summary>Gets whether the list of rows shows: from the first preview until the next scan, except while a step above it is being changed.</summary>
    public bool IsListVisible => Rows.Count > 0 && !IsEditingFolder && !IsEditingPatterns;

    /// <summary>Gets whether any alert bars are listed, open or closed, and the list they belong to shows.</summary>
    public bool HasAlertBars => AlertBars.Count > 0 && IsListVisible;

    /// <summary>Gets whether the footer offers Approve: while a preview is showing, even a stale one that cannot be approved.</summary>
    public bool IsApproveVisible => IsListVisible && State is MainWindowState.Scanned or MainWindowState.Previewed or MainWindowState.Confirming;

    /// <summary>Gets whether the footer shows the rename progress bar.</summary>
    public bool IsRenaming => State == MainWindowState.Renaming;

    /// <summary>Gets whether the rename has finished.</summary>
    public bool IsCompleted => State == MainWindowState.Completed;

    /// <summary>Gets whether a scan is running.</summary>
    public bool IsScanning => State == MainWindowState.Scanning;

    /// <summary>Gets the line of guidance or summary that belongs to the current state, shown where the list will go.</summary>
    public string? GuidanceText => State switch
    {
        _ when IsEditingFolder => Strings.GuidanceIdle,
        _ when IsEditingPatterns => Strings.GuidanceScanned,
        MainWindowState.Idle => Strings.GuidanceIdle,
        MainWindowState.NoFiles => Strings.GuidanceNoFiles,
        MainWindowState.Scanned => Strings.GuidanceScanned,
        MainWindowState.Previewed or MainWindowState.Confirming when Plan is not null => PreviewSummary(Plan),
        MainWindowState.Renaming when Plan is not null => Strings.RenamingItems(ItemsText(Plan)),
        MainWindowState.Completed => Strings.ResultsGuidance,
        _ => null,
    };

    // Paths pasted from Explorer or a shell often carry quotes.
    private string CleanFolder => WorkingFolder.Trim().Trim('"');

    /// <summary>Remembers the folder and both patterns for the next session (Q18). The window also calls this as it closes.</summary>
    public void SaveSettings() => _settings.Save(new AppSettings(
        CleanFolder.Length == 0 ? null : CleanFolder, FileTemplate.Template, FolderTemplate.Template, RenameFolders, DarkMode));

    private bool? DarkMode => RequestedTheme.Equals(ThemeVariant.Dark) ? true : RequestedTheme.Equals(ThemeVariant.Light) ? false : null;

    private bool CanScan() => !string.IsNullOrWhiteSpace(WorkingFolder)
        && State is not (MainWindowState.Scanning or MainWindowState.Confirming or MainWindowState.Renaming);

    private bool CanBrowse() => State is not (MainWindowState.Scanning or MainWindowState.Confirming or MainWindowState.Renaming);

    private bool CanApprove() => State == MainWindowState.Previewed && Plan?.Changes.Any() == true;

    private bool CanPreview() => State is MainWindowState.Scanned or MainWindowState.Previewed;

    private bool CanEditFolder() => State is MainWindowState.Scanned or MainWindowState.Previewed or MainWindowState.Completed;

    private bool CanEditPatterns() => State == MainWindowState.Previewed;

    [RelayCommand]
    private void ToggleTheme(ThemeVariant? showing)
    {
        RequestedTheme = Equals(showing, ThemeVariant.Dark) ? ThemeVariant.Light : ThemeVariant.Dark;
        SaveSettings();
    }

    [RelayCommand(CanExecute = nameof(CanEditFolder))]
    private void EditFolder() => IsEditingFolder = true;

    [RelayCommand(CanExecute = nameof(CanEditPatterns))]
    private void EditPatterns() => IsEditingPatterns = true;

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
        var path = CleanFolder;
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

        SaveSettings();
        _nameEdits.Clear();
        Plan = BuildPlan(_scan);
        FileFormatSummary = FileTemplate.Template.ToDisplayString();
        FolderFormatSummary = RenameFolders ? FolderTemplate.Template.ToDisplayString() : string.Empty;
        IsEditingPatterns = false;
        ShowPlan(Plan);
        IsPreviewOutOfDate = false;
        IsOutOfDateBarOpen = false;
        State = MainWindowState.Previewed;
    }

    [RelayCommand(CanExecute = nameof(CanApprove))]
    private async Task ApproveAsync(CancellationToken cancellationToken)
    {
        if (Plan is not { } plan || _scan is not { } scan)
        {
            return;
        }

        State = MainWindowState.Confirming;
        if (!await ConfirmAsync(plan, cancellationToken))
        {
            State = MainWindowState.Previewed;
            return;
        }

        RenameProgressValue = 0;
        RenameProgressMaximum = Math.Max(1, plan.Changes.Count());
        State = MainWindowState.Renaming;
        var progress = new Progress<RenameProgress>(report =>
        {
            RenameProgressMaximum = Math.Max(1, report.Total);
            RenameProgressValue = report.Completed;
        });
        ShowResult(scan, await _executor.ExecuteAsync(plan, progress, cancellationToken));
    }

    private async Task<bool> ConfirmAsync(RenamePlan plan, CancellationToken cancellationToken)
    {
        var request = new ConfirmationRequest(Strings.DialogTitle(ItemsText(plan)), Strings.DialogMessage, Strings.DialogDetail, Strings.DialogRename, Strings.DialogCancel);
        try
        {
            return await _dialogs.ConfirmAsync(request, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return false;
        }
    }

    // Closed alerts come back here, because every Preview builds fresh bars from the plan: only alerts that
    // still apply return (A3).
    private void ShowPlan(RenamePlan plan)
    {
        var hasFolders = plan.Items.Any(item => item.Kind == RenameItemKind.Folder);
        Rows = [.. plan.Items.Select(item => Editable(new RenameRowViewModel(item, null, hasFolders, isEditable: true)))];
        AlertBars = [.. plan.Alerts.Select(alert => new AlertBarViewModel(alert))];
    }

    private RenamePlan BuildPlan(ScanResult scan) =>
        RenamePlanner.Plan(scan, FileTemplate.Template, RenameFolders ? FolderTemplate.Template : null, _nameEdits);

    private RenameRowViewModel Editable(RenameRowViewModel row)
    {
        row.EditStarted += (_, _) => CancelOtherEdits(row);
        row.EditAccepted += (_, text) => ApplyEdit(row.Path, text);
        return row;
    }

    private void CancelOtherEdits(RenameRowViewModel editing)
    {
        foreach (var row in Rows.Where(r => r != editing))
        {
            row.CancelEdit();
        }
    }

    // Plans again with the typed name so clashes and warnings show up at once.
    private void ApplyEdit(string path, string text)
    {
        if (_scan is not { } scan)
        {
            return;
        }

        _nameEdits[path] = text;
        Plan = BuildPlan(scan);
        ShowPlan(Plan);
    }

    partial void OnStateChanged(MainWindowState value)
    {
        // Only a current preview can be edited: not a stale one, nor while approving or renaming.
        foreach (var row in Rows)
        {
            row.IsEditable = value == MainWindowState.Previewed;
        }
    }

    private void ShowResult(ScanResult scan, RenameResult result)
    {
        var hasFolders = result.Outcomes.Any(o => o.Item.Kind == RenameItemKind.Folder);
        Result = result;
        Rows = [.. result.Outcomes.Select(o => new RenameRowViewModel(o.Item, o, hasFolders))];
        AlertBars = [];
        SummaryHasFailures = result.Summary.Failed > 0;
        SummaryMessage = SummaryText(result.Summary);
        IsSummaryBarOpen = true;
        // Q15: the working folder may itself have been renamed.
        WorkingFolder = result.CurrentPathOf(scan.RootPath);
        SaveSettings();
        State = MainWindowState.Completed;
    }

    private static string SummaryText(RenameSummary summary) =>
        summary.Failed > 0 ? $"{Strings.SummaryMessage(summary)} {Strings.SummaryFailedHint}" : Strings.SummaryMessage(summary);

    partial void OnRenameFoldersChanged(bool value) => OnPatternChanged();

    private void BeginScan()
    {
        _scan = null;
        _nameEdits.Clear();
        IsEditingFolder = false;
        IsEditingPatterns = false;
        Plan = null;
        Rows = [];
        AlertBars = [];
        Result = null;
        IsSummaryBarOpen = false;
        SummaryMessage = null;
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
        IsEditingFolder = false;
        SaveSettings();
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
            // The stale plan and its rows are kept, shown dimmed, until the next Preview.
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

    private static string PreviewSummary(RenamePlan plan) =>
        plan.Changes.Any() ? Strings.WillBeRenamed(ItemsText(plan)) : Strings.NothingWillBeRenamed;

    private static string ItemsText(RenamePlan plan)
    {
        var changes = plan.Changes.ToList();
        var files = changes.Count(item => item.Kind == RenameItemKind.File);
        var folders = changes.Count(item => item.Kind == RenameItemKind.Folder);
        return (files, folders) switch
        {
            (_, 0) => Strings.AudioFiles(files),
            (0, _) => Strings.Folders(folders),
            _ => Strings.ListAnd(Strings.AudioFiles(files), Strings.Folders(folders)),
        };
    }
}
