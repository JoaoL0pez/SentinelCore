namespace SentinelCore.Core;

// DESK-04C1: ONLY synthetic evidence, not a Windows identity adapter.
// These values must never be taken from IPC JSON or considered credentials.
public sealed record IpcLabPeerIdentity(string UserSid, string LogonSid, int SessionId,
    int ProcessId, Guid InstanceTag);
public sealed record IpcLabPeerEvidence(IpcLabPeerIdentity? Identity, bool? LocalConnection,
    bool? TokenVerified, bool? ProcessBindingVerified, bool? ChannelAclVerified, bool? NonElevated);

public static class IpcLabIdentityPolicy
{
    // Canonical fixture representation; Windows token/SID validation belongs to C2.
    internal static bool IsCanonicalSid(string? value, bool logon)
    {
        if (value is null || value.Length > 184) return false;
        var parts = value.Split('-');
        if (parts.Length < 4 || parts.Length > 18 || parts[0] != "S" || parts[1] != "1" ||
            !ulong.TryParse(parts[2], System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var authority) ||
            authority > 0xffffffffffffUL || parts[2] != authority.ToString(System.Globalization.CultureInfo.InvariantCulture))
            return false;
        for (int i = 3; i < parts.Length; i++)
            if (!uint.TryParse(parts[i], System.Globalization.NumberStyles.None,
                System.Globalization.CultureInfo.InvariantCulture, out var sub) ||
                parts[i] != sub.ToString(System.Globalization.CultureInfo.InvariantCulture)) return false;
        return !logon || (authority == 5 && parts.Length == 6 && parts[3] == "5");
    }

    internal static bool Valid(IpcLabPeerIdentity? peer) => peer is not null &&
        IsCanonicalSid(peer.UserSid, false) && IsCanonicalSid(peer.LogonSid, true) &&
        peer.UserSid != peer.LogonSid && peer.SessionId > 0 && peer.ProcessId > 0 &&
        peer.InstanceTag != Guid.Empty;

    internal static bool MatchesFixture(IpcLabPeerIdentity expected, IpcLabPeerEvidence? observed) =>
        observed is not null && Valid(observed.Identity) && observed.Identity == expected &&
        observed.LocalConnection == true && observed.TokenVerified == true &&
        observed.ProcessBindingVerified == true && observed.ChannelAclVerified == true &&
        observed.NonElevated == true;

    // Lab model only: both directions must independently satisfy the synthetic evidence.
    // InstanceTag models a future pinned process instance; a GUID itself is not proof.
    // The same-logon restriction is for the non-elevated lab, not the future Session 0 service.
    public static bool AllowsSimulatedExchange(IpcLabPeerIdentity? expectedClient,
        IpcLabPeerIdentity? expectedServer, IpcLabPeerEvidence? observedClient,
        IpcLabPeerEvidence? observedServer) =>
        expectedClient is not null && expectedServer is not null &&
        Valid(expectedClient) && Valid(expectedServer) &&
        expectedClient.UserSid == expectedServer.UserSid &&
        expectedClient.LogonSid == expectedServer.LogonSid &&
        expectedClient.SessionId == expectedServer.SessionId &&
        expectedClient.ProcessId != expectedServer.ProcessId &&
        expectedClient.InstanceTag != expectedServer.InstanceTag &&
        MatchesFixture(expectedClient, observedClient) && MatchesFixture(expectedServer, observedServer);
}
