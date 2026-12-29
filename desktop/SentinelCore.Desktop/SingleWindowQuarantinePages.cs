namespace SentinelCore.Desktop;

// UX-4a quarantine page integrated presentation, behind the UX-0 flag, off
// by default. Replaces the legacy QuarantineWindow presentation only; the
// manageable-quarantine rules (DESK-53) and retention (DESK-54) are reused
// unchanged. Security contract, non-negotiable:
// - The renderer NEVER authorizes. The host lists the quarantine, owns the
//   entry mapping, recalculates count/bytes and decides every action; the
//   page only requests and displays.
// - No path, session id, script, command, helper argument or "confirmed"
//   flag ever comes from the page. Selection returns only opaque,
//   host-issued, single-use IDs with expiry (UX-0 OpaqueItemId); the
//   original path is host-formatted display detail, never an input.
// - Consent is ALWAYS native for restore, permanent deletion and the
//   retention purge, with the host-recalculated quantified summary
//   (items + bytes) and a safe default: Enter never confirms. Restoring
//   an antivirus item warns it may bring back a dangerous file and is
//   only for a confirmed false positive. UAC only where the existing
//   flow already requires it (system-quarantine undo); permanent
//   deletion never elevates from this surface, so a protected system
//   session that cannot be deleted unelevated is declared refused or
//   partial, never bypassed.
// - Permanent deletion is irreversible and never happens by default, on
//   page open, or by age alone. Retention is a host-owned preview
//   (count/bytes/age) followed by explicit native consent; unknown age
//   is never counted as old. Identity recheck before deletion (SHA-256
//   for antivirus items, manifest-listed files only for cleanup
//   sessions) stays in the existing manager, unchanged.
// - Prepare -> native consent -> execute is one shot: a pending
//   confirmation is single-use, expiring and bound to generation+digest
//   (UX-0 PendingConfirmation); page/selection change or expiry
//   invalidates it; restored selection never restores authorization.
// - Execution reuses the existing consented undo/delete paths unchanged
//   (antivirus undo, cleanup/deep/system undo, manageable quarantine,
//   retention). This file is presentation contract/state only and
//   executes nothing: it never lists, restores or deletes by itself.
// - Result is structured and honest (UX-0 OperationResult): partial,
//   refused and cancelled declared with counts and reason, never a raw
//   exception message and never success by absence of error. A refused
//   or partial item stays in quarantine and is declared as such.
// - Navigating never cancels a running listing; irreversible execution
//   blocks navigation (UX-0 SingleWindowNavigation); cancellation is
//   idempotent. Same-disk quarantine frees no space until permanent
//   deletion, and the page never promises otherwise.
internal enum QuarantineEntryKind
{
    Antivirus,
    Limpeza,
    Sistema,
}

// Closed catalog of actions the integrated quarantine page may request.
// Anything outside this list keeps its legacy flow; the page cannot
// invent an action, a retention age or a target.
internal enum QuarantineActionKind
{
    Restaurar,
    ExcluirPermanente,
    RetencaoAntigos,
}

internal static class SingleWindowQuarantinePages
{
    internal static readonly string[] Pages = ["quarentena"];

    // Retention age is a host-owned closed catalog value (DESK-54: 30+
    // days), never a number typed or chosen by the page.
    internal const int RetentionDays = 30;

    // Enter never confirms restore, deletion or retention purge.
    internal const bool EnterConfirms = false;

    internal static bool IsIntegratedEnabled(string page) =>
        Pages.Contains(page, StringComparer.OrdinalIgnoreCase) &&
        SingleWindowFlag.IsEnabled(page);

    // Every quarantine action changes the machine, so every one requires
    // native consent with the host-recalculated summary.
    internal static bool RequiresNativeConsent(QuarantineActionKind action) =>
        action is QuarantineActionKind.Restaurar
            or QuarantineActionKind.ExcluirPermanente
            or QuarantineActionKind.RetencaoAntigos;

    // Only permanent deletion and the retention purge are irreversible;
    // restore goes through the existing reversible undo paths.
    internal static bool IsIrreversible(QuarantineActionKind action) =>
        action is QuarantineActionKind.ExcluirPermanente
            or QuarantineActionKind.RetencaoAntigos;

    // Elevation is a host decision from the closed catalog, never a page
    // request: only system-quarantine restore keeps its existing UAC
    // flow. Antivirus/cleanup restore and every deletion stay unelevated.
    internal static bool RequiresElevation(
        QuarantineEntryKind kind, QuarantineActionKind action) =>
        kind is QuarantineEntryKind.Sistema &&
        action is QuarantineActionKind.Restaurar;
}

// One display row. Label/Detail are host-formatted text; Id is the opaque
// host-issued reference the page may return for selection. QuarantinedAt
// null is explicit unknown age, never rendered as recent or as old.
internal sealed record QuarantineSnapshotItem(
    OpaqueItemId Id,
    QuarantineEntryKind Kind,
    string Label,
    string Detail,
    long Bytes,
    DateTimeOffset? QuarantinedAt);

// Host-built snapshot for the integrated quarantine page. Generation binds
// the page to the exact listing; a newer generation replaces, never
// merges, stale rows. Truncation and the manager listing cap are declared
// with counts: items beyond the cap are unknown, never shown as absent.
internal sealed record QuarantineSnapshot(
    long Generation,
    int Schema,
    IReadOnlyList<QuarantineSnapshotItem> Items,
    int TotalAvailable,
    bool Truncated,
    bool ListingCapReached)
{
    internal const int MaxItems = 200;

    internal static QuarantineSnapshot Build(
        long generation, IReadOnlyList<QuarantineSnapshotItem> collected,
        bool listingCapReached)
    {
        ArgumentNullException.ThrowIfNull(collected);
        bool truncated = collected.Count > MaxItems;
        IReadOnlyList<QuarantineSnapshotItem> items = truncated
            ? collected.Take(MaxItems).ToArray()
            : collected;
        return new QuarantineSnapshot(
            generation, SingleWindowContract.Schema,
            items, collected.Count, truncated, listingCapReached);
    }

    internal int AntivirusCount =>
        Items.Count(i => i.Kind == QuarantineEntryKind.Antivirus);
    internal int LimpezaCount =>
        Items.Count(i => i.Kind == QuarantineEntryKind.Limpeza);
    internal int SistemaCount =>
        Items.Count(i => i.Kind == QuarantineEntryKind.Sistema);
    internal int UnknownAgeCount =>
        Items.Count(i => i.QuarantinedAt is null);
    internal long TotalBytes => Items.Sum(i => i.Bytes);
}

// Host-owned retention preview presented before any consent: how many
// items are at least RetentionDays old and how many bytes permanent
// deletion would release. Preview deletes nothing; unknown-age items are
// excluded from the count and declared separately, never presumed old.
internal sealed record QuarantineRetentionPreview(
    long Generation,
    int Schema,
    int RetentionDays,
    int ItemCount,
    long TotalBytes,
    int UnknownAgeCount,
    DateTimeOffset? OldestAt)
{
    internal static QuarantineRetentionPreview Build(
        long generation, QuarantineSnapshot snapshot, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        var cutoff = now.AddDays(-SingleWindowQuarantinePages.RetentionDays);
        var old = snapshot.Items
            .Where(i => i.QuarantinedAt is { } at && at <= cutoff)
            .ToArray();
        return new QuarantineRetentionPreview(
            generation, SingleWindowContract.Schema,
            SingleWindowQuarantinePages.RetentionDays,
            old.Length, old.Sum(i => i.Bytes),
            snapshot.UnknownAgeCount,
            old.Length == 0 ? null : old.Min(i => i.QuarantinedAt));
    }

    // Nothing old enough means no consent is even offered.
    internal bool HasCandidates => ItemCount > 0;
}
