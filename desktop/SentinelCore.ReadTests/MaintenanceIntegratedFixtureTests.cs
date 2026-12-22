using System.Diagnostics;
using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-13O/P: composed test-only transaction over newly created, fixed fixture slots.
internal static partial class MaintenanceIdentityTests
{
    private sealed class IntegratedFixture
    {
        private readonly string root;
        private readonly PolicyRow[] rows;
        private readonly WindowsPipeLabTests.LabToken principal;
        private readonly PolicyContext context;
        private readonly PolicyReview policy;
        internal Guid ReservationId => MaintenanceRootGuard.ScopeReservationId(new(context.Root.Volume, context.Root.Index));
        private IntegratedFixture(string root, PolicyRow[] rows, WindowsPipeLabTests.LabToken principal,
            PolicyContext context, PolicyReview policy)
        { this.root = root; this.rows = rows; this.principal = principal; this.context = context; this.policy = policy; }

        private static PolicyPrincipal Project(WindowsPipeLabTests.LabToken? token) => token is null
            ? new("", "", 0, false, false) : new(token.UserSid, token.LogonSid, token.Session, true, false);

        internal static IntegratedFixture? Prepare(string root, string[] selection, bool? allowed)
        {
            var slots = selection.ToArray();
            if (slots.Length is < 1 or > 2 || slots.Any(x => x is not ("a.tmp" or "b.tmp")) ||
                slots.Distinct(StringComparer.Ordinal).Count() != slots.Length || allowed != true) return null;
            var identity = WindowsPipeLabTests.TryMaintenanceToken();
            if (identity is null) return null;
            var now = DateTimeOffset.UtcNow;
            var rows = new List<PolicyRow>();
            foreach (var slot in slots)
            {
                var evidence = Observe(root, slot, now);
                if (evidence is null) return null;
                rows.Add(new(slot, evidence));
            }
            var context = new PolicyContext(Project(identity), allowed, TemporaryScope.CurrentUser, rows[0].Evidence.Root);
            var policy = PolicyReview.Prepare(context, rows.ToArray(), now);
            return policy is null ? null : new(root, rows.ToArray(), identity, context, policy);
        }

        // The hooks below are private fixture instrumentation, not production extension points.
        // Suppression models unavailable verification evidence; it never converts failure into success.
        internal BatchResult Execute(bool confirmed, bool? allowed, CancellationToken token = default,
            Action<int>? beforeTarget = null, Action? afterVerification = null, bool suppressConfirmation = false)
        {
            var watch = Stopwatch.StartNew();
            PolicyContext Current(Identity key) => context with { Principal = Project(WindowsPipeLabTests.TryMaintenanceToken()), Allowed = allowed, Root = key };
            if (!policy.Start(policy.Id, confirmed, Current(context.Root), DateTimeOffset.UtcNow, token)) return new(false, []);
            try
            {
                MaintenanceRootGuard? opened;
                try { opened = MaintenanceRootGuard.OpenDirectory(root, token); }
                catch (OperationCanceledException) { return new(false, []); }
                using var rootGuard = opened;
                if (rootGuard is null || rootGuard.RootKey != new MaintenanceRootGuard.DirectoryIdentity(context.Root.Volume, context.Root.Index))
                    return new(false, []);
                using var reservation = WindowsPipeLabTests.TryReserveMaintenanceFixture(ReservationId, principal);
                if (reservation is null) return new(false, []);
                var results = new List<BatchItem>();
                bool halted = false;
                foreach (var row in rows)
                {
                    if (halted) { results.Add(Account(BatchOutcome.NotStarted, 0)); continue; }
                    var trace = new RemovalTrace();
                    try
                    {
                        beforeTarget?.Invoke(results.Count);
                        token.ThrowIfCancellationRequested();
                        // Called only after the exact snapshot is checked on the exclusive target handle.
                        bool Admit(Snapshot snapshot) => !reservation.SafePipeHandle.IsClosed && !reservation.SafePipeHandle.IsInvalid &&
                            rootGuard.Recheck(token) &&
                            policy.CheckNext(Current(snapshot.Root), row.Slot, snapshot, DateTimeOffset.UtcNow, watch.Elapsed, token, retainUntilClose: true);
                        var observed = Observe(root, row.Slot, DateTimeOffset.UtcNow, token, row.Evidence, trace, Admit);
                        if (trace.Outcome == BatchOutcome.Removed && (observed != row.Evidence || suppressConfirmation))
                            trace.Outcome = BatchOutcome.Indeterminate;
                        if (trace.Outcome == BatchOutcome.Blocked && token.IsCancellationRequested) trace.Outcome = BatchOutcome.Cancelled;
                    }
                    catch (OperationCanceledException) { trace.Outcome = BatchOutcome.Cancelled; }
                    results.Add(Account(trace.Outcome, row.Evidence.Bytes));
                    // More conservative than the earlier batch: any non-confirmed target stops new targets.
                    halted = trace.Outcome != BatchOutcome.Removed || token.IsCancellationRequested;
                }
                afterVerification?.Invoke(); // reserve still held while publishing fixture results
                return new(true, results.ToArray());
            }
            finally { policy.Close(); }
        }
    }

    internal static void RunIntegratedFixture()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13O/P failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/10 {label}");
        }
        var temp = Path.GetTempPath().TrimEnd('\\'); FileIntegrity.CheckDirectoryPath(temp, CancellationToken.None);
        if (!Exact(new DriveInfo(temp[..3]).DriveFormat, "NTFS")) throw new InvalidOperationException("DESK-13O/P requires NTFS.");
        var old = DateTime.UtcNow.AddDays(-14);
        void Scenario(Action<string> test)
        {
            string root = Directory.CreateTempSubdirectory("sc-integrated-").FullName;
            try
            {
                foreach (var (slot, size) in new[] { ("a.tmp", 8), ("b.tmp", 13), ("note.txt", 5) })
                {
                    string path = Path.Combine(root, slot);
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
        IntegratedFixture Prepare(string root, params string[] slots) => IntegratedFixture.Prepare(root, slots, true) ?? throw new InvalidOperationException("Integrated review unavailable.");
        bool Exists(string root, string slot) => File.Exists(Path.Combine(root, slot));
        int Probe(Guid id) => WindowsPipeLabTests.ProbeLease(id).GetAwaiter().GetResult();
        bool Outcomes(BatchResult result, params BatchOutcome[] states) => result.Accepted && result.Items.Select(x => x.Outcome).SequenceEqual(states);
        Scenario(root => Check(IntegratedFixture.Prepare(root, ["a.tmp"], null) is null && IntegratedFixture.Prepare(root, ["note.txt"], true) is null &&
            IntegratedFixture.Prepare(root, ["a.tmp", "a.tmp"], true) is null && Exists(root, "a.tmp"), "unknown policy and invalid selection refused"));
        Scenario(root => {
            var plan = Prepare(root, "a.tmp");
            Check(!plan.Execute(false, true).Accepted && !plan.Execute(true, true).Accepted && Exists(root, "a.tmp"), "refusal burns integrated review");
        });
        Scenario(root => {
            var plan = Prepare(root, "a.tmp");
            Check(!plan.Execute(true, false).Accepted && !plan.Execute(true, true).Accepted && Exists(root, "a.tmp"), "revoked fixture policy denies and consumes review");
        });
        Scenario(root => {
            var plan = Prepare(root, "a.tmp"); var independentReview = Prepare(root, "b.tmp");
            var own = WindowsPipeLabTests.TryMaintenanceToken() ?? throw new InvalidOperationException("Token unavailable.");
            using (var occupied = WindowsPipeLabTests.TryReserveMaintenanceFixture(plan.ReservationId, own) ?? throw new InvalidOperationException("Reservation unavailable."))
                if (plan.ReservationId != independentReview.ReservationId || plan.Execute(true, true).Accepted ||
                    independentReview.Execute(true, true).Accepted || !Exists(root, "a.tmp") || !Exists(root, "b.tmp"))
                    throw new InvalidOperationException("Occupied reservation admitted.");
            Check(!plan.Execute(true, true).Accepted && !independentReview.Execute(true, true).Accepted &&
                Probe(plan.ReservationId) == 0 && Exists(root, "a.tmp") && Exists(root, "b.tmp"), "occupied reservation burns review and releases normally");
        });
        Scenario(root => {
            var plan = Prepare(root, "a.tmp"); bool before = false, after = false;
            var result = plan.Execute(true, true, beforeTarget: _ => before = Probe(plan.ReservationId) == WindowsPipeLabTests.LeaseBusy,
                afterVerification: () => after = Probe(plan.ReservationId) == WindowsPipeLabTests.LeaseBusy && !Exists(root, "a.tmp"));
            Check(before && after && Probe(plan.ReservationId) == 0 && Outcomes(result, BatchOutcome.Removed) && result.ConfirmedLogicalBytes == 8 && Exists(root, "b.tmp"), "reservation held through verification and unselected slot preserved");
        });
        Scenario(root => {
            var plan = Prepare(root, "b.tmp", "a.tmp"); var result = plan.Execute(true, true);
            Check(result.Accepted && result.Items.SequenceEqual(new[] { Account(BatchOutcome.Removed, 13), Account(BatchOutcome.Removed, 8) }) && result.ConfirmedLogicalBytes == 21 && !Exists(root, "a.tmp") && !Exists(root, "b.tmp"), "two verified slots and ordered logical accounting");
        });
        Scenario(root => {
            var plan = Prepare(root, "a.tmp", "b.tmp"); File.SetLastWriteTimeUtc(Path.Combine(root, "a.tmp"), old.AddDays(1));
            var result = plan.Execute(true, true);
            Check(Outcomes(result, BatchOutcome.Blocked, BatchOutcome.NotStarted) && result.ConfirmedLogicalBytes == 0 && Exists(root, "a.tmp") && Exists(root, "b.tmp"), "changed snapshot stops remaining targets");
        });
        Scenario(root => {
            var plan = Prepare(root, "a.tmp", "b.tmp");
            using var held = new FileStream(Path.Combine(root, "a.tmp"), FileMode.Open, FileAccess.Read, FileShare.Read);
            var result = plan.Execute(true, true);
            Check(Outcomes(result, BatchOutcome.Blocked, BatchOutcome.NotStarted) && result.ConfirmedLogicalBytes == 0 && Exists(root, "a.tmp") && Exists(root, "b.tmp"), "locked slot stops remaining targets");
        });
        Scenario(root => {
            var plan = Prepare(root, "a.tmp", "b.tmp"); using var stop = new CancellationTokenSource();
            var result = plan.Execute(true, true, stop.Token, beforeTarget: i => { if (i == 1) stop.Cancel(); });
            Check(Outcomes(result, BatchOutcome.Removed, BatchOutcome.Cancelled) && result.ConfirmedLogicalBytes == 8 && !Exists(root, "a.tmp") && Exists(root, "b.tmp") && !plan.Execute(true, true).Accepted, "cancellation preserves prior confirmation and prevents replay");
        });
        Scenario(root => {
            var plan = Prepare(root, "a.tmp", "b.tmp"); var result = plan.Execute(true, true, suppressConfirmation: true);
            Check(Outcomes(result, BatchOutcome.Indeterminate, BatchOutcome.NotStarted) && result.ConfirmedLogicalBytes == 0 && !Exists(root, "a.tmp") && Exists(root, "b.tmp") && !plan.Execute(true, true).Accepted && Probe(plan.ReservationId) == 0, "simulated missing confirmation stops batch without retry");
        });
        Console.WriteLine("DESK-13O/P integrated maintenance fixture: 10 tests passed.");
    }
}
