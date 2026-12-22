namespace SentinelCore.Desktop;

#if SENTINELCORE_EXECUTOR_FIXTURE
internal enum MaintenanceRemovalState { NotStarted, Blocked, NativeRejected, Indeterminate, Removed, Cancelled }
internal sealed record MaintenanceRemovalResult(bool Accepted, IReadOnlyList<MaintenanceRemovalState> Outcomes, long ConfirmedLogicalBytes);
#endif
