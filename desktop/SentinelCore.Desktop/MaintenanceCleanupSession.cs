using System.Security.Cryptography;
using System.Text;

namespace SentinelCore.Desktop;

// DESK-14A: closed composition of the existing maintenance mechanisms for the
// future cleanup flow. It reuses MaintenanceBoundReview (physical selection,
// fresh signed policy, native admission/reservation and, in the fixture build
// only, same-handle disposition) instead of adding another laboratory.
// Production stays blocked: LoadProduction() is null until protected
// provisioning and durable rollback state are homologated, so the production
// entry below can never reach observation or disposition today.
//
// DESK-14A corretivo 01 (cross-review): consent is no longer a bare bool.
// CleanupConfirmation binds one prepared session, its exact selection digest
// (root identity, names and logical bytes), the principal, the CurrentUser
// scope and a short expiry; it is single-use. Results are structured in every
// path (including cancellation): ObservedBytes only ever counts targets whose
// outcome is Observed, and TargetBytes exposes the per-target logical bytes
// so DESK-14C can reconcile partial progress without guessing.
internal enum CleanupSessionState { Prepared, Observing, Completed, Blocked, Cancelled, Refused }
internal enum CleanupTargetOutcome { NotStarted, Observed, Blocked, Cancelled }
internal sealed record CleanupSessionProgress(int Completed, int Total, long ObservedBytes, long TotalBytes);
internal sealed record CleanupSessionResult(bool Accepted, CleanupSessionState State,
    CleanupTargetOutcome[] Outcomes, long[] TargetBytes, long ObservedBytes);

// Issued only by MaintenanceCleanupSession.Confirm for that exact session.
// A confirmation from another session, an expired one, or a reused one is
// refused; presenting any confirmation (valid or not) consumes the session,
// so a refused attempt requires reprepare + reconfirm (DESK-14B flow).
internal sealed class CleanupConfirmation
{
    internal Guid SessionId { get; }
    internal string SelectionDigest { get; }
    internal MaintenancePrincipal Principal { get; }
    internal TemporaryScope Scope { get; }
    internal DateTimeOffset IssuedUtc { get; }
    internal DateTimeOffset ExpiresUtc { get; }
    internal CleanupConfirmation(Guid sessionId, string selectionDigest, MaintenancePrincipal principal,
        TemporaryScope scope, DateTimeOffset issuedUtc, DateTimeOffset expiresUtc)
    {
        SessionId = sessionId; SelectionDigest = selectionDigest; Principal = principal;
        Scope = scope; IssuedUtc = issuedUtc; ExpiresUtc = expiresUtc;
    }
}

internal sealed class MaintenanceCleanupSession : IDisposable
{
    // Aligned with the bound review's own two-minute freshness window.
    internal static readonly TimeSpan MaxConfirmationValidity = TimeSpan.FromMinutes(2);
    private readonly MaintenanceBoundReview review;
    private readonly MaintenancePrincipal principal;
    private readonly Guid sessionId = Guid.NewGuid();
    private readonly string selectionDigest;
    private readonly long[] targetBytes;
    private readonly object gate = new();
    private bool consumed;
    private bool disposed;
    private MaintenanceCleanupSession(MaintenanceBoundReview review, MaintenancePrincipal principal,
        MaintenanceRootGuard root, IReadOnlyList<string> names)
    {
        this.review = review; this.principal = principal;
        targetBytes = review.TargetBytes;
        var text = new StringBuilder();
        text.Append(root.RootKey.Volume).Append(':').Append(root.RootKey.Index);
        for (int i = 0; i < names.Count; i++)
            text.Append('\n').Append(names[i]).Append(':').Append(targetBytes[i]);
        selectionDigest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text.ToString())));
    }

    internal int TargetCount => review.TargetCount;
    internal long TotalBytes => review.TotalBytes;

    // Fixture/internal composition over an already verified policy observation
    // and disposable or explicitly selected roots. No production caller yet.
    internal static MaintenanceCleanupSession? Prepare(MaintenanceRootGuard root, IReadOnlyList<string> names,
        MaintenancePrincipal principal, MaintenancePolicyObservation? policy, CancellationToken token)
    {
        var review = MaintenanceBoundReview.Prepare(root, names, principal, policy, token);
        return review is null ? null : new(review, principal, root, names);
    }

    // Only entry intended for a future production caller (DESK-14B). Deny by
    // default while there is no production authority: never substitute a
    // fixture policy, a cached consent or a renderer-supplied target list.
    // Note the scope distinction: the signed authority is provisioned for the
    // machine (LocalMachine/HKLM, DESK-13U/Y) while the cleanup scope it may
    // authorize here is TemporaryScope.CurrentUser only; a machine authority
    // never widens the target scope by itself.
    internal static MaintenanceCleanupSession? TryOpenProduction(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (MaintenanceAuthority.LoadProduction() is null) return null;
        // Provisioning, durable generation floor/rollback and the production
        // root/selection binding are not homologated yet (see docs/DESK-14.md).
        return null;
    }

    // DESK-14B seam: the UI confirms exactly what was prepared. Validity is
    // clamped to MaxConfirmationValidity; a non-positive validity yields an
    // already-expired confirmation (used by tests, refused on presentation).
    internal CleanupConfirmation Confirm(TimeSpan? validity = null)
    {
        var now = DateTimeOffset.UtcNow;
        var span = validity ?? MaxConfirmationValidity;
        if (span > MaxConfirmationValidity) span = MaxConfirmationValidity;
        return new(sessionId, selectionDigest, principal, TemporaryScope.CurrentUser, now, now + span);
    }

    // Claims the single use of this session. Returns false (Refused) when the
    // session was already consumed/disposed or the confirmation is missing,
    // foreign, expired, or bound to another selection/principal/scope.
    private bool Claim(CleanupConfirmation? confirmation)
    {
        lock (gate)
        {
            if (consumed || disposed) return false;
            consumed = true;
            var now = DateTimeOffset.UtcNow;
            return confirmation is not null && confirmation.SessionId == sessionId &&
                confirmation.SelectionDigest == selectionDigest &&
                confirmation.Principal == principal &&
                confirmation.Scope == TemporaryScope.CurrentUser &&
                confirmation.IssuedUtc <= now && now <= confirmation.ExpiresUtc;
        }
    }

    private CleanupSessionResult Result(bool accepted, CleanupSessionState state,
        CleanupTargetOutcome[] outcomes) =>
        new(accepted, state, outcomes, (long[])targetBytes.Clone(),
            outcomes.Select((o, i) => o == CleanupTargetOutcome.Observed ? targetBytes[i] : 0).Sum());

    // Sequential re-observation of every selected target under a fresh policy
    // observation per step. This is the DESK-14C progress/cancellation seam.
    // Callback contract: progress is invoked outside the session gate, after
    // each observed target; it may cancel the token or dispose the session
    // (the next step then stops as Cancelled/Blocked), must not call back
    // into ObserveAll/ExecuteFixture (the session is already consumed and
    // would refuse), and if it throws, the run stops as Blocked with the
    // bytes observed so far preserved. Cancellation is always reported as a
    // structured result, never as an exception. No outcome here authorizes
    // or performs deletion.
    internal CleanupSessionResult ObserveAll(CleanupConfirmation? confirmation,
        Func<MaintenancePolicyObservation?> refresh, Action<CleanupSessionProgress>? progress,
        CancellationToken token)
    {
        var outcomes = Enumerable.Repeat(CleanupTargetOutcome.NotStarted, TargetCount).ToArray();
        if (!Claim(confirmation)) return Result(false, CleanupSessionState.Refused, outcomes);
        bool accepted;
        try { accepted = review.Start(true, refresh, token); }
        catch (OperationCanceledException)
        {
            outcomes[0] = CleanupTargetOutcome.Cancelled;
            return Result(false, CleanupSessionState.Cancelled, outcomes);
        }
        if (!accepted) return Result(false, CleanupSessionState.Refused, outcomes);
        for (int i = 0; i < outcomes.Length; i++)
        {
            if (token.IsCancellationRequested)
            {
                outcomes[i] = CleanupTargetOutcome.Cancelled;
                return Result(true, CleanupSessionState.Cancelled, outcomes);
            }
            bool observed;
            try { observed = review.ObserveNext(refresh, token); }
            catch (OperationCanceledException)
            {
                outcomes[i] = CleanupTargetOutcome.Cancelled;
                return Result(true, CleanupSessionState.Cancelled, outcomes);
            }
            if (!observed)
            {
                outcomes[i] = CleanupTargetOutcome.Blocked;
                return Result(true, CleanupSessionState.Blocked, outcomes);
            }
            outcomes[i] = CleanupTargetOutcome.Observed;
            long observedBytes = outcomes.Select((o, j) => o == CleanupTargetOutcome.Observed ? targetBytes[j] : 0).Sum();
            try { progress?.Invoke(new(i + 1, outcomes.Length, observedBytes, TotalBytes)); }
            catch { return Result(true, CleanupSessionState.Blocked, outcomes); }
        }
        return Result(true, CleanupSessionState.Completed, outcomes);
    }

#if SENTINELCORE_EXECUTOR_FIXTURE
    // Test executable only: same-handle disposition of disposable fixture
    // slots through the existing bound review. No production/renderer caller.
    internal MaintenanceRemovalResult ExecuteFixture(CleanupConfirmation? confirmation,
        Func<MaintenancePolicyObservation?> refresh, CancellationToken token)
    {
        if (!Claim(confirmation))
            return new(false, Array.AsReadOnly(
                Enumerable.Repeat(MaintenanceRemovalState.NotStarted, TargetCount).ToArray()), 0);
        return review.ExecuteFixture(true, refresh, token);
    }
#endif

    // Synchronized and idempotent. Disposing during ObserveAll seals the
    // review so the next step stops; disposing during ExecuteFixture waits
    // for the in-flight fixture step through the review gate.
    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
        }
        review.Dispose();
    }
}
