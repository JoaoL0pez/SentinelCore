using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-14A: closed policy+executor composition over disposable fixtures only.
// No production authority, no preexisting file is a target, and observation
// outcomes never delete anything. Corretivo 01: bound expiring confirmation,
// structured cancellation, per-target bytes and partial-progress accounting.
internal static class MaintenanceCleanupSessionTests
{
    private static byte[] Envelope(RSA key, string sid, DateTimeOffset now, long generation = 4, long floor = 4, string decision = "allow")
    {
        string N(long value) => value.ToString(CultureInfo.InvariantCulture);
        var data = Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-maintenance-policy-v1", sid, N(generation),
            N(now.AddMinutes(-1).ToUnixTimeSeconds()), N(now.AddHours(1).ToUnixTimeSeconds()), decision, ""));
        var spki = key.ExportSubjectPublicKeyInfo();
        string B(byte[] b) => Convert.ToBase64String(b);
        return Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-machine-authority-v1", N(floor), B(SHA256.HashData(spki)),
            B(spki), B(data), B(key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)), ""));
    }

    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-14A failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/13 {label}");
        }
        var token = CancellationToken.None;
        var now = DateTimeOffset.UtcNow;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        byte[] original = Envelope(key, own.UserSid, now);
        MaintenancePolicyObservation? Parse(byte[] bytes) => MaintenancePolicySource.Parse(bytes, DateTimeOffset.UtcNow, token);
        var policy = Parse(original) ?? throw new InvalidOperationException("Fixture policy unavailable.");
        var revoked = Parse(Envelope(key, own.UserSid, now, 5, 5, "deny"));
        Check(MaintenanceCleanupSession.TryOpenProduction(token) is null &&
            MaintenanceAuthority.LoadProduction() is null, "production entry denied without provisioned authority");
        string path = Directory.CreateTempSubdirectory("sc-desk14-").FullName;
        string[] names = ["a.tmp", "b.tmp", "c.tmp"];
        MaintenanceRootGuard? root = null;
        try
        {
            foreach (var name in names)
            {
                string p = Path.Combine(path, name);
                using (var f = new FileStream(p, FileMode.CreateNew, FileAccess.Write, FileShare.None)) f.WriteByte(42);
                File.SetCreationTimeUtc(p, now.UtcDateTime.AddDays(-14));
                File.SetLastWriteTimeUtc(p, now.UtcDateTime.AddDays(-14));
            }
            root = MaintenanceRootGuard.OpenDirectory(path, token)
                ?? throw new InvalidOperationException("Fixture root unavailable.");
            MaintenanceCleanupSession? Prepare(params string[] selected) =>
                MaintenanceCleanupSession.Prepare(root, selected, own, policy, token);
            var other = own with { Session = own.Session + 1 };
            Check(Prepare() is null && Prepare("../a.tmp") is null && Prepare("a.tmp", "a.tmp") is null &&
                Prepare("missing.tmp") is null && Prepare("sub/a.tmp") is null && Prepare("") is null &&
                Prepare(Enumerable.Range(0, 33).Select(i => $"f{i}.tmp").ToArray()) is null &&
                MaintenanceCleanupSession.Prepare(root, ["a.tmp"], own, null, token) is null &&
                MaintenanceCleanupSession.Prepare(root, ["a.tmp"], other, policy, token) is null,
                "closed selection rejects empty aliases duplicates and missing targets");
            using (var refused = Prepare("a.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var result = refused.ObserveAll(null, () => policy, null, token);
                Check(!result.Accepted && result.State == CleanupSessionState.Refused && result.ObservedBytes == 0 &&
                    refused.ObserveAll(refused.Confirm(), () => policy, null, token).State == CleanupSessionState.Refused,
                    "refusal consumes the session without observation");
            }
            using (var session = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var progress = new List<CleanupSessionProgress>();
                var result = session.ObserveAll(session.Confirm(), () => policy, progress.Add, token);
                Check(session.TargetCount == 2 && session.TotalBytes == 2 && result.Accepted &&
                    result.State == CleanupSessionState.Completed && result.ObservedBytes == 2 &&
                    result.TargetBytes.SequenceEqual([1L, 1L]) &&
                    result.Outcomes.All(x => x == CleanupTargetOutcome.Observed) &&
                    progress.Select(x => x.Completed).SequenceEqual([1, 2]) &&
                    progress.Select(x => x.ObservedBytes).SequenceEqual([1L, 2L]) &&
                    names.All(n => File.Exists(Path.Combine(path, n))),
                    "bound observation completes with progress and preserves fixtures");
                Check(session.ObserveAll(session.Confirm(), () => policy, null, token).State == CleanupSessionState.Refused,
                    "completed session cannot be replayed");
            }
            using (var blocked = Prepare("c.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var result = blocked.ObserveAll(blocked.Confirm(), () => revoked, null, token);
                Check(!result.Accepted && result.State == CleanupSessionState.Refused && result.ObservedBytes == 0 &&
                    File.Exists(Path.Combine(path, "c.tmp")), "revoked fresh policy refuses before admission");
            }
            using (var cancelled = Prepare("c.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                // Structured result, never an exception (corretivo 01).
                var result = cancelled.ObserveAll(cancelled.Confirm(), () => policy, null, cts.Token);
                Check(!result.Accepted && result.State == CleanupSessionState.Cancelled &&
                    result.Outcomes[0] == CleanupTargetOutcome.Cancelled && result.ObservedBytes == 0 &&
                    File.Exists(Path.Combine(path, "c.tmp")), "pre cancellation stops without mutation");
            }
            using (var first = Prepare("a.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            using (var second = Prepare("b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            using (var third = Prepare("c.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var foreign = second.ObserveAll(first.Confirm(), () => policy, null, token);
                var expired = first.ObserveAll(first.Confirm(TimeSpan.FromSeconds(-1)), () => policy, null, token);
                var ownResult = third.ObserveAll(third.Confirm(), () => policy, null, token);
                Check(foreign.State == CleanupSessionState.Refused && expired.State == CleanupSessionState.Refused &&
                    ownResult.State == CleanupSessionState.Completed && ownResult.ObservedBytes == 1 &&
                    names.All(n => File.Exists(Path.Combine(path, n))),
                    "confirmation binds session selection principal scope and expiry");
            }
            using (var partial = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            using (var cts = new CancellationTokenSource())
            {
                var result = partial.ObserveAll(partial.Confirm(), () => policy,
                    p => { if (p.Completed == 1) cts.Cancel(); }, cts.Token);
                Check(result.Accepted && result.State == CleanupSessionState.Cancelled &&
                    result.Outcomes.SequenceEqual([CleanupTargetOutcome.Observed, CleanupTargetOutcome.Cancelled]) &&
                    result.ObservedBytes == 1 && result.TargetBytes.SequenceEqual([1L, 1L]) &&
                    names.All(n => File.Exists(Path.Combine(path, n))),
                    "mid cancellation preserves confirmed observed bytes");
            }
            using (var faulty = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var result = faulty.ObserveAll(faulty.Confirm(), () => policy,
                    _ => throw new InvalidOperationException("progress sink"), token);
                Check(result.Accepted && result.State == CleanupSessionState.Blocked &&
                    result.Outcomes[0] == CleanupTargetOutcome.Observed && result.ObservedBytes == 1 &&
                    names.All(n => File.Exists(Path.Combine(path, n))),
                    "progress callback failure blocks preserving observed bytes");
            }
            using (var disposed = Prepare("c.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                disposed.Dispose();
                disposed.Dispose();
                Check(disposed.ObserveAll(disposed.Confirm(), () => policy, null, token).State == CleanupSessionState.Refused &&
                    File.Exists(Path.Combine(path, "c.tmp")), "dispose is idempotent and refuses later use");
            }
            using (var midway = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                int reads = 0;
                var result = midway.ObserveAll(midway.Confirm(),
                    () => ++reads > 3 ? revoked : policy, null, token);
                Check(result.Accepted && result.State == CleanupSessionState.Blocked &&
                    result.Outcomes.SequenceEqual([CleanupTargetOutcome.Observed, CleanupTargetOutcome.Blocked]) &&
                    result.ObservedBytes == 1 && names.All(n => File.Exists(Path.Combine(path, n))),
                    "mid block preserves confirmed observed bytes");
            }
            using (var fixture = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var result = fixture.ExecuteFixture(fixture.Confirm(), () => policy, token);
                Check(result.Accepted && result.ConfirmedLogicalBytes == 2 &&
                    result.Outcomes.All(x => x == MaintenanceRemovalState.Removed) &&
                    !fixture.ExecuteFixture(fixture.Confirm(), () => policy, token).Accepted &&
                    !File.Exists(Path.Combine(path, "a.tmp")) && !File.Exists(Path.Combine(path, "b.tmp")) &&
                    File.Exists(Path.Combine(path, "c.tmp")),
                    "fixture disposition removes only the selected disposable slots");
            }
        }
        finally
        {
            // Release the root guard handle before deleting the fixture tree;
            // sessions above are already disposed by their using blocks.
            root?.Dispose();
            foreach (var name in names)
            {
                string p = Path.Combine(path, name);
                if (File.Exists(p)) File.Delete(p);
            }
            Directory.Delete(path);
        }
        if (count != 13) throw new InvalidOperationException("Incomplete DESK-14A ledger.");
        Console.WriteLine("DESK-14A cleanup session composition: 13 tests passed.");
    }
}
