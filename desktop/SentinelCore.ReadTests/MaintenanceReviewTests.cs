using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class MaintenanceReviewTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13G failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/06 {label}");
        }
        var now = DateTimeOffset.UtcNow; var old = now.UtcDateTime.AddDays(-14);
        string root = Directory.CreateTempSubdirectory("sc-review-").FullName;
        string child = Path.Combine(root, "child"); Directory.CreateDirectory(child);
        var scope = TemporaryScope.CurrentUser;
        void Add(string folder, string name, int size, bool aged = true)
        {
            string p = Path.Combine(folder, name);
            using (var stream = new FileStream(p, FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(new byte[size]);
            if (aged) { File.SetCreationTimeUtc(p, old); File.SetLastWriteTimeUtc(p, old); }
        }
        try
        {
            Add(root, "a.tmp", 4); Add(child, "a.tmp", 7); Add(root, "report.tmp", 9); Add(root, "recent.tmp", 3, false);
            var rows = new List<TemporaryReviewRow>();
            var obs = MaintenanceRead.ScanRoot(scope, root, now, CancellationToken.None, review: rows);
            Check(obs.Available && rows.Count == 1 && rows[0] == new TemporaryReviewRow(scope, "a.tmp", 0, 4), "flat review contains eligible leaf metadata only");
            rows.Clear(); obs = MaintenanceRead.ScanRoot(scope, root, now, CancellationToken.None, depth: 2, review: rows);
            Check(rows.Count == 2 && rows.Select(r => r.Depth).Order().SequenceEqual(new[] { 0, 1 }) && rows.Sum(r => r.LogicalBytes) == 11 && rows.All(r => r.Name == "a.tmp"), "expanded review distinguishes same names by row and depth");
            Check(MaintenancePlanLab.Estimate(obs).Candidates == rows.Count && MaintenancePlanLab.Estimate(obs).LogicalBytes == rows.Sum(r => r.LogicalBytes), "review and estimate share observation");
            rows.Clear(); for (int i = 0; i < 129; i++) Add(root, $"f{i:000}.tmp", 1);
            obs = MaintenanceRead.ScanRoot(scope, root, now, CancellationToken.None, depth: 2, review: rows);
            Check(rows.Count == MaintenanceRead.MaxReviewRows && MaintenancePlanLab.Estimate(obs).Candidates == 131, "review cap does not truncate aggregate");
            rows.Clear(); var missing = MaintenanceRead.ScanRoot(scope, Path.Combine(root, "missing"), now, CancellationToken.None, review: rows);
            Check(!missing.Available && rows.Count == 0, "unavailable scope publishes no review rows");
            using var stop = new CancellationTokenSource(); stop.Cancel(); bool cancelled = false;
            try { MaintenanceRead.ScanRoot(scope, root, now, stop.Token, review: rows); } catch (OperationCanceledException) { cancelled = true; }
            Check(cancelled && rows.Count == 0 && File.Exists(Path.Combine(root, "report.tmp")), "cancelled review preserves evidence");
        }
        finally { Directory.Delete(root, true); } // test-owned tree, no links
        Console.WriteLine("DESK-13G maintenance review: 6 tests passed.");
    }
}
