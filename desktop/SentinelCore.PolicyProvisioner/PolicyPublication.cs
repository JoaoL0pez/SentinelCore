using SentinelCore.Desktop;

namespace SentinelCore.PolicyProvisioner;

internal enum PublicationState { Refused, Preview, Confirmed, Indeterminate }
internal sealed record PolicyValue(bool Known, byte[]? Bytes);
internal static class PolicyPublication
{
    // Caller holds a cooperative administrative reservation; a failed/uncertain write is never retried.
    internal static PublicationState Run(Func<PolicyValue> read, Func<byte[], bool> write, byte[] candidate,
        byte[] pin, string sid, long floor, string expected, bool publish, CancellationToken token)
    {
        bool attempted = false;
        try
        {
            token.ThrowIfCancellationRequested();
            var prior = read();
            if (!prior.Known) return PublicationState.Refused;
            var plan = MaintenanceProvisioningPlan.Prepare(prior.Bytes, candidate, prior.Bytes is null, pin, sid, floor, DateTimeOffset.UtcNow, token);
            if (plan is null || (plan.PreviousDigest ?? "ABSENT") != expected) return PublicationState.Refused;
            var fresh = read();
            if (!fresh.Known || !plan.MatchesPredecessor(fresh.Bytes, token)) return PublicationState.Refused;
            if (!publish) return PublicationState.Preview;
            // Re-evaluate current validity before the irreversible publication attempt.
            var refreshed = MaintenanceProvisioningPlan.Prepare(fresh.Bytes, plan.CopyEnvelope(), fresh.Bytes is null, pin, sid, floor, DateTimeOffset.UtcNow, token);
            if (refreshed is null || refreshed.ProposedDigest != plan.ProposedDigest) return PublicationState.Refused;
            token.ThrowIfCancellationRequested();
            attempted = true;
            if (!write(plan.CopyEnvelope())) return PublicationState.Indeterminate;
            var after = read();
            if (!after.Known || after.Bytes is null || !after.Bytes.AsSpan().SequenceEqual(plan.CopyEnvelope())) return PublicationState.Indeterminate;
            var observed = MaintenancePolicySource.Parse(after.Bytes, DateTimeOffset.UtcNow, CancellationToken.None);
            return observed?.Digest == plan.ProposedDigest ? PublicationState.Confirmed : PublicationState.Indeterminate;
        }
        catch (Exception) { return attempted ? PublicationState.Indeterminate : PublicationState.Refused; }
    }
}
