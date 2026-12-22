using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class OperationAuditLabTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine($"PASS: {++count:00}/10 {name}");
        }
        LabOperationRequest Request() => new(Guid.NewGuid(), LabOperation.RestartSpooler,
            Guid.NewGuid(), Guid.NewGuid(), 1, Guid.NewGuid());
        var admin = Guid.NewGuid();
        var a = new LabApproval(admin, admin, true, true, true, true);
        var r = Request();
        var lab = new OperationAuditLab();
        Check(lab.Consume(r, a, 0) == LabDecision.Denied &&
            lab.Snapshot().Events.Single().Outcome == LabAuditOutcome.Denied, "denial without authorization recorded");
        Check(lab.Grant(r, a, 0) == LabDecision.Granted && lab.Consume(r, a, 1) == LabDecision.Simulated &&
            lab.Snapshot().Events.Select(x => x.Outcome).SequenceEqual(new[] { LabAuditOutcome.Denied,
                LabAuditOutcome.Granted, LabAuditOutcome.Simulated }) &&
            lab.Snapshot().Events.All(x => x.RequestId == r.RequestId), "correlated grant and simulated result");
        Check(lab.Consume(r, a, 1) == LabDecision.Denied &&
            lab.Snapshot().Events.Last().Outcome == LabAuditOutcome.Denied, "replay denial retained");
        var invalid = r with { RequestId = Guid.Empty, Operation = (LabOperation)99 };
        Check(lab.Grant(invalid, a, 1) == LabDecision.Denied &&
            lab.Snapshot().Events.Last() is { RequestId: null, Operation: null, Outcome: LabAuditOutcome.Denied },
            "invalid identifiers and operation minimized");
        var revoked = Request();
        Check(lab.Grant(revoked, a, 1) == LabDecision.Granted && lab.Revoke(revoked.RequestId) &&
            lab.Consume(revoked, a, 1) == LabDecision.Denied &&
            lab.Snapshot().Events.Any(x => x.RequestId == revoked.RequestId && x.Outcome == LabAuditOutcome.Revoked),
            "revocation and later denial recorded");
        var expired = Request(); var cancelled = Request();
        using var cts = new CancellationTokenSource(); cts.Cancel();
        Check(lab.Grant(expired, a, 1) == LabDecision.Granted && lab.Consume(expired, a, 61) == LabDecision.Denied &&
            lab.Grant(cancelled, a, 61, cts.Token) == LabDecision.Denied &&
            lab.Snapshot().Events.Count(x => x.RequestId == expired.RequestId && x.Outcome == LabAuditOutcome.Denied) == 1 &&
            lab.Snapshot().Events.Last().Outcome == LabAuditOutcome.Denied, "expiry and cancellation denied in audit");
        var snapshot = lab.Snapshot(); var pending = Request();
        Check(lab.Grant(pending, a, 61) == LabDecision.Granted && lab.Disconnect() &&
            lab.Consume(pending, a, 61) == LabDecision.Denied && lab.Snapshot().Closed &&
            lab.Snapshot().UnrecordedAttempts == 1 && lab.Snapshot().Events.Last().Outcome == LabAuditOutcome.Closed,
            "disconnect seals outstanding grants");
        Check(!snapshot.Closed && snapshot.UnrecordedAttempts == 0 && snapshot.Events.Count + 2 == lab.Snapshot().Events.Count &&
            snapshot.Events.Select(x => x.Sequence).SequenceEqual(Enumerable.Range(1, snapshot.Events.Count)),
            "snapshot detached and sequential");
        var race = new OperationAuditLab(); var rr = Request();
        bool granted = race.Grant(rr, a, 0) == LabDecision.Granted;
        var results = new LabDecision[16];
        Parallel.For(0, results.Length, i => results[i] = race.Consume(rr, a, 0));
        var records = race.Snapshot().Events;
        Check(granted && results.Count(x => x == LabDecision.Simulated) == 1 &&
            records.Count(x => x.Outcome == LabAuditOutcome.Simulated) == 1 &&
            records.Count(x => x.Outcome == LabAuditOutcome.Denied) == 15 &&
            records.Select(x => x.Sequence).SequenceEqual(Enumerable.Range(1, 17)), "concurrent consume one result and ordered records");
        var full = new OperationAuditLab(); var f = Request();
        bool capacity = full.Grant(f, a, 0) == LabDecision.Granted;
        for (int i = 1; i < OperationAuditLab.Capacity - 1; i++) capacity &= full.Consume(null, null, 0) == LabDecision.Denied;
        var before = full.Snapshot();
        Check(capacity && full.Consume(f, a, 0) == LabDecision.Denied && full.Grant(Request(), a, 0) == LabDecision.Denied &&
            full.Snapshot().Closed && full.Snapshot().UnrecordedAttempts == 2 &&
            full.Snapshot().Events.SequenceEqual(before.Events) && before.Events.Count == OperationAuditLab.Capacity - 1,
            "audit capacity fails closed without eviction");
        if (count != 10) throw new Exception("FAIL: audit ledger");
        Console.WriteLine("DESK-04E audit: 10 tests passed.");
    }
}
