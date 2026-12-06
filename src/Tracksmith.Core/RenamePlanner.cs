namespace Tracksmith.Core;

/// <summary>Works out every proposed file and folder name, and the alerts about them, from a scan result and two patterns.</summary>
public static class RenamePlanner
{
    /// <summary>
    /// Plans the renames. Pass a null <paramref name="folderTemplate"/> to leave folder names alone.
    /// The scan's files and folders must already be in natural order, as the scanner delivers them (D3, F2).
    /// </summary>
    public static RenamePlan Plan(ScanResult scan, NameTemplate fileTemplate, NameTemplate? folderTemplate)
    {
        var folderItems = folderTemplate is null ? [] : PlanFolders(scan, folderTemplate);
        var items = new List<RenameItem>();
        foreach (var folder in scan.Folders)
        {
            if (folderItems.TryGetValue(folder.Path, out var folderItem))
            {
                items.Add(folderItem);
            }

            items.AddRange(PlanFiles(folder, fileTemplate));
        }

        return new RenamePlan(items, RenameAlerts.From(items));
    }

    private static IEnumerable<RenameItem> PlanFiles(ScannedFolder folder, NameTemplate template)
    {
        var proposals = folder.Files.Select(file => ProposeFile(file, template)).ToList();
        return NameAssignment.Resolve(proposals, folder.OtherNames);
    }

    private static NameProposal ProposeFile(AudioFile file, NameTemplate template)
    {
        var rendered = TemplateRenderer.Render(template, file.Tags);
        return NameProposal.From(RenameItemKind.File, file.Path, file.Name, Path.GetExtension(file.Name), rendered);
    }

    // Folders collide with their siblings under one parent (D2), so they are resolved per parent.
    private static Dictionary<string, RenameItem> PlanFolders(ScanResult scan, NameTemplate template)
    {
        var otherNamesByFolder = scan.Folders.ToDictionary(f => f.Path, f => f.OtherNames, StringComparer.OrdinalIgnoreCase);
        var result = new Dictionary<string, RenameItem>(StringComparer.OrdinalIgnoreCase);
        var byParent = scan.Folders
            .Where(folder => folder.Files.Count > 0 && ParentOf(folder.Path) is not null)
            .GroupBy(folder => ParentOf(folder.Path)!, StringComparer.OrdinalIgnoreCase);
        foreach (var siblings in byParent)
        {
            var proposals = siblings.Select(folder => ProposeFolder(folder, template)).ToList();
            var renameable = proposals.Select(p => p.CurrentName).ToHashSet(StringComparer.OrdinalIgnoreCase);
            // The parent lists its subfolders among its other names; those that are planned here are not taken.
            var taken = otherNamesByFolder.GetValueOrDefault(siblings.Key, []).Where(name => !renameable.Contains(name));
            foreach (var item in NameAssignment.Resolve(proposals, taken))
            {
                result[item.Path] = item;
            }
        }

        return result;
    }

    private static NameProposal ProposeFolder(ScannedFolder folder, NameTemplate template)
    {
        var name = Path.GetFileName(Path.TrimEndingDirectorySeparator(folder.Path));
        var results = folder.Files.Select(file => TemplateRenderer.Render(template, file.Tags));
        var rendered = FolderSource(results) ?? new RenderResult(RenderStatus.MissingTags, null, template.Fields);
        return NameProposal.From(RenameItemKind.Folder, folder.Path, name, string.Empty, rendered);
    }

    // F2: the first file whose tags suit the folder pattern supplies the name; otherwise the most telling failure is reported.
    private static RenderResult? FolderSource(IEnumerable<RenderResult> results)
    {
        RenderResult? emptyName = null;
        foreach (var result in results)
        {
            if (result.Status == RenderStatus.Rendered)
            {
                return result;
            }

            if (result.Status == RenderStatus.EmptyName)
            {
                emptyName ??= result;
            }
        }

        return emptyName;
    }

    private static string? ParentOf(string path) => Path.GetDirectoryName(Path.TrimEndingDirectorySeparator(path));
}
