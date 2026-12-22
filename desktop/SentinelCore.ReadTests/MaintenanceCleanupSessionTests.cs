using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-14A: closed policy+executor composition over disposable fixtures only.
// No production authority, no preexisting file is a target, and observation
// outcomes never delete anything.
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
            Console.WriteLine($"PASS: {++count:00}/08 {label}");
        }
        var token = CancellationToken.None;
        var now = DateTimeOffset.UtcNow;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        byte[] original = Envelope(key, own.UserSid, now);
        MaintenancePolicyObservation? Parse(byte[] bytes) => MaintenancePolicySource.Parse(bytes, DateTimeOffset.UtcNow, token);
        var policy = Parse(original) ?? throw new InvalidOperationException("Fixture policy unavailable.");
        var revoked = Parse(Envelope(key, own.UserSid, now, 5, 5, "deny"));
        Check(MaintenanceCleanupSession.TryOpenProduction(true, token) is null &&
            MaintenanceCleanupSession.TryOpenProduction(false, token) is null &&
            MaintenanceAuthority.LoadProduction() is null, "production entry denied without provisioned authority");
        string path = Directory.CreateTempSubdirectory("sc-desk14-").FullName;
        string[] names = ["a.tmp", "b.tmp", "c.tmp"];
        try
        {
            foreach (var name in names)
            {
                string p = Path.Combine(path, name);
                using (var f = new FileStream(p, FileMode.CreateNew, FileAccess.Write, FileShare.None)) f.WriteByte(42);
                File.SetCreationTimeUtc(p, now.UtcDateTime.AddDays(-14));
                File.SetLastWriteTimeUtc(p, now.UtcDateTime.AddDays(-14));
            }
            using var root = MaintenanceRootGuard.OpenDirectory(path, token)
                ?? throw new InvalidOperationException("Fixture root unavailable.");
            MaintenanceCleanupSession? Prepare(params string[] selected) =>
                MaintenanceCleanupSession.Prepare(root, selected, own, policy, token);
            Check(Prepare() is null && Prepare("../a.tmp") is null && Prepare("a.tmp", "a.tmp") is null &&
                Prepare("missing.tmp") is null, "closed selection rejects empty aliases duplicates and missing targets");
            using (var refused = Prepare("a.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var result = refused.ObserveAll(false, () => policy, null, token);
                Check(!result.Accepted && result.State == CleanupSessionState.Refused &&
                    refused.ObserveAll(true, () => policy, null, token).State == CleanupSessionState.Refused,
                    "refusal consumes the session without observation");
            }
            using (var session = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var progress = new List<CleanupSessionProgress>();
                var result = session.ObserveAll(true, () => policy, progress.Add, token);
                Check(session.TargetCount == 2 && session.TotalBytes == 2 && result.Accepted &&
                    result.State == CleanupSessionState.Completed && result.ObservedBytes == 2 &&
                    result.Outcomes.All(x => x == CleanupTargetOutcome.Observed) &&
                    progress.Select(x => x.Completed).SequenceEqual([1, 2]) &&
                    names.All(n => File.Exists(Path.Combine(path, n))),
                    "bound observation completes with progress and preserves fixtures");
                Check(session.ObserveAll(true, () => policy, null, token).State == CleanupSessionState.Refused,
                    "completed session cannot be replayed");
            }
            using (var blocked = Prepare("c.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var result = blocked.ObserveAll(true, () => revoked, null, token);
                Check(!result.Accepted && result.State == CleanupSessionState.Refused &&
                    File.Exists(Path.Combine(path, "c.tmp")), "revoked fresh policy refuses before admission");
            }
            using (var cancelled = Prepare("c.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            using (var cts = new CancellationTokenSource())
            {
                cts.Cancel();
                bool threw = false;
                try { cancelled.ObserveAll(true, () => policy, null, cts.Token); }
                catch (OperationCanceledException) { threw = true; }
                Check(threw && File.Exists(Path.Combine(path, "c.tmp")), "pre cancellation stops without mutation");
            }
            using (var fixture = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Session unavailable."))
            {
                var result = fixture.ExecuteFixture(true, () => policy, token);
                Check(result.Accepted && result.ConfirmedLogicalBytes == 2 &&
                    result.Outcomes.All(x => x == MaintenanceRemovalState.Removed) &&
                    !File.Exists(Path.Combine(path, "a.tmp")) && !File.Exists(Path.Combine(path, "b.tmp")) &&
                    File.Exists(Path.Combine(path, "c.tmp")),
                    "fixture disposition removes only the selected disposable slots");
            }
        }
        finally
        {
            foreach (var name in names)
            {
                string p = Path.Combine(path, name);
                if (File.Exists(p)) File.Delete(p);
            }
            Directory.Delete(path);
        }
        if (count != 8) throw new InvalidOperationException("Incomplete DESK-14A ledger.");
        Console.WriteLine("DESK-14A cleanup session composition: 8 tests passed.");
    }
}
