using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-14C: monotonic progress, deterministic cancellation and reconciled
// results over disposable fixtures only. Bytes are observed/confirmed,
// never "freed"; partial is never completion; indeterminate stops with
// no retry; production stays refused/Unavailable.
internal static class MaintenanceCleanupProgressTests
{
    private static byte[] Envelope(RSA key, string sid, DateTimeOffset now)
    {
        string N(long value) => value.ToString(CultureInfo.InvariantCulture);
        var data = Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-maintenance-policy-v1", sid, N(4),
            N(now.AddMinutes(-1).ToUnixTimeSeconds()), N(now.AddHours(1).ToUnixTimeSeconds()), "allow", ""));
        var spki = key.ExportSubjectPublicKeyInfo();
        string B(byte[] b) => Convert.ToBase64String(b);
        return Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-machine-authority-v1", N(4), B(SHA256.HashData(spki)),
            B(spki), B(data), B(key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)), ""));
    }

    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-14C progress failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var token = CancellationToken.None;
        var now = DateTimeOffset.UtcNow;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        var policy = MaintenancePolicySource.Parse(Envelope(key, own.UserSid, now), now, token)
            ?? throw new InvalidOperationException("Fixture policy unavailable.");
        string path = Directory.CreateTempSubdirectory("sc-desk14c-").FullName;
        string[] names = ["a.tmp", "b.tmp", "c.tmp"];
        int[] sizes = [3, 5, 7];
        MaintenanceRootGuard? root = null;
        try
        {
            for (int i = 0; i < names.Length; i++)
            {
                string p = Path.Combine(path, names[i]);
                using (var f = new FileStream(p, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    f.Write(new byte[sizes[i]]);
                File.SetCreationTimeUtc(p, now.UtcDateTime.AddDays(-14));
                File.SetLastWriteTimeUtc(p, now.UtcDateTime.AddDays(-14));
            }
            root = MaintenanceRootGuard.OpenDirectory(path, token)
                ?? throw new InvalidOperationException("Fixture root unavailable.");
            int opens = 0;
            MaintenanceCleanupSession? Open(IReadOnlyList<CleanupSelectionItem> items, CancellationToken t)
            {
                opens++;
                return MaintenanceCleanupSession.Prepare(root, items.Select(i => i.Name).ToArray(), own, policy, t);
            }
            CleanupSelectionItem Item(int i) => new(names[i], sizes[i], TemporaryScope.CurrentUser);
            bool AllExist() => names.All(n => File.Exists(Path.Combine(path, n)));
            MaintenanceCleanupFlow Flow(Func<MaintenancePolicyObservation?>? refresh = null) =>
                new(Open, refresh ?? (() => policy), () => now);
            MaintenanceCleanupFlow PreparedFlow(Func<MaintenancePolicyObservation?>? refresh = null)
            {
                var flow = Flow(refresh);
                flow.SetSelection([Item(0), Item(1), Item(2)]);
                flow.Prepare(token); flow.RequestConfirmation(); flow.Confirm();
                return flow;
            }

            using (var flow = PreparedFlow())
            {
                var snaps = new List<CleanupProgressSnapshot>();
                var result = flow.RunConfirmed(snaps.Add, token);
                Check(snaps.Select(s => s.Completed).SequenceEqual([1, 2, 3]) &&
                    snaps.Select(s => s.ObservedBytes).SequenceEqual([3L, 8L, 15L]) &&
                    snaps.All(s => s.Fraction >= 0 && s.Fraction <= 1) && AllExist(),
                    "progress monotonic per target with observed bytes only");
                Check(result.State == CleanupFlowState.Completed && result.Summary.Reconciles &&
                    result.Summary is { ObservedCount: 3, ObservedBytes: 15, BlockedCount: 0,
                        CancelledCount: 0, PendingCount: 0, IsPartial: false } && AllExist(),
                    "completed result reconciles count and bytes exactly");
            }
            using (var flow = PreparedFlow())
            using (var cts = new CancellationTokenSource())
            {
                var result = flow.RunConfirmed(p => { if (p.Completed == 1) cts.Cancel(); }, cts.Token);
                Check(result.State == CleanupFlowState.Cancelled && result.Summary.Reconciles &&
                    result.Summary is { ObservedCount: 1, ObservedBytes: 3, CancelledCount: 1,
                        CancelledBytes: 5, PendingCount: 1, PendingBytes: 7, IsPartial: true } && AllExist(),
                    "cancel during preserves observed and reconciles partial");
            }
            int reads = 0;
            using (var flow = PreparedFlow(() => ++reads > 3 ? null : policy))
            {
                int opensBefore = opens;
                var result = flow.RunConfirmed(null, token);
                var again = flow.RunConfirmed(null, token);
                Check(result.State == CleanupFlowState.Blocked && result.Summary.IsIndeterminate &&
                    result.Summary.Reconciles && result.Summary.ObservedBytes == 3 &&
                    again.State == CleanupFlowState.Blocked && opens == opensBefore && AllExist(),
                    "indeterminate blocked stops without retry and preserves bytes");
            }
            using (var flow = PreparedFlow())
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                var result = flow.RunConfirmed(null, cts.Token);
                Check(result.State == CleanupFlowState.Cancelled && result.Summary.Reconciles &&
                    result.Summary is { ObservedCount: 0, ObservedBytes: 0, CancelledCount: 1, PendingCount: 2 } && AllExist(),
                    "cancel before start deterministic with nothing observed");
            }
            using (var flow = PreparedFlow())
            using (var cts = new CancellationTokenSource())
            {
                var result = flow.RunConfirmed(p => { if (p.Completed == p.Total) cts.Cancel(); }, cts.Token);
                Check(result.State == CleanupFlowState.Completed && !result.Summary.IsPartial && AllExist(),
                    "cancel after completion does not rewrite completed result");
            }
            using (var flow = PreparedFlow())
            using (var cts = new CancellationTokenSource())
            {
                var result = flow.RunConfirmed(p => { if (p.Completed == 1) cts.Cancel(); }, cts.Token);
                string text = string.Join("\n", result.Summary.Lines(flow.Selection, b => b + " bytes"));
                Check(result.Summary.Headline.Contains("parcial") &&
                    !text.Contains("liberado") && !text.Contains("concluída") && AllExist(),
                    "partial headline never completion and never freed bytes");
            }
            using (var flow = new MaintenanceCleanupFlow(
                (_, t) => MaintenanceCleanupSession.TryOpenProduction(t), () => null, () => now))
            {
                flow.SetSelection([Item(0)]);
                var state = flow.Prepare(token);
                var result = flow.RunConfirmed(null, token);
                string text = string.Join("\n", result.Summary.Lines(flow.Selection, b => b + " bytes"));
                Check(state == CleanupFlowState.Unavailable && result.State == CleanupFlowState.Unavailable &&
                    result.Summary.Reconciles && !text.Contains("liberado") && AllExist(),
                    "production unavailable summary promises no freed bytes");
            }
            int defectReads = 0;
            using (var flow = PreparedFlow(() =>
                ++defectReads > 3 ? throw new InvalidOperationException("refresh defect") : policy))
            {
                var result = flow.RunConfirmed(null, token);
                Check(result.State == CleanupFlowState.Blocked && result.Summary.Defect &&
                    result.Summary.IsIndeterminate && result.Summary.ObservedBytes == 3 && AllExist(),
                    "defect distinguished from ordinary block without retry");
            }
            using (var flow = PreparedFlow())
            {
                var task = Task.Run(() => flow.RunConfirmed(_ => flow.Dispose(), token));
                bool ended = flow.WaitForRunEnd(TimeSpan.FromSeconds(30));
                bool finished = task.Wait(TimeSpan.FromSeconds(30));
                Check(ended && finished && flow.IsDisposed && !flow.IsRunning &&
                    task.Result.Summary.Reconciles && AllExist(),
                    "dispose during run deterministic end state reconciles");
            }
            using (var flow = PreparedFlow())
            using (var cts = new CancellationTokenSource())
            {
                var result = flow.RunConfirmed(p => { if (p.Completed == 2) cts.Cancel(); }, cts.Token);
                string[] lines = result.Summary.Lines(flow.Selection, b => b + " bytes");
                Check(result.Outcomes.SequenceEqual([CleanupTargetOutcome.Observed,
                        CleanupTargetOutcome.Observed, CleanupTargetOutcome.Cancelled]) &&
                    lines.Any(l => l.Contains("a.tmp") && l.Contains("observado")) &&
                    lines.Any(l => l.Contains("c.tmp") && l.Contains("cancelado")) && AllExist(),
                    "per-target outcomes exact with distinct bytes and labels");
            }
            {
                var synthetic = CleanupRunSummary.Build(CleanupFlowState.Blocked,
                    [Item(0), Item(1), Item(2)],
                    [CleanupTargetOutcome.Observed, CleanupTargetOutcome.Blocked, CleanupTargetOutcome.NotStarted], false);
                Check(synthetic.Reconciles && synthetic.IsPartial && synthetic.IsIndeterminate &&
                    synthetic.TotalBytes == 15 && synthetic.PendingBytes == 7,
                    "reconciliation invariant holds for blocked pending mix");
            }
        }
        finally
        {
            root?.Dispose();
            foreach (var name in names)
            {
                string p = Path.Combine(path, name);
                if (File.Exists(p)) File.Delete(p);
            }
            Directory.Delete(path);
        }
        if (count != 12) throw new InvalidOperationException("Incomplete DESK-14C progress ledger.");
        Console.WriteLine("DESK-14C progress cancellation results: 12 tests passed.");
    }
}
