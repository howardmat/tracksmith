using System.Globalization;
using System.Resources;
using Tracksmith.App.ViewModels;
using Tracksmith.Core;

namespace Tracksmith.App.Resources;

/// <summary>User-facing text of the app, read from <c>Strings.resx</c>. Views bind to the properties with <c>x:Static</c>.</summary>
internal static class Strings
{
    private static readonly ResourceManager Manager = new("Tracksmith.App.Resources.Strings", typeof(Strings).Assembly);

    public static string TemplatePlaceholder => Get(nameof(TemplatePlaceholder));

    public static string InsertTag => Get(nameof(InsertTag));

    public static string WorkingFolder => Get(nameof(WorkingFolder));

    public static string FolderPathPlaceholder => Get(nameof(FolderPathPlaceholder));

    public static string Browse => Get(nameof(Browse));

    public static string ChangeButton => Get(nameof(ChangeButton));

    public static string ChangeFolder => Get(nameof(ChangeFolder));

    public static string ChangePatterns => Get(nameof(ChangePatterns));

    public static string ToggleTheme => Get(nameof(ToggleTheme));

    public static string FormatFiles => Get(nameof(FormatFiles));

    public static string FormatFolders => Get(nameof(FormatFolders));

    public static string Scan => Get(nameof(Scan));

    public static string CancelScan => Get(nameof(CancelScan));

    public static string Preview => Get(nameof(Preview));

    public static string FileName => Get(nameof(FileName));

    public static string FolderName => Get(nameof(FolderName));

    public static string ChangeFolderName => Get(nameof(ChangeFolderName));

    public static string NoAudioTitle => Get(nameof(NoAudioTitle));

    public static string PreviewOutOfDateTitle => Get(nameof(PreviewOutOfDateTitle));

    public static string PreviewOutOfDateMessage => Get(nameof(PreviewOutOfDateMessage));

    public static string ScanCancelled => Get(nameof(ScanCancelled));

    public static string GuidanceIdle => Get(nameof(GuidanceIdle));

    public static string GuidanceNoFiles => Get(nameof(GuidanceNoFiles));

    public static string GuidanceScanned => Get(nameof(GuidanceScanned));

    public static string PatternRequiredFile => Get(nameof(PatternRequiredFile));

    public static string PatternRequiredFolder => Get(nameof(PatternRequiredFolder));

    public static string NothingWillBeRenamed => Get(nameof(NothingWillBeRenamed));

    public static string TemplateTextPart(string label) => Format(nameof(TemplateTextPart), label);

    public static string RowNewName(string name) => Format(nameof(RowNewName), name);

    public static string RemoveChip(string tagName) => Format(nameof(RemoveChip), tagName);

    public static string NoAudioMessage(string folder) => Format(nameof(NoAudioMessage), folder);

    public static string FolderNotFound(string folder) => Format(nameof(FolderNotFound), folder);

    public static string FolderNotReadable(string folder) => Format(nameof(FolderNotReadable), folder);

    public static string ScanningProgress(int audioFilesRead) => Format(nameof(ScanningProgress), AudioFiles(audioFilesRead));

    public static string ScanSummary(int audioFiles, int folders) => Format(nameof(ScanSummary), AudioFiles(audioFiles), Folders(folders));

    public static string WillBeRenamed(string what) => Format(nameof(WillBeRenamed), what);

    public static string ListAnd(string first, string second) => Format(nameof(ListAnd), first, second);

    public static string AudioFiles(int count) => Format(count == 1 ? "AudioFileOne" : "AudioFileMany", count);

    public static string Folders(int count) => Format(count == 1 ? "FolderOne" : "FolderMany", count);

    public static string KeepsCurrentName => Get(nameof(KeepsCurrentName));

    public static string EditName => Get(nameof(EditName));

    public static string AcceptEdit => Get(nameof(AcceptEdit));

    public static string CancelEdit => Get(nameof(CancelEdit));

    public static string ReasonEmptyName => Get(nameof(ReasonEmptyName));

    public static string DialogMessage => Get(nameof(DialogMessage));

    public static string DialogDetail => Get(nameof(DialogDetail));

    public static string DialogRename => Get(nameof(DialogRename));

    public static string DialogCancel => Get(nameof(DialogCancel));

    public static string ApproveAndRename => Get(nameof(ApproveAndRename));

    public static string ResultsGuidance => Get(nameof(ResultsGuidance));

    public static string ScanAgain => Get(nameof(ScanAgain));

    public static string CurrentName => Get(nameof(CurrentName));

    public static string NewName => Get(nameof(NewName));

    public static string Status => Get(nameof(Status));

    public static string SummaryTitle => Get(nameof(SummaryTitle));

    public static string SummaryFailedHint => Get(nameof(SummaryFailedHint));

    public static string ReasonNumbered(bool folder) => Get(folder ? "ReasonNumberedFolder" : "ReasonNumberedFile");

    public static string ReasonMissingTags(string fields) => Format(nameof(ReasonMissingTags), fields);

    public static string ReasonNoTaggedFiles(string fields) => Format(nameof(ReasonNoTaggedFiles), fields);

    public static string StatusLabel(RowStatus status) => Get($"Status{status}");

    public static string AlertTitle(RenameAlertKind kind) => Get($"Alert{AlertKey(kind)}Title");

    public static string AlertMessage(RenameAlertKind kind, int count) => Format($"Alert{AlertKey(kind)}{(count == 1 ? "One" : "Many")}", count);

    public static string DialogTitle(string items) => Format(nameof(DialogTitle), items);

    public static string RenamingItems(string items) => Format(nameof(RenamingItems), items);

    public static string SummaryMessage(RenameSummary summary) =>
        Format(nameof(SummaryMessage), summary.Renamed, summary.Renamed + summary.Failed, summary.Failed, summary.Unchanged);

    private static string AlertKey(RenameAlertKind kind) => kind switch
    {
        RenameAlertKind.DuplicateFileNames => "DuplicateFiles",
        RenameAlertKind.MissingTags => "MissingTags",
        RenameAlertKind.DuplicateFolderNames => "DuplicateFolders",
        RenameAlertKind.FoldersWithoutTags => "NoFolderTags",
        _ => "EmptyNames",
    };

    private static string Format(string name, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(name), args);

    private static string Get(string name) =>
        Manager.GetString(name, CultureInfo.CurrentUICulture) ?? throw new InvalidOperationException($"No text named {name}.");
}
