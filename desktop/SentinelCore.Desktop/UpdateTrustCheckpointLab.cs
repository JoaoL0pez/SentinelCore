using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;

namespace SentinelCore.Desktop;

// Fixture checkpoint bytes and independently supplied digest. Not a durable trust store.
internal sealed record UpdateTrustCheckpoint(string Version, long Generation, DateTimeOffset ObservedUtc, string KeyDigest);
internal static class UpdateTrustCheckpointLab
{
    private static bool Digest(string? value) => value is { Length: 64 } && value.All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f');
    private static string Hex(byte[] bytes) => Convert.ToHexString(bytes).ToLowerInvariant();
    private static bool Valid(UpdateTrustCheckpoint state) => UpdateVersion.TryParse(state.Version, out _) && state.Generation >= 0 &&
        state.ObservedUtc.Offset == TimeSpan.Zero && state.ObservedUtc >= DateTimeOffset.UnixEpoch && Digest(state.KeyDigest);

    internal static byte[] Encode(UpdateTrustCheckpoint state)
    {
        if (!Valid(state)) throw new ArgumentException("Invalid fixture checkpoint.");
        return Encoding.ASCII.GetBytes(FormattableString.Invariant($"SC-UPDATE-LAB-1\n{state.Version}\n{state.Generation}\n{state.ObservedUtc.UtcTicks}\n{state.KeyDigest}\n"));
    }

    internal static UpdateTrustCheckpoint? Recover(byte[] bytes, string trustedDigest, string expectedKeyDigest,
        long trustedMinimumGeneration, DateTimeOffset now)
    {
        if (bytes.Length is < 1 or > 256 || !Digest(trustedDigest) || !Digest(expectedKeyDigest) || trustedMinimumGeneration < 0 || now.Offset != TimeSpan.Zero) return null;
        var copy = (byte[])bytes.Clone();
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(copy), Convert.FromHexString(trustedDigest))) return null;
        var fields = Encoding.ASCII.GetString(copy).Split('\n');
        if (fields.Length != 6 || fields[0] != "SC-UPDATE-LAB-1" || fields[5] != "" || fields[4] != expectedKeyDigest ||
            !long.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out long generation) ||
            !long.TryParse(fields[3], NumberStyles.None, CultureInfo.InvariantCulture, out long ticks) ||
            ticks < DateTimeOffset.UnixEpoch.UtcTicks || ticks > DateTimeOffset.MaxValue.UtcTicks) return null;
        var state = new UpdateTrustCheckpoint(fields[1], generation, new DateTimeOffset(ticks, TimeSpan.Zero), fields[4]);
        if (!Valid(state) || generation < trustedMinimumGeneration || state.ObservedUtc > now || !copy.SequenceEqual(Encode(state))) return null;
        return state;
    }

    // Preview a successor only after the existing verifier validates exact signed bytes and package.
    // No mutation, execution, installation, automatic persistence or retry authorization.
    internal static UpdateTrustCheckpoint? VerifySuccessor(UpdateTrustCheckpoint state, byte[] manifest, byte[] signature,
        byte[] trustedSpki, string installed, string expected, UpdateChannel channel, string artifact,
        DateTimeOffset now, Stream package, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!Valid(state) || now.Offset != TimeSpan.Zero || now < state.ObservedUtc || trustedSpki.Length is < 1 or > 1024 ||
            !UpdateVersion.TryParse(state.Version, out var previous) || !UpdateVersion.TryParse(expected, out var proposed) || proposed.CompareTo(previous) <= 0) return null;
        byte[] anchor = (byte[])trustedSpki.Clone();
        if (Hex(SHA256.HashData(anchor)) != state.KeyDigest) return null;
        if (!UpdateManifestLab.VerifyWithGeneration(manifest, signature, anchor, installed, expected, channel, artifact,
            state.Generation, now, package, out long generation, token)) return null;
        token.ThrowIfCancellationRequested();
        return new(expected, generation, now, state.KeyDigest);
    }
}
