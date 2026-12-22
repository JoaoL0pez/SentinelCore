using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-13I/J: composition only in ReadTests, no arbitrary paths or runtime UI.
internal static partial class MaintenanceIdentityTests
{
    private enum BatchOutcome { Blocked, NativeRejected, Indeterminate, Removed, Cancelled, NotStarted }
    private sealed class RemovalTrace { internal BatchOutcome Outcome = BatchOutcome.Blocked; }
    private sealed record BatchRow(string Slot, Snapshot Expected, CleanupFixture GrantTarget);
    private sealed record BatchItem(BatchOutcome Outcome, long ConfirmedLogicalBytes);
    private sealed record BatchResult(bool Accepted, BatchItem[] Items)
    {
        internal long ConfirmedLogicalBytes => Items.Sum(x => x.ConfirmedLogicalBytes);
    }
    private static BatchItem Account(BatchOutcome outcome, long bytes) =>
        new(outcome, outcome == BatchOutcome.Removed ? bytes : 0);
    private static bool Halt(BatchOutcome outcome) => outcome is BatchOutcome.Indeterminate or BatchOutcome.Cancelled;

    private sealed class FixtureBatch
    {
        private readonly string root;
        private readonly BatchRow[] rows;
        private readonly MaintenanceExecutionLab grant;
        private FixtureBatch(string root, BatchRow[] rows, MaintenanceExecutionLab grant)
        { this.root = root; this.rows = rows; this.grant = grant; }
        internal CleanupReview Review => grant.Review;

        internal static FixtureBatch? Prepare(string root, string[] selected, DateTimeOffset now)
        {
            var slots = selected.ToArray();
            if (slots.Length is < 1 or > 2 || slots.Distinct(StringComparer.Ordinal).Count() != slots.Length ||
                slots.Any(s => s is not ("a.tmp" or "b.tmp"))) return null;
            var rows = new List<BatchRow>();
            foreach (var slot in slots)
            {
                var snapshot = Observe(root, slot, now);
                if (snapshot is null) return null;
                rows.Add(new(slot, snapshot, new(Guid.NewGuid(), TemporaryScope.CurrentUser, snapshot.Bytes, 1, true)));
            }
            if (rows.Select(x => x.Expected.File).Distinct().Count() != rows.Count) return null;
            var grant = MaintenanceExecutionLab.Prepare(rows.Select(x => x.GrantTarget).ToArray(), now);
            return grant is null ? null : new(root, rows.ToArray(), grant);
        }

        internal BatchResult Execute(Guid id, bool confirmed, DateTimeOffset now, CancellationToken token = default)
        {
            // Grant rehearsal binds the reviewed fixture selection, not fresh physical evidence.
            // The same-handle Observe check below is mandatory independently for each target.
            var authorization = grant.Rehearse(id, confirmed, now,
                rows.Select(x => new CleanupObservation(x.GrantTarget, true, false)).ToArray(), token);
            if (!authorization.Accepted || authorization.Outcomes.Length != rows.Length ||
                authorization.Outcomes.Any(x => x != CleanupFixtureOutcome.WouldRemove)) return new(false, []);
            var results = new List<BatchItem>();
            bool halted = false;
            foreach (var row in rows)
            {
                if (halted) { results.Add(Account(BatchOutcome.NotStarted, 0)); continue; }
                var trace = new RemovalTrace();
                try
                {
                    token.ThrowIfCancellationRequested();
                    // The existing fixture guard opens an exclusive handle, checks the exact snapshot,
                    // requests disposition only on that handle, and verifies absence after closing.
                    var result = Observe(root, row.Slot, now, token, row.Expected, trace);
                    if (trace.Outcome == BatchOutcome.Removed && result != row.Expected)
                        trace.Outcome = BatchOutcome.Indeterminate;
                }
                catch (OperationCanceledException) { trace.Outcome = BatchOutcome.Cancelled; }
                results.Add(Account(trace.Outcome, row.Expected.Bytes));
                halted = Halt(trace.Outcome);
            }
            return new(true, results.ToArray());
        }
    }

    internal static void RunBatchFixture()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13I/J failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/10 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        var old = now.UtcDateTime.AddDays(-14);
        var temp = Path.GetTempPath().TrimEnd('\\');
        FileIntegrity.CheckDirectoryPath(temp, CancellationToken.None);
        if (!Exact(new DriveInfo(temp[..3]).DriveFormat, "NTFS")) throw new InvalidOperationException("DESK-13I/J requires NTFS.");
        // Each scenario owns a newly created tree and fixed slots only; never reuse a failed batch.
        void Scenario(Action<string> test)
        {
            string root = Directory.CreateTempSubdirectory("sc-batch-").FullName;
            try
            {
                foreach (var (name, size) in new[] { ("a.tmp", 8), ("b.tmp", 13), ("note.txt", 5) })
                {
                    string path = Path.Combine(root, name);
                    using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(new byte[size]);
                    File.SetCreationTimeUtc(path, old); File.SetLastWriteTimeUtc(path, old);
                }
                test(root);
                if (!File.Exists(Path.Combine(root, "note.txt"))) throw new InvalidOperationException("Unselected fixture lost.");
            }
            finally
            {
                foreach (var slot in new[] { "a.tmp", "b.tmp", "note.txt" }) File.Delete(Path.Combine(root, slot));
                Directory.Delete(root);
            }
        }
        FixtureBatch Prepare(string root, params string[] slots) => FixtureBatch.Prepare(root, slots, now) ?? throw new InvalidOperationException("Fixture review unavailable.");
        bool Exists(string root, string slot) => File.Exists(Path.Combine(root, slot));
        Scenario(root => Check(FixtureBatch.Prepare(root, [], now) is null && FixtureBatch.Prepare(root, ["a.tmp", "a.tmp"], now) is null &&
            FixtureBatch.Prepare(root, ["note.txt"], now) is null && Exists(root, "a.tmp"), "closed selection denies empty duplicate and unrelated slots"));
        Scenario(root => {
            var batch = Prepare(root, "a.tmp");
            Check(!batch.Execute(batch.Review.Id, false, now).Accepted && !batch.Execute(batch.Review.Id, true, now).Accepted && Exists(root, "a.tmp"), "refusal burns physical batch review");
        });
        Scenario(root => {
            var batch = Prepare(root, "a.tmp");
            Check(!batch.Execute(Guid.Empty, true, now).Accepted && !batch.Execute(batch.Review.Id, true, now).Accepted && Exists(root, "a.tmp"), "wrong review never reaches disposition");
        });
        Scenario(root => {
            var batch = Prepare(root, "a.tmp"); var reversed = Prepare(root, "b.tmp");
            Check(!batch.Execute(batch.Review.Id, true, batch.Review.ExpiresUtc).Accepted && !reversed.Execute(reversed.Review.Id, true, now.AddSeconds(-1)).Accepted && Exists(root, "a.tmp") && Exists(root, "b.tmp"), "expired and reversed clock deny batch");
        });
        Scenario(root => {
            var batch = Prepare(root, "a.tmp"); using var stop = new CancellationTokenSource(); stop.Cancel();
            Check(!batch.Execute(batch.Review.Id, true, now, stop.Token).Accepted && !batch.Execute(batch.Review.Id, true, now).Accepted && Exists(root, "a.tmp"), "pre cancellation consumes review without removal");
        });
        Scenario(root => {
            string[] slots = ["a.tmp"]; var batch = Prepare(root, slots); slots[0] = "b.tmp";
            var result = batch.Execute(batch.Review.Id, true, now);
            Check(result.Accepted && result.Items.SequenceEqual(new[] { Account(BatchOutcome.Removed, 8) }) && result.ConfirmedLogicalBytes == 8 && !Exists(root, "a.tmp") && Exists(root, "b.tmp") && !batch.Execute(batch.Review.Id, true, now).Accepted, "detached selection confirms only reviewed slot once");
        });
        Scenario(root => {
            var batch = Prepare(root, "a.tmp", "b.tmp"); File.SetLastWriteTimeUtc(Path.Combine(root, "a.tmp"), old.AddDays(1));
            var result = batch.Execute(batch.Review.Id, true, now);
            Check(result.Accepted && result.Items.SequenceEqual(new[] { Account(BatchOutcome.Blocked, 8), Account(BatchOutcome.Removed, 13) }) && result.ConfirmedLogicalBytes == 13 && Exists(root, "a.tmp") && !Exists(root, "b.tmp"), "changed target skipped and confirmed bytes counted separately");
        });
        Scenario(root => {
            var batch = Prepare(root, "a.tmp", "b.tmp");
            using var held = new FileStream(Path.Combine(root, "a.tmp"), FileMode.Open, FileAccess.Read, FileShare.Read);
            var result = batch.Execute(batch.Review.Id, true, now);
            Check(result.Accepted && result.Items.SequenceEqual(new[] { Account(BatchOutcome.Blocked, 8), Account(BatchOutcome.Removed, 13) }) && Exists(root, "a.tmp"), "held target blocked while independent slot completes");
        });
        Scenario(root => {
            var batch = Prepare(root, "b.tmp", "a.tmp"); var result = batch.Execute(batch.Review.Id, true, now);
            Check(result.Accepted && result.Items.SequenceEqual(new[] { Account(BatchOutcome.Removed, 13), Account(BatchOutcome.Removed, 8) }) && result.ConfirmedLogicalBytes == 21 && !Exists(root, "a.tmp") && !Exists(root, "b.tmp"), "two confirmed slots retain order and logical sum");
        });
        Check(Halt(BatchOutcome.Indeterminate) && Halt(BatchOutcome.Cancelled) && !Halt(BatchOutcome.Blocked) && !Halt(BatchOutcome.NativeRejected) &&
            new[] { BatchOutcome.Indeterminate, BatchOutcome.Cancelled, BatchOutcome.Blocked, BatchOutcome.NativeRejected, BatchOutcome.NotStarted }.All(x => Account(x, 8).ConfirmedLogicalBytes == 0), "indeterminate and cancelled stop rule and zero unconfirmed bytes");
        Console.WriteLine("DESK-13I/J composed fixture batch: 10 tests passed.");
    }
}
