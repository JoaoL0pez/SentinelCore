using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-27: expanded safe cleanup. Closed user-cache categories only,
// first level, old files, moved to quarantine with manifest and undo.
// Nothing is deleted; personal folders, Windows Temp, browser profiles,
// subfolders, recent files and executables stay out of scope.
internal sealed record CacheCategory(string Id, string Label, string RelativePath,
    string[] Extensions, string[] NamePrefixes, int MinimumAgeDays);
internal sealed record CacheCandidate(string CategoryId, string Name, long Bytes);
internal sealed record CacheScanResult(bool Accepted, string State, CacheCandidate[] Candidates,
    string[] UnavailableCategories);
internal sealed record CacheCleanupResult(bool Accepted, string State, string? QuarantineId,
    CacheCandidate[] Moved, CacheCandidate[] Skipped, long MovedBytes,
    CleanupItemOutcome[]? Detalhes = null, long BytesPlanejados = 0,
    long BytesLiberados = 0, long QuarentenaBytesApos = -1);
internal sealed record CacheUndoResult(bool Accepted, string State,
    CacheCandidate[] Restored, CacheCandidate[] Skipped);

internal static class CacheCleanup
{
    internal const int MaxFiles = 32;
    internal const long MaxBytes = 64L << 20;
    internal const int MaxCandidates = 128;
    private const string ManifestName = "manifesto.json";
    private const FileAttributes Excluded = FileAttributes.Hidden | FileAttributes.System |
        FileAttributes.ReadOnly | FileAttributes.Encrypted | FileAttributes.ReparsePoint |
        FileAttributes.Directory;

    internal static readonly CacheCategory[] Categories =
    [
        new("crash-dumps", "Relatórios de falha do usuário (CrashDumps)", "CrashDumps",
            [".dmp"], [], 30),
        new("inet-cache", "Cache de internet do Windows (INetCache)",
            Path.Combine("Microsoft", "Windows", "INetCache"),
            [".tmp", ".temp", ".dat", ".cache", ".bin"], [], 7),
        new("shader-cache", "Cache de shaders DirectX (D3DSCache)", "D3DSCache",
            [".tmp", ".temp", ".dat", ".cache", ".bin"], [], 7),
        new("thumbnail-cache", "Cache de miniaturas e ícones do Explorer",
            Path.Combine("Microsoft", "Windows", "Explorer"),
            [".db"], ["thumbcache_", "iconcache_"], 7),
    ];

    internal static CacheCategory? Category(string id) =>
        Categories.FirstOrDefault(c => c.Id == id);

    internal static string? ProductionLocalRoot()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrEmpty(local) || !FileIntegrity.IsLocalPath(local) ? null : local;
        }
        catch { return null; }
    }

    internal static CacheScanResult ScanProduction(CancellationToken token)
    {
        var local = ProductionLocalRoot();
        var quarantine = SafeCleanup.ProductionQuarantineRoot();
        if (local is null || quarantine is null)
            return new(false, "indisponivel", [], Categories.Select(c => c.Id).ToArray());
        return Scan(local, DateTimeOffset.UtcNow, token);
    }

    internal static CacheCleanupResult ExecuteProduction(IReadOnlyList<CacheCandidate> selection,
        CancellationToken token)
    {
        var local = ProductionLocalRoot();
        var quarantine = SafeCleanup.ProductionQuarantineRoot();
        if (local is null || quarantine is null)
            return new(false, "indisponivel", null, [], [], 0);
        return Execute(local, quarantine, selection, DateTimeOffset.UtcNow, token);
    }

    internal static CacheUndoResult UndoProduction(string sessionId, CancellationToken token)
    {
        var local = ProductionLocalRoot();
        var quarantine = SafeCleanup.ProductionQuarantineRoot();
        if (local is null || quarantine is null)
            return new(false, "indisponivel", [], []);
        return Undo(local, quarantine, sessionId, token);
    }

    private static bool SafeName(CacheCategory category, string name) =>
        !string.IsNullOrEmpty(name) && name == Path.GetFileName(name) &&
        name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
        category.Extensions.Any(e => name.EndsWith(e, StringComparison.OrdinalIgnoreCase)) &&
        (category.NamePrefixes.Length == 0 ||
         category.NamePrefixes.Any(p => name.StartsWith(p, StringComparison.OrdinalIgnoreCase)));

    private static bool Eligible(CacheCategory category, FileInfo info, DateTimeOffset now) =>
        SafeName(category, info.Name) && (info.Attributes & Excluded) == 0 &&
        info.CreationTimeUtc.Kind == DateTimeKind.Utc &&
        info.LastWriteTimeUtc.Kind == DateTimeKind.Utc &&
        info.CreationTimeUtc >= DateTime.UnixEpoch &&
        info.LastWriteTimeUtc >= DateTime.UnixEpoch &&
        info.CreationTimeUtc <= now.UtcDateTime.AddDays(-category.MinimumAgeDays) &&
        info.LastWriteTimeUtc <= now.UtcDateTime.AddDays(-category.MinimumAgeDays);

    internal static CacheScanResult Scan(string localRoot, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var candidates = new List<CacheCandidate>();
        var unavailable = new List<string>();
        foreach (var category in Categories)
        {
            token.ThrowIfCancellationRequested();
            var root = Path.Combine(localRoot, category.RelativePath);
            try
            {
                FileIntegrity.CheckDirectoryPath(root, token);
                var options = new EnumerationOptions
                {
                    RecurseSubdirectories = false, IgnoreInaccessible = false,
                    AttributesToSkip = 0, ReturnSpecialDirectories = false
                };
                foreach (var item in new DirectoryInfo(root).EnumerateFileSystemInfos("*", options))
                {
                    token.ThrowIfCancellationRequested();
                    if (candidates.Count >= MaxCandidates) break;
                    if (item is not FileInfo file) continue;
                    try
                    {
                        if (!string.Equals(Path.GetDirectoryName(file.FullName), root,
                                StringComparison.OrdinalIgnoreCase)) continue;
                        if (Eligible(category, file, now) && file.Length >= 0)
                            candidates.Add(new(category.Id, file.Name, file.Length));
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { /* single unreadable entry never becomes a candidate */ }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch { unavailable.Add(category.Id); }
        }
        return new(true, unavailable.Count == 0 ? "concluido" : "parcial",
            candidates.ToArray(), unavailable.ToArray());
    }

    private static bool ValidSelection(IReadOnlyList<CacheCandidate> selection) =>
        selection.Count is >= 1 and <= MaxFiles &&
        selection.Sum(s => s.Bytes) is >= 0 and <= MaxBytes &&
        selection.All(s => Category(s.CategoryId) is CacheCategory c && SafeName(c, s.Name) && s.Bytes >= 0) &&
        selection.Select(s => s.CategoryId + "/" + s.Name)
            .Distinct(StringComparer.OrdinalIgnoreCase).Count() == selection.Count;

    // Transactional: capture hash+identity, journal+flush, then move
    // with re-verification; interrupted sessions stay recoverable.
    internal static CacheCleanupResult Execute(string localRoot, string quarantineRoot,
        IReadOnlyList<CacheCandidate> selection, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!ValidSelection(selection))
            return new(false, "selecao-invalida", null, [], [], 0);
        var plannedBytes = selection.Sum(x => x.Bytes);
        if (!CleanupJournal.QuotaAllows(quarantineRoot, plannedBytes,
                out var measure))
            return new(false, "quarentena-cheia", null, [], selection.ToArray(),
                0, selection.Select(x => new CleanupItemOutcome(x.Name,
                    "recusado", "teto-total-da-quarentena", x.Bytes)).ToArray(),
                plannedBytes, 0, measure.Bytes);
        var outcomes = new List<CleanupItemOutcome>();
        var skipped = new List<CacheCandidate>();
        var planned = new List<(CacheCandidate Item, CacheCategory Category,
            string Sha256, string Identity)>();
        foreach (var item in selection)
        {
            token.ThrowIfCancellationRequested();
            var category = Category(item.CategoryId)!;
            var source = Path.Combine(localRoot, category.RelativePath,
                item.Name);
            var info = new FileInfo(source);
            if (!info.Exists || !Eligible(category, info, now) ||
                info.Length != item.Bytes ||
                DeepCleanup.HasReparseComponent(
                    Path.Combine(localRoot, category.RelativePath)))
            {
                skipped.Add(item);
                outcomes.Add(new(item.Name, "recusado",
                    "divergiu-ou-inelegivel", item.Bytes));
                continue;
            }
            if (!CleanupJournal.TryCapture(source, item.Bytes,
                    out var sha, out var identity))
            {
                skipped.Add(item);
                outcomes.Add(new(item.Name, "recusado",
                    "hardlink-ou-em-uso", item.Bytes));
                continue;
            }
            planned.Add((item, category, sha, identity));
        }
        if (planned.Count == 0)
            return new(false, "nada-elegivel", null, [], skipped.ToArray(), 0,
                outcomes.ToArray(), plannedBytes, 0, measure.Bytes);
        var sessionId = "cache-" + now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var moved = new List<(CacheCandidate Item, string Sha256,
            string Identity)>();
        try
        {
            if (Directory.Exists(sessionDir) || File.Exists(sessionDir) ||
                DeepCleanup.HasReparseComponent(quarantineRoot))
                return new(false, "indisponivel", null, [], skipped.ToArray(),
                    0, outcomes.ToArray(), plannedBytes, 0, measure.Bytes);
            Directory.CreateDirectory(sessionDir);
            if (!CleanupJournal.WritePrepared(sessionDir, sessionId,
                    "current-user-cache-categories",
                    planned.Select(x => new JournalItem(x.Category.Id,
                        x.Item.Name, x.Item.Bytes, "local", x.Sha256,
                        x.Identity)).ToArray()))
                return new(false, "journal-recusado", sessionId, [],
                    skipped.ToArray(), 0, outcomes.ToArray(), plannedBytes,
                    0, measure.Bytes);
            foreach (var (item, category, sha, identity) in planned)
            {
                token.ThrowIfCancellationRequested();
                var source = Path.Combine(localRoot, category.RelativePath,
                    item.Name);
                var targetDir = Path.Combine(sessionDir, category.Id);
                var target = Path.Combine(targetDir, item.Name);
                try
                {
                    if (File.Exists(target) || Directory.Exists(target) ||
                        !CleanupJournal.VerifyStored(source, item.Bytes, sha,
                            identity.Length > 0 ? identity : null))
                    {
                        skipped.Add(item);
                        outcomes.Add(new(item.Name, "recusado",
                            "mudou-antes-de-mover", item.Bytes));
                        continue;
                    }
                    Directory.CreateDirectory(targetDir);
                    if (DeepCleanup.HasReparseComponent(targetDir))
                    {
                        skipped.Add(item);
                        outcomes.Add(new(item.Name, "recusado",
                            "destino-inseguro", item.Bytes));
                        continue;
                    }
                    File.Move(source, target);
                    if (!CleanupJournal.VerifyStored(target, item.Bytes, sha))
                    {
                        try
                        {
                            if (File.Exists(target) && !File.Exists(source))
                                File.Move(target, source);
                        }
                        catch { }
                        skipped.Add(item);
                        outcomes.Add(new(item.Name, "recusado",
                            "divergiu-apos-mover", item.Bytes));
                        continue;
                    }
                    moved.Add((item, sha,
                        CleanupJournal.IdentityOfFile(target)));
                    outcomes.Add(new(item.Name, "movido",
                        "quarentena-reversivel", item.Bytes));
                }
                catch (OperationCanceledException) { throw; }
                catch
                {
                    skipped.Add(item);
                    outcomes.Add(new(item.Name, "recusado", "falha-ao-mover",
                        item.Bytes));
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
        List<(CacheCandidate Item, string Sha256, string Identity)> moved,
        List<CacheCandidate> skipped)
    {
        var manifest = new
        {
            schema = 2, sessionId,
            createdUtc = now.ToString("o"),
            scope = "current-user-cache-categories",
            reversible = true,
            moved = moved.Select(m => new
            {
                category = m.Item.CategoryId, name = m.Item.Name,
                bytes = m.Item.Bytes, sha256 = m.Sha256,
                identity = m.Identity
            }).ToArray(),
            skipped = skipped.Select(m => new
            { category = m.CategoryId, name = m.Name, bytes = m.Bytes })
                .ToArray()
        };
        var bytes = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(
            manifest, new JsonSerializerOptions { WriteIndented = true }));
        using var stream = new FileStream(
            Path.Combine(sessionDir, ManifestName), FileMode.CreateNew,
            FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    internal static CacheUndoResult Undo(string localRoot, string quarantineRoot,
        string sessionId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (string.IsNullOrEmpty(sessionId) || sessionId != Path.GetFileName(sessionId) ||
            sessionId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !sessionId.StartsWith("cache-", StringComparison.Ordinal))
            return new(false, "sessao-invalida", [], []);
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var manifestPath = Path.Combine(sessionDir, ManifestName);
        if (!Directory.Exists(sessionDir) ||
            DeepCleanup.HasReparseComponent(sessionDir))
            return new(false, "indisponivel", [], []);
        var journal = CleanupJournal.TryRead(sessionDir, sessionId);
        var items = new List<(CacheCandidate Item, string Sha256,
            string Identity)>();
        var absentPlanned = new List<CacheCandidate>();
        try
        {
            if (File.Exists(manifestPath))
            {
                using var doc = JsonDocument.Parse(
                    File.ReadAllText(manifestPath));
                foreach (var e in doc.RootElement.GetProperty("moved")
                             .EnumerateArray())
                    items.Add((new CacheCandidate(
                        e.GetProperty("category").GetString() ?? "",
                        e.GetProperty("name").GetString() ?? "",
                        e.GetProperty("bytes").GetInt64()),
                        e.TryGetProperty("sha256", out var h)
                            ? h.GetString() ?? "" : "",
                        e.TryGetProperty("identity", out var id)
                            ? id.GetString() ?? "" : ""));
                if (journal is not null &&
                    (journal.Scope != "current-user-cache-categories" ||
                     items.Any(i => !journal.Planned.Any(plan =>
                         plan.Category == i.Item.CategoryId &&
                         plan.Name == i.Item.Name &&
                         plan.Bytes == i.Item.Bytes &&
                         string.Equals(plan.Sha256, i.Sha256,
                             StringComparison.OrdinalIgnoreCase)))))
                    return new(false, "journal-divergiu", [], []);
            }
            else if (journal is not null &&
                     journal.Scope == "current-user-cache-categories")
            {
                foreach (var plan in journal.Planned)
                {
                    var item = new CacheCandidate(plan.Category, plan.Name,
                        plan.Bytes);
                    if (File.Exists(Path.Combine(sessionDir, plan.Category,
                            plan.Name)))
                        items.Add((item, plan.Sha256, ""));
                    else absentPlanned.Add(item);
                }
            }
            else return new(false, "indisponivel", [], []);
        }
        catch { return new(false, "manifesto-invalido", [], []); }
        var restored = new List<CacheCandidate>();
        var skipped = new List<CacheCandidate>(absentPlanned);
        foreach (var (item, sha, identity) in items)
        {
            token.ThrowIfCancellationRequested();
            var category = Category(item.CategoryId);
            if (category is null || !SafeName(category, item.Name))
            { skipped.Add(item); continue; }
            var source = Path.Combine(sessionDir, category.Id, item.Name);
            var targetDir = Path.Combine(localRoot, category.RelativePath);
            var target = Path.Combine(targetDir, item.Name);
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
                    DeepCleanup.HasReparseComponent(targetDir))
                { skipped.Add(item); continue; }
                Directory.CreateDirectory(targetDir);
                if (DeepCleanup.HasReparseComponent(targetDir) ||
                    File.Exists(target))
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
