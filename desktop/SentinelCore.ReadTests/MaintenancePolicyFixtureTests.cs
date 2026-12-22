using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-13K/L: read-only decision rehearsal. Evidence is not a production grant.
internal static partial class MaintenanceIdentityTests
{
    private sealed record PolicyPrincipal(string User, string Logon, int Session, bool Interactive, bool Elevated);
    private sealed record PolicyRow(string Slot, Snapshot Evidence);
    private sealed record PolicyContext(PolicyPrincipal Principal, bool? Allowed, TemporaryScope Scope, Identity Root);
    private sealed class PolicyReview
    {
        internal const int MaxTargets = 32;
        internal const long MaxBytes = 64L * 1024 * 1024;
        internal static readonly TimeSpan Budget = TimeSpan.FromSeconds(30);
        private static readonly object Gate = new();
        private static PolicyReview? active;
        private readonly PolicyContext expected;
        private readonly PolicyRow[] rows;
        private readonly DateTimeOffset issued;
        private DateTimeOffset last;
        private TimeSpan elapsed;
        private bool consumed, closed;
        private int next;
        internal Guid Id { get; } = Guid.NewGuid();
        private PolicyReview(PolicyContext context, PolicyRow[] rows, DateTimeOffset now)
        { expected = context; this.rows = rows; issued = last = now; }
        private static bool Valid(PolicyContext c) => c.Allowed == true && c.Scope == TemporaryScope.CurrentUser &&
            !string.IsNullOrWhiteSpace(c.Principal.User) && !string.IsNullOrWhiteSpace(c.Principal.Logon) && c.Principal.Session > 0 &&
            c.Principal.Interactive && !c.Principal.Elevated && c.Root.Index != 0;
        private static bool ValidTime(DateTimeOffset now) => now.Offset == TimeSpan.Zero && now.Year is >= 2000 and <= 9998;
        internal static PolicyReview? Prepare(PolicyContext context, PolicyRow[] selected, DateTimeOffset now)
        {
            if (!Valid(context) || !ValidTime(now) || selected.Length is < 1 or > MaxTargets) return null;
            var copy = selected.ToArray();
            if (copy.Any(x => x is null || x.Slot is not ("a.tmp" or "b.tmp" or @"child\c.tmp") ||
                x.Evidence is null || x.Evidence.Root != context.Root || x.Evidence.Parent.Volume != context.Root.Volume ||
                x.Evidence.File.Volume != context.Root.Volume || x.Evidence.Parent.Index == 0 || x.Evidence.File.Index == 0 ||
                x.Evidence.Bytes is < 0 or > MaxBytes ||
                (x.Slot == @"child\c.tmp" ? x.Evidence.Parent == context.Root : x.Evidence.Parent != context.Root)) ||
                copy.Select(x => x.Slot).Distinct(StringComparer.Ordinal).Count() != copy.Length ||
                copy.Select(x => x.Evidence.File).Distinct().Count() != copy.Length || copy.Sum(x => x.Evidence.Bytes) > MaxBytes) return null;
            return new(context, copy, now);
        }
        internal bool Start(Guid id, bool confirmed, PolicyContext current, DateTimeOffset now, CancellationToken token = default)
        {
            lock (Gate)
            {
                if (consumed || closed) return false;
                consumed = true;
                if (active is not null || !confirmed || id != Id || !Valid(current) || current != expected ||
                    !ValidTime(now) || now < issued || now >= issued.AddMinutes(2) || token.IsCancellationRequested)
                { closed = true; return false; }
                active = this; last = now; return true;
            }
        }
        internal bool CheckNext(PolicyContext current, string slot, Snapshot? evidence, DateTimeOffset now,
            TimeSpan monotonicElapsed, CancellationToken token = default, bool retainUntilClose = false)
        {
            lock (Gate)
            {
                if (active != this || closed) return false;
                if (!Valid(current) || current != expected || !ValidTime(now) || now < last || now >= issued.AddMinutes(2) ||
                    monotonicElapsed < elapsed || monotonicElapsed >= Budget || token.IsCancellationRequested || next >= rows.Length ||
                    slot != rows[next].Slot || evidence != rows[next].Evidence)
                { closed = true; active = null; return false; }
                last = now; elapsed = monotonicElapsed; next++;
                // Only a logical admission, not an instruction to mutate a path.
                if (next == rows.Length && !retainUntilClose) { closed = true; active = null; }
                return true;
            }
        }
        internal void Close()
        { lock (Gate) { closed = true; if (active == this) active = null; } }
    }

    internal static void RunPolicyFixture()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13K/L failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        var principal = new PolicyPrincipal(Guid.NewGuid().ToString("N"), Guid.NewGuid().ToString("N"), 1, true, false);
        var key = new Identity(17, 1);
        var context = new PolicyContext(principal, true, TemporaryScope.CurrentUser, key);
        var a = new Snapshot(key, key, new(17, 2), 8, 1, 2, 0);
        var b = a with { File = new(17, 3), Bytes = 13 };
        PolicyRow[] rows = [new("a.tmp", a), new("b.tmp", b)];
        PolicyReview Make(PolicyContext? c = null, PolicyRow[]? r = null) =>
            PolicyReview.Prepare(c ?? context, r ?? rows, now) ?? throw new InvalidOperationException("Fixture policy unavailable.");
        bool Start(PolicyReview p) => p.Start(p.Id, true, context, now);
        bool Next(PolicyReview p, string slot, Snapshot? evidence) => p.CheckNext(context, slot, evidence, now, TimeSpan.Zero);
        Check(PolicyReview.Prepare(context with { Allowed = null }, rows, now) is null &&
              PolicyReview.Prepare(context with { Allowed = false }, rows, now) is null &&
              PolicyReview.Prepare(context with { Scope = TemporaryScope.Windows }, rows, now) is null, "unknown policy and windows scope denied");
        Check(PolicyReview.Prepare(context with { Principal = principal with { Elevated = true } }, rows, now) is null &&
              PolicyReview.Prepare(context with { Principal = principal with { Session = 0 } }, rows, now) is null &&
              PolicyReview.Prepare(context with { Principal = principal with { Interactive = false } }, rows, now) is null, "elevation and noninteractive identity denied");
        var wrong = Make(); var changed = context with { Principal = principal with { Logon = Guid.NewGuid().ToString("N") } };
        Check(!wrong.Start(wrong.Id, true, changed, now) && !Start(wrong), "changed logon burns review");
        Check(PolicyReview.Prepare(context, [new(@"..\a.tmp", a)], now) is null &&
              PolicyReview.Prepare(context, [new("alias.tmp", a)], now) is null &&
              PolicyReview.Prepare(context, [new("a.tmp", a), new("b.tmp", a)], now) is null, "closed slots deny traversal aliases and duplicate identity");
        Check(PolicyReview.Prepare(context, [], now) is null &&
              PolicyReview.Prepare(context, Enumerable.Repeat(rows[0], PolicyReview.MaxTargets + 1).ToArray(), now) is null &&
              PolicyReview.Prepare(context, [new("a.tmp", a with { Bytes = PolicyReview.MaxBytes }), rows[1]], now) is null, "count and aggregate byte limits deny plans");
        var p = Make(); var competing = Make();
        Check(Start(p) && !Start(competing) && Next(p, "a.tmp", a) && Next(p, "b.tmp", b) && !Next(p, "b.tmp", b) && !Start(competing), "exclusive in process admission and one pass");
        p = Make(); var successor = Make();
        Check(Start(p) && Next(p, "a.tmp", a) && !p.CheckNext(changed, "b.tmp", b, now, TimeSpan.Zero) && !Next(p, "b.tmp", b) && Start(successor), "identity rechecked before each target and lease released"); successor.Close();
        p = Make(); Check(Start(p) && !p.CheckNext(context, "a.tmp", a, now.AddMinutes(2), TimeSpan.Zero) && !Next(p, "a.tmp", a), "expiry during batch seals review");
        p = Make(); Check(Start(p) && p.CheckNext(context, "a.tmp", a, now.AddSeconds(1), TimeSpan.FromSeconds(1)) &&
            !p.CheckNext(context, "b.tmp", b, now, TimeSpan.FromSeconds(2)), "clock reversal denied during batch");
        p = Make(); Check(Start(p) && !p.CheckNext(context, "a.tmp", a, now, PolicyReview.Budget), "cooperative elapsed budget enforced");
        p = Make(); using var stop = new CancellationTokenSource(); stop.Cancel();
        Check(Start(p) && !p.CheckNext(context, "a.tmp", a, now, TimeSpan.Zero, stop.Token) && !Next(p, "a.tmp", a), "cancelled lease cannot resume");

        // Physical evidence from independent, newly created roots. No disposition call.
        var temp = Path.GetTempPath().TrimEnd('\\'); FileIntegrity.CheckDirectoryPath(temp, CancellationToken.None);
        string root = Directory.CreateTempSubdirectory("sc-policy-").FullName;
        string other = Directory.CreateTempSubdirectory("sc-policy-").FullName;
        try
        {
            foreach (var directory in new[] { root, other })
            {
                var file = Path.Combine(directory, "a.tmp");
                using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(new byte[8]);
                File.SetCreationTimeUtc(file, now.UtcDateTime.AddDays(-14)); File.SetLastWriteTimeUtc(file, now.UtcDateTime.AddDays(-14));
            }
            var local = Observe(root, "a.tmp", now) ?? throw new InvalidOperationException("Fixture identity unavailable.");
            var foreign = Observe(other, "a.tmp", now) ?? throw new InvalidOperationException("Fixture identity unavailable.");
            var physical = context with { Root = local.Root };
            var plan = Make(physical, [new("a.tmp", local)]);
            var valid = Make(physical, [new("a.tmp", local)]);
            Check(local.Root != foreign.Root && PolicyReview.Prepare(physical, [new("a.tmp", foreign)], now) is null &&
                plan.Start(plan.Id, true, physical, now) && !plan.CheckNext(physical, "a.tmp", foreign, now, TimeSpan.Zero) &&
                valid.Start(valid.Id, true, physical, now) && valid.CheckNext(physical, "a.tmp", Observe(root, "a.tmp", now), now, TimeSpan.Zero) &&
                File.Exists(Path.Combine(root, "a.tmp")) && File.Exists(Path.Combine(other, "a.tmp")), "physical root substitution denied and both fixtures preserved");
        }
        finally
        {
            foreach (var directory in new[] { root, other }) { File.Delete(Path.Combine(directory, "a.tmp")); Directory.Delete(directory); }
        }
        Console.WriteLine("DESK-13K/L maintenance policy fixture: 12 tests passed.");
    }
}
