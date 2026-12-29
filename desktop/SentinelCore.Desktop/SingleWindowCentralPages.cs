namespace SentinelCore.Desktop;

// UX-3 decomposition of the "Central avancada" deposit window into named
// integrated destinations, behind the UX-0 flag, off by default. The
// deposit dies: every Central section maps to exactly one named page in
// the main window, reusing the UX-1 read contract and the UX-2 action
// contract unchanged. Security contract, non-negotiable:
// - The renderer NEVER authorizes. The host owns plan, selection, summary
//   and every schedule definition; the page only requests and displays.
// - No path, script, command, helper argument, category name, task name
//   or "confirmed" flag ever comes from the page. Selection returns only
//   opaque, host-issued, single-use IDs with expiry (UX-0 OpaqueItemId).
// - Consent is ALWAYS native for anything that changes the machine:
//   cleanup, startup change, repair and creating/removing a scheduled
//   task, with the host-recalculated summary and a safe default (Enter
//   never confirms a destructive action). UAC only where the existing
//   flow already requires it (system cleanup, elevated repair).
// - Scheduled maintenance stays report-only, off by default: it never
//   cleans, moves, quarantines, repairs or deletes automatically, and
//   the integrated page cannot turn it into an automatic action.
// - Prepare -> native consent -> execute is one shot: a pending
//   confirmation is single-use, expiring and bound to generation+digest
//   (UX-0 PendingConfirmation); page/selection change or expiry
//   invalidates it; restored selection never restores authorization.
// - Execution reuses the existing business rules/controllers unchanged
//   (DeepCleanup, space analysis, startup optimization, GuidedRepairs,
//   ActionHistory, ScheduledMaintenance). This file is presentation
//   contract/state only and executes nothing.
// - Navigating never cancels a running analysis; irreversible execution
//   blocks navigation (UX-0 SingleWindowNavigation); cancellation is
//   idempotent and declared in the structured result, never as success.
internal enum CentralPageKind
{
    Action,   // UX-2 contract: prepare -> native consent -> execute
    Read,     // UX-1 contract: host snapshot, display only
    Schedule, // host-owned report-only schedule definition
}

// One named destination replacing a Central deposit section. Title is the
// user-facing name; there is no generic "advanced" bucket left.
internal sealed record CentralDestination(
    string Page, string Title, CentralPageKind Kind);

// Closed catalog of decomposed Central destinations. Anything outside
// this list keeps its legacy window; the page cannot invent a section,
// and no section may fall back into an unnamed deposit.
internal static class SingleWindowCentralPages
{
    internal static readonly CentralDestination[] Destinations =
    [
        new("limpar", "Limpar", CentralPageKind.Action),
        new("espaco", "Espaço", CentralPageKind.Read),
        new("otimizar", "Otimizar", CentralPageKind.Action),
        new("reparar", "Reparar", CentralPageKind.Action),
        new("historico", "Histórico", CentralPageKind.Read),
        new("agendamentos", "Agendamentos", CentralPageKind.Schedule),
    ];

    internal static bool IsIntegratedEnabled(string page) =>
        Destinations.Any(d => string.Equals(
            d.Page, page, StringComparison.OrdinalIgnoreCase)) &&
        SingleWindowFlag.IsEnabled(page);

    // Every destination that can change the machine requires native
    // consent; read destinations never mutate and never ask.
    internal static bool RequiresNativeConsent(CentralPageKind kind) =>
        kind is CentralPageKind.Action or CentralPageKind.Schedule;
}

// Host-owned schedule state presented on the integrated Agendamentos
// page. Frequency/day/hour are host-validated values from the closed
// catalog; next run is explicit and unknown is never rendered as a
// promise. ReportOnly is structurally true: this surface cannot
// represent an automatic cleanup/repair schedule.
internal sealed record ScheduleSnapshot(
    long Generation,
    int Schema,
    bool Enabled,
    string FrequencyLabel,
    DateTimeOffset? NextRun,
    DateTimeOffset? LastReportAt)
{
    internal const bool ReportOnly = true;

    internal static ScheduleSnapshot Build(
        long generation, bool enabled, string frequencyLabel,
        DateTimeOffset? nextRun, DateTimeOffset? lastReportAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(frequencyLabel);
        // A disabled schedule has no next run; never invent one.
        return new ScheduleSnapshot(
            generation, SingleWindowContract.Schema, enabled,
            frequencyLabel, enabled ? nextRun : null, lastReportAt);
    }

    internal bool NextRunUnknown => Enabled && NextRun is null;
}
