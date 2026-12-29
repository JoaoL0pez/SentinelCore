namespace SentinelCore.Desktop;

// UX-1 read-only integrated pages (behind the UX-0 flag, off by default).
// Scope: presentation of host-collected reading snapshots only (diagnostics
// summary, action history, space analysis). No action, selection, consent or
// execution originates here: the page displays, the host collects and owns
// every value. Unknown is explicit and never rendered as healthy; truncation
// is declared with counts; no raw exception message reaches the surface.
internal enum ReadItemState
{
    Known,
    Attention,
    Unknown,
}

// One display row. Label/Value are host-formatted text; DetailId is an opaque
// host-issued reference for expandable detail (never a path or command).
internal sealed record ReadItem(
    string Label, string Value, ReadItemState State, OpaqueItemId? DetailId);

// Host-built snapshot for one read page. Generation binds the page to the
// exact collection; a newer generation replaces, never merges, stale rows.
internal sealed record ReadSnapshot(
    string Page,
    long Generation,
    int Schema,
    IReadOnlyList<ReadItem> Items,
    int TotalAvailable,
    bool Truncated)
{
    internal const int MaxItems = 200;

    internal static ReadSnapshot Build(
        string page, long generation, IReadOnlyList<ReadItem> collected)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(page);
        ArgumentNullException.ThrowIfNull(collected);
        bool truncated = collected.Count > MaxItems;
        IReadOnlyList<ReadItem> items = truncated
            ? collected.Take(MaxItems).ToArray()
            : collected;
        return new ReadSnapshot(
            page, generation, SingleWindowContract.Schema,
            items, collected.Count, truncated);
    }

    // Honest summary counts: unknown is counted, never folded into known.
    internal int KnownCount => Items.Count(i => i.State == ReadItemState.Known);
    internal int AttentionCount =>
        Items.Count(i => i.State == ReadItemState.Attention);
    internal int UnknownCount =>
        Items.Count(i => i.State == ReadItemState.Unknown);
}

// Gate for presenting a read page integrated instead of its legacy window.
// Flag off (default) keeps the legacy window as the only presentation; the
// flag enables presentation only and never relaxes consent or validation.
internal static class SingleWindowReadPages
{
    internal static readonly string[] Pages =
        ["diagnostico", "historico", "espaco"];

    internal static bool IsIntegratedEnabled(string page) =>
        Pages.Contains(page, StringComparer.OrdinalIgnoreCase) &&
        SingleWindowFlag.IsEnabled(page);
}
