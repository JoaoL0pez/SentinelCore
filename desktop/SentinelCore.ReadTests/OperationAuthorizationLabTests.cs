using SentinelCore.Core;

namespace SentinelCore.ReadTests;

internal static class OperationAuthorizationLabTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception("FAIL: " + name);
            Console.WriteLine($"PASS: {++count:00}/12 {name}");
        }
        LabOperationRequest Request(LabOperation operation = LabOperation.RestartSpooler) =>
            new(Guid.NewGuid(), operation, Guid.NewGuid(), Guid.NewGuid(), 1, Guid.NewGuid());
        var admin = Guid.NewGuid();
        var a = new LabApproval(admin, admin, true, true, true, true);
        var r = Request();
        var lab = new OperationAuthorizationLab();
        Check(lab.Consume(r, a, 0) == LabDecision.Denied && lab.Grant(null, a, 0) == LabDecision.Denied &&
            lab.Grant(r, null, 0) == LabDecision.Denied, "deny without grant and complete evidence");
        Check(lab.Grant(r with { Operation = (LabOperation)99 }, a, 0) == LabDecision.Denied &&
            lab.Grant(r with { Operation = 0 }, a, 0) == LabDecision.Denied &&
            lab.Grant(r with { Session = 0 }, a, 0) == LabDecision.Denied &&
            lab.Grant(r with { Instance = Guid.Empty }, a, 0) == LabDecision.Denied, "closed catalog and valid fixture identity");
        Check(new[] { a with { Administrator = false }, a with { Administrator = null }, a with { IdentityVerified = null },
            a with { ExplicitApproval = false }, a with { PolicyAllows = false }, a with { PolicyAllows = null },
            a with { EffectiveIdentity = Guid.NewGuid() } }.All(x => lab.Grant(r, x, 0) == LabDecision.Denied),
            "administrator alone is not authorization");
        Check(r.Requester != admin && lab.Grant(r, a, 1) == LabDecision.Granted &&
            lab.Consume(r, a, 2) == LabDecision.Simulated, "separate requester and authorizer simulated spooler");
        var defender = Request(LabOperation.UpdateDefender);
        Check(lab.Grant(defender, a, 2) == LabDecision.Granted && lab.Consume(defender, a, 2) == LabDecision.Simulated,
            "defender update is simulation only");
        Check(lab.Grant(r, a, 3) == LabDecision.Denied && lab.Consume(r, a, 3) == LabDecision.Denied,
            "duplicate grant and replay denied");
        bool Mismatch(LabOperationRequest original, LabOperationRequest changed, LabApproval current) =>
            lab.Grant(original, a, 4) == LabDecision.Granted && lab.Consume(changed, current, 4) == LabDecision.Denied &&
            lab.Consume(original, a, 4) == LabDecision.Denied;
        var m1 = Request(); var m2 = Request(); var m3 = Request(); var m4 = Request(); var m5 = Request();
        Check(Mismatch(m1, m1 with { Operation = LabOperation.UpdateDefender }, a) &&
            Mismatch(m2, m2 with { Requester = Guid.NewGuid() }, a) &&
            Mismatch(m3, m3 with { Logon = Guid.NewGuid() }, a) && Mismatch(m4, m4 with { Session = 2 }, a) &&
            Mismatch(m5, m5 with { Instance = Guid.NewGuid() }, a), "request binding and burn on mismatch");
        var m6 = Request(); var m7 = Request(); var other = Guid.NewGuid();
        Check(Mismatch(m6, m6, a with { Authorizer = other, EffectiveIdentity = other }) &&
            Mismatch(m7, m7, a with { PolicyAllows = false }), "revalidate authorizer and current policy");
        var exp = Request(); var early = Request();
        Check(lab.Grant(exp, a, 5) == LabDecision.Granted && lab.Grant(early, a, 5) == LabDecision.Granted &&
            lab.Consume(early, a, 64) == LabDecision.Simulated && lab.Consume(exp, a, 65) == LabDecision.Denied &&
            lab.Grant(Request(), a, 64) == LabDecision.Denied && lab.Grant(Request(), a, long.MaxValue) == LabDecision.Denied,
            "expiration boundary and clock rollback denied");
        var revoked = Request(); var cancelled = Request(); using var cts = new CancellationTokenSource(); cts.Cancel();
        Check(lab.Grant(revoked, a, 65) == LabDecision.Granted && lab.Revoke(revoked.RequestId) &&
            !lab.Revoke(revoked.RequestId) && lab.Consume(revoked, a, 65) == LabDecision.Denied &&
            lab.Grant(cancelled, a, 65, cts.Token) == LabDecision.Denied && lab.Grant(cancelled, a, 65) == LabDecision.Granted &&
            lab.Consume(cancelled, a, 65, cts.Token) == LabDecision.Denied && lab.Consume(cancelled, a, 65) == LabDecision.Denied,
            "revocation and cancellation fail closed");
        var concurrent = Request(); var decisions = new LabDecision[16];
        var granted = lab.Grant(concurrent, a, 65);
        Parallel.For(0, decisions.Length, i => decisions[i] = lab.Consume(concurrent, a, 65));
        Check(granted == LabDecision.Granted && decisions.Count(x => x == LabDecision.Simulated) == 1 &&
            decisions.Count(x => x == LabDecision.Denied) == 15, "one concurrent consume wins");
        var bounded = new OperationAuthorizationLab(); var first = Request();
        bool full = bounded.Grant(first, a, 0) == LabDecision.Granted && bounded.Revoke(first.RequestId);
        for (int i = 1; i < 64; i++) full &= bounded.Grant(Request(), a, 0) == LabDecision.Granted;
        Check(full && bounded.Grant(Request(), a, 60) == LabDecision.Denied &&
            bounded.Grant(first, a, 60) == LabDecision.Denied, "bounded ledger never evicts replay evidence");
        if (count != 12) throw new Exception("FAIL: authorization ledger");
        Console.WriteLine("DESK-04D authorization: 12 tests passed.");
    }
}
