namespace Tracksmith.Core;

/// <summary>How one item of a plan ended.</summary>
public enum RenameStatus
{
    /// <summary>The item now has its proposed name.</summary>
    Renamed,

    /// <summary>The item could not be renamed and still has its current name; see <see cref="RenameOutcome.Reason"/>.</summary>
    Failed,

    /// <summary>The proposed name equals the current one, so nothing was done (E5).</summary>
    Unchanged,
}

/// <summary>The result for one item of a plan.</summary>
/// <param name="Item">The planned item this outcome belongs to.</param>
/// <param name="Status">How the item ended.</param>
/// <param name="Reason">A readable reason; set only when <paramref name="Status"/> is <see cref="RenameStatus.Failed"/>.</param>
public sealed record RenameOutcome(RenameItem Item, RenameStatus Status, string? Reason = null);

/// <summary>Totals over the outcomes of a run. Unchanged items are never counted as renames (E5).</summary>
public sealed record RenameSummary(int Renamed, int Failed, int Unchanged);

/// <summary>Progress of a run: <paramref name="Completed"/> of <paramref name="Total"/> items that needed a rename.</summary>
public sealed record RenameProgress(int Completed, int Total);

/// <summary>The outcome of every item of a plan, in plan order.</summary>
/// <param name="Outcomes">One outcome per plan item, in the same order as <see cref="RenamePlan.Items"/>.</param>
public sealed record RenameResult(IReadOnlyList<RenameOutcome> Outcomes)
{
    /// <summary>Gets the counts per status.</summary>
    public RenameSummary Summary => new(
        Outcomes.Count(o => o.Status == RenameStatus.Renamed),
        Outcomes.Count(o => o.Status == RenameStatus.Failed),
        Outcomes.Count(o => o.Status == RenameStatus.Unchanged));

    /// <summary>
    /// Maps a path from the scan to where it is now, following every folder that was renamed along the way
    /// (for example to point the working folder box at the renamed folder).
    /// </summary>
    /// <param name="originalPath">A path as it was when the plan was made.</param>
    public string CurrentPathOf(string originalPath)
    {
        var renamedFolders = Outcomes
            .Where(o => o.Status == RenameStatus.Renamed && o.Item.Kind == RenameItemKind.Folder)
            .ToDictionary(o => o.Item.Path, o => o.Item.ProposedName, StringComparer.Ordinal);
        return Resolve(originalPath, renamedFolders);
    }

    private static string Resolve(string path, Dictionary<string, string> renamedFolders)
    {
        if (Path.GetDirectoryName(path) is not { } parent)
        {
            return path;
        }

        var name = renamedFolders.TryGetValue(path, out var newName) ? newName : Path.GetFileName(path);
        return Path.Combine(Resolve(parent, renamedFolders), name);
    }
}

/// <summary>Applies a <see cref="RenamePlan"/> to the disk.</summary>
public interface IRenameExecutor
{
    /// <summary>
    /// Renames files first, then folders deepest first (E1), through temporary names so swaps and case-only
    /// changes work (E2). A failure never stops the batch (E4). No log is written (Q16).
    /// </summary>
    /// <param name="plan">The plan to apply; items that are unchanged are skipped (E5).</param>
    /// <param name="progress">Receives a report each time an item that needed a rename has ended.</param>
    /// <param name="cancellationToken">
    /// Stops the run between groups of renames. Work already started is finished, so nothing is left under a
    /// temporary name; items not reached come back as <see cref="RenameStatus.Failed"/> with a cancelled reason.
    /// </param>
    Task<RenameResult> ExecuteAsync(RenamePlan plan, IProgress<RenameProgress>? progress, CancellationToken cancellationToken);
}
