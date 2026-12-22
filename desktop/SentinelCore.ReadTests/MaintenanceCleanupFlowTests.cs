using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-14B: confirmation/selective flow over disposable fixtures only. The
// opener seam injects fixture sessions here; production opening refuses.
// Refusal, expiry and closing never execute, and every non-completed
// outcome requires reprepare + reconfirm with a new session.
internal static class MaintenanceCleanupFlowTests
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
            if (!ok) throw new InvalidOperationException("DESK-14B flow failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var token = CancellationToken.None;
        var now = DateTimeOffset.UtcNow;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        var policy = MaintenancePolicySource.Parse(Envelope(key, own.UserSid, now), now, token)
            ?? throw new InvalidOperationException("Fixture policy unavailable.");
        string path = Directory.CreateTempSubdirectory("sc-desk14b-").FullName;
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
            var clock = now;
            MaintenanceCleanupFlow Flow(Func<MaintenancePolicyObservation?>? refresh = null) =>
                new(Open, refresh ?? (() => policy), () => clock);

            using (var flow = Flow())
            {
                Check(flow.State == CleanupFlowState.Idle && flow.SelectionCount == 0 &&
                    flow.Prepare(token) == CleanupFlowState.Idle && opens == 0 && AllExist(),
                    "initial selection empty and nothing pre-marked or prepared");
            }
            using (var flow = new MaintenanceCleanupFlow((_, t) => MaintenanceCleanupSession.TryOpenProduction(t), () => null, () => clock))
            {
                flow.SetSelection([Item(0)]);
                Check(flow.Prepare(token) == CleanupFlowState.Unavailable && !flow.RequestConfirmation() &&
                    !flow.Confirm() && flow.RunConfirmed(null, token).State == CleanupFlowState.Unavailable && AllExist(),
                    "production unavailable without confirmation panel or fallback");
            }
            using (var flow = Flow())
            {
                flow.SetSelection([Item(0), Item(1)]);
                var progress = new List<CleanupProgressSnapshot>();
                Check(flow.Prepare(token) == CleanupFlowState.Prepared && flow.RequestConfirmation() &&
                    flow.Confirm() && flow.RunConfirmed(progress.Add, token) is
                        { State: CleanupFlowState.Completed, ObservedBytes: 8, TotalBytes: 8 } &&
                    progress.Select(p => p.ObservedBytes).SequenceEqual([3L, 8L]) && AllExist(),
                    "confirmed subset only completes with distinct per-target bytes");
            }
            using (var flow = Flow())
            {
                flow.SetSelection([Item(0), Item(1)]);
                flow.Prepare(token); flow.RequestConfirmation();
                Check(flow.Refuse() == CleanupFlowState.Refused && !flow.Confirm() &&
                    flow.RunConfirmed(null, token).State == CleanupFlowState.Refused && AllExist(),
                    "refusal means do not execute and preserves fixtures");
                flow.SetSelection([Item(2)]);
                flow.Prepare(token); flow.RequestConfirmation();
                Check(flow.Confirm() && flow.RunConfirmed(null, token).State == CleanupFlowState.Completed && AllExist(),
                    "reprepare and reconfirm after refusal uses a new session");
            }
            clock = now;
            using (var flow = Flow())
            {
                flow.SetSelection([Item(0)]);
                flow.Prepare(token); flow.RequestConfirmation();
                clock = now.AddMinutes(3);
                Check(flow.ExpireIfNeeded() && flow.State == CleanupFlowState.Expired && !flow.Confirm() &&
                    flow.RunConfirmed(null, token).State == CleanupFlowState.Expired && AllExist(),
                    "confirmation timeout expires without execution");
            }
            clock = now;
            using (var flow = Flow())
            {
                flow.SetSelection([Item(0), Item(1)]);
                flow.Prepare(token); flow.RequestConfirmation();
                clock = now.AddSeconds(119);
                bool confirmed = flow.Confirm();
                clock = now.AddSeconds(121);
                Check(confirmed && flow.RunConfirmed(null, token).State == CleanupFlowState.Expired && AllExist(),
                    "confirmation never cloned or reissued with fresh validity");
            }
            clock = now;
            using (var flow = Flow())
            {
                flow.SetSelection([Item(0)]);
                flow.Prepare(token); flow.RequestConfirmation();
                flow.SetSelection([Item(1)]);
                Check(flow.State == CleanupFlowState.Selected && !flow.Confirm() &&
                    flow.RunConfirmed(null, token).State == CleanupFlowState.Selected && AllExist(),
                    "selection change invalidates preparation and confirmation");
            }
            using (var flow = Flow())
            {
                bool windows = flow.SetSelection([new("a.tmp", 3, TemporaryScope.Windows)]);
                bool duplicate = flow.SetSelection([Item(0), Item(0)]);
                bool oversized = flow.SetSelection([new("a.tmp", MaintenanceCleanupFlow.MaxTotalBytes + 1, TemporaryScope.CurrentUser)]);
                bool tooMany = flow.SetSelection(Enumerable.Range(0, 33)
                    .Select(i => new CleanupSelectionItem($"f{i}.tmp", 1, TemporaryScope.CurrentUser)).ToArray());
                Check(!windows && !duplicate && !oversized && !tooMany && flow.State == CleanupFlowState.Idle && AllExist(),
                    "windows scope duplicates and visible limits rejected before session");
            }
            int reads = 0;
            using (var flow = Flow(() => ++reads > 3 ? throw new InvalidOperationException("refresh defect") : policy))
            {
                flow.SetSelection([Item(0), Item(1)]);
                flow.Prepare(token); flow.RequestConfirmation(); flow.Confirm();
                var result = flow.RunConfirmed(null, token);
                Check(result.State == CleanupFlowState.Blocked && result.ObservedBytes == 3 && AllExist(),
                    "refresh exception structured as blocked preserving observed bytes");
            }
            using (var flow = Flow())
            using (var cts = new CancellationTokenSource())
            {
                flow.SetSelection([Item(0), Item(1)]);
                flow.Prepare(token); flow.RequestConfirmation(); flow.Confirm();
                var result = flow.RunConfirmed(p => { if (p.Completed == 1) cts.Cancel(); }, cts.Token);
                Check(result.State == CleanupFlowState.Cancelled && result.ObservedBytes == 3 && AllExist(),
                    "cancellation structured preserving observed bytes");
            }
            using (var flow = Flow())
            {
                flow.SetSelection([Item(0), Item(1)]);
                flow.Prepare(token); flow.RequestConfirmation(); flow.Confirm();
                var task = Task.Run(() => flow.RunConfirmed(_ => flow.Dispose(), token));
                bool finished = task.Wait(TimeSpan.FromSeconds(30));
                Check(finished && (task.Result.State is CleanupFlowState.Blocked or CleanupFlowState.Cancelled
                    or CleanupFlowState.Completed) && AllExist(),
                    "dispose during run seals flow without deadlock or exception");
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
        if (count != 12) throw new InvalidOperationException("Incomplete DESK-14B flow ledger.");
        Console.WriteLine("DESK-14B cleanup confirmation flow: 12 tests passed.");
    }
}
