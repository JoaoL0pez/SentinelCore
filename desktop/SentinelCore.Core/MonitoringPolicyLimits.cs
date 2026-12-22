namespace SentinelCore.Core;

// SVC-06C: injected constraints only. No source of administrative authority or policy writes.
public sealed record MonitoringPolicyLimits(int MinimumIntervalSeconds, int MaximumTimeoutSeconds,
    int MaximumBackoffSeconds, int MaximumCapacity, int MaximumRetentionMinutes)
{
    public static MonitoringPolicyLimits ProductBounds => new(1, 300, 300, 10000, 43200);

    public bool Allows(MonitoringSettings? proposed)
    {
        if (MinimumIntervalSeconds is < 1 or > 300 || MaximumTimeoutSeconds is < 1 or > 300
            || MaximumBackoffSeconds < MinimumIntervalSeconds || MaximumBackoffSeconds > 300
            || MaximumCapacity is < 1 or > 10000 || MaximumRetentionMinutes is < 1 or > 43200
            || proposed is null) return false;
        try { _ = proposed.CreatePolicy(); }
        catch (ArgumentOutOfRangeException) { return false; }
        return proposed.IntervalSeconds >= MinimumIntervalSeconds && proposed.TimeoutSeconds <= MaximumTimeoutSeconds
            && proposed.MaximumBackoffSeconds <= MaximumBackoffSeconds && proposed.Capacity <= MaximumCapacity
            && proposed.RetentionMinutes <= MaximumRetentionMinutes;
    }
}
