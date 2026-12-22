using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class MaintenanceBoundReviewTests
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
    private static byte[] Descriptor(string sddl)
    {
        var sd = new RawSecurityDescriptor(sddl); var b = new byte[sd.BinaryLength]; sd.GetBinaryForm(b, 0); return b;
    }
    // Child can only reserve a first-level disposable fixture under its own temp folder.
    // No deletion, arbitrary target path, file contents or production policy access.
    internal static async Task<int> RunChildAsync()
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        try
        {
            byte[] input = new byte[128]; var stream = Console.OpenStandardInput();
            int length = await stream.ReadAtLeastAsync(input, 1, false, timeout.Token);
            while (length < input.Length)
            {
                int n = await stream.ReadAsync(input.AsMemory(length), timeout.Token);
                if (n == 0) break; length += n;
            }
            if (length is < 1 or >= 128) return 3;
            string leaf = Encoding.ASCII.GetString(input, 0, length);
            if (!leaf.StartsWith("sc-bound-", StringComparison.Ordinal) || leaf.Contains("..", StringComparison.Ordinal) || leaf.Any(c => !char.IsAsciiLetterOrDigit(c) && c is not ('-' or '.' or '_'))) return 3;
            string path = Path.Combine(Path.GetTempPath().TrimEnd('\\'), leaf);
            var own = MaintenancePrincipal.Observe();
            if (own is null) return 3;
            using var root = MaintenanceRootGuard.OpenDirectory(path, timeout.Token);
            if (root is null) return 3;
            using var key = RSA.Create(2048); var now = DateTimeOffset.UtcNow;
            var policy = MaintenancePolicySource.Parse(Envelope(key, own.UserSid, now), now, timeout.Token);
            if (policy is null) return 3;
            using var admission = MaintenanceNativeAdmission.TryPrepare(root, policy.Authority, own, true, policy.Floor, timeout.Token);
            return admission is null ? 2 : 0;
        }
        catch { return 3; }
    }
    private static async Task<int> Probe(string fixture)
    {
        string executable = Environment.ProcessPath ?? throw new InvalidOperationException("Test host unavailable.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, CreateNoWindow = true };
        if (string.Equals(Path.GetFileName(executable), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--maintenance-bound-fixture-child");
        using var child = Process.Start(start) ?? throw new InvalidOperationException("Test child unavailable.");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        try
        {
            await child.StandardInput.BaseStream.WriteAsync(Encoding.ASCII.GetBytes(Path.GetFileName(fixture)), timeout.Token);
            child.StandardInput.Close(); await child.WaitForExitAsync(timeout.Token); return child.ExitCode;
        }
        finally
        {
            if (!child.HasExited) { try { child.Kill(); } catch (InvalidOperationException) when (child.HasExited) { }
                if (!child.WaitForExit(5000)) throw new InvalidOperationException("Owned child did not terminate."); }
        }
    }
    internal static async Task RunAsync()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13U/V failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var token = CancellationToken.None; var now = DateTimeOffset.UtcNow;
        var own = MaintenancePrincipal.Observe() ?? throw new InvalidOperationException("Token unavailable.");
        using var key = RSA.Create(2048);
        byte[] original = Envelope(key, own.UserSid, now);
        MaintenancePolicyObservation? Parse(byte[] bytes) => MaintenancePolicySource.Parse(bytes, DateTimeOffset.UtcNow, token);
        var policy = Parse(original) ?? throw new InvalidOperationException("Fixture policy unavailable.");
        Check(MaintenancePolicySource.ProtectedDescriptor(Descriptor("O:SYD:P(A;;KA;;;SY)(A;;KA;;;BA)(A;;KR;;;BU)")), "trusted owner and read only users accepted");
        Check(!MaintenancePolicySource.ProtectedDescriptor(Descriptor("O:BUD:P(A;;KA;;;SY)")) &&
            !MaintenancePolicySource.ProtectedDescriptor(Descriptor("O:SYD:P(A;;KW;;;BU)")) &&
            !MaintenancePolicySource.ProtectedDescriptor(Descriptor("O:SY")), "untrusted owner write and absent dacl denied");
        Check(policy.Authority.Allows(own, TemporaryScope.CurrentUser, true, now, policy.Floor) && Parse(original)?.Digest == policy.Digest &&
            MaintenanceAuthority.LoadProduction() is null, "canonical envelope bound without production enrollment");
        Check(Parse(Envelope(key, own.UserSid, now, floor: 5)) is null && Parse(original.Concat(new byte[] { 10 }).ToArray()) is null &&
            Parse(new byte[4097]) is null, "stale malformed and oversized envelopes denied");
        var revoked = Parse(Envelope(key, own.UserSid, now, 5, 5, "deny"));
        Check(revoked is not null && !revoked.Authority.Allows(own, TemporaryScope.CurrentUser, true, now, revoked.Floor) && revoked.Digest != policy.Digest, "signed revocation denies and changes observation");
        string temp = Path.GetTempPath().TrimEnd('\\'); FileIntegrity.CheckDirectoryPath(temp, token);
        string path = Directory.CreateTempSubdirectory("sc-bound-").FullName;
        string[] names = ["a.tmp", "b.tmp", "note.txt"];
        try
        {
            foreach (var name in names)
            {
                string p = Path.Combine(path, name);
                using (var f = new FileStream(p, FileMode.CreateNew, FileAccess.Write, FileShare.None)) f.WriteByte(42);
                File.SetCreationTimeUtc(p, now.UtcDateTime.AddDays(-14)); File.SetLastWriteTimeUtc(p, now.UtcDateTime.AddDays(-14));
            }
            using var root = MaintenanceRootGuard.OpenDirectory(path, token) ?? throw new InvalidOperationException("Fixture root unavailable.");
            var a = root.ObserveLeaf("a.tmp", now, token); var b = root.ObserveLeaf("b.tmp", now, token);
            Check(a is not null && b is not null && a.File != b.File && a.Root == b.Root && a.Bytes == 1, "physical leaf evidence distinguishes equal length files");
            MaintenanceBoundReview? Prepare(params string[] selected) => MaintenanceBoundReview.Prepare(root, selected, own, policy, token);
            Check(Prepare("../a.tmp") is null && Prepare("note.txt") is null && Prepare("a.tmp", "a.tmp") is null &&
                Prepare() is null && Prepare("missing.tmp") is null, "closed bounded selection rejects aliases and missing targets");
            using (var refused = Prepare("a.tmp") ?? throw new InvalidOperationException("Review unavailable."))
                Check(!refused.Start(false, () => policy, token) && !refused.Start(true, () => policy, token), "refusal consumes physical review");
            using (var reviewed = Prepare("a.tmp", "b.tmp") ?? throw new InvalidOperationException("Review unavailable."))
            {
                Check(reviewed.Start(true, () => policy, token) && !reviewed.Start(true, () => policy, token) && reviewed.ObserveNext(() => policy, token), "selection and current policy bound to one admission");
                Check(await Probe(path) == 2 && !reviewed.ObserveNext(() => revoked, token) && !reviewed.ObserveNext(() => policy, token), "distinct process blocked and revoked review sealed");
            }
            Check(await Probe(path) == 0, "distinct process admitted after release");
            using (var changed = Prepare("b.tmp") ?? throw new InvalidOperationException("Review unavailable."))
            {
                if (!changed.Start(true, () => policy, token)) throw new InvalidOperationException("Admission unavailable.");
                File.SetLastWriteTimeUtc(Path.Combine(path, "b.tmp"), now.UtcDateTime.AddDays(-13));
                Check(!changed.ObserveNext(() => policy, token) && !changed.ObserveNext(() => policy, token) && names.All(n => File.Exists(Path.Combine(path, n))), "changed metadata seals review and preserves all fixtures");
            }
        }
        finally { foreach (var name in names) File.Delete(Path.Combine(path, name)); Directory.Delete(path); }
        Console.WriteLine("DESK-13U/V protected source and bound review: 12 tests passed.");
    }
}
