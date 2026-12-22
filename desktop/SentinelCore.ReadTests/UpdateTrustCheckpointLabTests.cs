using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class UpdateTrustCheckpointLabTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/10 {label}"); }
        string Hash(byte[] bytes) => Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
        using var key = RSA.Create(2048); using var other = RSA.Create(2048);
        byte[] spki = key.ExportSubjectPublicKeyInfo(), payload = Encoding.UTF8.GetBytes("fixture only");
        const string current = "v2.1.0-beta.1", next = "v2.1.0-beta.2", artifact = "SentinelCore-Portable-x64.zip";
        var now = new DateTimeOffset(2026,12,9,12,0,0,TimeSpan.Zero);
        var state = new UpdateTrustCheckpoint(current, 1, now.AddMinutes(-1), Hash(spki));
        byte[] bytes = UpdateTrustCheckpointLab.Encode(state);
        var digest = Hash(bytes);
        UpdateTrustCheckpoint? Recover(byte[] data, string? anchor = null, string? keyDigest = null, long floor = 1, DateTimeOffset? time = null) =>
            UpdateTrustCheckpointLab.Recover(data, anchor ?? digest, keyDigest ?? state.KeyDigest, floor, time ?? now);
        Check(Recover(bytes) == state, "checkpoint canonical roundtrip with external anchor");
        byte[] bad = (byte[])bytes.Clone(); bad[0] ^= 1;
        Check(Recover(bad) is null && Recover(bytes, Hash(bad)) is null, "altered bytes and wrong digest denied");
        Check(Recover(bytes, floor: 2) is null && Recover(bytes, keyDigest: Hash(other.ExportSubjectPublicKeyInfo())) is null, "external generation and key floor enforced");
        Check(Recover(bytes, time: now.AddHours(-1)) is null && Recover(bytes, time: now.ToOffset(TimeSpan.FromHours(1))) is null, "clock reversal and non UTC denied");
        byte[] noncanonical = Encoding.ASCII.GetBytes(Encoding.ASCII.GetString(bytes).Replace("\n1\n", "\n01\n"));
        Check(Recover(noncanonical, Hash(noncanonical)) is null && Recover(new byte[257]) is null, "noncanonical and oversized checkpoint denied");
        byte[] Manifest(string version, long generation) => JsonSerializer.SerializeToUtf8Bytes(new { schema=1,product="SentinelCore",repository=UpdateCatalogue.OfficialRepository,channel="beta",version,platform="win-x64",artifact,size=payload.Length,sha256=Hash(payload),generation,issued="2026-12-09T00:00:00Z",expires="2026-12-10T00:00:00Z" });
        UpdateTrustCheckpoint? Advance(UpdateTrustCheckpoint prior, string version = next, long generation = 2, byte[]? anchor = null, byte[]? content = null, RSA? signer = null, DateTimeOffset? time = null, CancellationToken token = default)
        {
            var manifest = Manifest(version, generation);
            using var stream = new MemoryStream(content ?? payload);
            return UpdateTrustCheckpointLab.VerifySuccessor(prior, manifest, (signer ?? key).SignData(manifest, HashAlgorithmName.SHA256, RSASignaturePadding.Pss), anchor ?? spki, current, version, UpdateChannel.Beta, artifact, time ?? now, stream, token);
        }
        var successor = Advance(state);
        Check(successor is not null && successor.Version == next && successor.Generation == 2 && successor.ObservedUtc == now && state.Generation == 1, "successor requires signed manifest and exact payload");
        Check(Advance(state, generation:1) is null && Advance(state, content:payload[..^1]) is null && Advance(state, signer:other) is null, "failed verification retains old checkpoint");
        Check(Advance(successor!, generation:3) is null && Advance(successor!, version:current,generation:4) is null, "higher generation cannot replay or downgrade version");
        Check(Advance(state, anchor:other.ExportSubjectPublicKeyInfo(), signer:other) is null && Advance(state, time:now.AddMinutes(-2)) is null, "successor denies key substitution and reversed clock");
        using var cts = new CancellationTokenSource(); cts.Cancel(); bool cancelled = false;
        try { Advance(state, token:cts.Token); } catch (OperationCanceledException) { cancelled = true; }
        Check(cancelled && state.Generation == 1, "cancelled verification never advances checkpoint");
        Console.WriteLine("UPD-03B trust checkpoint lab: 10 tests passed.");
    }
}
