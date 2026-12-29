namespace SentinelCore.Desktop;

// UX-2 action pages (Limpar/Otimizar/Reparar) integrated presentation,
// behind the UX-0 flag, off by default. Security contract, non-negotiable:
// - The renderer NEVER authorizes. The page may only *request* that the host
//   prepare a plan for a closed-catalog action; the host collects, selects,
//   recalculates the exact summary and owns every value.
// - No path, script, command, helper argument, category name or "confirmed"
//   flag ever comes from the page. Selection returns only opaque,
//   host-issued, single-use IDs with expiry (UX-0 OpaqueItemId).
// - Consent is ALWAYS native (SentinelDialog/UAC where the existing flow
//   requires it), with the host-recalculated summary and a safe default
//   (Enter never confirms a destructive action). The integrated page never
//   replaces, pre-answers or weakens that consent.
// - Prepare -> native consent -> execute is one shot: a pending confirmation
//   is single-use, expiring and bound to generation+digest (UX-0
//   PendingConfirmation); page/selection change or expiry invalidates it;
//   restored selection never restores authorization.
// - Execution reuses the existing business rules/controllers (SafeCleanup,
//   DeepCleanup, startup optimization, GuidedRepairs) unchanged: same
//   closed catalogs, limits, quarantine/undo and partial/refused honesty.
//   This file is presentation contract/state only and executes nothing.
// - Navigating never cancels a running analysis; irreversible execution
//   blocks navigation (UX-0 SingleWindowNavigation); cancellation is
//   idempotent and declared in the structured result, never as success.
internal enum ActionPageKind
{
    Limpar,
    Otimizar,
    Reparar,
}

// Closed catalog of integrated action pages. Anything outside this list
// keeps its legacy window; the page cannot invent an action.
internal static class SingleWindowActionPages
{
    internal static readonly string[] Pages =
        ["limpar", "otimizar", "reparar"];

    internal static bool IsIntegratedEnabled(string page) =>
        Pages.Contains(page, StringComparer.OrdinalIgnoreCase) &&
        SingleWindowFlag.IsEnabled(page);

    // Elevation is a host decision from the closed catalog, never a page
    // request: system cleanup and elevated repairs keep their existing UAC
    // flow; user-scope cleanup/startup never elevates from this surface.
    internal static bool RequiresNativeConsent(ActionPageKind kind) =>
        kind is ActionPageKind.Limpar or ActionPageKind.Otimizar
            or ActionPageKind.Reparar;
}

// Host-prepared plan presented on the integrated page. Items are display
// rows bound to opaque IDs; counts/bytes are host-recalculated at prepare
// time and again before consent. Unknown size is explicit, never zeroed
// into a promise of freed space.
internal sealed record ActionPlanItem(
    OpaqueItemId Id, string Label, long? EstimatedBytes, bool Reversible);

internal sealed record ActionPlan(
    ActionPageKind Kind,
    long Generation,
    int Schema,
    IReadOnlyList<ActionPlanItem> Items,
    int TotalAvailable,
    bool Truncated)
{
    internal const int MaxItems = 200;

    internal static ActionPlan Build(
        ActionPageKind kind, long generation,
        IReadOnlyList<ActionPlanItem> prepared)
    {
        ArgumentNullException.ThrowIfNull(prepared);
        bool truncated = prepared.Count > MaxItems;
        IReadOnlyList<ActionPlanItem> items = truncated
            ? prepared.Take(MaxItems).ToArray()
            : prepared;
        return new ActionPlan(
            kind, generation, SingleWindowContract.Schema,
            items, prepared.Count, truncated);
    }

    internal int UnknownSizeCount =>
        Items.Count(i => i.EstimatedBytes is null);
    internal long KnownEstimatedBytes =>
        Items.Sum(i => i.EstimatedBytes ?? 0);
}
