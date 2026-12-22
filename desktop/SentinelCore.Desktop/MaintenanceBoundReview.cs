namespace SentinelCore.Desktop;

// Desktop preparation is read-only; disposition candidate is exclusive to ReadTests. The caller owns
// the root guard. A fresh policy observation is required at each step, not cached consent.
internal sealed class MaintenanceBoundReview : IDisposable
{
    private const int MaxTargets = 32;
    private const long MaxBytes = 64L * 1024 * 1024;
    private readonly MaintenanceRootGuard root;
    private readonly MaintenancePrincipal principal;
    private readonly MaintenancePolicyObservation policy;
    private readonly MaintenanceRootGuard.LeafSnapshot[] rows;
    private readonly DateTimeOffset created;
    private readonly System.Diagnostics.Stopwatch age = System.Diagnostics.Stopwatch.StartNew();
    private MaintenanceNativeAdmission? admission;
    private readonly object gate = new();
    private bool consumed, sealedReview;
    private int next;
    private DateTimeOffset last;
    internal int TargetCount => rows.Length;
    internal long TotalBytes => rows.Sum(x => x.Bytes);
    // Per-target logical bytes in selection order (DESK-14A corretivo 01):
    // lets the session bind its confirmation digest and reconcile partial
    // progress per target instead of only a batch total.
    internal long[] TargetBytes => rows.Select(x => x.Bytes).ToArray();
    private MaintenanceBoundReview(MaintenanceRootGuard root, MaintenancePrincipal principal, MaintenancePolicyObservation policy,
        MaintenanceRootGuard.LeafSnapshot[] rows, DateTimeOffset created)
    { this.root = root; this.principal = principal; this.policy = policy; this.rows = rows; this.created = last = created; }

    internal static MaintenanceBoundReview? Prepare(MaintenanceRootGuard root, IReadOnlyList<string> names,
        MaintenancePrincipal principal, MaintenancePolicyObservation? policy, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var now = DateTimeOffset.UtcNow;
        if (policy is null || MaintenancePrincipal.Observe() != principal ||
            !policy.Authority.Allows(principal, TemporaryScope.CurrentUser, true, now, policy.Floor) ||
            names.Count is < 1 or > MaxTargets || !root.Recheck(token)) return null;
        var rows = new List<MaintenanceRootGuard.LeafSnapshot>();
        var seenNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var seenIds = new HashSet<MaintenanceRootGuard.DirectoryIdentity>();
        long total = 0;
        var selection = names.Take(MaxTargets + 1).ToArray();
        if (selection.Length is < 1 or > MaxTargets) return null;
        foreach (var name in selection)
        {
            token.ThrowIfCancellationRequested();
            if (!seenNames.Add(name)) return null;
            var item = root.ObserveLeaf(name, now, token);
            if (item is null || !seenIds.Add(item.File) || item.Bytes > MaxBytes - total) return null;
            total += item.Bytes; rows.Add(item);
        }
        token.ThrowIfCancellationRequested();
        return new(root, principal, policy, rows.ToArray(), now);
    }

    private bool Current(MaintenancePolicyObservation? fresh, DateTimeOffset now) =>
        !sealedReview && fresh is not null && fresh.Digest == policy.Digest && fresh.Floor == policy.Floor &&
        now >= created && now >= last && age.Elapsed < TimeSpan.FromMinutes(2) &&
        fresh.Authority.Allows(principal, TemporaryScope.CurrentUser, true, now, fresh.Floor) &&
        MaintenancePrincipal.Observe() == principal;

    internal bool Start(bool consent, Func<MaintenancePolicyObservation?> refresh, CancellationToken token)
    {
        lock (gate) return StartLocked(consent, refresh, token);
    }
    private bool StartLocked(bool consent, Func<MaintenancePolicyObservation?> refresh, CancellationToken token)
    {
        if (consumed || sealedReview) return false;
        consumed = true;
        try
        {
            token.ThrowIfCancellationRequested();
            if (!consent || !Current(refresh(), DateTimeOffset.UtcNow)) { sealedReview = true; return false; }
            admission = MaintenanceNativeAdmission.TryPrepare(root, policy.Authority, principal, true, policy.Floor, token);
            if (admission is null) sealedReview = true;
            return admission is not null;
        }
        catch { sealedReview = true; throw; }
    }

    // Sequential re-observation of the exact selected row. A true result is metadata evidence,
    // not a permit to delete later: the metadata handle closes before returning.
    internal bool ObserveNext(Func<MaintenancePolicyObservation?> refresh, CancellationToken token)
    {
        lock (gate) return ObserveNextLocked(refresh, token);
    }
    private bool ObserveNextLocked(Func<MaintenancePolicyObservation?> refresh, CancellationToken token)
    {
        if (sealedReview || admission is null || next >= rows.Length) return false;
        try
        {
            token.ThrowIfCancellationRequested();
            var now = DateTimeOffset.UtcNow;
            if (!Current(refresh(), now) || !admission.Recheck(token) || root.ObserveLeaf(rows[next].Name, now, token) != rows[next] ||
                !Current(refresh(), DateTimeOffset.UtcNow) || !admission.Recheck(token)) { sealedReview = true; return false; }
            last = DateTimeOffset.UtcNow;
            if (last < now) { sealedReview = true; return false; }
            next++; return true;
        }
        catch { sealedReview = true; throw; }
    }
#if SENTINELCORE_EXECUTOR_FIXTURE
    // Only compiled into the test executable. No production or renderer caller. Keep the
    // existing review, policy and reservation bound throughout the same-handle candidate.
    internal MaintenanceRemovalResult ExecuteFixture(bool consent, Func<MaintenancePolicyObservation?> refresh, CancellationToken token)
    {
        lock (gate)
        {
            var outcomes = Enumerable.Repeat(MaintenanceRemovalState.NotStarted, rows.Length).ToArray();
            long confirmed = 0;
            bool accepted = false;
            try
            {
                try { accepted = StartLocked(consent, refresh, token); }
                catch (OperationCanceledException) { outcomes[0] = MaintenanceRemovalState.Cancelled; }
                if (accepted)
                {
                    for (int i = 0; i < rows.Length; i++)
                    {
                        if (token.IsCancellationRequested) { outcomes[i] = MaintenanceRemovalState.Cancelled; break; }
                        bool Authorized()
                        {
                            var now = DateTimeOffset.UtcNow;
                            bool ok = Current(refresh(), now) && admission!.Recheck(token);
                            if (ok) last = now;
                            return ok;
                        }
                        // Check before obtaining DELETE access and again on that exact handle.
                        try
                        {
                            if (!Authorized()) { outcomes[i] = MaintenanceRemovalState.Blocked; break; }
                            outcomes[i] = root.RemoveReviewedLeaf(rows[i], Authorized, token);
                        }
                        catch (OperationCanceledException) { outcomes[i] = MaintenanceRemovalState.Cancelled; break; }
                        if (outcomes[i] != MaintenanceRemovalState.Removed) break;
                        confirmed += rows[i].Bytes;
                    }
                }
                return new(accepted, Array.AsReadOnly(outcomes), confirmed);
            }
            finally { sealedReview = true; admission?.Dispose(); }
        }
    }
#endif

    public void Dispose() { lock (gate) { sealedReview = true; admission?.Dispose(); } }
}
