using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class MaintenanceExpandedTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13D/E failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/14 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        var old = now.UtcDateTime.AddDays(-14);
        var scope = TemporaryScope.CurrentUser;
        var token = CancellationToken.None;
        string root = Path.Combine(Path.GetTempPath(), "sc-expanded-fixture-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            void Add(string folder, string name, int size)
            {
                var path = Path.Combine(folder, name);
                File.WriteAllBytes(path, new byte[size]);
                File.SetCreationTimeUtc(path, old); File.SetLastWriteTimeUtc(path, old);
            }
            var one = Directory.CreateDirectory(Path.Combine(root, "one")).FullName;
            var two = Directory.CreateDirectory(Path.Combine(one, "two")).FullName;
            var three = Directory.CreateDirectory(Path.Combine(two, "three")).FullName;
            var evidence = Directory.CreateDirectory(Path.Combine(root, "logs")).FullName;
            var hidden = Directory.CreateDirectory(Path.Combine(root, "private")).FullName;
            Add(root, "a.tmp", 2); Add(one, "b.tmp", 3); Add(two, "c.temp", 5); Add(three, "d.tmp", 7);
            Add(evidence, "e.tmp", 11); Add(hidden, "f.tmp", 13);
            File.SetAttributes(hidden, File.GetAttributes(hidden) | FileAttributes.Hidden);
            TemporaryEstimate Scan(int depth) => MaintenancePlanLab.Estimate(MaintenanceRead.ScanRoot(scope, root, now, token, depth: depth));
            Check(Scan(0).LogicalBytes == 2, "default stays flat");
            Check(Scan(1).LogicalBytes == 5, "one level adds only direct child files");
            var extended = Scan(2);
            Check(extended.LogicalBytes == 10 && extended.Candidates == 3 && extended.Coverage == "parcial", "two levels and deeper coverage partial");
            Check(extended.LogicalBytes == 10 && File.Exists(Path.Combine(evidence, "e.tmp")) && File.Exists(Path.Combine(hidden, "f.tmp")), "evidence and hidden directories preserved and excluded");
            var bounded = MaintenanceRead.ScanRoot(scope, root, now, token, 2, 2);
            Check(bounded.Available && !bounded.Complete && bounded.Entries.Length == 2 && Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length == 6, "shared traversal budget preserves fixture");
            Check(!MaintenanceRead.ScanRoot(scope, root, now, token, depth: 3).Available && !MaintenanceRead.ScanRoot(scope, root, now, token, depth: -1).Available, "invalid depth refused");
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool stopped = false;
            try { ScanCancelled(); } catch (OperationCanceledException) { stopped = true; }
            void ScanCancelled() => MaintenanceRead.ScanRoot(scope, root, now, cancelled.Token, depth: 2);
            Check(stopped, "expanded pre cancellation");
        }
        finally { Directory.Delete(root, true); } // test-owned tree only, no links
        var a = new CleanupFixture(Guid.NewGuid(), scope, 12, 1, true);
        var b = new CleanupFixture(Guid.NewGuid(), scope, 20, 1, true);
        var c = new CleanupFixture(Guid.NewGuid(), scope, 30, 1, true);
        MaintenanceExecutionLab Prepare(params CleanupFixture[] rows) => MaintenanceExecutionLab.Prepare(rows, now)!;
        Check(MaintenanceExecutionLab.Prepare([a, a], now) is null && MaintenanceExecutionLab.Prepare([a with { Eligible = false }], now) is null &&
            MaintenanceExecutionLab.Prepare([a with { LogicalBytes = MaintenanceExecutionLab.MaxBytes }, b], now) is null, "duplicate ineligible and oversized plans denied");
        CleanupFixture[] selection = [a, b]; var detached = Prepare(selection); selection[0] = c;
        Check(detached.Review.Count == 2 && detached.Review.LogicalBytes == 32 && detached.Rehearse(detached.Review.Id, true, now, [new(a, true, false), new(b, true, false)]).SimulatedBytes == 32, "review detached and bound to selection");
        var denied = Prepare(a);
        Check(!denied.Rehearse(denied.Review.Id, false, now, []).Accepted && !denied.Rehearse(denied.Review.Id, true, now, [new(a, true, false)]).Accepted, "refusal consumes review");
        var stale = Prepare(a); var wrong = Prepare(a); var reversed = Prepare(a);
        Check(!stale.Rehearse(stale.Review.Id, true, now.AddMinutes(2), []).Accepted && !wrong.Rehearse(Guid.Empty, true, now, []).Accepted && !reversed.Rehearse(reversed.Review.Id, true, now.AddSeconds(-1), []).Accepted, "expiry wrong review and clock reversal denied");
        var changed = Prepare(a, b, c);
        var mixed = changed.Rehearse(changed.Review.Id, true, now, [new(a, true, false), new(b with { Revision = 2 }, true, false), new(c with { Eligible = false }, true, false)]);
        Check(mixed.Accepted && mixed.SimulatedBytes == 12 && mixed.Outcomes.SequenceEqual(new[] { CleanupFixtureOutcome.WouldRemove, CleanupFixtureOutcome.Changed, CleanupFixtureOutcome.Blocked }), "revalidation and simulated bytes only");
        var absent = Prepare(a, b, c);
        var failures = absent.Rehearse(absent.Review.Id, true, now, [new(a, true, true), new(b, false, false)]);
        Check(failures.Accepted && failures.SimulatedBytes == 0 && failures.Outcomes.SequenceEqual(new[] { CleanupFixtureOutcome.Failed, CleanupFixtureOutcome.Unavailable, CleanupFixtureOutcome.Unavailable }), "failure missing and denied evidence distinct from success");
        var duplicate = Prepare(a); var unrelated = Prepare(a); var stoppedPlan = Prepare(a);
        using var stop = new CancellationTokenSource(); stop.Cancel();
        Check(!duplicate.Rehearse(duplicate.Review.Id, true, now, [new(a, true, false), new(a, true, false)]).Accepted &&
            !unrelated.Rehearse(unrelated.Review.Id, true, now, [new(b, true, false)]).Accepted &&
            !stoppedPlan.Rehearse(stoppedPlan.Review.Id, true, now, [], stop.Token).Accepted, "ambiguous evidence and cancellation deny rehearsal");
        Console.WriteLine("DESK-13D/E expanded maintenance: 14 tests passed.");
    }
}
