using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;
using SentinelCore.PolicyProvisioner;

namespace SentinelCore.ReadTests;

internal static class MaintenancePublicationSelectionTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13Y/Z failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/10 {label}");
        }
        var token = CancellationToken.None;
        var now = DateTimeOffset.UtcNow;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        var spki = key.ExportSubjectPublicKeyInfo(); var pin = SHA256.HashData(spki);
        string N(long n) => n.ToString(CultureInfo.InvariantCulture);
        string B(byte[] b) => Convert.ToBase64String(b);
        byte[] Envelope(long gen, string decision)
        {
            var data = Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-maintenance-policy-v1", own.UserSid, N(gen),
                N(now.AddMinutes(-1).ToUnixTimeSeconds()), N(now.AddHours(1).ToUnixTimeSeconds()), decision, ""));
            return Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-machine-authority-v1", N(gen), B(pin), B(spki), B(data),
                B(key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)), ""));
        }
        byte[] original = Envelope(4, "allow"), revoked = Envelope(5, "deny");
        byte[]? value = null; int writes = 0; bool known = true;
        PolicyValue Read() => new(known, value);
        bool Write(byte[] b) { writes++; value = b; return true; }
        PublicationState Run(byte[] candidate, string expected, bool publish, Func<PolicyValue>? reader = null, Func<byte[], bool>? writer = null, CancellationToken ct = default) =>
            PolicyPublication.Run(reader ?? Read, writer ?? Write, candidate, pin, own.UserSid, 4, expected, publish, ct);
        Check(Run(original, "ABSENT", false) == PublicationState.Preview && writes == 0 && value is null, "preview does not write policy");
        known = false;
        Check(Run(original, "ABSENT", true) == PublicationState.Refused && writes == 0, "unknown is not confirmed absence");
        known = true; int reads = 0;
        Check(Run(original, "ABSENT", true, () => new(true, ++reads == 1 ? null : original)) == PublicationState.Refused && writes == 0,
            "changed predecessor blocks publication");
        Check(Run(original, "ABSENT", true) == PublicationState.Confirmed && writes == 1 && value!.AsSpan().SequenceEqual(original), "initial publication requires exact readback");
        string digest = Convert.ToHexString(SHA256.HashData(original));
        Check(Run(revoked, digest, true) == PublicationState.Confirmed && writes == 2 && value!.AsSpan().SequenceEqual(revoked) &&
            Run(original, Convert.ToHexString(SHA256.HashData(revoked)), true) == PublicationState.Refused && writes == 2, "revocation confirmed and rollback refused");
        value = original;
        Check(Run(revoked, digest, true, writer: _ => { writes++; return true; }) == PublicationState.Indeterminate && writes == 3,
            "unconfirmed publication never retries");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        Check(Run(revoked, digest, true, ct: cancelled.Token) == PublicationState.Refused && writes == 3, "cancelled publication does not write");

        string path = Directory.CreateTempSubdirectory("sc-visual-selection-").FullName;
        string file = Path.Combine(path, "a.tmp");
        try
        {
            using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write)) stream.WriteByte(1);
            File.SetCreationTimeUtc(file, now.UtcDateTime.AddDays(-10)); File.SetLastWriteTimeUtc(file, now.UtcDateTime.AddDays(-10));
            using var root = MaintenanceRootGuard.OpenDirectory(path, token) ?? throw new InvalidOperationException("Fixture unavailable.");
            var rows = new List<TemporaryReviewRow>();
            MaintenanceRead.ScanRoot(TemporaryScope.CurrentUser, path, now, token, review: rows, physicalRoot: root);
            Check(rows.Count == 1 && rows[0].Physical is not null && MaintenancePhysicalSelection.CheckRoot(root, rows, token), "flat row binds observed physical identity");
            Check(!MaintenancePhysicalSelection.Eligible([rows[0] with { Depth = 1 }]) &&
                !MaintenancePhysicalSelection.Eligible([rows[0] with { Scope = TemporaryScope.Windows }]) &&
                !MaintenancePhysicalSelection.Eligible([rows[0] with { Physical = null }]) &&
                !MaintenancePhysicalSelection.Eligible([rows[0], rows[0]]), "mixed scope missing and duplicate evidence refused");
            File.SetLastWriteTimeUtc(file, now.UtcDateTime.AddDays(-9));
            Check(!MaintenancePhysicalSelection.CheckRoot(root, rows, token) && File.Exists(file), "changed metadata refuses confirmation without removal");
        }
        finally { File.Delete(file); Directory.Delete(path); }
        Console.WriteLine("DESK-13Y/Z publication and visual selection: 10 tests passed.");
    }
}
