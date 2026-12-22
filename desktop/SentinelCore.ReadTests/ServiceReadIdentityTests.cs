using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class ServiceReadIdentityTests
{
    public static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/08 {label}"); }
        var client = new IpcLabPeerIdentity("S-1-5-21-100-200-300-1001", "S-1-5-5-1-2", 1, 100,
            Guid.Parse("11111111-1111-1111-1111-111111111111"));
        var service = new ServiceLabIdentity("S-1-5-19", "S-1-5-80-1-2-3-4-5", 0, 101,
            Guid.Parse("22222222-2222-2222-2222-222222222222"));
        var c = new IpcLabPeerEvidence(client, true, true, true, true, true);
        var s = new ServiceLabEvidence(service, true, true, true, true, true, true, true);
        bool Allows(IpcLabPeerEvidence? a, ServiceLabEvidence? b, bool? authorized = true) =>
            ServiceReadIdentityLab.AllowsSimulatedRead(client, service, a, b, authorized);
        bool Expected(IpcLabPeerIdentity a, ServiceLabIdentity b) =>
            ServiceReadIdentityLab.AllowsSimulatedRead(a, b, c with { Identity = a }, s with { Identity = b }, true);
        Check(Allows(c,s) && !Allows(null,s) && !Allows(c,null), "distinct interactive and session zero fixture peers");
        Check(!Expected(client, service with { UserSid = "S-1-5-18" }) &&
            !Expected(client, service with { UserSid = "S-1-5-20" }) && !Expected(client,service with { SessionId = 1 }) &&
            !Expected(client,service with { ServiceSid = "S-1-5-80-1" }) &&
            !Expected(client,service with { ServiceSid = "S-1-5-80-01-2-3-4-5" }), "wrong service account session or sid denied");
        Check(!Allows(c,s with { Identity = service with { ServiceSid = "S-1-5-80-6-7-8-9-10" } }) &&
            !Allows(c,s with { ServiceSidEnabled = false }) && !Allows(c,s with { ServiceSidEnabled = null }), "exact enabled service sid required");
        Check(!Allows(c,s,false) && !Allows(c,s,null) && !Allows(c with { NonElevated = false },s) &&
            !Allows(c with { NonElevated = null },s) && !Expected(client with { SessionId = 0 },service) &&
            !Expected(client with { UserSid = "S-1-5-19" },service), "interactive authorization and non elevated token required");
        Check(!Allows(c with { Identity = client with { LogonSid = "S-1-5-5-1-3" } },s) &&
            !Allows(c,s with { Identity = service with { ProcessId = 102 } }) &&
            !Expected(client,service with { ProcessId = client.ProcessId }) &&
            !Expected(client,service with { InstanceTag = client.InstanceTag }), "wrong peer and reused process binding denied");
        Check(!Allows(c with { LocalConnection = false },s) && !Allows(c,s with { LocalConnection = null }) &&
            !Allows(c with { TokenVerified = null },s) && !Allows(c,s with { TokenVerified = false }) &&
            !Allows(c with { ProcessBindingVerified = false },s) && !Allows(c,s with { ProcessBindingVerified = null }) &&
            !Allows(c with { ChannelAclVerified = null },s) && !Allows(c,s with { ChannelAclVerified = false }) &&
            !Allows(c,s with { ProtectedDeploymentVerified = null }) && !Allows(c,s with { LeastPrivilegeVerified = false }),
            "missing trust evidence denies exchange");
        IpcResponse? Exchange(byte[] frame, bool? authorized = true, CancellationToken cancellation = default) =>
            ServiceReadIdentityLab.ExchangeFixture(client,service,c,s,authorized,frame,cancellation);
        var req = new IpcRequest(Guid.Parse("f2bcac47-90bd-4cf7-8418-3e1c23456789"), IpcOperation.GetStatus);
        var frame = IpcContract.EncodeRequest(req);
        var cap = req with { Operation = IpcOperation.GetCapabilities };
        Check(Exchange(frame) == IpcContract.Simulate(req) && Exchange(IpcContract.EncodeRequest(cap)) == IpcContract.Simulate(cap) &&
            Exchange(frame,false) is null, "only correlated simulated read responses");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        bool cancellationObserved = false;
        try { Exchange(frame,true,cancelled.Token); } catch (OperationCanceledException) { cancellationObserved = true; }
        Check(Exchange(frame[..^1]) is null && Exchange(IpcContract.EncodeResponse(IpcContract.Simulate(req))) is null &&
            Exchange(new byte[4097+4]) is null && cancellationObserved, "invalid frames and cancellation never dispatch");
        Console.WriteLine("SVC-03A/B service read identity lab: 8 tests passed.");
    }
}
