using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace SentinelCore.Desktop;

// Proposed enterprise authority: signed exact bytes from an independently provisioned machine
// authority, never a key supplied alongside the policy. No production anchor or store yet.
internal sealed class MaintenanceAuthority
{
    private readonly string user;
    private readonly long generation;
    private readonly DateTimeOffset issued, expires;
    private readonly bool allowed;
    private MaintenanceAuthority(string user, long generation, DateTimeOffset issued, DateTimeOffset expires, bool allowed)
    { this.user = user; this.generation = generation; this.issued = issued; this.expires = expires; this.allowed = allowed; }

    internal string UserSid => user;
    internal long Generation => generation;

    internal static MaintenanceAuthority? LoadProduction() => null; // deny until protected provisioning and rollback state are homologated

    internal bool Allows(MaintenancePrincipal? principal, TemporaryScope scope, bool consent, DateTimeOffset now, long minimumGeneration) =>
        allowed && consent && principal is not null && principal.Session > 0 && principal.UserSid == user &&
        scope == TemporaryScope.CurrentUser && minimumGeneration > 0 && generation >= minimumGeneration &&
        now.Offset == TimeSpan.Zero && issued <= now && now < expires;

    // Closed canonical format: domain, SID, generation, issued/expires Unix seconds, allow/deny; final LF.
    // The expected key digest and generation floor are independent trusted inputs, never policy fields.
    internal static MaintenanceAuthority? Verify(byte[] data, byte[] proof, byte[] spki, byte[] expectedKeyDigest,
        long minimumGeneration, DateTimeOffset now, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (data.Length is < 1 or > 512 || proof.Length != 256 || spki.Length is < 1 or > 1024 ||
            expectedKeyDigest.Length != 32 || minimumGeneration < 1 || now.Offset != TimeSpan.Zero) return null;
        try
        {
            data = (byte[])data.Clone(); proof = (byte[])proof.Clone(); spki = (byte[])spki.Clone();
            expectedKeyDigest = (byte[])expectedKeyDigest.Clone();
            if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(spki), expectedKeyDigest) || data.Any(b => b > 127)) return null;
            using var key = RSA.Create(); key.ImportSubjectPublicKeyInfo(spki, out int read);
            if (read != spki.Length || key.KeySize != 2048 || !key.VerifyData(data, proof, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)) return null;
            string[] fields = Encoding.ASCII.GetString(data).Split('\n');
            if (fields.Length != 7 || fields[0] != "SentinelCore-maintenance-policy-v1" || fields[6] != "" ||
                fields[5] is not ("allow" or "deny") || fields[1].Length is < 1 or > 184 ||
                new SecurityIdentifier(fields[1]).Value != fields[1]) return null;
            bool Number(int i, out long n) => long.TryParse(fields[i], NumberStyles.None, CultureInfo.InvariantCulture, out n) &&
                n.ToString(CultureInfo.InvariantCulture) == fields[i];
            if (!Number(2, out long gen) || gen < minimumGeneration || !Number(3, out long start) || !Number(4, out long end)) return null;
            var issued = DateTimeOffset.FromUnixTimeSeconds(start); var expires = DateTimeOffset.FromUnixTimeSeconds(end);
            if (issued > now || expires <= now || expires <= issued || expires - issued > TimeSpan.FromDays(7)) return null;
            token.ThrowIfCancellationRequested();
            return new(fields[1], gen, issued, expires, fields[5] == "allow");
        }
        catch (Exception ex) when (ex is CryptographicException or ArgumentException or InvalidOperationException or NotSupportedException)
        { token.ThrowIfCancellationRequested(); return null; }
    }
}
