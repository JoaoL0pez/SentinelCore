using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class MaintenanceAdmissionTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13S/T failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var token = CancellationToken.None;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Maintenance token unavailable.");
        var old = WindowsPipeLabTests.TryMaintenanceToken() ?? throw new InvalidOperationException("IPC token unavailable.");
        Check(own.UserSid == old.UserSid && own.LogonSid == old.LogonSid && own.Session == old.Session, "native own token matches homologated evidence");
        Check(MaintenanceAuthority.LoadProduction() is null && MaintenanceNativeAdmission.TryOpenCurrentUser(true, token) is null &&
            MaintenanceNativeAdmission.TryOpenCurrentUser(false, token) is null, "missing production authority denies without fallback");
        using var key = RSA.Create(2048); using var otherKey = RSA.Create(2048);
        var spki = key.ExportSubjectPublicKeyInfo(); var pin = SHA256.HashData(spki);
        var now = DateTimeOffset.UtcNow;
        byte[] Data(string user, long gen = 4, string decision = "allow", long? start = null, long? end = null) => Encoding.ASCII.GetBytes(
            string.Join("\n", "SentinelCore-maintenance-policy-v1", user, gen.ToString(CultureInfo.InvariantCulture),
                (start ?? now.AddMinutes(-1).ToUnixTimeSeconds()).ToString(CultureInfo.InvariantCulture),
                (end ?? now.AddHours(1).ToUnixTimeSeconds()).ToString(CultureInfo.InvariantCulture), decision, ""));
        byte[] Sign(byte[] data) => key.SignData(data, HashAlgorithmName.SHA256, RSASignaturePadding.Pss);
        MaintenanceAuthority? Verify(byte[] data, long floor = 4) => MaintenanceAuthority.Verify(data, Sign(data), spki, pin, floor, now);
        var data = Data(own.UserSid); var policy = Verify(data) ?? throw new InvalidOperationException("Fixture authority refused.");
        Check(policy.Allows(own, TemporaryScope.CurrentUser, true, now, 4) && !policy.Allows(own, TemporaryScope.Windows, true, now, 4), "signed authority bound to current user scope");
        Check(!policy.Allows(own, TemporaryScope.CurrentUser, false, now, 4) &&
            Verify(Data(own.UserSid, decision: "deny"))?.Allows(own, TemporaryScope.CurrentUser, true, now, 4) == false, "consent and explicit policy denial take precedence");
        Check(!policy.Allows(own with { UserSid = "S-1-5-18" }, TemporaryScope.CurrentUser, true, now, 4) &&
            !policy.Allows(null, TemporaryScope.CurrentUser, true, now, 4), "wrong or missing user denied");
        Check(Verify(data, 5) is null && !policy.Allows(own, TemporaryScope.CurrentUser, true, now, 5) &&
            Verify(Data(own.UserSid, end: now.ToUnixTimeSeconds())) is null && !policy.Allows(own, TemporaryScope.CurrentUser, true, now.AddHours(2), 4), "generation floor and expiry enforced");
        Check(MaintenanceAuthority.Verify(data, Sign(data), spki, SHA256.HashData(otherKey.ExportSubjectPublicKeyInfo()), 4, now) is null &&
            MaintenanceAuthority.Verify(Data(own.UserSid, decision: "deny"), Sign(data), spki, pin, 4, now) is null &&
            Verify(Data(own.UserSid, decision: "ALLOW")) is null, "wrong anchor altered bytes and noncanonical policy denied");
        var temp = Path.GetTempPath().TrimEnd('\\'); FileIntegrity.CheckDirectoryPath(temp, token);
        string a = Directory.CreateTempSubdirectory("sc-admission-a-").FullName;
        string b = Directory.CreateTempSubdirectory("sc-admission-b-").FullName;
        try
        {
            using (var f = new FileStream(Path.Combine(a, "note.txt"), FileMode.CreateNew, FileAccess.Write, FileShare.None)) f.WriteByte(1);
            using var first = MaintenanceRootGuard.OpenDirectory(a, token) ?? throw new InvalidOperationException("Fixture root unavailable.");
            using var second = MaintenanceRootGuard.OpenDirectory(a, token) ?? throw new InvalidOperationException("Second root unavailable.");
            using var independent = MaintenanceRootGuard.OpenDirectory(b, token) ?? throw new InvalidOperationException("Independent root unavailable.");
            Check(MaintenanceNativeAdmission.TryPrepare(first, null, own, true, 4, token) is null &&
                MaintenanceNativeAdmission.TryPrepare(first, policy, own, false, 4, token) is null &&
                MaintenanceNativeAdmission.TryPrepare(first, policy, own with { Session = own.Session + 1 }, true, 4, token) is null, "native preflight denies missing policy refusal and wrong session");
            using (var admission = MaintenanceNativeAdmission.TryPrepare(first, policy, own, true, 4, token) ?? throw new InvalidOperationException("Fixture admission unavailable."))
            {
                Check(admission.Recheck(token) && MaintenanceNativeAdmission.TryPrepare(second, policy, own, true, 4, token) is null, "native shared scope refuses second reservation");
                using var separate = MaintenanceNativeAdmission.TryPrepare(independent, policy, own, true, 4, token);
                Check(separate is not null && separate.Recheck(token) && admission.Recheck(token), "independent physical scope admitted without file mutation");
                using var cancel = new CancellationTokenSource(); cancel.Cancel(); bool denied = false;
                try { _ = admission.Recheck(cancel.Token); } catch (OperationCanceledException) { denied = true; }
                Check(denied && !admission.Recheck(token) && MaintenanceNativeAdmission.TryPrepare(second, policy, own, true, 4, token) is null, "cancelled observation does not silently release reservation");
            }
            using var next = MaintenanceNativeAdmission.TryPrepare(second, policy, own, true, 4, token);
            Check(next is not null && next.Recheck(token) && File.Exists(Path.Combine(a, "note.txt")), "released scope admitted and fixture preserved");
        }
        finally { File.Delete(Path.Combine(a, "note.txt")); Directory.Delete(a); Directory.Delete(b); }
        Console.WriteLine("DESK-13S/T maintenance authority and admission: 12 tests passed.");
    }
}
