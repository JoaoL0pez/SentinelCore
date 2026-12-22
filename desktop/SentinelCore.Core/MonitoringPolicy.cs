namespace SentinelCore.Core;

// SVC-06A: closed interval policy; does not schedule a task or modify the OS.
public sealed class MonitoringPolicy
{
    public TimeSpan Interval { get; }
    public TimeSpan Timeout { get; }
    public TimeSpan MaximumBackoff { get; }
    public static MonitoringPolicy Default => new(TimeSpan.FromSeconds(60), TimeSpan.FromSeconds(20), TimeSpan.FromSeconds(300));

    public MonitoringPolicy(TimeSpan interval, TimeSpan timeout, TimeSpan maximumBackoff)
    {
        if (interval < TimeSpan.FromSeconds(1) || interval > TimeSpan.FromMinutes(5)
            || timeout < TimeSpan.FromSeconds(1) || timeout > interval
            || maximumBackoff < interval || maximumBackoff > TimeSpan.FromMinutes(5))
            throw new ArgumentOutOfRangeException(nameof(interval), "Invalid monitoring limits.");
        Interval = interval; Timeout = timeout; MaximumBackoff = maximumBackoff;
    }

    public TimeSpan NextDelay(TimeSpan previous, MonitoringOutcome outcome)
    {
        if (previous < Interval || previous > MaximumBackoff || !Enum.IsDefined(outcome) || outcome == MonitoringOutcome.Cancelled)
            throw new ArgumentOutOfRangeException(nameof(previous));
        return outcome == MonitoringOutcome.Complete ? Interval :
            TimeSpan.FromTicks(Math.Min(MaximumBackoff.Ticks, previous.Ticks * 2));
    }
}
