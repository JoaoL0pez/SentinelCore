namespace SentinelCore.Core;

// SVC-03A/B: synthetic trust evidence only. Never deserialize this evidence from a peer.
// Session-zero service identity is deliberately separate from the DESK-04 same-logon fixture.
public sealed record ServiceLabIdentity(string UserSid, string ServiceSid, int SessionId,
    int ProcessId, Guid InstanceTag);
public sealed record ServiceLabEvidence(ServiceLabIdentity? Identity, bool? LocalConnection,
    bool? TokenVerified, bool? ProcessBindingVerified, bool? ChannelAclVerified,
    bool? ServiceSidEnabled, bool? ProtectedDeploymentVerified, bool? LeastPrivilegeVerified);

public static class ServiceReadIdentityLab
{
    private static bool ValidService(ServiceLabIdentity? value) => value is not null &&
        value.UserSid == "S-1-5-19" && value.SessionId == 0 && value.ProcessId > 0 &&
        value.InstanceTag != Guid.Empty && IpcLabIdentityPolicy.IsCanonicalSid(value.ServiceSid, false) &&
        value.ServiceSid.StartsWith("S-1-5-80-", StringComparison.Ordinal) &&
        value.ServiceSid.Split('-').Length == 9;

    public static bool AllowsSimulatedRead(IpcLabPeerIdentity? expectedClient,
        ServiceLabIdentity? expectedService, IpcLabPeerEvidence? observedClient,
        ServiceLabEvidence? observedService, bool? clientAuthorized)
    {
        if (clientAuthorized != true || expectedClient is null || expectedService is null ||
            !IpcLabIdentityPolicy.Valid(expectedClient) || !ValidService(expectedService) ||
            expectedClient.UserSid is "S-1-5-18" or "S-1-5-19" or "S-1-5-20" ||
            expectedClient.UserSid.StartsWith("S-1-5-80-", StringComparison.Ordinal) ||
            expectedClient.ProcessId == expectedService.ProcessId ||
            expectedClient.InstanceTag == expectedService.InstanceTag) return false;
        return observedClient is not null && IpcLabIdentityPolicy.MatchesFixture(expectedClient, observedClient) &&
            observedService is not null && observedService.Identity == expectedService &&
            observedService.LocalConnection == true && observedService.TokenVerified == true &&
            observedService.ProcessBindingVerified == true && observedService.ChannelAclVerified == true &&
            observedService.ServiceSidEnabled == true && observedService.ProtectedDeploymentVerified == true &&
            observedService.LeastPrivilegeVerified == true;
    }

    // No transport, OS token access, monitoring sample, side effects or real authority.
    // Denial occurs before decoding; response remains explicitly Simulated.
    public static IpcResponse? ExchangeFixture(IpcLabPeerIdentity? expectedClient,
        ServiceLabIdentity? expectedService, IpcLabPeerEvidence? observedClient,
        ServiceLabEvidence? observedService, bool? clientAuthorized,
        ReadOnlyMemory<byte> frame, CancellationToken cancellation = default)
    {
        cancellation.ThrowIfCancellationRequested();
        if (!AllowsSimulatedRead(expectedClient, expectedService, observedClient, observedService, clientAuthorized)) return null;
        if (!IpcContract.TryDecodeRequest(frame, out var request, cancellation)) return null;
        return IpcContract.Simulate(request, cancellation);
    }
}
