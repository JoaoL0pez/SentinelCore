namespace SentinelCore.Core;

// DESK-04D: in-memory fictional identities and clock only. No OS authentication,
// IPC, credential, command, executor or elevation. Never accept evidence from JSON/UI.
public enum LabOperation { RestartSpooler = 1, UpdateDefender = 2 }
public enum LabDecision { Denied, Granted, Simulated }
public sealed record LabOperationRequest(Guid RequestId, LabOperation Operation, Guid Requester,
    Guid Logon, int Session, Guid Instance);
public sealed record LabApproval(Guid Authorizer, Guid EffectiveIdentity, bool? IdentityVerified,
    bool? Administrator, bool? ExplicitApproval, bool? PolicyAllows);

public sealed class OperationAuthorizationLab
{
    private const int Capacity = 64;
    private const long LifetimeSeconds = 60;
    private sealed record Entry(LabOperationRequest Request, LabApproval Approval, long Expires, bool Spent);
    private readonly object gate = new();
    private readonly Dictionary<Guid, Entry> entries = new();
    private long lastSecond = -1;

    // A trusted fixture supplies elapsed seconds; rollback fails closed. Production
    // requires a trusted monotonic clock, authenticated evidence and durable audit.
    private bool AcceptTime(long second)
    {
        if (second < 0 || second < lastSecond || second > long.MaxValue - LifetimeSeconds) return false;
        lastSecond = second;
        return true;
    }

    private static bool Valid(LabOperationRequest? r, LabApproval? a) =>
        r is not null && a is not null && r.RequestId != Guid.Empty &&
        (r.Operation is LabOperation.RestartSpooler or LabOperation.UpdateDefender) &&
        r.Requester != Guid.Empty && r.Logon != Guid.Empty && r.Session > 0 && r.Instance != Guid.Empty &&
        a.Authorizer != Guid.Empty && a.Authorizer == a.EffectiveIdentity &&
        a.IdentityVerified == true && a.Administrator == true && a.ExplicitApproval == true && a.PolicyAllows == true;

    // No parameter bag: both examples are fixed machine-scope operations. A grant
    // is bound to every field, not a reusable administrative session or bearer secret.
    public LabDecision Grant(LabOperationRequest? request, LabApproval? approval, long second,
        CancellationToken cancellation = default)
    {
        lock (gate)
        {
            if (!AcceptTime(second) || cancellation.IsCancellationRequested || !Valid(request, approval) ||
                entries.Count >= Capacity || entries.ContainsKey(request!.RequestId)) return LabDecision.Denied;
            entries.Add(request!.RequestId, new(request, approval!, second + LifetimeSeconds, false));
            return LabDecision.Granted;
        }
    }

    public LabDecision Consume(LabOperationRequest? request, LabApproval? currentEvidence, long second,
        CancellationToken cancellation = default)
    {
        lock (gate)
        {
            if (request is null || !entries.TryGetValue(request.RequestId, out var entry) || entry.Spent)
                return LabDecision.Denied;
            // Burn on any use attempt, including mismatch, cancellation and expiry.
            entries[request.RequestId] = entry with { Spent = true };
            if (!AcceptTime(second) || cancellation.IsCancellationRequested || second >= entry.Expires ||
                !Valid(request, currentEvidence) || request != entry.Request || currentEvidence != entry.Approval)
                return LabDecision.Denied;
            return LabDecision.Simulated; // deliberately no callback or executor
        }
    }

    public bool Revoke(Guid requestId)
    {
        lock (gate)
        {
            if (!entries.TryGetValue(requestId, out var entry) || entry.Spent) return false;
            entries[requestId] = entry with { Spent = true };
            return true;
        }
    }
}
