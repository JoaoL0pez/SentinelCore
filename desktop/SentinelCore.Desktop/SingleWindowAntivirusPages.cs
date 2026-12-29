namespace SentinelCore.Desktop;

// UX-4b antivirus page integrated presentation, behind the UX-0 flag, off
// by default. Replaces the legacy AntivirusWindow presentation only; scan,
// quarantine, monitor, feed, reputation and exclusion rules are reused
// unchanged. Backup stays UX-4c and quarantine management stays UX-4a.
// Security contract, non-negotiable:
// - The renderer NEVER authorizes. The host owns selection, scan plan,
//   findings, counts and every action; the page only requests and
//   displays. No path, process id, URL, hash, script, command, helper
//   argument or "confirmed" flag ever comes from the page: files and
//   folders come from native selectors, findings return only opaque,
//   host-issued, single-use IDs with expiry (UX-0 OpaqueItemId), and
//   display names/paths are host-formatted detail, never an input.
// - Consent is ALWAYS native for every action that changes the machine
//   or leaves it: quarantining flagged files or an active process,
//   turning Downloads/real-time monitoring or a scheduled scan on,
//   updating the signature feed, the reputation lookup (only the
//   SHA-256 leaves, only by gesture) and adding/removing an exclusion.
//   Safe default: Enter never confirms. Turning a monitor off never
//   needs consent. No action on this surface elevates; UAC stays only
//   where an existing flow already requires it, outside this page.
// - Honest protection state: "Protegido" only when every collected
//   signal agrees; an adverse Defender signal, a disabled monitor the
//   user enabled, or any unknown makes it "Atencao necessaria" or
//   explicit unknown, never healthy by absence of data. No signs is
//   not clean or safe, a known hash is not safe and an unknown hash is
//   neither malicious nor clean. This is not a complete antivirus and
//   never replaces Defender; real-time monitoring does not intercept
//   execution, and the page never promises otherwise.
// - Scans keep their existing closed limits (folder 2048 files; system
//   20000 files / 500000 entries) and declare truncation with counts:
//   unscanned remainder is unknown, never shown as verified. Progress
//   is honest (files done of files planned when known), cancellation
//   is idempotent, and navigating never cancels a running scan.
// - Exclusions expire (30 days), hash is preferred and a path exclusion
//   warns it can hide malware; an expired exclusion never silently
//   renews. The signature feed stays signed and fail-closed: invalid
//   or unsigned feed changes nothing.
// - Prepare -> native consent -> execute is one shot: a pending
//   confirmation is single-use, expiring and bound to generation+digest
//   (UX-0 PendingConfirmation); page/selection change or expiry
//   invalidates it; restored selection never restores authorization.
// - This file is presentation contract/state only and executes nothing:
//   it never scans, quarantines, monitors, fetches or excludes by
//   itself. Result is structured and honest (UX-0 OperationResult):
//   partial, refused and cancelled declared with counts and reason,
//   never a raw exception message and never success by absence of error.
internal enum AntivirusActionKind
{
    VerificarArquivos,
    VerificarPasta,
    VarreduraSistema,
    QuarentenaSinalizados,
    ProcessoAtivo,
    MonitorDownloads,
    TempoReal,
    VarreduraAgendada,
    FeedAssinaturas,
    ReputacaoRede,
    Exclusoes,
}

internal enum AntivirusProtectionState
{
    Protegido,
    AtencaoNecessaria,
    Desconhecido,
}

internal static class SingleWindowAntivirusPages
{
    internal static readonly string[] Pages = ["antivirus"];

    // Enter never confirms quarantine, process action, monitor enable,
    // feed update, reputation lookup or exclusion change.
    internal const bool EnterConfirms = false;

    // Exclusions expire; the host owns the value, never the page.
    internal const int ExclusionExpiryDays = 30;

    internal static bool IsIntegratedEnabled(string page) =>
        Pages.Contains(page, StringComparer.OrdinalIgnoreCase) &&
        SingleWindowFlag.IsEnabled(page);

    // Read-only scans need no consent; everything that mutates the
    // machine, enables monitoring, or sends anything off it does.
    internal static bool RequiresNativeConsent(AntivirusActionKind action) =>
        action is AntivirusActionKind.QuarentenaSinalizados
            or AntivirusActionKind.ProcessoAtivo
            or AntivirusActionKind.MonitorDownloads
            or AntivirusActionKind.TempoReal
            or AntivirusActionKind.VarreduraAgendada
            or AntivirusActionKind.FeedAssinaturas
            or AntivirusActionKind.ReputacaoRede
            or AntivirusActionKind.Exclusoes;

    // Files and folders always come from native selectors, never from
    // a path typed or returned by the page.
    internal static bool RequiresNativeSelector(AntivirusActionKind action) =>
        action is AntivirusActionKind.VerificarArquivos
            or AntivirusActionKind.VerificarPasta
            or AntivirusActionKind.ReputacaoRede
            or AntivirusActionKind.Exclusoes;

    // Only the reputation lookup leaves the machine, only by gesture,
    // and only the SHA-256 is sent. Everything else stays local.
    internal static bool LeavesMachine(AntivirusActionKind action) =>
        action is AntivirusActionKind.ReputacaoRede
            or AntivirusActionKind.FeedAssinaturas;

    // No antivirus action elevates from this surface.
    internal static bool RequiresElevation(AntivirusActionKind action) => false;
}

// One display row for a scan finding. Label/Detail are host-formatted
// text; Id is the opaque host-issued reference the page may return for
// selection. Flagged false with Unknown true is explicit unknown,
// never rendered as clean.
internal sealed record AntivirusFindingItem(
    OpaqueItemId Id,
    string Label,
    string Detail,
    bool Flagged,
    bool Unknown);

// Host-built snapshot for the integrated antivirus page. Generation
// binds the page to the exact collection; a newer generation replaces,
// never merges, stale rows. Monitor age null is explicit unknown age,
// never rendered as recently verified. Truncation is declared with
// counts: the unscanned remainder is unknown, never verified.
internal sealed record AntivirusSnapshot(
    long Generation,
    int Schema,
    AntivirusProtectionState Protection,
    IReadOnlyList<AntivirusFindingItem> Findings,
    int FilesScanned,
    int FilesPlanned,
    bool Truncated,
    bool DownloadsMonitorOn,
    bool RealtimeOn,
    DateTimeOffset? MonitorCheckedAt)
{
    internal const int MaxFindings = 200;

    internal static AntivirusSnapshot Build(
        long generation, AntivirusProtectionState protection,
        IReadOnlyList<AntivirusFindingItem> findings,
        int filesScanned, int filesPlanned, bool truncated,
        bool downloadsMonitorOn, bool realtimeOn,
        DateTimeOffset? monitorCheckedAt)
    {
        ArgumentNullException.ThrowIfNull(findings);
        bool capped = findings.Count > MaxFindings;
        IReadOnlyList<AntivirusFindingItem> items = capped
            ? findings.Take(MaxFindings).ToArray()
            : findings;
        return new AntivirusSnapshot(
            generation, SingleWindowContract.Schema, protection,
            items, filesScanned, filesPlanned, truncated || capped,
            downloadsMonitorOn, realtimeOn, monitorCheckedAt);
    }

    internal int FlaggedCount => Findings.Count(f => f.Flagged);
    internal int UnknownCount => Findings.Count(f => f.Unknown);
    internal bool MonitorAgeUnknown => MonitorCheckedAt is null;

    // Protection is only claimed when the host state says so; findings
    // or unknowns can never upgrade it from the page.
    internal bool ClaimsProtected =>
        Protection == AntivirusProtectionState.Protegido &&
        FlaggedCount == 0 && UnknownCount == 0 && !Truncated;
}
