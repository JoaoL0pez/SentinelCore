using System.Security.Cryptography;

namespace SentinelCore.Desktop;

// UX-0 foundation for the single-window architecture (behind a flag, off by
// default). Security contract, non-negotiable:
// - The renderer NEVER authorizes. The host owns plan, selection and summary.
// - The page returns only opaque, host-issued, single-use IDs with expiry.
// - No path, script, command, helper argument or "confirmed" flag ever comes
//   from the page. Destructive/elevated consent stays native, with the exact
//   host-recalculated summary and a safe default.
// - Navigating never cancels a running analysis; an irreversible execution
//   blocks navigation; a pending confirmation is invalidated by page or
//   selection change or by expiry; restored selection never restores
//   authorization.
// This file is pure contract/state logic: nothing here changes current
// behavior while the flag is off, and no page becomes default before
// interactive homologation.
internal static class SingleWindowFlag
{
    // Opt-in only, per page, for homologation builds. Default: off.
    // Environment variable is a developer/homologation switch, not a user
    // setting, and it can only enable integrated *presentation*; it never
    // relaxes consent, validation or authorization.
    internal const string EnvironmentVariable = "SENTINELCORE_UX_JANELA_UNICA";

    internal static bool IsEnabled(string page)
    {
        if (string.IsNullOrWhiteSpace(page)) return false;
        string? raw = Environment.GetEnvironmentVariable(EnvironmentVariable);
        if (string.IsNullOrWhiteSpace(raw)) return false;
        foreach (string part in raw.Split(',', StringSplitOptions.TrimEntries |
                                              StringSplitOptions.RemoveEmptyEntries))
        {
            if (string.Equals(part, page, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}

// Versioned host<->page contract. Schema 2 is additive over schema 1
// (page_actions): unknown fields are refused, origin is checked by the host
// before any message is accepted, and every snapshot carries a generation so
// stale page state can never act on a newer host plan.
internal static class SingleWindowContract
{
    internal const int Schema = 2;
    internal static readonly TimeSpan ConfirmationLifetime = TimeSpan.FromMinutes(2);
    internal static readonly TimeSpan ItemIdLifetime = TimeSpan.FromMinutes(10);
}

// Opaque host-issued item reference. The page sees only the id; the host maps
// it back to the real item it selected and recalculates everything.
internal sealed record OpaqueItemId(string Value, DateTimeOffset ExpiresAt)
{
    internal static OpaqueItemId Issue(DateTimeOffset now)
    {
        Span<byte> bytes = stackalloc byte[16];
        RandomNumberGenerator.Fill(bytes);
        return new OpaqueItemId(
            Convert.ToHexString(bytes).ToLowerInvariant(),
            now + SingleWindowContract.ItemIdLifetime);
    }

    internal bool IsLive(DateTimeOffset now) =>
        Value.Length == 32 && now < ExpiresAt;
}

// Host-owned pending confirmation: single-use, expiring, bound to the exact
// snapshot generation and selection digest the host recalculated. Any page
// change, selection change or expiry invalidates it.
internal sealed class PendingConfirmation
{
    private bool consumed;

    internal PendingConfirmation(long snapshotGeneration, string selectionDigest,
                                 DateTimeOffset now)
    {
        SnapshotGeneration = snapshotGeneration;
        SelectionDigest = selectionDigest;
        ExpiresAt = now + SingleWindowContract.ConfirmationLifetime;
    }

    internal long SnapshotGeneration { get; }
    internal string SelectionDigest { get; }
    internal DateTimeOffset ExpiresAt { get; }
    internal bool Invalidated { get; private set; }

    internal void Invalidate() => Invalidated = true;

    // Returns true exactly once, only for the same generation/digest, before
    // expiry, and only if never invalidated. The caller must still show the
    // native consent with the host-recalculated summary afterwards.
    internal bool TryConsume(long snapshotGeneration, string selectionDigest,
                             DateTimeOffset now)
    {
        if (consumed || Invalidated || now >= ExpiresAt) return false;
        if (snapshotGeneration != SnapshotGeneration) return false;
        if (!string.Equals(selectionDigest, SelectionDigest,
                           StringComparison.Ordinal)) return false;
        consumed = true;
        return true;
    }
}

// Structured operation result: counts and reasons, honest partial/refused,
// never a raw exception message and never success by absence of error.
internal sealed record OperationResult(
    int Requested, int Completed, int Refused, int Failed,
    bool Cancelled, string? ReasonCode)
{
    internal bool IsPartial => !Cancelled && Completed < Requested;
    internal bool IsComplete => !Cancelled && Requested > 0 &&
                                Completed == Requested && Refused == 0 &&
                                Failed == 0;
}

// Navigation state for integrated pages: current section is always explicit,
// back returns to the previous section, and navigation is blocked while an
// irreversible execution is running (analysis keeps running across pages).
internal sealed class SingleWindowNavigation
{
    private readonly Stack<string> backStack = new();

    internal string Current { get; private set; } = "dashboard";
    internal bool IrreversibleRunning { get; set; }

    internal bool TryNavigate(string section)
    {
        if (string.IsNullOrWhiteSpace(section) || IrreversibleRunning)
            return false;
        if (string.Equals(section, Current, StringComparison.Ordinal))
            return true;
        backStack.Push(Current);
        Current = section;
        return true;
    }

    internal bool TryBack()
    {
        if (IrreversibleRunning || backStack.Count == 0) return false;
        Current = backStack.Pop();
        return true;
    }
}
