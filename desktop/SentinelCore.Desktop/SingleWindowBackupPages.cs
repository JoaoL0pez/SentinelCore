namespace SentinelCore.Desktop;

// UX-4c backup page integrated presentation, behind the UX-0 flag, off
// by default. Replaces the legacy backup buttons presentation only;
// snapshot, retention, change-check and restore rules (RansomwareBackup)
// are reused unchanged. Updates stay UX-4d.
// Security contract, non-negotiable:
// - The renderer NEVER authorizes. The host owns folder/destination
//   selection, snapshot plan, version inventory, counts and every
//   action; the page only requests and displays. No path, snapshot
//   name, manifest entry, hash, script, command, helper argument or
//   "confirmed" flag ever comes from the page: the protected folder
//   and the external destination come from native selectors, versions
//   return only opaque, host-issued, single-use IDs with expiry
//   (UX-0 OpaqueItemId), and display names/paths are host-formatted
//   detail, never an input.
// - Consent is ALWAYS native for every action that writes or deletes:
//   creating a snapshot (local or external) because retention prunes
//   older snapshots of ours, and restoring because differing current
//   files are preserved and then replaced. The native summary is
//   quantified and host-recalculated (files/bytes when known, version
//   age, partial or truncated declared, snapshots retention would
//   prune). Safe default: Enter never confirms. Checking changes is
//   read-only and needs no consent. No action on this surface
//   elevates; UAC stays only where an existing flow already requires
//   it, outside this page.
// - Honest backup state: a snapshot existing is not protection
//   guaranteed. "Atual" only for a complete, verified, recent-enough
//   snapshot the host collected; partial/truncated, unverified,
//   same-disk external destination, unknown age or no snapshot is
//   declared as such, never upgraded by the page. A same-disk
//   destination does not protect against that disk failing or being
//   reached by ransomware, and the page says so before consent.
//   Nothing is uploaded and originals are never modified by backup
//   or verification; restore preserves differing current files.
// - Existing closed limits stay (512 files, depth 8, 256 MiB per
//   file, 2 GiB total, keep 5 snapshots) and truncation is declared
//   with counts: files beyond the limit are not backed up, never
//   shown as protected. DESK-65: restore may target a chosen
//   version by opaque host-issued ID (partial declared, never
//   upgraded); a partial snapshot never prunes a complete one in
//   retention. The manifest is
//   a checksum record, not authentication: a same-user attacker
//   could alter backup and manifest together, and the page never
//   claims otherwise.
// - Prepare -> native consent -> execute is one shot: a pending
//   confirmation is single-use, expiring and bound to generation+digest
//   (UX-0 PendingConfirmation); page/selection change or expiry
//   invalidates it; restored selection never restores authorization.
//   Cancellation is idempotent and navigating never cancels a
//   running snapshot or restore.
// - This file is presentation contract/state only and executes nothing:
//   it never copies, prunes, restores or deletes by itself. Result
//   is structured and honest (UX-0 OperationResult): partial,
//   refused and cancelled declared with counts and reason, never a
//   raw exception message and never success by absence of error.
internal enum BackupActionKind
{
    CriarBackupLocal,
    CriarBackupExterno,
    VerificarAlteracoes,
    RestaurarUltimoLocal,
    RestaurarUltimoExterno,
    RestaurarVersaoLocal,
    RestaurarVersaoExterna,
}

internal enum BackupState
{
    Atual,
    Parcial,
    SemBackup,
    Desconhecido,
}

internal static class SingleWindowBackupPages
{
    internal static readonly string[] Pages = ["backup"];

    // Enter never confirms snapshot creation (retention prunes) or
    // restore (current files are preserved and replaced).
    internal const bool EnterConfirms = false;

    // Existing closed limits, host-owned; the page never widens them.
    internal const int MaxFiles = 512;
    internal const int KeepSnapshots = 5;

    internal static bool IsIntegratedEnabled(string page) =>
        Pages.Contains(page, StringComparer.OrdinalIgnoreCase) &&
        SingleWindowFlag.IsEnabled(page);

    // Creating writes a snapshot and retention prunes older ones;
    // restoring replaces current files after preserving them. Both
    // always need native consent. Checking changes is read-only.
    internal static bool RequiresNativeConsent(BackupActionKind action) =>
        action is BackupActionKind.CriarBackupLocal
            or BackupActionKind.CriarBackupExterno
            or BackupActionKind.RestaurarUltimoLocal
            or BackupActionKind.RestaurarUltimoExterno
            or BackupActionKind.RestaurarVersaoLocal
            or BackupActionKind.RestaurarVersaoExterna;

    // Protected folder and external destination always come from
    // native selectors, never from a path returned by the page.
    internal static bool RequiresNativeSelector(BackupActionKind action) => true;

    // Nothing is uploaded; every backup action stays on this machine
    // or on the user-chosen external destination.
    internal static bool LeavesMachine(BackupActionKind action) => false;

    // No backup action elevates from this surface.
    internal static bool RequiresElevation(BackupActionKind action) => false;
}

// One display row for a snapshot version. Label/Detail are
// host-formatted text; Id is the opaque host-issued reference the
// page may return for selection. Partial true is explicit partial,
// never rendered as a complete version. CreatedAt null is explicit
// unknown age, never rendered as recent.
internal sealed record BackupVersionItem(
    OpaqueItemId Id,
    string Label,
    string Detail,
    bool Partial,
    bool Verified,
    DateTimeOffset? CreatedAt);

// Host-built snapshot for the integrated backup page. Generation
// binds the page to the exact collection; a newer generation
// replaces, never merges, stale rows. SameDiskDestination is
// declared before consent, never hidden. Truncation is declared
// with counts: files beyond the limit are not backed up.
internal sealed record BackupSnapshot(
    long Generation,
    int Schema,
    BackupState State,
    IReadOnlyList<BackupVersionItem> Versions,
    bool Truncated,
    bool SameDiskDestination,
    bool SuspiciousChanges)
{
    internal const int MaxVersions = 50;

    internal static BackupSnapshot Build(
        long generation, BackupState state,
        IReadOnlyList<BackupVersionItem> versions,
        bool truncated, bool sameDiskDestination, bool suspiciousChanges)
    {
        ArgumentNullException.ThrowIfNull(versions);
        bool capped = versions.Count > MaxVersions;
        IReadOnlyList<BackupVersionItem> items = capped
            ? versions.Take(MaxVersions).ToArray()
            : versions;
        return new BackupSnapshot(
            generation, SingleWindowContract.Schema, state,
            items, truncated || capped, sameDiskDestination,
            suspiciousChanges);
    }

    internal int PartialCount => Versions.Count(v => v.Partial);
    internal int UnknownAgeCount => Versions.Count(v => v.CreatedAt is null);

    // Current is only claimed when the host state says so and the
    // newest version is complete, verified, dated and not truncated
    // or suspicious; the page can never upgrade it.
    internal bool ClaimsCurrent =>
        State == BackupState.Atual && !Truncated && !SuspiciousChanges &&
        Versions.Count > 0 && !Versions[0].Partial && Versions[0].Verified &&
        Versions[0].CreatedAt is not null;
}
