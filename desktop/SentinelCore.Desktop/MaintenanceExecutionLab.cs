namespace SentinelCore.Desktop;

// Pure fixture rehearsal. IDs are invented, not Windows file identity or authorization.
// No callback, filesystem, path, command or runtime UI integration.
internal enum CleanupFixtureOutcome { WouldRemove, Changed, Unavailable, Blocked, Failed, Cancelled }
internal sealed record CleanupFixture(Guid Id, TemporaryScope Scope, long LogicalBytes, long Revision, bool Eligible);
internal sealed record CleanupObservation(CleanupFixture Metadata, bool Available, bool SimulatedFailure);
internal sealed record CleanupReview(Guid Id, int Count, long LogicalBytes, DateTimeOffset ExpiresUtc);
internal sealed record CleanupResult(bool Accepted, CleanupFixtureOutcome[] Outcomes, long SimulatedBytes);

internal sealed class MaintenanceExecutionLab
{
    internal const int MaxTargets = 128;
    internal const long MaxBytes = 1L << 30;
    private readonly CleanupFixture[] targets;
    private readonly DateTimeOffset issued;
    private readonly CleanupReview review;
    private bool consumed;
    private readonly object gate = new();
    private MaintenanceExecutionLab(CleanupFixture[] targets, DateTimeOffset now)
    {
        this.targets = targets; issued = now;
        review = new(Guid.NewGuid(), targets.Length, targets.Sum(x => x.LogicalBytes), now.AddMinutes(2));
    }
    internal CleanupReview Review => review;
    private static bool Valid(CleanupFixture? f) => f is not null && f.Id != Guid.Empty && Enum.IsDefined(f.Scope) &&
        f.LogicalBytes is >= 0 and <= MaxBytes && f.Revision > 0;
    internal static MaintenanceExecutionLab? Prepare(CleanupFixture[] selected, DateTimeOffset now, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (now.Offset != TimeSpan.Zero || now.Year < 2000 || now.Year > 9998 || selected.Length is < 1 or > MaxTargets) return null;
        var copy = selected.ToArray();
        if (copy.Any(x => !Valid(x) || !x.Eligible) || copy.Select(x => x.Id).Distinct().Count() != copy.Length || copy.Sum(x => x.LogicalBytes) > MaxBytes) return null;
        token.ThrowIfCancellationRequested();
        return new(copy, now);
    }
    internal CleanupResult Rehearse(Guid reviewId, bool confirmed, DateTimeOffset now, CleanupObservation[] current, CancellationToken token = default)
    {
        CleanupResult Denied() => new(false, [], 0);
        lock (gate)
        {
            if (consumed) return Denied();
            consumed = true; // one attempt, including refusal or cancellation
        }
        if (!confirmed || reviewId != review.Id || now.Offset != TimeSpan.Zero || now < issued || now >= review.ExpiresUtc || token.IsCancellationRequested || current.Length > MaxTargets) return Denied();
        var observations = current.ToArray();
        if (observations.Any(x => x is null || !Valid(x.Metadata)) || observations.Select(x => x.Metadata.Id).Distinct().Count() != observations.Length ||
            observations.Any(x => !targets.Any(t => t.Id == x.Metadata.Id))) return Denied();
        var outcomes = new List<CleanupFixtureOutcome>(); long bytes = 0;
        foreach (var target in targets)
        {
            if (token.IsCancellationRequested) { outcomes.Add(CleanupFixtureOutcome.Cancelled); continue; }
            var observed = observations.SingleOrDefault(x => x.Metadata.Id == target.Id);
            var result = observed is null || !observed.Available ? CleanupFixtureOutcome.Unavailable :
                !observed.Metadata.Eligible ? CleanupFixtureOutcome.Blocked :
                observed.Metadata != target ? CleanupFixtureOutcome.Changed :
                observed.SimulatedFailure ? CleanupFixtureOutcome.Failed : CleanupFixtureOutcome.WouldRemove;
            outcomes.Add(result);
            if (result == CleanupFixtureOutcome.WouldRemove) bytes += target.LogicalBytes;
        }
        return new(true, outcomes.ToArray(), bytes);
    }
}
