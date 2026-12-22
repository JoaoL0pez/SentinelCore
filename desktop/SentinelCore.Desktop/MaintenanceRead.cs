using System.IO;
using System.Security;

namespace SentinelCore.Desktop;

// Read-only metadata preview. No arbitrary path from the renderer, file contents,
// deletion, commands, persistence or execution authorization. Default scope is flat; optional bounded depth.
internal sealed record TemporaryReviewRow(TemporaryScope Scope, string Name, int Depth, long LogicalBytes)
{
    internal MaintenanceRootGuard.LeafSnapshot? Physical { get; init; }
}

internal static class MaintenanceRead
{
    internal const int MinimumAgeDays = 7;
    internal const int ExpandedDepth = 2;
    internal const int MaxReviewRows = 128;
    private const FileAttributes ExcludedAttributes = FileAttributes.Hidden | FileAttributes.System |
        FileAttributes.ReadOnly | FileAttributes.Encrypted | FileAttributes.SparseFile | FileAttributes.Compressed;
    private static readonly string[] EvidenceMarkers = ["log", "dump", "backup", "evidenc", "report", "relatorio", "relatório",
        "trace", "crash", "audit", "diagnos", "history", "historico", "histórico", "sentinel", "stationcare"];

    internal static string? RootFromKnownFolder(string folder)
    {
        if (string.IsNullOrEmpty(folder) || !FileIntegrity.IsLocalPath(folder)) return null;
        string root = Path.Combine(folder, "Temp");
        return FileIntegrity.IsLocalPath(root) ? root : null;
    }

    private static bool Overlaps(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase) ||
        a.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase) || b.StartsWith(a + "\\", StringComparison.OrdinalIgnoreCase);

    private static TemporaryObservation Unavailable(TemporaryScope scope) => new(scope, false, false, []);
    // A deliberate path/attribute refusal is not an IOException. Preserve the refusal as unavailable coverage.
    private static bool Expected(Exception ex) => ex is InvalidDataException or IOException or UnauthorizedAccessException or SecurityException or ArgumentException or NotSupportedException;

    internal static MaintenanceEstimate Collect(TemporaryScope[] selected, CancellationToken token, bool includeSubfolders = false, List<TemporaryReviewRow>? review = null, bool capturePhysical = false)
    {
        token.ThrowIfCancellationRequested();
        if (selected.Length == 0 || selected.Length > 2 || selected.Any(s => !Enum.IsDefined(s)) || selected.Distinct().Count() != selected.Length)
            return MaintenancePlanLab.Plan([], selected, token);
        string? windows = null, user = null;
        try
        {
            windows = RootFromKnownFolder(Environment.GetFolderPath(Environment.SpecialFolder.Windows, Environment.SpecialFolderOption.DoNotVerify));
            user = RootFromKnownFolder(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData, Environment.SpecialFolderOption.DoNotVerify));
        }
        catch (Exception ex) when (Expected(ex)) { return MaintenancePlanLab.Plan([], selected, token); }
        // Refuse ambiguous roots; the two categories must not overlap lexically.
        if (windows is not null && user is not null && Overlaps(windows, user)) return MaintenancePlanLab.Plan([], selected, token);
        var now = DateTimeOffset.UtcNow;
        var staged = review is null ? null : new List<TemporaryReviewRow>();
        using var physical = capturePhysical && staged is not null && selected.Contains(TemporaryScope.CurrentUser)
            ? MaintenanceRootGuard.TryOpenCurrentUser(TemporaryScope.CurrentUser, token) : null;
        var observations = selected.Select(s => ScanRoot(s, s == TemporaryScope.Windows ? windows : user, now, token, depth: includeSubfolders ? ExpandedDepth : 0, review: staged, physicalRoot: s == TemporaryScope.CurrentUser ? physical : null)).ToArray();
        var result = MaintenancePlanLab.Plan(observations, selected, token);
        token.ThrowIfCancellationRequested();
        if (review is not null && staged is not null) review.AddRange(staged.Take(Math.Max(0, MaxReviewRows - review.Count)));
        return result;
    }

    // Shared test seam uses only disposable fixture trees in the test executable.
    // The runtime calls this with the two fixed known-folder roots above.
    internal static TemporaryObservation ScanRoot(TemporaryScope scope, string? root, DateTimeOffset now,
        CancellationToken token, int limit = MaintenancePlanLab.MaxEntriesPerScope, int depth = 0, List<TemporaryReviewRow>? review = null, MaintenanceRootGuard? physicalRoot = null)
    {
        token.ThrowIfCancellationRequested();
        if (root is null || !Enum.IsDefined(scope) || limit is < 1 or > MaintenancePlanLab.MaxEntriesPerScope || depth is < 0 or > ExpandedDepth || now.Offset != TimeSpan.Zero || now.Year < 2000)
            return Unavailable(scope);
        try { FileIntegrity.CheckDirectoryPath(root, token); }
        catch (Exception ex) when (Expected(ex)) { return Unavailable(scope); }
        var entries = new List<TemporaryEntry>();
        var rows = new List<TemporaryReviewRow>();
        bool complete = true;
        void Scan(string folder, int level)
        {
            token.ThrowIfCancellationRequested();
            FileIntegrity.CheckDirectoryPath(folder, token);
            var options = new EnumerationOptions { RecurseSubdirectories = false, IgnoreInaccessible = false, AttributesToSkip = 0, ReturnSpecialDirectories = false };
            using var iterator = new DirectoryInfo(folder).EnumerateFileSystemInfos("*", options).GetEnumerator();
            while (true)
            {
                token.ThrowIfCancellationRequested();
                if (entries.Count == limit) { complete = false; break; } // shared budget, no extra enumeration
                if (!iterator.MoveNext()) break;
                var item = iterator.Current;
                string? descend = null;
                try
                {
                    if (!FileIntegrity.IsLocalPath(item.FullName) || !string.Equals(Path.GetDirectoryName(item.FullName), folder, StringComparison.OrdinalIgnoreCase))
                    { entries.Add(new(TemporaryEntryState.Unknown, null)); continue; }
                    var attributes = item.Attributes;
                    var state = Classify(item.Name, attributes, now, item is FileInfo file &&
                        FileIntegrity.IsEligibleAttributes(attributes, false) ? file.CreationTimeUtc : null,
                        item is FileInfo ordinary && FileIntegrity.IsEligibleAttributes(attributes, false) ? ordinary.LastWriteTimeUtc : null);
                    if (state == TemporaryEntryState.Unknown && item is DirectoryInfo && level < depth &&
                        FileIntegrity.IsEligibleAttributes(attributes, true) && (attributes & ExcludedAttributes) == 0)
                    {
                        // Count the directory against the shared budget, even if empty.
                        FileIntegrity.CheckDirectoryPath(item.FullName, token);
                        entries.Add(new(TemporaryEntryState.Excluded, null));
                        descend = item.FullName;
                    }
                    else if (state != TemporaryEntryState.EligibleMetadata) entries.Add(new(state, null));
                    else
                    {
                        var length = ((FileInfo)item).Length;
                        if (length >= 0 && length <= MaintenancePlanLab.MaxLogicalBytes)
                        {
                            if (review is not null && review.Count + rows.Count < MaxReviewRows)
                            {
                                // A display label, not an address or an execution identity.
                                var name = new string(item.Name.Select(c => char.IsControl(c) ||
                                    char.GetUnicodeCategory(c) == System.Globalization.UnicodeCategory.Format ? '\uFFFD' : c).ToArray());
                                var row = new TemporaryReviewRow(scope, name, level, length);
                                if (scope == TemporaryScope.CurrentUser && level == 0 && name == item.Name &&
                                    physicalRoot is not null && physicalRoot.MatchesRoot(root, token))
                                {
                                    try
                                    {
                                        var evidence = physicalRoot.ObserveLeaf(item.Name, now, token);
                                        if (evidence is not null && evidence.Bytes == length &&
                                            evidence.Created == ((FileInfo)item).CreationTimeUtc.ToFileTimeUtc() &&
                                            evidence.Written == ((FileInfo)item).LastWriteTimeUtc.ToFileTimeUtc() && evidence.Attributes == (uint)attributes)
                                            row = row with { Physical = evidence };
                                    }
                                    catch (Exception ex) when (Expected(ex)) { /* retain estimate without physical evidence */ }
                                }
                                rows.Add(row);
                            }
                            entries.Add(new(state, length));
                        }
                        else entries.Add(new(TemporaryEntryState.Unknown, null));
                    }
                }
                catch (Exception ex) when (Expected(ex)) { entries.Add(new(TemporaryEntryState.Unknown, null)); }
                if (descend is not null)
                {
                    if (entries.Count == limit) { complete = false; break; }
                    // Fail closed for the category if a descendant cannot be rechecked.
                    Scan(descend, level + 1);
                }
            }
            FileIntegrity.CheckDirectoryPath(folder, token);
        }
        try { Scan(root, 0); }
        catch (Exception ex) when (Expected(ex)) { return Unavailable(scope); }
        // Best effort only: path checks cannot prove identity against concurrent replacement.
        try { FileIntegrity.CheckDirectoryPath(root, token); }
        catch (Exception ex) when (Expected(ex)) { return Unavailable(scope); }
        token.ThrowIfCancellationRequested();
        var observation = new TemporaryObservation(scope, true, complete, entries.ToArray());
        if (review is not null && MaintenancePlanLab.Estimate(observation, token).LogicalBytes.HasValue)
            review.AddRange(rows); // publish only after category validation and aggregate bounds
        return observation;
    }

    internal static TemporaryEntryState Classify(string name, FileAttributes attributes, DateTimeOffset now, DateTime? created, DateTime? modified)
    {
        bool directory = attributes.HasFlag(FileAttributes.Directory);
        if (!FileIntegrity.IsEligibleAttributes(attributes, directory)) return TemporaryEntryState.Redirected;
        if (EvidenceMarkers.Any(marker => name.Contains(marker, StringComparison.OrdinalIgnoreCase))) return TemporaryEntryState.Evidence;
        if (directory) return TemporaryEntryState.Unknown; // nested trees explicitly not covered
        if ((attributes & ExcludedAttributes) != 0 || !(name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) || name.EndsWith(".temp", StringComparison.OrdinalIgnoreCase)))
            return TemporaryEntryState.Excluded;
        if (created is not DateTime c || modified is not DateTime m || c.Kind != DateTimeKind.Utc || m.Kind != DateTimeKind.Utc ||
            c < DateTime.UnixEpoch || m < DateTime.UnixEpoch || c > now.UtcDateTime || m > now.UtcDateTime) return TemporaryEntryState.Unknown;
        return c <= now.UtcDateTime.AddDays(-MinimumAgeDays) && m <= now.UtcDateTime.AddDays(-MinimumAgeDays)
            ? TemporaryEntryState.EligibleMetadata : TemporaryEntryState.Recent;
    }

    // Only the three minimized rules from the previous completed report, never a new sample.
    internal static MaintenanceAdvice[] Advice(ReportSnapshot? report)
    {
        int? Percent(string id)
        {
            var matches = report?.Regras.Where(r => r.Id == id).ToArray();
            return matches is { Length: 1 } && matches[0].Estado != "desconhecido" ? matches[0].Percentual : null;
        }
        return MaintenancePlanLab.Advise(Percent("CPU-001"), Percent("RAM-001"), Percent("DISK-001"), null, null);
    }
}
