namespace SentinelCore.Core;

// DESK-04E: simulation only. This is not a durable or tamper-resistant audit log.
public enum LabAuditAction { Grant, Consume, Revoke, Disconnect }
public enum LabAuditOutcome { Denied, Granted, Simulated, Revoked, Closed }
public sealed record LabAuditEvent(int Sequence, LabAuditAction Action, Guid? RequestId,
    LabOperation? Operation, LabAuditOutcome Outcome);
public sealed record LabAuditSnapshot(IReadOnlyList<LabAuditEvent> Events, bool Closed,
    long UnrecordedAttempts);

public sealed class OperationAuditLab
{
    public const int Capacity = 128;
    private readonly object gate = new();
    private readonly OperationAuthorizationLab policy = new();
    private readonly List<LabAuditEvent> events = new(Capacity);
    private bool closed;
    private long unrecorded;

    // Reserve capacity before any policy transition. No eviction or external sink.
    // The final slot is reserved for an explicit disconnect. Saturation seals the
    // instance and rejects all subsequent calls, including otherwise valid grants.
    private bool CanRecord(bool disconnect = false)
    {
        if (closed || events.Count >= Capacity - (disconnect ? 0 : 1))
        {
            closed = true;
            if (unrecorded < long.MaxValue) unrecorded++;
            return false;
        }
        return true;
    }

    private void Record(LabAuditAction action, Guid? id, LabOperation? operation, LabAuditOutcome outcome)
    {
        events.Add(new(events.Count + 1, action, id == Guid.Empty ? null : id,
            operation is LabOperation.RestartSpooler or LabOperation.UpdateDefender ? operation : null, outcome));
    }

    public LabDecision Grant(LabOperationRequest? request, LabApproval? approval, long second,
        CancellationToken cancellation = default)
    {
        lock (gate)
        {
            if (!CanRecord()) return LabDecision.Denied;
            var result = policy.Grant(request, approval, second, cancellation);
            Record(LabAuditAction.Grant, request?.RequestId, request?.Operation,
                result == LabDecision.Granted ? LabAuditOutcome.Granted : LabAuditOutcome.Denied);
            return result;
        }
    }

    public LabDecision Consume(LabOperationRequest? request, LabApproval? evidence, long second,
        CancellationToken cancellation = default)
    {
        lock (gate)
        {
            if (!CanRecord()) return LabDecision.Denied;
            var result = policy.Consume(request, evidence, second, cancellation);
            Record(LabAuditAction.Consume, request?.RequestId, request?.Operation,
                result == LabDecision.Simulated ? LabAuditOutcome.Simulated : LabAuditOutcome.Denied);
            return result;
        }
    }

    public bool Revoke(Guid requestId)
    {
        lock (gate)
        {
            if (!CanRecord()) return false;
            bool revoked = policy.Revoke(requestId);
            Record(LabAuditAction.Revoke, requestId, null,
                revoked ? LabAuditOutcome.Revoked : LabAuditOutcome.Denied);
            return revoked;
        }
    }

    public bool Disconnect()
    {
        lock (gate)
        {
            if (!CanRecord(disconnect: true)) return false;
            Record(LabAuditAction.Disconnect, null, null, LabAuditOutcome.Closed);
            closed = true;
            return true;
        }
    }

    public LabAuditSnapshot Snapshot()
    {
        lock (gate) return new(Array.AsReadOnly(events.ToArray()), closed, unrecorded);
    }
}
