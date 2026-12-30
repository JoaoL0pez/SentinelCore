using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-24: first real cleanup, deliberately narrow and reversible.
// Scope: only current-user Temp, first level, .tmp/.temp, created and
// modified at least 7 days ago (MaintenanceRead.Classify), physically
// rechecked selection (<=32 files, <=64 MiB). Nothing is deleted:
// files are moved to a per-session quarantine folder with a manifest,
// and Undo moves them back. Personal folders, Windows Temp, subfolders,
// recent files and every other category stay out of scope.
internal sealed record SafeCleanupItem(string Name, long Bytes);
internal sealed record SafeCleanupResult(bool Accepted, string State, string? QuarantineId,
    SafeCleanupItem[] Moved, SafeCleanupItem[] Skipped, long MovedBytes,
    CleanupItemOutcome[]? Detalhes = null, long BytesPlanejados = 0,
    long BytesLiberados = 0, long QuarentenaBytesApos = -1);
internal sealed record SafeCleanupUndoResult(bool Accepted, string State,
    SafeCleanupItem[] Restored, SafeCleanupItem[] Skipped);

internal static class SafeCleanup
{
    internal const string QuarantineFolderName = "QuarentenaLimpeza";
    private const string ManifestName = "manifesto.json";

    internal static string? ProductionTempRoot()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return MaintenanceRead.RootFromKnownFolder(local);
        }
        catch { return null; }
    }

    internal static string? ProductionQuarantineRoot()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(local) || !FileIntegrity.IsLocalPath(local)) return null;
            var root = Path.Combine(local, "SentinelCore", QuarantineFolderName);
            return FileIntegrity.IsLocalPath(root) ? root : null;
        }
        catch { return null; }
    }

    // Production entry: fixed roots only, never renderer-supplied paths.
    internal static SafeCleanupResult ExecuteProduction(IReadOnlyList<TemporaryReviewRow> rows,
        CancellationToken token)
    {
        var temp = ProductionTempRoot();
        var quarantine = ProductionQuarantineRoot();
        if (temp is null || quarantine is null || !MaintenancePhysicalSelection.Check(rows, token))
            return new(false, "indisponivel", null, [], [], 0);
        return Execute(temp, quarantine, rows, DateTimeOffset.UtcNow, token);
    }

    internal static SafeCleanupUndoResult UndoProduction(string sessionId, CancellationToken token)
    {
        var temp = ProductionTempRoot();
        var quarantine = ProductionQuarantineRoot();
        if (temp is null || quarantine is null)
            return new(false, "indisponivel", [], []);
        return Undo(temp, quarantine, sessionId, token);
    }

    private static bool SafeName(string name) =>
        !string.IsNullOrEmpty(name) && name == Path.GetFileName(name) &&
        name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
        (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
         name.EndsWith(".temp", StringComparison.OrdinalIgnoreCase));

    // Transactional: capture hash+identity for the whole selection,
    // write+flush the journal, then move with re-verification. Crash
    // after the journal leaves a visible recoverable session.
    internal static SafeCleanupResult Execute(string tempRoot, string quarantineRoot,
        IReadOnlyList<TemporaryReviewRow> rows, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!MaintenancePhysicalSelection.Eligible(rows) ||
            rows.Any(r => !SafeName(r.Name)) ||
            rows.Select(r => r.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Count)
            return new(false, "selecao-invalida", null, [], [], 0);
        try { FileIntegrity.CheckDirectoryPath(tempRoot, token); }
        catch { return new(false, "indisponivel", null, [], [], 0); }
        var plannedBytes = rows.Sum(r => r.LogicalBytes);
        if (!CleanupJournal.QuotaAllows(quarantineRoot, plannedBytes,
                out var measure))
            return new(false, "quarentena-cheia", null, [],
                rows.Select(r => new SafeCleanupItem(r.Name, r.LogicalBytes)).ToArray(),
                0, rows.Select(r => new CleanupItemOutcome(r.Name, "recusado",
                    "teto-total-da-quarentena", r.LogicalBytes)).ToArray(),
                plannedBytes, 0, measure.Bytes);
        var outcomes = new List<CleanupItemOutcome>();
        var skipped = new List<SafeCleanupItem>();
        var planned = new List<(TemporaryReviewRow Row, string Sha256,
            string Identity)>();
        foreach (var row in rows)
        {
            token.ThrowIfCancellationRequested();
            var source = Path.Combine(tempRoot, row.Name);
            var info = new FileInfo(source);
            if (!info.Exists || info.Length != row.LogicalBytes ||
                MaintenanceRead.Classify(row.Name, info.Attributes, now,
                    info.CreationTimeUtc, info.LastWriteTimeUtc) != TemporaryEntryState.EligibleMetadata ||
                (info.Attributes & FileAttributes.ReparsePoint) != 0 ||
                DeepCleanup.HasReparseComponent(tempRoot))
            {
                skipped.Add(new(row.Name, row.LogicalBytes));
                outcomes.Add(new(row.Name, "recusado",
                    "divergiu-ou-inelegivel", row.LogicalBytes));
                continue;
            }
            if (!CleanupJournal.TryCapture(source, row.LogicalBytes,
                    out var sha, out var identity))
            {
                skipped.Add(new(row.Name, row.LogicalBytes));
                outcomes.Add(new(row.Name, "recusado",
                    "hardlink-ou-em-uso", row.LogicalBytes));
                continue;
            }
            planned.Add((row, sha, identity));
        }
        if (planned.Count == 0)
            return new(false, "nada-elegivel", null, [], skipped.ToArray(), 0,
                outcomes.ToArray(), plannedBytes, 0, measure.Bytes);
        var sessionId = now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var moved = new List<(SafeCleanupItem Item, string Sha256,
            string Identity)>();
        try
        {
            if (Directory.Exists(sessionDir) || File.Exists(sessionDir) ||
                DeepCleanup.HasReparseComponent(quarantineRoot))
                return new(false, "indisponivel", null, [], skipped.ToArray(),
                    0, outcomes.ToArray(), plannedBytes, 0, measure.Bytes);
            Directory.CreateDirectory(sessionDir);
            if (!CleanupJournal.WritePrepared(sessionDir, sessionId,
                    "current-user-temp-first-level",
                    planned.Select(x => new JournalItem("", x.Row.Name,
                        x.Row.LogicalBytes, "temp", x.Sha256,
                        x.Identity)).ToArray()))
                return new(false, "journal-recusado", sessionId, [],
                    skipped.ToArray(), 0, outcomes.ToArray(), plannedBytes,
                    0, measure.Bytes);
            foreach (var (row, sha, identity) in planned)
            {
                token.ThrowIfCancellationRequested();
                var item = new SafeCleanupItem(row.Name, row.LogicalBytes);
                var source = Path.Combine(tempRoot, row.Name);
                var target = Path.Combine(sessionDir, row.Name);
                try
                {
                    if (File.Exists(target) || Directory.Exists(target) ||
                        !CleanupJournal.VerifyStored(source, row.LogicalBytes,
                            sha, identity.Length > 0 ? identity : null))
                    {
                        skipped.Add(item);
                        outcomes.Add(new(row.Name, "recusado",
                            "mudou-antes-de-mover", row.LogicalBytes));
                        continue;
                    }
                    File.Move(source, target);
                    if (!CleanupJournal.VerifyStored(target, row.LogicalBytes,
                            sha))
                    {
                        try
                        {
                            if (File.Exists(target) && !File.Exists(source))
                                File.Move(target, source);
                        }
                        catch { }
                        skipped.Add(item);
                        outcomes.Add(new(row.Name, "recusado",
                            "divergiu-apos-mover", row.LogicalBytes));
                        continue;
                    }
                    moved.Add((item, sha,
                        CleanupJournal.IdentityOfFile(target)));
                    outcomes.Add(new(row.Name, "movido",
                        "quarentena-reversivel", row.LogicalBytes));
                }
                catch (OperationCanceledException) { throw; }
                catch
                {
                    skipped.Add(item);
                    outcomes.Add(new(row.Name, "recusado", "falha-ao-mover",
                        row.LogicalBytes));
                }
            }
            WriteManifest(sessionDir, sessionId, now, moved, skipped);
        }
        catch (OperationCanceledException)
        {
            try { WriteManifest(sessionDir, sessionId, now, moved, skipped); }
            catch { }
            return new(moved.Count > 0, "cancelado", sessionId,
                moved.Select(m => m.Item).ToArray(), skipped.ToArray(),
                moved.Sum(m => m.Item.Bytes), outcomes.ToArray(),
                plannedBytes, 0, -1);
        }
        catch
        {
            return new(false, "indisponivel", sessionId,
                moved.Select(m => m.Item).ToArray(), skipped.ToArray(),
                moved.Sum(m => m.Item.Bytes), outcomes.ToArray(),
                plannedBytes, 0, -1);
        }
        var after = CleanupJournal.Measure(quarantineRoot);
        return new(true, skipped.Count == 0 ? "concluido" : "parcial",
            sessionId, moved.Select(m => m.Item).ToArray(),
            skipped.ToArray(), moved.Sum(m => m.Item.Bytes),
            outcomes.ToArray(), plannedBytes, 0,
            after.Truncated ? -1 : after.Bytes);
    }

    private static void WriteManifest(string sessionDir, string sessionId,
        DateTimeOffset now,
        List<(SafeCleanupItem Item, string Sha256, string Identity)> moved,
        List<SafeCleanupItem> skipped)
    {
        var manifest = new
        {
            schema = 2, sessionId,
            createdUtc = now.ToString("o"),
            scope = "current-user-temp-first-level",
            reversible = true,
            moved = moved.Select(m => new
            {
                name = m.Item.Name, bytes = m.Item.Bytes,
                sha256 = m.Sha256, identity = m.Identity
            }).ToArray(),
            skipped = skipped.Select(m => new
            { name = m.Name, bytes = m.Bytes }).ToArray()
        };
        var bytes = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(
            manifest, new JsonSerializerOptions { WriteIndented = true }));
        using var stream = new FileStream(
            Path.Combine(sessionDir, ManifestName), FileMode.CreateNew,
            FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    internal static SafeCleanupUndoResult Undo(string tempRoot, string quarantineRoot,
        string sessionId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (string.IsNullOrEmpty(sessionId) || sessionId != Path.GetFileName(sessionId) ||
            sessionId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return new(false, "sessao-invalida", [], []);
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var manifestPath = Path.Combine(sessionDir, ManifestName);
        if (!Directory.Exists(sessionDir) ||
            DeepCleanup.HasReparseComponent(sessionDir))
            return new(false, "indisponivel", [], []);
        var journal = CleanupJournal.TryRead(sessionDir, sessionId);
        var items = new List<(SafeCleanupItem Item, string Sha256,
            string Identity)>();
        var absentPlanned = new List<SafeCleanupItem>();
        try
        {
            if (File.Exists(manifestPath))
            {
                using var doc = JsonDocument.Parse(
                    File.ReadAllText(manifestPath));
                foreach (var e in doc.RootElement.GetProperty("moved")
                             .EnumerateArray())
                    items.Add((new SafeCleanupItem(
                        e.GetProperty("name").GetString() ?? "",
                        e.GetProperty("bytes").GetInt64()),
                        e.TryGetProperty("sha256", out var h)
                            ? h.GetString() ?? "" : "",
                        e.TryGetProperty("identity", out var id)
                            ? id.GetString() ?? "" : ""));
                if (journal is not null &&
                    (journal.Scope != "current-user-temp-first-level" ||
                     items.Any(i => !journal.Planned.Any(plan =>
                         plan.Name == i.Item.Name &&
                         plan.Bytes == i.Item.Bytes &&
                         string.Equals(plan.Sha256, i.Sha256,
                             StringComparison.OrdinalIgnoreCase)))))
                    return new(false, "journal-divergiu", [], []);
            }
            else if (journal is not null &&
                     journal.Scope == "current-user-temp-first-level")
            {
                // Interrupted session: restore what actually arrived in
                // quarantine, declare the rest skipped.
                foreach (var plan in journal.Planned)
                {
                    var item = new SafeCleanupItem(plan.Name, plan.Bytes);
                    if (File.Exists(Path.Combine(sessionDir, plan.Name)))
                        items.Add((item, plan.Sha256, ""));
                    else absentPlanned.Add(item);
                }
            }
            else return new(false, "indisponivel", [], []);
        }
        catch { return new(false, "manifesto-invalido", [], []); }
        var restored = new List<SafeCleanupItem>();
        var skipped = new List<SafeCleanupItem>(absentPlanned);
        foreach (var (item, sha, identity) in items)
        {
            token.ThrowIfCancellationRequested();
            if (!SafeName(item.Name)) { skipped.Add(item); continue; }
            var source = Path.Combine(sessionDir, item.Name);
            var target = Path.Combine(tempRoot, item.Name);
            try
            {
                var info = new FileInfo(source);
                var sourceOk = info.Exists && info.Length == item.Bytes &&
                    (info.Attributes & FileAttributes.ReparsePoint) == 0 &&
                    (sha.Length == 0
                        ? CleanupJournal.IsSingleLinkFile(source)
                        : CleanupJournal.VerifyStored(source, item.Bytes, sha,
                            identity.Length > 0 ? identity : null));
                if (!sourceOk || File.Exists(target) ||
                    Directory.Exists(target) ||
                    DeepCleanup.HasReparseComponent(tempRoot))
                { skipped.Add(item); continue; }
                File.Move(source, target);
                restored.Add(item);
            }
            catch (OperationCanceledException) { throw; }
            catch { skipped.Add(item); }
        }
        return new(true, skipped.Count == 0 ? "concluido" : "parcial",
            restored.ToArray(), skipped.ToArray());
    }
}
