using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// No command line path or production enrollment. Only newly created, fixed fixture slots.
internal static class MaintenanceExecutorFixtureTests
{
    private static byte[] Envelope(RSA key, string sid, DateTimeOffset now, long generation, long floor, string decision = "allow")
    {
        string N(long value) => value.ToString(CultureInfo.InvariantCulture);
        string B(byte[] bytes) => Convert.ToBase64String(bytes);
        byte[] data = Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-maintenance-policy-v1", sid, N(generation),
            N(now.AddMinutes(-1).ToUnixTimeSeconds()), N(now.AddHours(1).ToUnixTimeSeconds()), decision, ""));
        byte[] spki = key.ExportSubjectPublicKeyInfo();
        return Encoding.ASCII.GetBytes(string.Join("\n", "SentinelCore-machine-authority-v1", N(floor), B(SHA256.HashData(spki)),
            B(spki), B(data), B(key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)), ""));
    }

    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13W/X failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        var token = CancellationToken.None;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        using var other = RSA.Create(2048);
        byte[] pin = SHA256.HashData(key.ExportSubjectPublicKeyInfo());
        byte[] original = Envelope(key, own.UserSid, now, 4, 4);
        byte[] successor = Envelope(key, own.UserSid, now, 5, 5, "deny");
        MaintenanceProvisioningPlan? Plan(byte[]? old, byte[] next, bool absent = false, long floor = 4) =>
            MaintenanceProvisioningPlan.Prepare(old, next, absent, pin, own.UserSid, floor, now, token);
        var initial = Plan(null, original, true);
        Check(initial is not null && initial.MatchesPredecessor(null, token) && !initial.MatchesPredecessor(original, token) &&
            initial.CopyEnvelope().AsSpan().SequenceEqual(original) && Plan(null, original) is null && MaintenanceAuthority.LoadProduction() is null,
            "explicit initial provisioning plan without enrollment");
        var advance = Plan(original, successor);
        Check(advance is not null && advance.Generation == 5 && advance.MatchesPredecessor(original, token) &&
            !advance.MatchesPredecessor(successor, token) && !advance.MatchesPredecessor(null, token), "successor bound to exact predecessor");
        Check(Plan(original, original) is null && Plan(successor, original) is null && Plan(original, successor, floor: 5) is null &&
            Plan(original, Envelope(key, own.UserSid, now, 5, 4)) is null, "generation and floor regressions refused");
        Check(Plan(original, Envelope(other, own.UserSid, now, 5, 5)) is null &&
            Plan(original, Envelope(key, "S-1-5-18", now, 5, 5)) is null && Plan([1, 2, 3], successor) is null,
            "wrong authority user and corrupt predecessor refused");
        var detached = advance!.CopyEnvelope(); detached[0] ^= 1;
        Check(advance.CopyEnvelope().AsSpan().SequenceEqual(successor) &&
            MaintenancePolicySource.Parse(advance.CopyEnvelope(), now, token) is { } denial &&
            !denial.Authority.Allows(own, TemporaryScope.CurrentUser, true, now, denial.Floor), "detached revocation plan retains signed denial");

        var policy = MaintenancePolicySource.Parse(original, now, token) ?? throw new InvalidOperationException("Policy unavailable.");
        var revoked = MaintenancePolicySource.Parse(successor, now, token);
        string temp = Path.GetTempPath().TrimEnd('\\');
        FileIntegrity.CheckDirectoryPath(temp, token);
        string path = Directory.CreateTempSubdirectory("sc-executor-").FullName;
        string[] names = ["a.tmp", "b.tmp", "note.txt"];
        string P(string name) => Path.Combine(path, name);
        void Add(string name, int length)
        {
            using (var f = new FileStream(P(name), FileMode.CreateNew, FileAccess.Write, FileShare.None)) f.Write(new byte[length]);
            File.SetCreationTimeUtc(P(name), now.UtcDateTime.AddDays(-14));
            File.SetLastWriteTimeUtc(P(name), now.UtcDateTime.AddDays(-14));
        }
        bool AllPresent() => names.All(n => File.Exists(P(n)));
        try
        {
            Add("a.tmp", 8); Add("b.tmp", 13); Add("note.txt", 5);
            using var root = MaintenanceRootGuard.OpenDirectory(path, token) ?? throw new InvalidOperationException("Fixture root unavailable.");
            MaintenanceBoundReview Prepare(params string[] selection) => MaintenanceBoundReview.Prepare(root, selection, own, policy, token)
                ?? throw new InvalidOperationException("Fixture review unavailable.");
            using (var review = Prepare("a.tmp", "b.tmp"))
            {
                var refused = review.ExecuteFixture(false, () => policy, token);
                var replay = review.ExecuteFixture(true, () => policy, token);
                Check(!refused.Accepted && !replay.Accepted && refused.ConfirmedLogicalBytes == 0 && AllPresent(), "refusal seals executor without mutation");
            }
            using (var review = Prepare("a.tmp", "b.tmp"))
            {
                int reads = 0;
                var result = review.ExecuteFixture(true, () => ++reads == 3 ? revoked : policy, token);
                Check(result.Accepted && result.Outcomes.SequenceEqual(new[] { MaintenanceRemovalState.Blocked, MaintenanceRemovalState.NotStarted }) &&
                    result.ConfirmedLogicalBytes == 0 && AllPresent(), "revocation at exclusive handle blocks entire batch");
            }
            using (var review = Prepare("a.tmp", "b.tmp"))
            {
                File.SetLastWriteTimeUtc(P("a.tmp"), now.UtcDateTime.AddDays(-13));
                var result = review.ExecuteFixture(true, () => policy, token);
                Check(result.Accepted && result.Outcomes.SequenceEqual(new[] { MaintenanceRemovalState.Blocked, MaintenanceRemovalState.NotStarted }) &&
                    result.ConfirmedLogicalBytes == 0 && AllPresent(), "changed snapshot stops remaining targets");
            }
            using (var review = Prepare("a.tmp", "b.tmp"))
            using (var held = new FileStream(P("a.tmp"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                var result = review.ExecuteFixture(true, () => policy, token);
                Check(result.Accepted && result.Outcomes.SequenceEqual(new[] { MaintenanceRemovalState.Blocked, MaintenanceRemovalState.NotStarted }) &&
                    result.ConfirmedLogicalBytes == 0 && AllPresent(), "exclusive handle contention preserves fixtures");
            }
            using (var review = Prepare("a.tmp", "b.tmp"))
            using (var stop = new CancellationTokenSource())
            {
                stop.Cancel(); var result = review.ExecuteFixture(true, () => policy, stop.Token);
                Check(!result.Accepted && result.Outcomes[0] == MaintenanceRemovalState.Cancelled && result.ConfirmedLogicalBytes == 0 && AllPresent(),
                    "pre cancellation burns review without removal");
            }
            using (var review = Prepare("a.tmp", "b.tmp"))
            using (var stop = new CancellationTokenSource())
            {
                int reads = 0;
                var result = review.ExecuteFixture(true, () => { if (++reads == 4) stop.Cancel(); return policy; }, stop.Token);
                Check(result.Accepted && result.Outcomes.SequenceEqual(new[] { MaintenanceRemovalState.Removed, MaintenanceRemovalState.Cancelled }) &&
                    result.ConfirmedLogicalBytes == 8 && !File.Exists(P("a.tmp")) && File.Exists(P("b.tmp")) && File.Exists(P("note.txt")) &&
                    !review.ExecuteFixture(true, () => policy, token).Accepted, "cancellation preserves confirmed bytes and prevents replay");
            }
            Add("a.tmp", 8);
            using (var review = Prepare("a.tmp", "b.tmp"))
            {
                var result = review.ExecuteFixture(true, () => policy, token);
                Check(result.Accepted && result.Outcomes.All(x => x == MaintenanceRemovalState.Removed) && result.ConfirmedLogicalBytes == 21 &&
                    !File.Exists(P("a.tmp")) && !File.Exists(P("b.tmp")) && File.Exists(P("note.txt")), "same handle disposition confirms two selected slots only");
            }
        }
        finally { foreach (var name in names) File.Delete(P(name)); Directory.Delete(path); }
        Console.WriteLine("DESK-13W/X provisioning plan and executor fixture: 12 tests passed.");
    }
}
