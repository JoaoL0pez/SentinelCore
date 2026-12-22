using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;

namespace SentinelCore.Desktop;

// Fixture-only verification. No production key, durable anti-rollback state, file paths or execution.
internal static class UpdateManifestLab
{
    internal const int MaxManifestBytes = 4096, MaxPackageBytes = 512 * 1024 * 1024;
    internal static bool Verify(byte[] manifest, byte[] signature, byte[] trustedSpki, string installed,
        string expectedVersion, UpdateChannel selectedChannel, string expectedArtifact, long trustedGeneration,
        DateTimeOffset trustedNow, Stream package, CancellationToken token = default)
    {
        return VerifyWithGeneration(manifest, signature, trustedSpki, installed, expectedVersion, selectedChannel,
            expectedArtifact, trustedGeneration, trustedNow, package, out _, token);
    }

    internal static bool VerifyWithGeneration(byte[] manifest, byte[] signature, byte[] trustedSpki, string installed,
        string expectedVersion, UpdateChannel selectedChannel, string expectedArtifact, long trustedGeneration,
        DateTimeOffset trustedNow, Stream package, out long verifiedGeneration, CancellationToken token = default)
    {
        verifiedGeneration = 0;
        token.ThrowIfCancellationRequested();
        if (manifest.Length is < 1 or > MaxManifestBytes || signature.Length != 256 || trustedSpki.Length is < 1 or > 1024 ||
            trustedGeneration < 0 || trustedNow.Offset != TimeSpan.Zero || !Enum.IsDefined(selectedChannel) ||
            !UpdateVersion.TryParse(installed, out var current) || !UpdateVersion.TryParse(expectedVersion, out var expected) ||
            expected.CompareTo(current) <= 0 || (selectedChannel == UpdateChannel.Stable && expected.Beta.HasValue) ||
            expectedArtifact is not ("SentinelCore-Portable-x64.zip" or "SentinelCore-Setup-x64.exe")) return false;
        try
        {
            // Snapshot bounded input before verifying the exact bytes subsequently parsed.
            byte[] data = (byte[])manifest.Clone();
            byte[] anchor = (byte[])trustedSpki.Clone(), proof = (byte[])signature.Clone();
            _ = new UTF8Encoding(false, true).GetCharCount(data);
            using var key = RSA.Create();
            key.ImportSubjectPublicKeyInfo(anchor, out int read);
            if (read != anchor.Length || key.KeySize != 2048 || !key.VerifyData(data, proof, HashAlgorithmName.SHA256, RSASignaturePadding.Pss)) return false;
            using var doc = JsonDocument.Parse(data, new JsonDocumentOptions { MaxDepth = 4 });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return false;
            var fields = new HashSet<string>(StringComparer.Ordinal) { "schema", "product", "repository", "channel", "version", "platform", "artifact", "size", "sha256", "generation", "issued", "expires" };
            foreach (var p in root.EnumerateObject()) if (!fields.Remove(p.Name)) return false;
            if (fields.Count != 0) return false;
            string? S(string name) => root.GetProperty(name).ValueKind == JsonValueKind.String ? root.GetProperty(name).GetString() : null;
            bool N(string name, out long value) { value = 0; var p = root.GetProperty(name); return p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out value); }
            bool Date(string name, out DateTimeOffset value) => DateTimeOffset.TryParseExact(S(name), "yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out value);
            if (!N("schema", out long schema) || schema != 1 || S("product") != "SentinelCore" || S("repository") != UpdateCatalogue.OfficialRepository ||
                S("channel") != (expected.Beta.HasValue ? "beta" : "stable") || S("version") != expectedVersion || S("platform") != "win-x64" || S("artifact") != expectedArtifact ||
                !N("size", out long size) || size is < 1 or > MaxPackageBytes || !N("generation", out long generation) || generation <= trustedGeneration ||
                !Date("issued", out var issued) || !Date("expires", out var expires) || issued > trustedNow || expires <= trustedNow || expires <= issued || expires - issued > TimeSpan.FromDays(30)) return false;
            string? digest = S("sha256");
            if (digest is null || digest.Length != 64 || digest.Any(c => !(c is >= '0' and <= '9' or >= 'a' and <= 'f'))) return false;
            token.ThrowIfCancellationRequested();
            if (!package.CanRead || !package.CanSeek || package.Position != 0 || package.Length != size) return false;
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[65536];
            long remaining = size;
            while (remaining > 0)
            {
                token.ThrowIfCancellationRequested();
                int n = package.Read(buffer, 0, (int)Math.Min(buffer.Length, remaining));
                if (n <= 0) return false;
                hash.AppendData(buffer, 0, n);
                remaining -= n;
            }
            token.ThrowIfCancellationRequested();
            if (package.ReadByte() != -1 || package.Length != size || package.Position != size) return false;
            bool equal = CryptographicOperations.FixedTimeEquals(hash.GetHashAndReset(), Convert.FromHexString(digest));
            token.ThrowIfCancellationRequested();
            if (equal) verifiedGeneration = generation;
            return equal;
        }
        catch (Exception ex) when (ex is CryptographicException or JsonException or InvalidOperationException or IOException or ArgumentException or NotSupportedException) { token.ThrowIfCancellationRequested(); return false; }
    }
}
