namespace SentinelCore.Desktop;

// Volatile read-only confirmation; no grant, no policy bypass, no disposition.
internal static class MaintenancePhysicalSelection
{
    internal static bool Eligible(IReadOnlyList<TemporaryReviewRow> rows)
    {
        if (rows.Count is < 1 or > 32) return false;
        var ids = new HashSet<MaintenanceRootGuard.DirectoryIdentity>();
        long total = 0;
        foreach (var row in rows)
        {
            if (row.Scope != TemporaryScope.CurrentUser || row.Depth != 0 || row.Physical is not { } item ||
                item.Name != row.Name || item.Bytes != row.LogicalBytes || item.Bytes < 0 ||
                item.Bytes > 64L * 1024 * 1024 - total || !ids.Add(item.File)) return false;
            total += item.Bytes;
        }
        return true;
    }
    internal static bool Check(IReadOnlyList<TemporaryReviewRow> rows, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Eligible(rows)) return false;
        using var root = MaintenanceRootGuard.TryOpenCurrentUser(TemporaryScope.CurrentUser, token);
        return root is not null && CheckRoot(root, rows, token);
    }
    internal static bool CheckRoot(MaintenanceRootGuard root, IReadOnlyList<TemporaryReviewRow> rows, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!Eligible(rows) || !root.Recheck(token)) return false;
        foreach (var row in rows)
        {
            token.ThrowIfCancellationRequested();
            if (root.ObserveLeaf(row.Physical!.Name, DateTimeOffset.UtcNow, token) != row.Physical) return false;
        }
        return root.Recheck(token);
    }
}
