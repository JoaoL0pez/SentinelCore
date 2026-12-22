using System;
using SentinelCore.Core;

namespace SentinelCore.Desktop;

// Fictional scenarios only. No OS identity, transport, callback or executor.
internal enum SimulationScenario { Approved, NoApproval, PolicyDenied, Expired, Revoked, Replay }
internal sealed record SimulationResult(LabDecision Decision, LabDecision? FirstUse, LabAuditSnapshot Audit);

internal sealed class OperationSimulation
{
    private readonly OperationAuditLab audit = new();
    private readonly Guid requester = Guid.NewGuid(), logon = Guid.NewGuid(), instance = Guid.NewGuid(), authorizer = Guid.NewGuid();
    private long fictionalSecond;

    internal static bool IsOperation(LabOperation operation) => operation is LabOperation.RestartSpooler or LabOperation.UpdateDefender;

    internal SimulationResult Run(LabOperation operation, SimulationScenario scenario)
    {
        if (!IsOperation(operation) || !Enum.IsDefined(scenario))
            return new(LabDecision.Denied, null, audit.Snapshot());
        if (audit.Snapshot().Closed) return new(LabDecision.Denied, null, audit.Snapshot());
        // Fixed synthetic identities and time, never claims about the real operator.
        var request = new LabOperationRequest(Guid.NewGuid(), operation, requester, logon, 1, instance);
        var approval = new LabApproval(authorizer, authorizer, true, true,
            scenario != SimulationScenario.NoApproval, scenario != SimulationScenario.PolicyDenied);
        long start = fictionalSecond;
        fictionalSecond += 61;
        var grant = audit.Grant(request, approval, start);
        if (grant != LabDecision.Granted) return new(LabDecision.Denied, null, audit.Snapshot());
        if (scenario == SimulationScenario.Revoked) audit.Revoke(request.RequestId);
        var first = audit.Consume(request, approval, start + (scenario == SimulationScenario.Expired ? 60 : 1));
        if (scenario == SimulationScenario.Replay)
            return new(audit.Consume(request, approval, start + 2), first, audit.Snapshot());
        return new(first, null, audit.Snapshot());
    }

    internal LabAuditSnapshot Snapshot() => audit.Snapshot();
    internal void Close() { if (!audit.Snapshot().Closed) audit.Disconnect(); }
}
