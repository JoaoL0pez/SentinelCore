namespace SentinelCore.Core;

// SVC-03C: one exchange on caller-owned fixture streams. Evidence is supplied
// out of band by the test, never decoded from the stream. Not a production channel.
public sealed record ServiceLabReadResult(IpcResponse Envelope, MonitoringHostObservation? Observation);

public sealed class ServiceReadChannelLab
{
    private readonly MonitoringHostLab host;
    public ServiceReadChannelLab(MonitoringHostLab host) =>
        this.host = host ?? throw new ArgumentNullException(nameof(host));
    private int used;

    public async Task<ServiceLabReadResult?> ExchangeAsync(Stream input, Stream output,
        IpcLabPeerIdentity? expectedClient, ServiceLabIdentity? expectedService,
        IpcLabPeerEvidence? observedClient, ServiceLabEvidence? observedService,
        bool? clientAuthorized, CancellationToken cancellation = default)
    {
        if (Interlocked.Exchange(ref used, 1) != 0)
            throw new InvalidOperationException("Fixture channel is single-use.");
        cancellation.ThrowIfCancellationRequested();
        if (!ServiceReadIdentityLab.AllowsSimulatedRead(expectedClient, expectedService,
            observedClient, observedService, clientAuthorized)) return null;
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        if (ReferenceEquals(input, output)) throw new ArgumentException("Separate fixture streams required.");
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellation);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        var request = await IpcFrameStream.ReadRequestAsync(input, deadline.Token).ConfigureAwait(false);
        // The observation is a local typed result only. IPC v1 carries no measurements.
        var observation = request.Operation == IpcOperation.GetStatus ? host.Observe() : null;
        var status = observation is not null && observation.LastObserved?.Reading is null
            ? IpcResponseStatus.Unavailable : IpcResponseStatus.Simulated;
        var response = new IpcResponse(request.RequestId, request.Operation, status);
        await IpcFrameStream.WriteResponseAsync(output, response, deadline.Token).ConfigureAwait(false);
        await output.FlushAsync(deadline.Token).ConfigureAwait(false);
        deadline.Token.ThrowIfCancellationRequested();
        return new(response, observation);
    }
}
