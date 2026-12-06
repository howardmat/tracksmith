using System.Globalization;
using System.Resources;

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

    private static string Format(string name, params object[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(name), args);

    private static string Get(string name) =>
        Manager.GetString(name, CultureInfo.CurrentUICulture) ?? throw new InvalidOperationException($"No text named {name}.");
}
