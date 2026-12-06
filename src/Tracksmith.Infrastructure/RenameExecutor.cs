using System.IO.Abstractions;
using Tracksmith.Core;

namespace Tracksmith.Infrastructure;

/// <summary>Applies a plan through <see cref="IFileSystem"/>, so tests can use an in-memory file system.</summary>
public sealed class RenameExecutor(IFileSystem fileSystem) : IRenameExecutor
{
    /// <inheritdoc />
    public Task<RenameResult> ExecuteAsync(RenamePlan plan, IProgress<RenameProgress>? progress, CancellationToken cancellationToken) =>
        // Moves are synchronous, so they run off the caller's thread. Cancellation is handled between
        // groups instead of through Task.Run, so a cancelled run still reports what it did.
        Task.Run(() => new Run(fileSystem, plan, progress, cancellationToken).Execute(), CancellationToken.None);

    private readonly record struct Entry(int Index, RenameItem Item);

    private sealed class Run(IFileSystem fileSystem, RenamePlan plan, IProgress<RenameProgress>? progress, CancellationToken cancellationToken)
    {
        private readonly RenameOutcome?[] _outcomes = new RenameOutcome?[plan.Items.Count];
        private readonly int _total = plan.Items.Count(item => !item.IsUnchanged);
        private int _completed;

        public RenameResult Execute()
        {
            foreach (var group in Groups())
            {
                if (cancellationToken.IsCancellationRequested)
                {
                    group.ForEach(entry => Record(entry, RenameStatus.Failed, RenameMessages.Cancelled));
                }
                else
                {
                    RenameGroup(group);
                }
            }

            return new RenameResult([.. plan.Items.Select((item, i) => _outcomes[i] ?? new RenameOutcome(item, RenameStatus.Unchanged))]);
        }

        // E1: files first, then folders deepest first. A folder's own path is still valid when its turn comes,
        // because only its descendants (already done) are renamed before it, never its ancestors.
        private IEnumerable<List<Entry>> Groups()
        {
            var changes = plan.Items.Select((item, index) => new Entry(index, item)).Where(entry => !entry.Item.IsUnchanged).ToList();
            var files = changes.Where(e => e.Item.Kind == RenameItemKind.File);
            var folders = changes.Where(e => e.Item.Kind == RenameItemKind.Folder).OrderByDescending(e => Depth(e.Item.ParentPath));
            return files.Concat(folders).GroupBy(e => (e.Item.Kind, e.Item.ParentPath)).Select(g => g.ToList());
        }

        private static int Depth(string path) => path.Count(c => c is '/' or '\\');

        // E2: every item in a folder moves to a temporary name first, then to its final name, so swaps
        // and case-only changes never collide with a name that is about to be freed.
        private void RenameGroup(List<Entry> group)
        {
            var staged = new List<(Entry Entry, string TempPath)>();
            foreach (var entry in group)
            {
                if (Stage(entry, group) is { } tempPath)
                {
                    staged.Add((entry, tempPath));
                }
            }

            foreach (var (entry, tempPath) in staged)
            {
                Finish(entry, tempPath);
            }
        }

        private string? Stage(Entry entry, List<Entry> group)
        {
            var item = entry.Item;
            // A target held by another item of this group is fine: that item is moving away (checked again in Finish).
            if (!Exists(item) || (TargetPath(item) is var target && Exists(target) && !group.Any(other => IsSamePath(other.Item.Path, target))))
            {
                Record(entry, RenameStatus.Failed, Exists(item) ? RenameMessages.TargetExists(item.ProposedName) : RenameMessages.SourceMissing);
                return null;
            }

            var tempPath = fileSystem.Path.Combine(item.ParentPath, "." + Guid.NewGuid().ToString("N") + ".tmp");
            if (TryMove(item, item.Path, tempPath) is { } reason)
            {
                Record(entry, RenameStatus.Failed, reason);
                return null;
            }

            return tempPath;
        }

        private void Finish(Entry entry, string tempPath)
        {
            var item = entry.Item;
            var target = TargetPath(item);
            var reason = Exists(target) ? RenameMessages.TargetExists(item.ProposedName) : TryMove(item, tempPath, target);
            if (reason is null)
            {
                Record(entry, RenameStatus.Renamed);
                return;
            }

            var rollbackFailure = TryMove(item, tempPath, item.Path);
            Record(entry, RenameStatus.Failed, rollbackFailure is null ? reason : RenameMessages.RollbackFailed(reason, fileSystem.Path.GetFileName(tempPath)));
        }

        private string? TryMove(RenameItem item, string from, string to)
        {
            try
            {
                if (item.Kind == RenameItemKind.File)
                {
                    fileSystem.File.Move(from, to);
                }
                else
                {
                    fileSystem.Directory.Move(from, to);
                }

                return null;
            }
            catch (Exception ex) when (RenameFailureReason.IsMoveFailure(ex))
            {
                return RenameFailureReason.For(ex);
            }
        }

        private string TargetPath(RenameItem item) => fileSystem.Path.Combine(item.ParentPath, item.ProposedName);

        private bool Exists(RenameItem item) =>
            item.Kind == RenameItemKind.File ? fileSystem.File.Exists(item.Path) : fileSystem.Directory.Exists(item.Path);

        private bool Exists(string path) => fileSystem.File.Exists(path) || fileSystem.Directory.Exists(path);

        // Case-insensitive on purpose: on Windows and macOS a case-only change targets the item's own name.
        private static bool IsSamePath(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);

        private void Record(Entry entry, RenameStatus status, string? reason = null)
        {
            _outcomes[entry.Index] = new RenameOutcome(entry.Item, status, reason);
            progress?.Report(new RenameProgress(++_completed, _total));
        }
    }
}
