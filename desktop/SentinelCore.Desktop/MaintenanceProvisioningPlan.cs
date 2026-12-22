using System.Security.Cryptography;

namespace SentinelCore.Desktop;

// Offline administrative preparation only. The pin, user and floor must be supplied from
// independently trusted administrative state. No key creation, registry write, elevation or enrollment.
internal sealed class MaintenanceProvisioningPlan
{
    private readonly byte[] proposed;
    internal string? PreviousDigest { get; }
    internal string ProposedDigest { get; }
    internal long Generation { get; }
    private MaintenanceProvisioningPlan(byte[] proposed, string? previous, MaintenancePolicyObservation next)
    { this.proposed = proposed; PreviousDigest = previous; ProposedDigest = next.Digest; Generation = next.Authority.Generation; }
    internal byte[] CopyEnvelope() => (byte[])proposed.Clone();

    // First enrollment is explicit and only for known absence. An expired/corrupt predecessor
    // requires separate administrative recovery; there is no permissive replacement path.
    internal static MaintenanceProvisioningPlan? Prepare(byte[]? current, byte[] candidate, bool confirmedAbsent,
        byte[] trustedPin, string expectedUser, long trustedFloor, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (trustedPin.Length != 32 || trustedFloor < 1 || string.IsNullOrEmpty(expectedUser) ||
            candidate.Length is < 1 or > 4096 || (current is null) != confirmedAbsent) return null;
        var pin = Convert.ToHexString(trustedPin);
        candidate = (byte[])candidate.Clone();
        var next = MaintenancePolicySource.Parse(candidate, now, token);
        if (next is null || next.KeyDigest != pin || next.Authority.UserSid != expectedUser ||
            next.Floor != next.Authority.Generation || next.Floor < trustedFloor) return null;
        string? previous = null;
        if (current is not null)
        {
            var prior = MaintenancePolicySource.Parse(current, now, token);
            if (prior is null || prior.KeyDigest != pin || prior.Authority.UserSid != expectedUser ||
                prior.Floor != prior.Authority.Generation || prior.Floor < trustedFloor || next.Floor <= prior.Floor) return null;
            previous = prior.Digest;
        }
        token.ThrowIfCancellationRequested();
        return new(candidate, previous, next);
    }

    // Compare-and-publish precondition for a future privileged installer; not an atomic write.
    internal bool MatchesPredecessor(byte[]? observed, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        return PreviousDigest is null ? observed is null : observed is { Length: > 0 and <= 4096 } &&
            Convert.ToHexString(SHA256.HashData(observed)) == PreviousDigest;
    }
}
