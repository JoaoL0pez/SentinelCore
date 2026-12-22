namespace SentinelCore.Desktop;

// DESK-14A: closed composition of the existing maintenance mechanisms for the
// future cleanup flow. It reuses MaintenanceBoundReview (physical selection,
// fresh signed policy, native admission/reservation and, in the fixture build
// only, same-handle disposition) instead of adding another laboratory.
// Production stays blocked: LoadProduction() is null until protected
// provisioning and durable rollback state are homologated, so the production
// entry below can never reach observation or disposition today.
internal enum CleanupSessionState { Prepared, Observing, Completed, Blocked, Cancelled, Refused }
internal enum CleanupTargetOutcome { NotStarted, Observed, Blocked, Cancelled }
internal sealed record CleanupSessionProgress(int Completed, int Total, long TotalBytes);
internal sealed record CleanupSessionResult(bool Accepted, CleanupSessionState State,
    CleanupTargetOutcome[] Outcomes, long ObservedBytes);

internal sealed class MaintenanceCleanupSession : IDisposable
{
    private readonly MaintenanceBoundReview review;
    private readonly object gate = new();
    private bool consumed;
    private MaintenanceCleanupSession(MaintenanceBoundReview review) => this.review = review;

    internal int TargetCount => review.TargetCount;
    internal long TotalBytes => review.TotalBytes;

    // Fixture/internal composition over an already verified policy observation
    // and disposable or explicitly selected roots. No production caller yet.
    internal static MaintenanceCleanupSession? Prepare(MaintenanceRootGuard root, IReadOnlyList<string> names,
        MaintenancePrincipal principal, MaintenancePolicyObservation? policy, CancellationToken token)
    {
        var review = MaintenanceBoundReview.Prepare(root, names, principal, policy, token);
        return review is null ? null : new(review);
    }

    // Only entry intended for a future production caller (DESK-14B). Deny by
    // default while there is no production authority: never substitute a
    // fixture policy, a cached consent or a renderer-supplied target list.
    internal static MaintenanceCleanupSession? TryOpenProduction(bool consent, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!consent || MaintenanceAuthority.LoadProduction() is null) return null;
        // Provisioning, durable generation floor/rollback and the production
        // root/selection binding are not homologated yet (see docs/DESK-14.md).
        return null;
    }

    // Sequential re-observation of every selected target under a fresh policy
    // observation per step. This is the DESK-14C progress/cancellation seam:
    // progress is reported after each target, cancellation stops before the
    // next target and no outcome here authorizes or performs deletion.
    internal CleanupSessionResult ObserveAll(bool consent, Func<MaintenancePolicyObservation?> refresh,
        Action<CleanupSessionProgress>? progress, CancellationToken token)
    {
        lock (gate)
        {
            var outcomes = Enumerable.Repeat(CleanupTargetOutcome.NotStarted, TargetCount).ToArray();
            if (consumed) return new(false, CleanupSessionState.Refused, outcomes, 0);
            consumed = true;
            bool accepted;
            try { accepted = review.Start(consent, refresh, token); }
            catch (OperationCanceledException)
            {
                outcomes[0] = CleanupTargetOutcome.Cancelled;
                return new(false, CleanupSessionState.Cancelled, outcomes, 0);
            }
            if (!accepted) return new(false, CleanupSessionState.Refused, outcomes, 0);
            for (int i = 0; i < outcomes.Length; i++)
            {
                if (token.IsCancellationRequested)
                {
                    outcomes[i] = CleanupTargetOutcome.Cancelled;
                    return new(true, CleanupSessionState.Cancelled, outcomes, 0);
                }
                bool observed;
                try { observed = review.ObserveNext(refresh, token); }
                catch (OperationCanceledException)
                {
                    outcomes[i] = CleanupTargetOutcome.Cancelled;
                    return new(true, CleanupSessionState.Cancelled, outcomes, 0);
                }
                if (!observed)
                {
                    outcomes[i] = CleanupTargetOutcome.Blocked;
                    return new(true, CleanupSessionState.Blocked, outcomes, 0);
                }
                outcomes[i] = CleanupTargetOutcome.Observed;
                progress?.Invoke(new(i + 1, outcomes.Length, TotalBytes));
            }
            return new(true, CleanupSessionState.Completed, outcomes, TotalBytes);
        }
    }

#if SENTINELCORE_EXECUTOR_FIXTURE
    // Test executable only: same-handle disposition of disposable fixture
    // slots through the existing bound review. No production/renderer caller.
    internal MaintenanceRemovalResult ExecuteFixture(bool consent,
        Func<MaintenancePolicyObservation?> refresh, CancellationToken token)
    {
        lock (gate)
        {
            if (consumed)
                return new(false, Array.AsReadOnly(
                    Enumerable.Repeat(MaintenanceRemovalState.NotStarted, TargetCount).ToArray()), 0);
            consumed = true;
            return review.ExecuteFixture(consent, refresh, token);
        }
    }
#endif

    public void Dispose() => review.Dispose();
}
