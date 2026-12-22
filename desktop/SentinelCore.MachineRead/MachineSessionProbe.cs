using SentinelCore.Core;

namespace SentinelCore.MachineRead;

// One bounded-by-count session, no persistent sink; the WMI timeout is cooperative.
internal static class MachineSessionProbe
{
    internal static async Task<MonitoringSample> RunAsync(WindowsMachineProvider provider,
        TimeProvider clock, CancellationToken stop)
    {
        stop.ThrowIfCancellationRequested();
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(stop);
        var settings = new MonitoringSettings(1, 60, 20, 300, 2, 60);
        var session = provider.BindSession(clock, (_, _) =>
        {
            // Stop after the first terminal record. Never start a second collection.
            lifetime.Cancel();
            return Task.CompletedTask;
        }, settings, MonitoringPolicyLimits.ProductBounds)
            ?? throw new InvalidOperationException("Probe session rejected.");
        await session.RunAsync(lifetime.Token).ConfigureAwait(false);
        stop.ThrowIfCancellationRequested();
        var history = session.History();
        if (session.State.Phase != MonitoringPhase.Stopped || history.Count != 1 ||
            history[0].Sample.Sequence != 1 || history[0].Sample.Outcome == MonitoringOutcome.Cancelled)
            throw new InvalidOperationException("Probe terminal evidence unavailable.");
        return history[0].Sample;
    }
}
