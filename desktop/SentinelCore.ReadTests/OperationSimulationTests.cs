using System;
using System.Linq;
using SentinelCore.Core;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class OperationSimulationTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/10 {label}"); }
        var s = new OperationSimulation();
        Check(s.Snapshot().Events.Count == 0 && !s.Snapshot().Closed, "no automatic simulation");
        var a = s.Run(LabOperation.RestartSpooler, SimulationScenario.Approved);
        Check(a.Decision == LabDecision.Simulated && a.Audit.Events.Select(x=>x.Outcome).SequenceEqual(new[]{LabAuditOutcome.Granted,LabAuditOutcome.Simulated}) && a.Audit.Events[0].RequestId==a.Audit.Events[1].RequestId, "fictional approval and correlated audit");
        var b = s.Run(LabOperation.UpdateDefender, SimulationScenario.Approved);
        Check(b.Decision==LabDecision.Simulated && b.Audit.Events[^1].Operation==LabOperation.UpdateDefender && b.Audit.Events[^1].RequestId!=a.Audit.Events[^1].RequestId && a.Audit.Events.Count==2, "second catalog operation and detached snapshot");
        var denied=s.Run(LabOperation.RestartSpooler,SimulationScenario.NoApproval);
        Check(denied.Decision==LabDecision.Denied && denied.Audit.Events[^1].Action==LabAuditAction.Grant && denied.Audit.Events[^1].Outcome==LabAuditOutcome.Denied, "missing fictional approval denied");
        var policy=s.Run(LabOperation.UpdateDefender,SimulationScenario.PolicyDenied);
        Check(policy.Decision==LabDecision.Denied && policy.Audit.Events[^1].Action==LabAuditAction.Grant, "fictional policy denial");
        var expired=s.Run(LabOperation.RestartSpooler,SimulationScenario.Expired);
        Check(expired.Decision==LabDecision.Denied && expired.Audit.Events[^2].Outcome==LabAuditOutcome.Granted && expired.Audit.Events[^1].Action==LabAuditAction.Consume, "fictional expiry denies consumption");
        var revoked=s.Run(LabOperation.RestartSpooler,SimulationScenario.Revoked);
        Check(revoked.Decision==LabDecision.Denied && revoked.Audit.Events[^2].Outcome==LabAuditOutcome.Revoked && revoked.Audit.Events[^1].Outcome==LabAuditOutcome.Denied, "fictional revocation denies consumption");
        var replay=s.Run(LabOperation.UpdateDefender,SimulationScenario.Replay);
        Check(replay.FirstUse==LabDecision.Simulated && replay.Decision==LabDecision.Denied && replay.Audit.Events[^2].RequestId==replay.Audit.Events[^1].RequestId && replay.Audit.Events[^1].Outcome==LabAuditOutcome.Denied, "replay denied after simulated first use");
        Check(s.Run((LabOperation)999,SimulationScenario.Approved).Decision==LabDecision.Denied && s.Run(LabOperation.RestartSpooler,(SimulationScenario)999).Audit.Events.Count==replay.Audit.Events.Count, "invalid catalog and scenario rejected");
        var full=new OperationSimulation();
        for(int i=0;i<130;i++) full.Run(LabOperation.RestartSpooler,SimulationScenario.NoApproval);
        s.Close(); s.Close(); var closed=s.Run(LabOperation.UpdateDefender,SimulationScenario.Approved);
        Check(full.Snapshot().Closed && full.Snapshot().Events.Count==127 && full.Snapshot().UnrecordedAttempts==1 && closed.Decision==LabDecision.Denied && closed.Audit.Closed && closed.Audit.Events[^1].Outcome==LabAuditOutcome.Closed && new OperationSimulation().Snapshot().Events.Count==0, "bounded audit and close seal the instance");
        Console.WriteLine("DESK-05E operations simulation: 10 tests passed.");
    }
}
