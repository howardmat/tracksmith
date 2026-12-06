namespace Tracksmith.Core;

/// <summary>Counts the problems in a list of planned items.</summary>
internal static class RenameAlerts
{
    public static IReadOnlyList<RenameAlert> From(IReadOnlyList<RenameItem> items) =>
        [
            .. new[]
            {
                Count(items, RenameAlertKind.DuplicateFileNames, RenameItemKind.File, RenameNote.Numbered),
                Count(items, RenameAlertKind.MissingTags, RenameItemKind.File, RenameNote.MissingTags),
                Count(items, RenameAlertKind.DuplicateFolderNames, RenameItemKind.Folder, RenameNote.Numbered),
                Count(items, RenameAlertKind.FoldersWithoutTags, RenameItemKind.Folder, RenameNote.NoTaggedFiles),
                new RenameAlert(RenameAlertKind.EmptyNames, items.Count(item => item.Note == RenameNote.EmptyName)),
            }.Where(alert => alert.Count > 0),
        ];

    private static RenameAlert Count(IReadOnlyList<RenameItem> items, RenameAlertKind kind, RenameItemKind itemKind, RenameNote note) =>
        new(kind, items.Count(item => item.Kind == itemKind && item.Note == note));
}
