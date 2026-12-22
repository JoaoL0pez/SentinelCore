using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-14B follow-up: isolated confirmation binding tests with their own
// disposable fixture, independent from the DESK-14A session ledger.
// Forged confirmations below exist only to prove refusal; the UI flow
// never clones or re-issues a confirmation.
internal static class MaintenanceConfirmationTests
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
            if (!ok) throw new InvalidOperationException("DESK-14B confirmation failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/08 {label}");
        }
        var token = CancellationToken.None;
        var now = DateTimeOffset.UtcNow;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        var policy = MaintenancePolicySource.Parse(Envelope(key, own.UserSid, now), now, token)
            ?? throw new InvalidOperationException("Fixture policy unavailable.");
        string path = Directory.CreateTempSubdirectory("sc-desk14b-confirm-").FullName;
        string[] names = ["a.tmp", "b.tmp"];
        int[] sizes = [3, 5];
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
            MaintenanceCleanupSession Prepare(params string[] selected) =>
                MaintenanceCleanupSession.Prepare(root, selected, own, policy, token)
                ?? throw new InvalidOperationException("Session unavailable.");
            bool AllExist() => names.All(n => File.Exists(Path.Combine(path, n)));
            CleanupConfirmation Forge(CleanupConfirmation c, string? digest = null,
                MaintenancePrincipal? principal = null, TemporaryScope? scope = null) =>
                new(c.SessionId, digest ?? c.SelectionDigest, principal ?? c.Principal,
                    scope ?? c.Scope, c.IssuedUtc, c.ExpiresUtc);

            using (var small = Prepare("a.tmp"))
            using (var large = Prepare("a.tmp", "b.tmp"))
            {
                var result = large.ObserveAll(small.Confirm(), () => policy, null, token);
                Check(result.State == CleanupSessionState.Refused && result.ObservedBytes == 0 && AllExist(),
                    "foreign confirmation with distinct selection size refused");
            }
            using (var session = Prepare("a.tmp"))
            {
                var forged = Forge(session.Confirm(), digest: new string('0', 64));
                Check(session.ObserveAll(forged, () => policy, null, token).State == CleanupSessionState.Refused && AllExist(),
                    "selection digest divergence refused");
            }
            using (var session = Prepare("a.tmp"))
            {
                var forged = Forge(session.Confirm(), principal: own with { Session = own.Session + 1 });
                Check(session.ObserveAll(forged, () => policy, null, token).State == CleanupSessionState.Refused && AllExist(),
                    "principal divergence refused");
            }
            using (var session = Prepare("a.tmp"))
            {
                var forged = Forge(session.Confirm(), scope: TemporaryScope.Windows);
                Check(session.ObserveAll(forged, () => policy, null, token).State == CleanupSessionState.Refused && AllExist(),
                    "windows scope never widens current user confirmation");
            }
            using (var session = Prepare("a.tmp"))
            {
                var expired = session.Confirm(TimeSpan.FromSeconds(-1));
                Check(session.ObserveAll(expired, () => policy, null, token).State == CleanupSessionState.Refused &&
                    session.ObserveAll(session.Confirm(), () => policy, null, token).State == CleanupSessionState.Refused && AllExist(),
                    "expired presentation consumes session without observation");
            }
            using (var session = Prepare("a.tmp"))
            {
                var confirmation = session.Confirm();
                var first = session.ObserveAll(confirmation, () => policy, null, token);
                var replay = session.ObserveAll(confirmation, () => policy, null, token);
                Check(first.State == CleanupSessionState.Completed && first.ObservedBytes == 3 &&
                    replay.State == CleanupSessionState.Refused && AllExist(),
                    "reused confirmation refused after single use");
            }
            using (var session = Prepare("a.tmp"))
            {
                var clamped = session.Confirm(TimeSpan.FromMinutes(30));
                Check(clamped.ExpiresUtc - clamped.IssuedUtc == MaintenanceCleanupSession.MaxConfirmationValidity && AllExist(),
                    "validity above ceiling clamped to two minutes");
            }
            using (var session = Prepare("b.tmp"))
            {
                var result = session.ObserveAll(session.Confirm(), () => policy, null, token);
                Check(result.State == CleanupSessionState.Completed && result.ObservedBytes == 5 &&
                    result.TargetBytes.SequenceEqual([5L]) && AllExist(),
                    "bound confirmation observes exact distinct byte total");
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
        if (count != 8) throw new InvalidOperationException("Incomplete DESK-14B confirmation ledger.");
        Console.WriteLine("DESK-14B confirmation binding: 8 tests passed.");
    }
}
