namespace SentinelCore.Desktop;

// UX-4d updates page integrated presentation, behind the UX-0 flag,
// off by default. Replaces the legacy update window presentation
// only; the real updater rules (UpdateProduction, DESK-26) and the
// optional notice rules (UpdateNotice, DESK-50) are reused unchanged.
// This closes the UX-4 single-window sequence; nothing returns to a
// deposit window.
// Security contract, non-negotiable:
// - The renderer NEVER authorizes. The host owns installed-version
//   detection, candidate selection, download, hash verification and
//   installer launch; the page only requests and displays. No URL,
//   version string, asset name, hash, path, script, command, helper
//   argument or "confirmed" flag ever comes from the page: the
//   candidate returns only an opaque, host-issued, single-use ID
//   with expiry (UX-0 OpaqueItemId), and version/notes shown are
//   host-formatted detail, never an input. The fixed official
//   origin stays compiled in the host; a page-supplied origin is
//   never accepted.
// - Consent is ALWAYS native in the existing two steps: checking
//   for updates is a user gesture that leaves the machine (official
//   releases only, no token, no telemetry, no user data sent), and
//   downloading/installing needs its own native consent with a
//   host-recalculated summary (candidate version, prerelease or
//   stable channel declared, installer size when known, unsigned
//   build declared while signing is pending). Safe default: Enter
//   never confirms download or install. Nothing is downloaded or
//   installed automatically, ever; the optional notice stays off
//   by default, at most one check per day, and dismissing a
//   version never downloads anything. Turning the notice off never
//   needs consent.
// - Honest update state: "Atualizado" only when a check actually
//   completed against the official releases and found nothing
//   strictly newer. A failed, offline or never-run check is
//   Desconhecido, never "em dia". Unknown installed version is
//   declared and blocks candidate claims. No downgrade and no
//   reinstall of the same version; a prerelease candidate is
//   declared as prerelease, never presented as stable. Download
//   integrity is SHA-256 against SHA256SUMS.txt and the asset
//   digest of the same release: that proves the bytes match the
//   release, it does not authenticate the publisher, and the page
//   never claims otherwise while builds are unsigned. A hash
//   mismatch deletes the partial download and nothing runs.
// - Existing closed limits stay (installer size cap, response size
//   cap, official-repository URLs only) and truncation or refusal
//   is declared: an ambiguous or malformed release list is
//   unavailable, never a guess. Download cancellation is
//   idempotent and leaves no partial installer presented as ready;
//   navigating never cancels a running download silently.
// - Prepare -> native consent -> execute is one shot: a pending
//   confirmation is single-use, expiring and bound to
//   generation+digest (UX-0 PendingConfirmation); page/selection
//   change or expiry invalidates it; restored selection never
//   restores authorization. A candidate checked in an older
//   generation is rechecked by the host before download, never
//   trusted from the page.
// - This file is presentation contract/state only and executes
//   nothing: it never checks, downloads, verifies or installs by
//   itself. Result is structured and honest (UX-0
//   OperationResult): partial, refused and cancelled declared with
//   counts and reason, never a raw exception message and never
//   success by absence of error.
internal enum UpdateActionKind
{
    VerificarAtualizacoes,
    BaixarEInstalar,
    AtivarAvisoOpcional,
    DesativarAvisoOpcional,
    DispensarVersao,
}

internal enum UpdateState
{
    Atualizado,
    AtualizacaoDisponivel,
    Desconhecido,
}

internal static class SingleWindowUpdatePages
{
    internal static readonly string[] Pages = ["atualizacoes"];

    // Enter never confirms download or install.
    internal const bool EnterConfirms = false;

    // Existing closed limit, host-owned; the page never widens it.
    internal const long MaxSetupBytes = 256L * 1024 * 1024;

    internal static bool IsIntegratedEnabled(string page) =>
        Pages.Contains(page, StringComparer.OrdinalIgnoreCase) &&
        SingleWindowFlag.IsEnabled(page);

    // Checking leaves the machine by user gesture; downloading and
    // installing writes and runs an installer. Both always need
    // native consent, in two separate steps. Turning the optional
    // notice off and dismissing a version never need consent.
    internal static bool RequiresNativeConsent(UpdateActionKind action) =>
        action is UpdateActionKind.VerificarAtualizacoes
            or UpdateActionKind.BaixarEInstalar
            or UpdateActionKind.AtivarAvisoOpcional;

    // Only the check and the download leave the machine, always to
    // the fixed official releases origin compiled in the host.
    internal static bool LeavesMachine(UpdateActionKind action) =>
        action is UpdateActionKind.VerificarAtualizacoes
            or UpdateActionKind.BaixarEInstalar;

    // No update action elevates from this surface; the installer
    // keeps its own per-user flow outside this page.
    internal static bool RequiresElevation(UpdateActionKind action) => false;

    // Nothing automatic: no auto check without the opt-in notice,
    // no auto download, no auto install, on any surface.
    internal static bool Automatic(UpdateActionKind action) => false;
}

// One display row for the candidate the host selected. Label/Detail
// are host-formatted text; Id is the opaque host-issued reference
// the page may return for selection. Prerelease true is explicit
// prerelease, never rendered as stable. SizeBytes null is explicit
// unknown size, never rendered as small or ready.
internal sealed record UpdateCandidateItem(
    OpaqueItemId Id,
    string Label,
    string Detail,
    bool Prerelease,
    long? SizeBytes);

// Host-built snapshot for the integrated updates page. Generation
// binds the page to the exact check; a newer generation replaces,
// never merges, stale rows. InstalledKnown false is declared and
// blocks any candidate or up-to-date claim. NoticeEnabled mirrors
// the opt-in preference, off by default.
internal sealed record UpdateSnapshot(
    long Generation,
    int Schema,
    UpdateState State,
    bool InstalledKnown,
    bool NoticeEnabled,
    IReadOnlyList<UpdateCandidateItem> Candidates)
{
    internal const int MaxCandidates = 5;

    internal static UpdateSnapshot Build(
        long generation, UpdateState state, bool installedKnown,
        bool noticeEnabled, IReadOnlyList<UpdateCandidateItem> candidates)
    {
        ArgumentNullException.ThrowIfNull(candidates);
        IReadOnlyList<UpdateCandidateItem> items =
            candidates.Count > MaxCandidates
                ? candidates.Take(MaxCandidates).ToArray()
                : candidates;
        return new UpdateSnapshot(
            generation, SingleWindowContract.Schema, state,
            installedKnown, noticeEnabled, items);
    }

    internal int PrereleaseCount => Candidates.Count(c => c.Prerelease);
    internal int UnknownSizeCount => Candidates.Count(c => c.SizeBytes is null);

    // Up to date is only claimed when the host state says so, the
    // installed version is known and no candidate is waiting; the
    // page can never upgrade a failed or never-run check.
    internal bool ClaimsUpToDate =>
        State == UpdateState.Atualizado && InstalledKnown &&
        Candidates.Count == 0;

    // An available update is only claimed with a known installed
    // version and a host-selected candidate; prerelease stays
    // declared on the candidate itself.
    internal bool ClaimsAvailable =>
        State == UpdateState.AtualizacaoDisponivel && InstalledKnown &&
        Candidates.Count > 0;
}
