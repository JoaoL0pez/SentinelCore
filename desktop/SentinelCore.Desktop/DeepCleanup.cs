using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-54: deep cleanup in explicit levels. User level recursively scans
// only closed known-cache roots (browsers only while closed), shows an
// estimate per selectable category and moves files to reversible
// quarantine. System level is a separate confirmed/UAC flow. Recycle Bin
// and Windows.old are report-only here. Nothing is permanently deleted.
internal sealed record DeepCategory(string Id, string Label, string BaseKind,
    string[] Patterns, string[] Processes, int MinimumAgeDays, string[] Extensions);
internal sealed record DeepCandidate(string CategoryId, string BaseKind,
    string RelativePath, long Bytes);
internal sealed record DeepCategoryEstimate(string CategoryId, string Label,
    int Files, long Bytes, string State);
internal sealed record DeepScanResult(bool Accepted, string State,
    DeepCandidate[] Candidates, DeepCategoryEstimate[] Estimates, bool Truncated);
internal sealed record DeepCleanupResult(bool Accepted, string State, string? SessionId,
    int Moved, int Skipped, long MovedBytes,
    CleanupItemOutcome[]? Detalhes = null, long BytesPlanejados = 0,
    long BytesLiberados = 0, long QuarentenaBytesApos = -1);
internal sealed record DeepPurgeResult(bool Accepted, string State,
    int Deleted, int Skipped, long FreedBytes);
internal sealed record DeepUndoResult(bool Accepted, string State, int Restored, int Skipped);
internal sealed record SystemCategory(string Id, string Label, string BaseKind,
    string RelativePath, int MinimumAgeDays, string[] Extensions);
internal sealed record SystemEstimate(string CategoryId, string Label, int Files,
    long Bytes, string State);

internal static class DeepCleanup
{
    internal const int MaxFiles = 5000;
    internal const long MaxBytes = 4L << 30;
    internal const int MaxEntries = 200000;
    internal const int MaxDepth = 12;
    internal const string SystemFlag = "--limpeza-sistema";
    internal const string SystemUndoFlag = "--desfazer-limpeza-sistema";
    internal const string SystemPurgeFlag = "--expurgar-limpeza-sistema";
    private const string ManifestName = "manifesto.json";
    private static readonly string[] BlockedExtensions =
        [".exe", ".dll", ".sys", ".msi", ".msix", ".appx", ".bat", ".cmd",
         ".ps1", ".psm1", ".vbs", ".vbe", ".js", ".jse", ".wsf", ".wsh",
         ".sct", ".hta", ".scr", ".com", ".pif", ".jar", ".lnk", ".url",
         ".reg", ".ocx", ".cpl", ".msc", ".msp", ".gadget", ".scf", ".shb",
         ".ins", ".isp", ".lib", ".mde", ".nsh", ".vb", ".vxd", ".wsc", ".xnk"];
    private const FileAttributes Excluded = FileAttributes.System | FileAttributes.ReadOnly |
        FileAttributes.Encrypted | FileAttributes.ReparsePoint | FileAttributes.Directory;

    internal static readonly DeepCategory[] Categories =
    [
        new("temp-usuario", "Temporários do usuário (recursivo)", "local",
            [Path.Combine("Temp")], [], 7, [".tmp", ".temp", ".log", ".etl", ".dmp"]),
        new("chrome", "Google Chrome · cache", "local",
            [Path.Combine("Google", "Chrome", "User Data", "*", "Cache", "Cache_Data"),
             Path.Combine("Google", "Chrome", "User Data", "*", "Code Cache"),
             Path.Combine("Google", "Chrome", "User Data", "*", "GPUCache")],
            ["chrome"], 1, []),
        new("edge", "Microsoft Edge · cache", "local",
            [Path.Combine("Microsoft", "Edge", "User Data", "*", "Cache", "Cache_Data"),
             Path.Combine("Microsoft", "Edge", "User Data", "*", "Code Cache"),
             Path.Combine("Microsoft", "Edge", "User Data", "*", "GPUCache")],
            ["msedge"], 1, []),
        new("brave", "Brave · cache", "local",
            [Path.Combine("BraveSoftware", "Brave-Browser", "User Data", "*", "Cache", "Cache_Data"),
             Path.Combine("BraveSoftware", "Brave-Browser", "User Data", "*", "Code Cache")],
            ["brave"], 1, []),
        new("firefox", "Mozilla Firefox · cache", "roaming",
            [Path.Combine("Mozilla", "Firefox", "Profiles", "*", "cache2")],
            ["firefox"], 1, []),
        new("teams", "Microsoft Teams · cache", "roaming",
            [Path.Combine("Microsoft", "Teams", "Cache"),
             Path.Combine("Microsoft", "Teams", "Code Cache"),
             Path.Combine("Microsoft", "Teams", "GPUCache")],
            ["Teams", "ms-teams"], 3, []),
        new("discord", "Discord · cache", "roaming",
            [Path.Combine("discord", "Cache"), Path.Combine("discord", "Code Cache"),
             Path.Combine("discord", "GPUCache")], ["Discord"], 3, []),
        new("slack", "Slack · cache", "roaming",
            [Path.Combine("Slack", "Cache"), Path.Combine("Slack", "Code Cache"),
             Path.Combine("Slack", "GPUCache")], ["slack"], 3, []),
        new("vscode", "Visual Studio Code · cache", "roaming",
            [Path.Combine("Code", "Cache"), Path.Combine("Code", "CachedData"),
             Path.Combine("Code", "Code Cache"), Path.Combine("Code", "GPUCache")],
            ["Code"], 3, []),
        new("spotify", "Spotify · cache de dados", "local",
            [Path.Combine("Spotify", "Data")], ["Spotify"], 7, []),
        new("adobe", "Adobe · Media Cache", "roaming",
            [Path.Combine("Adobe", "Common", "Media Cache Files"),
             Path.Combine("Adobe", "Common", "Media Cache")],
            ["Premiere Pro", "AfterFX", "Photoshop"], 7, []),
        new("npm", "npm · cache", "local", [Path.Combine("npm-cache")], [], 7, []),
        new("pip", "pip · cache", "local", [Path.Combine("pip", "Cache")], [], 7, []),
        new("nuget", "NuGet · cache HTTP", "local",
            [Path.Combine("NuGet", "v3-cache")], [], 7, []),
        new("gradle", "Gradle · caches", "home",
            [Path.Combine(".gradle", "caches")], [], 14, []),
        new("yarn", "Yarn · cache", "local", [Path.Combine("Yarn", "Cache")], [], 14, []),
        new("logs-usuario", "Logs antigos de aplicativos do usuário", "local",
            [Path.Combine("Microsoft", "Windows", "WER")], [], 30,
            [".log", ".etl", ".dmp", ".wer"]),
    ];

    internal static readonly SystemCategory[] SystemCategories =
    [
        new("temp-windows", "Temporários do Windows", "windows", "Temp", 7,
            [".tmp", ".temp", ".log", ".etl", ".dmp"]),
        new("windows-update", "Cache de download do Windows Update", "windows",
            Path.Combine("SoftwareDistribution", "Download"), 3, []),
        new("delivery-optimization", "Delivery Optimization", "programdata",
            Path.Combine("Microsoft", "Windows", "DeliveryOptimization", "Cache"), 3, []),
        new("logs-cbs", "Logs CBS/DISM antigos", "windows",
            Path.Combine("Logs", "CBS"), 30, [".log", ".cab", ".etl"]),
        new("logs-dism", "Logs DISM antigos", "windows",
            Path.Combine("Logs", "DISM"), 30, [".log", ".cab", ".etl"]),
        new("wer-sistema", "Relatórios de erro do Windows", "programdata",
            Path.Combine("Microsoft", "Windows", "WER", "ReportArchive"), 30, []),
        new("minidump", "Minidumps antigos", "windows", "Minidump", 30, [".dmp"]),
    ];

    internal static DeepCategory? Category(string id) =>
        Categories.FirstOrDefault(c => c.Id == id);
    internal static SystemCategory? SystemCategoryById(string id) =>
        SystemCategories.FirstOrDefault(c => c.Id == id);

    internal static Dictionary<string, string> ProductionRoots()
    {
        var roots = new Dictionary<string, string>(StringComparer.Ordinal);
        void Add(string kind, Environment.SpecialFolder folder)
        {
            try
            {
                var path = Environment.GetFolderPath(folder,
                    Environment.SpecialFolderOption.DoNotVerify);
                if (!string.IsNullOrEmpty(path) && FileIntegrity.IsLocalPath(path))
                    roots[kind] = path;
            }
            catch { }
        }
        Add("local", Environment.SpecialFolder.LocalApplicationData);
        Add("roaming", Environment.SpecialFolder.ApplicationData);
        Add("home", Environment.SpecialFolder.UserProfile);
        Add("windows", Environment.SpecialFolder.Windows);
        Add("programdata", Environment.SpecialFolder.CommonApplicationData);
        return roots;
    }

    internal static bool ProcessRunning(string[] names) => names.Any(name =>
    {
        try { return Process.GetProcessesByName(name).Length > 0; }
        catch { return true; } // unknown means do not touch a live cache
    });

    private static bool SafeRelative(string relative)
    {
        if (string.IsNullOrWhiteSpace(relative) || Path.IsPathRooted(relative)) return false;
        var parts = relative.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 && parts.All(p => p is not ("." or "..") &&
            !p.Contains(':') && !p.EndsWith('.') && !p.EndsWith(' ') &&
            p.IndexOfAny(Path.GetInvalidFileNameChars()) < 0);
    }

    private static string Full(string root, string relative) =>
        Path.GetFullPath(Path.Combine(root, relative));

    private static bool Inside(string root, string path)
    {
        var r = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar) +
            Path.DirectorySeparatorChar;
        return Path.GetFullPath(path).StartsWith(r, StringComparison.OrdinalIgnoreCase);
    }

    internal static string[] ExpandPattern(string root, string pattern)
    {
        var parts = pattern.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
            StringSplitOptions.RemoveEmptyEntries);
        var current = new List<string> { "" };
        foreach (var part in parts)
        {
            var next = new List<string>();
            foreach (var prefix in current)
            {
                if (part != "*") { next.Add(Path.Combine(prefix, part)); continue; }
                try
                {
                    var dir = prefix.Length == 0 ? root : Path.Combine(root, prefix);
                    foreach (var child in Directory.GetDirectories(dir).Take(64))
                    {
                        var name = Path.GetFileName(child);
                        if ((File.GetAttributes(child) & FileAttributes.ReparsePoint) == 0)
                            next.Add(Path.Combine(prefix, name));
                    }
                }
                catch { }
            }
            current = next.Take(256).ToList();
            if (current.Count == 0) break;
        }
        return current.Where(SafeRelative).ToArray();
    }

    private static bool EligibleFile(FileInfo file, int ageDays, string[] extensions,
        DateTimeOffset now)
    {
        var ext = Path.GetExtension(file.Name);
        if (BlockedExtensions.Contains(ext, StringComparer.OrdinalIgnoreCase)) return false;
        if (extensions.Length > 0 &&
            !extensions.Contains(ext, StringComparer.OrdinalIgnoreCase)) return false;
        return (file.Attributes & Excluded) == 0 && file.Length >= 0 &&
            file.CreationTimeUtc >= DateTime.UnixEpoch &&
            file.LastWriteTimeUtc >= DateTime.UnixEpoch &&
            file.CreationTimeUtc <= now.UtcDateTime.AddDays(-ageDays) &&
            file.LastWriteTimeUtc <= now.UtcDateTime.AddDays(-ageDays);
    }

    private static IEnumerable<FileInfo> Walk(string root, CancellationToken token,
        Action visited, Func<bool> budgetLeft)
    {
        var stack = new Stack<(string Path, int Depth)>();
        stack.Push((root, 0));
        while (stack.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            if (!budgetLeft()) yield break;
            var (dir, depth) = stack.Pop();
            FileSystemInfo[] items;
            try
            {
                if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue;
                items = new DirectoryInfo(dir).GetFileSystemInfos();
            }
            catch { continue; }
            foreach (var item in items)
            {
                token.ThrowIfCancellationRequested();
                visited();
                if (!budgetLeft()) yield break;
                if ((item.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                if (item is DirectoryInfo sub && depth < MaxDepth) stack.Push((sub.FullName, depth + 1));
                else if (item is FileInfo file) yield return file;
            }
        }
    }

    internal static DeepScanResult Scan(IReadOnlyDictionary<string, string> roots,
        DateTimeOffset now, CancellationToken token,
        Func<string[], bool>? processRunning = null,
        Action<int, int>? progress = null)
    {
        processRunning ??= ProcessRunning;
        var candidates = new List<DeepCandidate>();
        var estimates = new List<DeepCategoryEstimate>();
        var entries = 0;
        var truncated = false;
        for (var ci = 0; ci < Categories.Length; ci++)
        {
            token.ThrowIfCancellationRequested();
            var category = Categories[ci];
            progress?.Invoke(ci, Categories.Length);
            if (!roots.TryGetValue(category.BaseKind, out var root) ||
                !Directory.Exists(root))
            {
                estimates.Add(new(category.Id, category.Label, 0, 0, "indisponivel"));
                continue;
            }
            if (category.Processes.Length > 0 && processRunning(category.Processes))
            {
                estimates.Add(new(category.Id, category.Label, 0, 0, "app-aberto"));
                continue;
            }
            var before = candidates.Count;
            var foundRoot = false;
            foreach (var pattern in category.Patterns)
            foreach (var prefix in ExpandPattern(root, pattern))
            {
                var dir = Full(root, prefix);
                if (!Inside(root, dir) || !Directory.Exists(dir)) continue;
                foundRoot = true;
                foreach (var file in Walk(dir, token, () => entries++,
                             () => entries < MaxEntries && candidates.Count < MaxFiles))
                {
                    try
                    {
                        if (!Inside(root, file.FullName) ||
                            !EligibleFile(file, category.MinimumAgeDays,
                                category.Extensions, now)) continue;
                        var relative = Path.GetRelativePath(root, file.FullName);
                        if (!SafeRelative(relative) ||
                            !AncestorsSafe(root, file.FullName)) continue;
                        candidates.Add(new(category.Id, category.BaseKind,
                            relative, file.Length));
                        if (candidates.Count >= MaxFiles) { truncated = true; break; }
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { }
                }
                if (entries >= MaxEntries) truncated = true;
            }
            var mine = candidates.Skip(before).ToArray();
            estimates.Add(new(category.Id, category.Label, mine.Length,
                mine.Sum(c => c.Bytes),
                !foundRoot ? "nao-encontrado" : truncated ? "parcial" : "pronto"));
        }
        progress?.Invoke(Categories.Length, Categories.Length);
        return new(true, truncated ? "parcial" : "concluido",
            candidates.ToArray(), estimates.ToArray(), truncated);
    }

    internal static DeepScanResult ScanProduction(CancellationToken token,
        Action<int, int>? progress = null) =>
        Scan(ProductionRoots(), DateTimeOffset.UtcNow, token, null, progress);

    private static bool CandidateBelongs(DeepCategory category, string root,
        DeepCandidate candidate)
    {
        if (candidate.CategoryId != category.Id ||
            candidate.BaseKind != category.BaseKind ||
            !SafeRelative(candidate.RelativePath) || candidate.Bytes < 0) return false;
        // Pattern match without touching the filesystem: undo must keep
        // working (and keep refusing forgeries) even if the cache folder
        // was deleted after quarantine. "*" matches exactly one segment.
        return category.Patterns.Any(pattern =>
        {
            var wanted = pattern.Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                StringSplitOptions.RemoveEmptyEntries);
            var actual = candidate.RelativePath.Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                StringSplitOptions.RemoveEmptyEntries);
            return actual.Length > wanted.Length && wanted
                .Select((part, i) => part == "*" || string.Equals(part,
                    actual[i], StringComparison.OrdinalIgnoreCase))
                .All(match => match);
        });
    }

    // Transactional execute: phase 1 validates and captures hash +
    // physical identity of every candidate without moving anything;
    // the journal binding the plan is created and flushed; only then
    // phase 2 moves, re-verifying identity/hash immediately before and
    // after each move (mismatch rolls back or is declared, never
    // silently accepted). A crash after the journal leaves a visible,
    // recoverable journal-only session instead of orphaned files.
    internal static DeepCleanupResult Execute(IReadOnlyDictionary<string, string> roots,
        string quarantineRoot, IReadOnlyList<DeepCandidate> selection,
        DateTimeOffset now, CancellationToken token, Action<int, int>? progress = null)
    {
        token.ThrowIfCancellationRequested();
        if (selection.Count is < 1 or > MaxFiles ||
            selection.Sum(s => s.Bytes) is < 0 or > MaxBytes ||
            selection.Select(s => s.CategoryId + "|" + s.RelativePath)
                .Distinct(StringComparer.OrdinalIgnoreCase).Count() != selection.Count)
            return new(false, "selecao-invalida", null, 0, 0, 0);
        var plannedBytes = selection.Sum(s => s.Bytes);
        if (!CleanupJournal.QuotaAllows(quarantineRoot, plannedBytes,
                out var measure))
            return new(false, "quarentena-cheia", null, 0, selection.Count, 0,
                selection.Select(s => new CleanupItemOutcome(s.RelativePath,
                    "recusado", "teto-total-da-quarentena", s.Bytes)).ToArray(),
                plannedBytes, 0, measure.Bytes);
        var outcomes = new List<CleanupItemOutcome>();
        var planned = new List<(DeepCandidate Item, string Root, string Sha256,
            string Identity)>();
        for (var i = 0; i < selection.Count; i++)
        {
            token.ThrowIfCancellationRequested();
            progress?.Invoke(i, selection.Count);
            var item = selection[i];
            var category = Category(item.CategoryId);
            string? root = null;
            var reason = category is null ? "categoria-desconhecida"
                : !roots.TryGetValue(category.BaseKind, out root) || root is null
                    ? "raiz-indisponivel"
                : !CandidateBelongs(category, root, item) ? "fora-da-categoria"
                : category.Processes.Length > 0 &&
                  ProcessRunning(category.Processes) ? "app-aberto" : null;
            if (reason is not null || category is null || root is null)
            {
                outcomes.Add(new(item.RelativePath, "recusado",
                    reason ?? "indisponivel", item.Bytes));
                continue;
            }
            var source = Full(root, item.RelativePath);
            var info = new FileInfo(source);
            if (!Inside(root, source) || !info.Exists ||
                info.Length != item.Bytes ||
                !EligibleFile(info, category.MinimumAgeDays,
                    category.Extensions, now) ||
                !AncestorsSafe(root, source))
            {
                outcomes.Add(new(item.RelativePath, "recusado",
                    "divergiu-ou-inelegivel", item.Bytes));
                continue;
            }
            if (!CleanupJournal.TryCapture(source, item.Bytes,
                    out var sha, out var identity))
            {
                outcomes.Add(new(item.RelativePath, "recusado",
                    "hardlink-ou-em-uso", item.Bytes));
                continue;
            }
            planned.Add((item, root, sha, identity));
        }
        if (planned.Count == 0)
            return new(false, "nada-elegivel", null, 0, outcomes.Count, 0,
                outcomes.ToArray(), plannedBytes, 0, measure.Bytes);
        var sessionId = "deep-" + now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var moved = new List<(string, string, long, string, string, string)>();
        var skipped = outcomes.Count;
        try
        {
            if (Directory.Exists(sessionDir) || File.Exists(sessionDir) ||
                HasReparseComponent(quarantineRoot))
                return new(false, "indisponivel", null, 0, selection.Count, 0,
                    outcomes.ToArray(), plannedBytes, 0, measure.Bytes);
            Directory.CreateDirectory(sessionDir);
            if (!CleanupJournal.WritePrepared(sessionDir, sessionId,
                    "deep-user-known-caches",
                    planned.Select(x => new JournalItem(x.Item.CategoryId,
                        x.Item.RelativePath, x.Item.Bytes, x.Item.BaseKind,
                        x.Sha256, x.Identity)).ToArray()))
                return new(false, "journal-recusado", sessionId, 0,
                    selection.Count, 0, outcomes.ToArray(), plannedBytes, 0,
                    measure.Bytes);
            foreach (var (item, root, sha, identity) in planned)
            {
                token.ThrowIfCancellationRequested();
                var source = Full(root, item.RelativePath);
                var target = Path.Combine(sessionDir, item.CategoryId,
                    item.RelativePath);
                try
                {
                    // Re-verify the exact planned object immediately
                    // before the move; a swapped file is refused.
                    if (File.Exists(target) || Directory.Exists(target) ||
                        !CleanupJournal.VerifyStored(source, item.Bytes, sha,
                            identity.Length > 0 ? identity : null) ||
                        !AncestorsSafe(root, source))
                    {
                        skipped++;
                        outcomes.Add(new(item.RelativePath, "recusado",
                            "mudou-antes-de-mover", item.Bytes));
                        continue;
                    }
                    using var targetGuard = EnsureTargetDirectory(
                        sessionDir, target);
                    if (targetGuard is null || File.Exists(target))
                    {
                        skipped++;
                        outcomes.Add(new(item.RelativePath, "recusado",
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
                        skipped++;
                        outcomes.Add(new(item.RelativePath, "recusado",
                            "divergiu-apos-mover", item.Bytes));
                        continue;
                    }
                    moved.Add((item.CategoryId, item.RelativePath, item.Bytes,
                        item.BaseKind, sha,
                        CleanupJournal.IdentityOfFile(target)));
                    outcomes.Add(new(item.RelativePath, "movido",
                        "quarentena-reversivel", item.Bytes));
                }
                catch (OperationCanceledException) { throw; }
                catch
                {
                    skipped++;
                    outcomes.Add(new(item.RelativePath, "recusado",
                        "falha-ao-mover", item.Bytes));
                }
            }
            WriteManifest(sessionDir, sessionId, "deep-user-known-caches", moved);
            progress?.Invoke(selection.Count, selection.Count);
        }
        catch (OperationCanceledException)
        {
            // Journal already binds the plan; manifest records what did
            // move so undo/recovery stay exact even after cancellation.
            try
            {
                WriteManifest(sessionDir, sessionId,
                    "deep-user-known-caches-cancelled", moved);
            }
            catch { }
            return new(moved.Count > 0, "cancelado", sessionId, moved.Count,
                skipped, moved.Sum(m => m.Item3), outcomes.ToArray(),
                plannedBytes, 0, -1);
        }
        catch
        {
            return new(false, "indisponivel", sessionId, moved.Count, skipped,
                moved.Sum(m => m.Item3), outcomes.ToArray(), plannedBytes, 0,
                -1);
        }
        var after = CleanupJournal.Measure(quarantineRoot);
        return new(true, skipped == 0 ? "concluido" : "parcial", sessionId,
            moved.Count, skipped, moved.Sum(m => m.Item3),
            outcomes.ToArray(), plannedBytes, 0,
            after.Truncated ? -1 : after.Bytes);
    }

    internal static DeepCleanupResult ExecuteProduction(
        IReadOnlyList<DeepCandidate> selection, CancellationToken token,
        Action<int, int>? progress = null)
    {
        var quarantine = SafeCleanup.ProductionQuarantineRoot();
        return quarantine is null
            ? new(false, "indisponivel", null, 0, 0, 0)
            : Execute(ProductionRoots(), quarantine, selection,
                DateTimeOffset.UtcNow, token, progress);
    }

    internal static string HashFile(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static void WriteManifest(string sessionDir, string sessionId, string scope,
        IEnumerable<(string Category, string Name, long Bytes, string BaseKind,
            string Sha256, string Identity)> moved)
    {
        // DESK-62: schema 2 binds every quarantined file to its SHA-256.
        // The elevated system undo additionally requires a protected ACL
        // (see EnsureSystemQuarantineRoot) and revalidates category,
        // destination and extension against the closed catalog, so a
        // forged or tampered manifest cannot plant executables.
        var manifest = new
        {
            schema = 2, sessionId,
            createdUtc = DateTimeOffset.UtcNow.ToString("o"), scope,
            reversible = true,
            moved = moved.Select(m => new
            { category = m.Category, name = m.Name, bytes = m.Bytes,
              baseKind = m.BaseKind, sha256 = m.Sha256,
              identity = m.Identity }).ToArray()
        };
        // CREATE_NEW: a planted manifest name (symlink included) is
        // refused instead of followed.
        var bytes = new UTF8Encoding(false).GetBytes(JsonSerializer.Serialize(
            manifest, new JsonSerializerOptions { WriteIndented = true }));
        using var stream = new FileStream(
            Path.Combine(sessionDir, ManifestName), FileMode.CreateNew,
            FileAccess.Write, FileShare.None);
        stream.Write(bytes, 0, bytes.Length);
        stream.Flush(flushToDisk: true);
    }

    private static bool BlockedExtension(string name) =>
        BlockedExtensions.Contains(Path.GetExtension(name),
            StringComparer.OrdinalIgnoreCase);

    private static bool ExtensionAllowed(string name, string[] extensions,
        bool requireExtension = false) =>
        !BlockedExtension(name) &&
        (!requireExtension || Path.GetExtension(name).Length > 0) &&
        (extensions.Length == 0 ||
            extensions.Contains(Path.GetExtension(name),
                StringComparer.OrdinalIgnoreCase));

    // Refuse if any existing ancestor between root (exclusive) and the
    // file's parent is a reparse point (junction/symlink redirection).
    private static bool AncestorsSafe(string root, string path)
    {
        // AUD-02/08: every existing component from the drive root to the
        // file's parent is checked, including the category/quarantine
        // root itself. A junction anywhere on the chain refuses.
        var dir = Path.GetDirectoryName(Path.GetFullPath(path));
        while (dir is not null)
        {
            try
            {
                if (Directory.Exists(dir) &&
                    (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
                    return false;
            }
            catch { return false; }
            var parent = Path.GetDirectoryName(dir);
            if (parent is null || parent == dir) break;
            dir = parent;
        }
        return true;
    }

    internal static bool HasReparseComponent(string path)
    {
        try
        {
            var full = Path.GetFullPath(path);
            var dir = Directory.Exists(full) || !File.Exists(full)
                ? full : Path.GetDirectoryName(full);
            while (dir is not null)
            {
                if (Directory.Exists(dir) &&
                    (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
                    return true;
                var parent = Path.GetDirectoryName(dir);
                if (parent is null || parent == dir) break;
                dir = parent;
            }
            return false;
        }
        catch { return true; }
    }

    // Creates missing target ancestors one component at a time and
    // returns the whole chain held by handle (no share-delete), so the
    // destination directory cannot be swapped for a junction between
    // the final check and File.Move. Existing reparse components refuse.
    private static DirectoryChainGuard? EnsureTargetDirectory(string root,
        string target)
    {
        try
        {
            var parent = Path.GetDirectoryName(Path.GetFullPath(target));
            if (parent is null || !Inside(root, target) ||
                HasReparseComponent(parent)) return null;
            var rootFull = Path.GetFullPath(root)
                .TrimEnd(Path.DirectorySeparatorChar);
            var missing = new List<string>();
            var dir = parent;
            while (!Directory.Exists(dir))
            {
                if (File.Exists(dir) || dir.Length <= rootFull.Length)
                    return null;
                missing.Add(dir);
                dir = Path.GetDirectoryName(dir);
                if (dir is null) return null;
            }
            if (HasReparseComponent(dir)) return null;
            for (var i = missing.Count - 1; i >= 0; i--)
            {
                Directory.CreateDirectory(missing[i]);
                if (HasReparseComponent(missing[i])) return null;
            }
            return DirectoryChainGuard.TryOpenExisting(parent);
        }
        catch { return null; }
    }

    private sealed record UndoItem(string Category, string Name, long Bytes,
        string BaseKind, string Sha256, string Root, string Identity = "");

    // DESK-62: undo never trusts the manifest alone. Every item is
    // revalidated against the closed catalog before anything moves:
    // category must exist, baseKind must match that category, the
    // destination must stay inside the category's own root, executable
    // extensions are always refused, category extension allow-lists are
    // enforced, and schema-2 items must match their recorded SHA-256.
    // System sessions are fail-closed as a whole: one invalid item (or a
    // legacy unsigned manifest) refuses the entire elevated undo.
    internal static DeepUndoResult Undo(IReadOnlyDictionary<string, string> roots,
        string quarantineRoot, string sessionId, CancellationToken token) =>
        UndoCore(roots, quarantineRoot, sessionId, token, system: false);

    internal static DeepUndoResult UndoSystem(
        IReadOnlyDictionary<string, string> roots, string quarantineRoot,
        string sessionId, CancellationToken token, bool verifyAcl = true) =>
        UndoCore(roots, quarantineRoot, sessionId, token, system: true, verifyAcl);

    // Source identity + hash, checked before the destination is even
    // consulted and again immediately before each individual move.
    [StructLayout(LayoutKind.Sequential)]
    private struct FileHandleInfo
    {
        public uint Attributes, CreationLow, CreationHigh, AccessLow,
            AccessHigh, WriteLow, WriteHigh, Volume, SizeHigh, SizeLow,
            Links, IndexHigh, IndexLow;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(
        SafeFileHandle handle, out FileHandleInfo info);

    // Hardlinked files share one object: moving or re-ACLing them would
    // affect every other name, so they are never quarantined/restored.
    internal static bool IsSingleLinkFile(SafeFileHandle handle) =>
        GetFileInformationByHandle(handle, out var info) && info.Links == 1 &&
        (info.Attributes & (uint)FileAttributes.ReparsePoint) == 0 &&
        (info.Attributes & (uint)FileAttributes.Directory) == 0;

    private static bool IsSingleLinkFile(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open,
                FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return IsSingleLinkFile(stream.SafeFileHandle);
        }
        catch { return false; }
    }

    private static bool UndoSourceOk(string sessionDir, UndoItem item)
    {
        try
        {
            var source = Path.Combine(sessionDir, item.Category, item.Name);
            var info = new FileInfo(source);
            if (!info.Exists || info.Length != item.Bytes ||
                (info.Attributes & FileAttributes.ReparsePoint) != 0 ||
                !AncestorsSafe(sessionDir, source)) return false;
            return item.Sha256.Length == 0
                ? IsSingleLinkFile(source)
                : CleanupJournal.VerifyStored(source, item.Bytes, item.Sha256,
                    item.Identity.Length > 0 ? item.Identity : null);
        }
        catch { return false; }
    }

    private static DeepUndoResult UndoCore(IReadOnlyDictionary<string, string> roots,
        string quarantineRoot, string sessionId, CancellationToken token,
        bool system, bool verifyAcl = true)
    {
        var prefix = system ? "system-" : "deep-";
        if (sessionId != Path.GetFileName(sessionId) ||
            !sessionId.StartsWith(prefix, StringComparison.Ordinal))
            return new(false, "sessao-invalida", 0, 0);
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        try
        {
            if (system && verifyAcl &&
                !VerifyProtectedSession(quarantineRoot, sessionDir))
                return new(false, "quarentena-sem-protecao", 0, 0);
            // Hold quarantine+session chain by handle for the whole undo.
            using var sessionGuard = system && verifyAcl
                ? DirectoryChainGuard.TryOpenExisting(sessionDir) : null;
            if (system && verifyAcl && sessionGuard is null)
                return new(false, "quarentena-sem-protecao", 0, 0);
            var expectedScope = system
                ? "deep-system-known-caches" : "deep-user-known-caches";
            var journal = CleanupJournal.TryRead(sessionDir, sessionId);
            var manifestPath = Path.Combine(sessionDir, ManifestName);
            var hasManifest = File.Exists(manifestPath);
            // Journal-only session: the process died after the journal
            // (and possibly after some moves) but before the manifest.
            // Recovery binds by the journal's pre-move SHA-256 through
            // exactly the same closed-catalog validation; planned items
            // absent from quarantine were never moved and are declared
            // skipped, never invented. Legacy schema-1 sessions have no
            // journal and keep the old path (elevated undo still refuses
            // them below).
            var journalOnly = !hasManifest && journal is not null;
            if (!hasManifest && !journalOnly)
                return new(false, "manifesto-invalido", 0, 0);
            if (journalOnly && journal!.Scope != expectedScope &&
                journal.Scope != expectedScope + "-cancelled")
                return new(false, "journal-divergiu", 0, 0);

            var raw = new List<(string Category, string Name, long Bytes,
                string BaseKind, string Sha256, string Identity)>();
            var schema = 2;
            if (hasManifest)
            {
                if (!IsSingleLinkFile(manifestPath) ||
                    new FileInfo(manifestPath).Length > 8L * 1024 * 1024)
                    return new(false, "manifesto-invalido", 0, 0);
                using var doc = JsonDocument.Parse(
                    File.ReadAllText(manifestPath));
                var rootEl = doc.RootElement;
                schema = rootEl.TryGetProperty("schema", out var sc) &&
                    sc.ValueKind == JsonValueKind.Number ? sc.GetInt32() : 1;
                if (system && (schema != 2 ||
                    (rootEl.TryGetProperty("sessionId", out var sid)
                        ? sid.GetString() : null) != sessionId ||
                    (rootEl.TryGetProperty("scope", out var scope)
                        ? scope.GetString() : null) != expectedScope))
                    return new(false, "manifesto-legado-recusado", 0, 0);
                foreach (var item in rootEl.GetProperty("moved").EnumerateArray())
                    raw.Add((
                        item.GetProperty("category").GetString() ?? "",
                        item.GetProperty("name").GetString() ?? "",
                        item.GetProperty("bytes").GetInt64(),
                        item.TryGetProperty("baseKind", out var b)
                            ? b.GetString() ?? "" : "",
                        item.TryGetProperty("sha256", out var h)
                            ? h.GetString() ?? "" : "",
                        item.TryGetProperty("identity", out var id)
                            ? id.GetString() ?? "" : ""));
                if (journal is not null)
                {
                    // Journal and manifest must agree: every moved item
                    // was planned with the same binding. Divergence is
                    // tampering or corruption; refuse, restore nothing.
                    var planned = journal.Planned.ToDictionary(
                        x => x.Category + "|" + x.Name,
                        StringComparer.OrdinalIgnoreCase);
                    if (journal.Scope != expectedScope &&
                        journal.Scope != expectedScope + "-cancelled" ||
                        raw.Any(r => !planned.TryGetValue(
                                r.Category + "|" + r.Name, out var plan) ||
                            plan.Bytes != r.Bytes ||
                            plan.BaseKind != r.BaseKind ||
                            !string.Equals(plan.Sha256, r.Sha256,
                                StringComparison.OrdinalIgnoreCase)))
                        return new(false, "journal-divergiu", 0, 0);
                }
            }
            else
            {
                foreach (var plan in journal!.Planned)
                    raw.Add((plan.Category, plan.Name, plan.Bytes,
                        plan.BaseKind, plan.Sha256, ""));
            }

            var items = new List<UndoItem>();
            long totalBytes = 0;
            var absentPlanned = 0;
            foreach (var (category, name, bytes, baseKind, sha, identity) in raw)
            {
                token.ThrowIfCancellationRequested();
                string? root = null;
                var valid = category == Path.GetFileName(category) &&
                    SafeRelative(name) && bytes >= 0 && bytes <= MaxBytes &&
                    roots.TryGetValue(baseKind, out root) && root is not null &&
                    (schema != 2 || (sha.Length == 64 &&
                        sha.All(Uri.IsHexDigit)));
                if (valid && system)
                {
                    var cat = SystemCategoryById(category);
                    valid = cat is not null && cat.BaseKind == baseKind &&
                        ExtensionAllowed(name, cat.Extensions, requireExtension: true) &&
                        name.StartsWith(
                            cat.RelativePath.TrimEnd(Path.DirectorySeparatorChar) +
                                Path.DirectorySeparatorChar,
                            StringComparison.OrdinalIgnoreCase);
                }
                else if (valid)
                {
                    var cat = Category(category);
                    valid = cat is not null && cat.BaseKind == baseKind &&
                        ExtensionAllowed(name, cat.Extensions) &&
                        CandidateBelongs(cat, root!,
                            new DeepCandidate(category, baseKind, name, bytes));
                }
                if (!valid || root is null)
                {
                    if (system) return new(false, "manifesto-invalido", 0, 0);
                    continue;
                }
                if (journalOnly && !File.Exists(
                        Path.Combine(sessionDir, category, name)))
                { absentPlanned++; continue; }
                totalBytes += bytes;
                if (items.Count >= MaxFiles || totalBytes > MaxBytes)
                {
                    if (system) return new(false, "manifesto-invalido", 0, 0);
                    break;
                }
                items.Add(new(category, name, bytes, baseKind, sha, root,
                    identity));
            }
            if (items.Select(i => i.Category + "|" + i.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() != items.Count)
                return new(false, "manifesto-invalido", 0, 0);
            if (system)
            {
                // Exact session inventory: any extra stored file refuses
                // the whole elevated undo. The journal is part of the
                // expected inventory when present; in a journal-only
                // session only actually-present planned files are
                // expected (absent planned items never moved).
                var expected = new HashSet<string>(
                    StringComparer.OrdinalIgnoreCase);
                if (hasManifest) expected.Add(ManifestName);
                if (journal is not null)
                    expected.Add(CleanupJournal.JournalName);
                foreach (var item in items)
                    expected.Add(Path.Combine(item.Category, item.Name));
                var found = Directory.EnumerateFiles(sessionDir, "*",
                        SearchOption.AllDirectories)
                    .Select(f => Path.GetRelativePath(sessionDir, f))
                    .ToArray();
                if (found.Length != expected.Count ||
                    found.Any(f => !expected.Contains(f)))
                    return new(false, "inventario-divergiu", 0, 0);
            }
            // Verify every source before moving anything (system), so a
            // tampered file cannot ride along with legitimate ones.
            var usable = new bool[items.Count];
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                // Hash/identity first; only then look at the destination.
                var ok = UndoSourceOk(sessionDir, item);
                if (ok)
                {
                    var target = Full(item.Root, item.Name);
                    ok = Inside(item.Root, target) && !File.Exists(target) &&
                        !Directory.Exists(target) &&
                        AncestorsSafe(item.Root, target);
                }
                if (!ok && system)
                    return new(false, "conteudo-divergiu", 0, 0);
                usable[i] = ok;
            }
            var restored = 0; var skipped = absentPlanned;
            for (var i = 0; i < items.Count; i++)
            {
                var item = items[i];
                token.ThrowIfCancellationRequested();
                if (!usable[i]) { skipped++; continue; }
                var source = Path.Combine(sessionDir, item.Category, item.Name);
                var target = Full(item.Root, item.Name);
                try
                {
                    // Re-verify hash immediately before this move and hold
                    // the destination chain by handle during File.Move;
                    // never overwrite an existing destination.
                    if (!UndoSourceOk(sessionDir, item) ||
                        File.Exists(target) || Directory.Exists(target))
                    { skipped++; continue; }
                    using var targetGuard = EnsureTargetDirectory(
                        item.Root, target);
                    if (targetGuard is null || File.Exists(target) ||
                        Directory.Exists(target) ||
                        !UndoSourceOk(sessionDir, item))
                    { skipped++; continue; }
                    File.Move(source, target);
                    restored++;
                }
                catch (OperationCanceledException) { throw; }
                catch { skipped++; }
            }
            return new(true, skipped == 0 ? "concluido" : "parcial",
                restored, skipped);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", 0, 0); }
    }

    internal static DeepUndoResult UndoProduction(string sessionId, CancellationToken token)
    {
        var quarantine = SafeCleanup.ProductionQuarantineRoot();
        return quarantine is null ? new(false, "indisponivel", 0, 0)
            : Undo(ProductionRoots(), quarantine, sessionId, token);
    }

    // ---- System level (separate, UAC, report-only sensitive areas) ----
    internal static string? SystemQuarantineRoot()
    {
        var roots = ProductionRoots();
        return roots.TryGetValue("programdata", out var root)
            ? Path.Combine(root, "SentinelCore", "QuarentenaSistema") : null;
    }

    internal static SystemEstimate[] ScanSystem(IReadOnlyDictionary<string, string> roots,
        DateTimeOffset now, CancellationToken token)
    {
        var result = new List<SystemEstimate>();
        foreach (var category in SystemCategories)
        {
            token.ThrowIfCancellationRequested();
            if (!roots.TryGetValue(category.BaseKind, out var root))
            {
                result.Add(new(category.Id, category.Label, 0, 0, "indisponivel"));
                continue;
            }
            var dir = Full(root, category.RelativePath);
            var files = 0; long bytes = 0; var entries = 0;
            try
            {
                if (!Directory.Exists(dir))
                {
                    result.Add(new(category.Id, category.Label, 0, 0, "nao-encontrado"));
                    continue;
                }
                if (!AncestorsSafe(root, dir))
                {
                    result.Add(new(category.Id, category.Label, 0, 0, "indisponivel"));
                    continue;
                }
                foreach (var file in Walk(dir, token, () => entries++,
                             () => entries < MaxEntries && files < MaxFiles))
                {
                    try
                    {
                        if (EligibleFile(file, category.MinimumAgeDays,
                                category.Extensions, now))
                        { files++; bytes += file.Length; }
                    }
                    catch { }
                }
                result.Add(new(category.Id, category.Label, files, bytes,
                    entries >= MaxEntries || files >= MaxFiles ? "parcial" : "pronto"));
            }
            catch (OperationCanceledException) { throw; }
            catch { result.Add(new(category.Id, category.Label, files, bytes, "parcial")); }
        }
        // Report-only: never offered for automatic movement/deletion here.
        foreach (var (id, label, relative) in new[]
        {
            ("windows-old", "Windows.old (somente relatório)", "Windows.old"),
            ("recycle", "Lixeira do sistema (somente relatório)", "$Recycle.Bin")
        })
        {
            long bytes = 0; var files = 0; var entries = 0;
            try
            {
                var drive = Path.GetPathRoot(Environment.SystemDirectory) ?? "C:\\";
                var dir = Path.Combine(drive, relative);
                if (Directory.Exists(dir))
                    foreach (var file in Walk(dir, token, () => entries++,
                                 () => entries < 50000))
                    { files++; try { bytes += file.Length; } catch { } }
                result.Add(new(id, label, files, bytes,
                    entries >= 50000 ? "parcial" : "somente-relatorio"));
            }
            catch { result.Add(new(id, label, files, bytes, "indisponivel")); }
        }
        return result.ToArray();
    }

    internal static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }


    // DESK-62: the system quarantine lives under ProgramData, where a
    // standard user can create folders by default. The elevated helper
    // therefore only trusts a quarantine tree it has hardened itself:
    // owner Administrators/SYSTEM, inheritance cut, full control for
    // Administrators+SYSTEM and read-only for Users (so the non-elevated
    // UI can still list sessions). A pre-existing tree owned by a
    // standard user is refused, never adopted, so forged sessions
    // planted before hardening cannot be legitimized.
    private static SecurityIdentifier AdminSid() =>
        new(WellKnownSidType.BuiltinAdministratorsSid, null);
    private static SecurityIdentifier SystemSid() =>
        new(WellKnownSidType.LocalSystemSid, null);
    private static SecurityIdentifier UsersSid() =>
        new(WellKnownSidType.BuiltinUsersSid, null);

    // AUD-02: directory chain held by handle. Every component from the
    // drive root is opened with FILE_FLAG_OPEN_REPARSE_POINT, refused if
    // it is a reparse point/device/offline, and its final path must match
    // the requested path exactly. Handles deny share-delete while held,
    // so a checked directory cannot be swapped for a junction between
    // verification, ACL application and the move that follows.
    private sealed class DirectoryChainGuard : IDisposable
    {
        private readonly List<SafeFileHandle> handles = [];
        internal SafeFileHandle Leaf => handles[^1];
        private DirectoryChainGuard() { }

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeInfo
        {
            public uint Attributes, CreationLow, CreationHigh, AccessLow,
                AccessHigh, WriteLow, WriteHigh, Volume, SizeHigh, SizeLow,
                Links, IndexHigh, IndexLow;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            ExactSpelling = true, SetLastError = true)]
        private static extern SafeFileHandle CreateFileW(string path,
            uint access, uint share, IntPtr security, uint disposition,
            uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetFileInformationByHandle(
            SafeFileHandle handle, out NativeInfo info);
        [StructLayout(LayoutKind.Sequential)]
        private struct SecurityAttributes
        {
            public uint Length;
            public IntPtr Descriptor;
            [MarshalAs(UnmanagedType.Bool)] public bool InheritHandle;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            ExactSpelling = true, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CreateDirectoryW(string path,
            ref SecurityAttributes attributes);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            ExactSpelling = true, SetLastError = true)]
        private static extern uint GetLongPathNameW(string path,
            StringBuilder longPath, uint capacity);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode,
            ExactSpelling = true, SetLastError = true)]
        private static extern uint GetFinalPathNameByHandleW(
            SafeFileHandle handle, StringBuilder path, uint capacity,
            uint flags);

        private const uint ReadAttributes = 0x80;
        private const uint ReadControl = 0x20000;
        private const uint WriteDac = 0x40000;
        private const uint WriteOwner = 0x80000;
        private const uint ShareReadWrite = 3; // no share-delete
        private const uint OpenExisting = 3;
        private const uint BackupSemantics = 0x02000000;
        private const uint OpenReparsePoint = 0x00200000;

        private static IEnumerable<string> Components(string full)
        {
            var root = Path.GetPathRoot(full);
            if (string.IsNullOrEmpty(root)) yield break;
            yield return root;
            var current = root;
            foreach (var part in full[root.Length..].Split(
                         [Path.DirectorySeparatorChar,
                          Path.AltDirectorySeparatorChar],
                         StringSplitOptions.RemoveEmptyEntries))
            {
                current = Path.Combine(current, part);
                yield return current;
            }
        }

        private SafeFileHandle OpenOne(string path, uint access)
        {
            var handle = CreateFileW(path, access, ShareReadWrite,
                IntPtr.Zero, OpenExisting,
                BackupSemantics | OpenReparsePoint, IntPtr.Zero);
            try
            {
                if (handle.IsInvalid ||
                    !GetFileInformationByHandle(handle, out var info))
                    throw new IOException("Directory handle refused.");
                var attrs = (FileAttributes)info.Attributes;
                if (!attrs.HasFlag(FileAttributes.Directory) ||
                    (attrs & (FileAttributes.ReparsePoint |
                              FileAttributes.Device |
                              FileAttributes.Offline)) != 0)
                    throw new IOException("Reparse directory refused.");
                var buffer = new StringBuilder(1024);
                var n = GetFinalPathNameByHandleW(handle, buffer,
                    (uint)buffer.Capacity, 0);
                var longBuffer = new StringBuilder(1024);
                var longN = GetLongPathNameW(Path.GetFullPath(path),
                    longBuffer, (uint)longBuffer.Capacity);
                var canonical = longN > 0 && longN < longBuffer.Capacity
                    ? longBuffer.ToString() : Path.GetFullPath(path);
                var expected = (@"\\?\" + canonical)
                    .TrimEnd(Path.DirectorySeparatorChar);
                if (n == 0 || n >= buffer.Capacity ||
                    !string.Equals(buffer.ToString()
                        .TrimEnd(Path.DirectorySeparatorChar), expected,
                        StringComparison.OrdinalIgnoreCase))
                    throw new IOException("Directory final path refused.");
                return handle;
            }
            catch { handle.Dispose(); throw; }
        }

        internal static DirectoryChainGuard? TryOpenExisting(string path,
            bool forAclWrite = false)
        {
            var guard = new DirectoryChainGuard();
            try
            {
                var full = Path.GetFullPath(path);
                if (!FileIntegrity.IsLocalPath(full) ||
                    !Directory.Exists(full)) { guard.Dispose(); return null; }
                var components = Components(full).ToArray();
                for (var i = 0; i < components.Length; i++)
                {
                    var leaf = i == components.Length - 1;
                    guard.handles.Add(guard.OpenOne(components[i],
                        ReadAttributes | ReadControl |
                        (leaf && forAclWrite ? WriteDac | WriteOwner : 0)));
                }
                return guard;
            }
            catch { guard.Dispose(); return null; }
        }

        // Opens the chain, creating only the leaf when missing. The
        // parent chain is held first; a leaf planted in the race is
        // opened through the same reparse/final-path checks and its
        // owner is verified by the caller before any ACL is written.
        internal static DirectoryChainGuard? TryOpenOrCreateLeaf(
            string path, byte[] descriptorBinary, out bool created)
        {
            created = false;
            var full = Path.GetFullPath(path);
            var parent = Path.GetDirectoryName(full);
            if (parent is null) return null;
            using var parentGuard = TryOpenExisting(parent);
            if (parentGuard is null) return null;
            if (!Directory.Exists(full) && !File.Exists(full))
            {
                // Atomic creation already carrying the protected DACL:
                // no inherited-ACL window, and a leaf planted in the
                // race makes creation fail into the checked open below
                // (reparse/owner refusal by the caller), never adopted.
                var pinned = GCHandle.Alloc(descriptorBinary,
                    GCHandleType.Pinned);
                try
                {
                    var attributes = new SecurityAttributes
                    {
                        Length = (uint)Marshal.SizeOf<SecurityAttributes>(),
                        Descriptor = pinned.AddrOfPinnedObject(),
                        InheritHandle = false,
                    };
                    created = CreateDirectoryW(full, ref attributes);
                }
                catch { created = false; }
                finally { pinned.Free(); }
            }
            return TryOpenExisting(full, forAclWrite: true);
        }

        public void Dispose()
        {
            for (var i = handles.Count - 1; i >= 0; i--) handles[i].Dispose();
            handles.Clear();
        }
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern uint SetSecurityInfo(SafeFileHandle handle,
        int objectType, uint securityInformation, IntPtr owner,
        IntPtr group, IntPtr dacl, IntPtr sacl);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern uint GetSecurityInfo(SafeFileHandle handle,
        int objectType, uint securityInformation, out IntPtr owner,
        out IntPtr group, out IntPtr dacl, out IntPtr sacl,
        out IntPtr securityDescriptor);
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern uint GetSecurityDescriptorLength(IntPtr descriptor);
    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);

    private const int SeFileObject = 1;
    private const uint OwnerSecurityInformation = 0x1;
    private const uint DaclSecurityInformation = 0x4;
    private const uint ProtectedDaclSecurityInformation = 0x80000000;

    private static RawSecurityDescriptor? ReadDescriptor(SafeFileHandle handle)
    {
        var result = GetSecurityInfo(handle, SeFileObject,
            OwnerSecurityInformation | DaclSecurityInformation,
            out _, out _, out _, out _, out var descriptor);
        if (result != 0 || descriptor == IntPtr.Zero) return null;
        try
        {
            var length = GetSecurityDescriptorLength(descriptor);
            if (length == 0 || length > 1024 * 1024) return null;
            var bytes = new byte[length];
            Marshal.Copy(descriptor, bytes, 0, (int)length);
            return new RawSecurityDescriptor(bytes, 0);
        }
        finally { LocalFree(descriptor); }
    }

    // Exact closed policy: owner Administrators/SYSTEM, protected DACL
    // present, and precisely three allow ACEs (Administrators and SYSTEM
    // full control, Users read-only) with no inherited, deny, extra-SID
    // or extra-mask entries. A null/empty DACL never passes.
    internal static bool DescriptorIsProtected(
        RawSecurityDescriptor? descriptor, bool directory)
    {
        if (descriptor?.Owner is null || descriptor.DiscretionaryAcl is null)
            return false;
        if (!descriptor.Owner.Equals(AdminSid()) &&
            !descriptor.Owner.Equals(SystemSid())) return false;
        if ((descriptor.ControlFlags &
             ControlFlags.DiscretionaryAclProtected) == 0) return false;
        var acl = descriptor.DiscretionaryAcl;
        if (acl.Count != 3) return false;
        var expectedInheritance = directory
            ? AceFlags.ContainerInherit | AceFlags.ObjectInherit
            : AceFlags.None;
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var ace in acl)
        {
            if (ace is not CommonAce common ||
                common.AceType != AceType.AccessAllowed ||
                (common.AceFlags & AceFlags.Inherited) != 0 ||
                (common.AceFlags & (AceFlags.ContainerInherit |
                    AceFlags.ObjectInherit | AceFlags.InheritOnly |
                    AceFlags.NoPropagateInherit)) != expectedInheritance)
                return false;
            var sid = common.SecurityIdentifier;
            var mask = (uint)common.AccessMask;
            if (sid.Equals(AdminSid()) || sid.Equals(SystemSid()))
            {
                if (mask != 0x001F01FF) return false;
            }
            else if (sid.Equals(UsersSid()))
            {
                var read = directory ? 0x000200A9u : 0x00020089u;
                if (mask != read && mask != (read | 0x00100000u))
                    return false;
            }
            else return false;
            if (!seen.Add(sid.Value)) return false;
        }
        return seen.Count == 3;
    }

    private static bool ApplyDescriptor(SafeFileHandle handle,
        FileSystemSecurity security)
    {
        var binary = security.GetSecurityDescriptorBinaryForm();
        if (binary.Length < 20) return false;
        var ownerOffset = BitConverter.ToInt32(binary, 4);
        var daclOffset = BitConverter.ToInt32(binary, 16);
        if (ownerOffset <= 0 || ownerOffset >= binary.Length ||
            daclOffset <= 0 || daclOffset >= binary.Length) return false;
        var pinned = GCHandle.Alloc(binary, GCHandleType.Pinned);
        try
        {
            var basePtr = pinned.AddrOfPinnedObject();
            return SetSecurityInfo(handle, SeFileObject,
                OwnerSecurityInformation | DaclSecurityInformation |
                ProtectedDaclSecurityInformation,
                basePtr + ownerOffset, IntPtr.Zero,
                basePtr + daclOffset, IntPtr.Zero) == 0;
        }
        finally { pinned.Free(); }
    }

    internal static bool VerifyProtectedAcl(string path)
    {
        try
        {
            using var guard = DirectoryChainGuard.TryOpenExisting(path);
            return guard is not null &&
                   DescriptorIsProtected(ReadDescriptor(guard.Leaf), directory: true);
        }
        catch { return false; }
    }

    private static bool VerifyProtectedFileAcl(string path)
    {
        try
        {
            if (HasReparseComponent(path) || !File.Exists(path) ||
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                return false;
            using var stream = new FileStream(path, FileMode.Open,
                FileAccess.Read, FileShare.ReadWrite);
            return IsSingleLinkFile(stream.SafeFileHandle) &&
                DescriptorIsProtected(
                    ReadDescriptor(stream.SafeFileHandle), directory: false);
        }
        catch { return false; }
    }

    // Verifies the whole system session tree: quarantine, session,
    // category folders and manifest must all carry the protected ACL
    // and no component may be a reparse point (AUD-20).
    internal static bool VerifyProtectedSession(string quarantineRoot,
        string sessionDir)
    {
        try
        {
            if (!VerifyProtectedAcl(quarantineRoot) ||
                !VerifyProtectedAcl(sessionDir)) return false;
            // A completed session carries the manifest; an interrupted
            // one carries only the journal. At least one binding file
            // must exist, and every binding file present (the loop
            // below covers all files) must carry the protected ACL.
            if (!File.Exists(Path.Combine(sessionDir, ManifestName)) &&
                !File.Exists(Path.Combine(sessionDir,
                    CleanupJournal.JournalName))) return false;
            foreach (var dir in Directory.EnumerateDirectories(sessionDir,
                         "*", SearchOption.AllDirectories))
                if (!VerifyProtectedAcl(dir)) return false;
            foreach (var file in Directory.EnumerateFiles(sessionDir, "*",
                         SearchOption.AllDirectories))
                if (!VerifyProtectedFileAcl(file)) return false;
            return true;
        }
        catch { return false; }
    }

    private static DirectorySecurity ProtectedDirectorySecurity()
    {
        var security = new DirectorySecurity();
        security.SetOwner(AdminSid());
        security.SetAccessRuleProtection(isProtected: true,
            preserveInheritance: false);
        const InheritanceFlags inherit =
            InheritanceFlags.ContainerInherit |
            InheritanceFlags.ObjectInherit;
        security.AddAccessRule(new FileSystemAccessRule(AdminSid(),
            FileSystemRights.FullControl, inherit,
            PropagationFlags.None, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(SystemSid(),
            FileSystemRights.FullControl, inherit,
            PropagationFlags.None, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(UsersSid(),
            FileSystemRights.ReadAndExecute, inherit,
            PropagationFlags.None, AccessControlType.Allow));
        return security;
    }

    internal static bool HardenDirectory(string path)
    {
        try
        {
            var security = ProtectedDirectorySecurity();
            using var guard = DirectoryChainGuard.TryOpenOrCreateLeaf(
                path, security.GetSecurityDescriptorBinaryForm(),
                out var created);
            if (guard is null) return false;
            if (!created)
            {
                var owner = ReadDescriptor(guard.Leaf)?.Owner;
                if (owner is null ||
                    (!owner.Equals(AdminSid()) &&
                     !owner.Equals(SystemSid())))
                    return false; // planted by a standard user: refuse
                if (!ApplyDescriptor(guard.Leaf, security)) return false;
            }
            return DescriptorIsProtected(ReadDescriptor(guard.Leaf),
                directory: true);
        }
        catch { return false; }
    }

    private static bool HardenFile(string path)
    {
        try
        {
            if (HasReparseComponent(path) || !File.Exists(path) ||
                (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                return false;
            using var stream = new FileStream(path, FileMode.Open,
                FileAccess.ReadWrite, FileShare.Read);
            if (!IsSingleLinkFile(stream.SafeFileHandle)) return false;
            var security = new FileSecurity();
            security.SetOwner(AdminSid());
            security.SetAccessRuleProtection(isProtected: true,
                preserveInheritance: false);
            security.AddAccessRule(new FileSystemAccessRule(AdminSid(),
                FileSystemRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(SystemSid(),
                FileSystemRights.FullControl, AccessControlType.Allow));
            security.AddAccessRule(new FileSystemAccessRule(UsersSid(),
                FileSystemRights.Read, AccessControlType.Allow));
            // A quarantined file may still be owned by a standard user;
            // the owner must become Administrators or that user keeps
            // implicit WRITE_DAC and could re-open the quarantine.
            using var privileges = EnableOwnershipPrivileges();
            return ApplyDescriptor(stream.SafeFileHandle, security) &&
                   DescriptorIsProtected(
                       ReadDescriptor(stream.SafeFileHandle),
                       directory: false);
        }
        catch { return false; }
    }

    private static bool HardenSessionSubtree(string sessionDir,
        string targetParent)
    {
        try
        {
            var sessionFull = Path.GetFullPath(sessionDir)
                .TrimEnd(Path.DirectorySeparatorChar);
            var parentFull = Path.GetFullPath(targetParent);
            if (!Inside(sessionFull, parentFull + Path.DirectorySeparatorChar +
                        "x") && parentFull != sessionFull) return false;
            var relative = Path.GetRelativePath(sessionFull, parentFull);
            var current = sessionFull;
            if (relative != ".")
                foreach (var part in relative.Split(
                             Path.DirectorySeparatorChar,
                             StringSplitOptions.RemoveEmptyEntries))
                {
                    current = Path.Combine(current, part);
                    if (!HardenDirectory(current)) return false;
                }
            return true;
        }
        catch { return false; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Luid { public uint Low; public int High; }

    [StructLayout(LayoutKind.Sequential)]
    private struct LuidAndAttributes
    {
        public Luid Luid;
        public uint Attributes;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TokenPrivileges
    {
        public uint Count;
        public LuidAndAttributes First;
        public LuidAndAttributes Second;
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(IntPtr process,
        uint access, out SafeFileHandle token);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode,
        ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool LookupPrivilegeValueW(string? system,
        string name, out Luid luid);
    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool AdjustTokenPrivileges(SafeFileHandle token,
        [MarshalAs(UnmanagedType.Bool)] bool disableAll,
        ref TokenPrivileges state, uint bufferLength,
        ref TokenPrivileges previous, out uint returned);
    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();

    private sealed class PrivilegeScope : IDisposable
    {
        private readonly SafeFileHandle? token;
        private TokenPrivileges previous;
        private readonly bool adjusted;

        internal PrivilegeScope(SafeFileHandle? token,
            TokenPrivileges previous, bool adjusted)
        {
            this.token = token;
            this.previous = previous;
            this.adjusted = adjusted;
        }

        public void Dispose()
        {
            try
            {
                if (adjusted && token is not null && !token.IsInvalid)
                    AdjustTokenPrivileges(token, false, ref previous,
                        (uint)Marshal.SizeOf<TokenPrivileges>(),
                        ref previous, out _);
            }
            catch { }
            token?.Dispose();
        }
    }

    // Enables SeTakeOwnership/SeRestore only around the ACL write and
    // restores the previous token state afterwards. Best-effort: if the
    // privileges are unavailable the ACL write itself fails closed.
    private static PrivilegeScope EnableOwnershipPrivileges()
    {
        try
        {
            if (!OpenProcessToken(GetCurrentProcess(), 0x28, out var token))
                return new PrivilegeScope(null, default, false);
            if (!LookupPrivilegeValueW(null, "SeTakeOwnershipPrivilege",
                    out var take) ||
                !LookupPrivilegeValueW(null, "SeRestorePrivilege",
                    out var restore))
                return new PrivilegeScope(token, default, false);
            var state = new TokenPrivileges
            {
                Count = 2,
                First = new LuidAndAttributes
                    { Luid = take, Attributes = 0x2 },
                Second = new LuidAndAttributes
                    { Luid = restore, Attributes = 0x2 },
            };
            var previous = new TokenPrivileges { Count = 2 };
            var ok = AdjustTokenPrivileges(token, false, ref state,
                (uint)Marshal.SizeOf<TokenPrivileges>(), ref previous,
                out _);
            return new PrivilegeScope(token, previous, ok);
        }
        catch { return new PrivilegeScope(null, default, false); }
    }

    // Hardens ProgramData\SentinelCore and QuarentenaSistema. Returns
    // false when either level is a junction, missing-but-uncreatable or
    // owned by a standard user (possible plant); the helper then does
    // nothing and never rewrites the ACL of a junction target.
    internal static bool EnsureSystemQuarantineRoot(string quarantine)
    {
        var parent = Path.GetDirectoryName(quarantine);
        return parent is not null && HardenDirectory(parent) &&
            HardenDirectory(quarantine);
    }

    // Runs only in the elevated helper after in-app confirmation + UAC.
    internal static bool ValidSystemSessionId(string? id)
    {
        // system-yyyyMMddHHmmss-<128-bit hex>; closed format kills ADS,
        // traversal and alias spellings at every production entry point.
        if (id is null || id.Length != 7 + 14 + 1 + 32 ||
            !id.StartsWith("system-", StringComparison.Ordinal) ||
            id[21] != '-') return false;
        for (var i = 7; i < 21; i++)
            if (!char.IsAsciiDigit(id[i])) return false;
        for (var i = 22; i < id.Length; i++)
            if (!Uri.IsHexDigit(id[i]) || char.IsAsciiLetterUpper(id[i]))
                return false;
        return true;
    }

    // Legacy system sessions generated before the transactional front
    // carry an 8-hex suffix that ValidSystemSessionId rightly refuses
    // for restore. They may only be purged (permanently deleted) by the
    // explicit elevated purge, never restored elevated.
    internal static bool ValidLegacySystemSessionId(string? id)
    {
        if (id is null || id.Length != 7 + 14 + 1 + 8 ||
            !id.StartsWith("system-", StringComparison.Ordinal) ||
            id[21] != '-') return false;
        for (var i = 7; i < 21; i++)
            if (!char.IsAsciiDigit(id[i])) return false;
        for (var i = 22; i < id.Length; i++)
            if (!Uri.IsHexDigit(id[i]) || char.IsAsciiLetterUpper(id[i]))
                return false;
        return true;
    }

    // Explicit elevated purge of one system session. Verify-only ACL
    // (never creates/hardens/adopts), exact inventory, closed catalog,
    // schema-2/journal items hash-verified before deletion, legacy
    // schema-1 items size-checked and deleted only. The manifest and
    // journal are removed last and only when every listed file is gone,
    // so a partial purge stays visible and retryable instead of
    // orphaning the remainder. Nothing outside the session is touched.
    internal static DeepPurgeResult PurgeSystemSession(string quarantineRoot,
        string sessionId, bool verifyAcl = true)
    {
        if (!ValidSystemSessionId(sessionId) &&
            !ValidLegacySystemSessionId(sessionId))
            return new(false, "sessao-invalida", 0, 0, 0);
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        try
        {
            if (!Directory.Exists(sessionDir) ||
                HasReparseComponent(sessionDir))
                return new(false, "indisponivel", 0, 0, 0);
            if (verifyAcl &&
                !VerifyProtectedSession(quarantineRoot, sessionDir))
                return new(false, "quarentena-sem-protecao", 0, 0, 0);
            using var sessionGuard = verifyAcl
                ? DirectoryChainGuard.TryOpenExisting(sessionDir) : null;
            if (verifyAcl && sessionGuard is null)
                return new(false, "quarentena-sem-protecao", 0, 0, 0);
            var journal = CleanupJournal.TryRead(sessionDir, sessionId);
            var manifestPath = Path.Combine(sessionDir, ManifestName);
            var hasManifest = File.Exists(manifestPath);
            if (!hasManifest && journal is null)
                return new(false, "sem-manifesto", 0, 0, 0);
            var raw = new List<(string Category, string Name, long Bytes,
                string Sha256)>();
            var schema = 2;
            if (hasManifest)
            {
                if (!IsSingleLinkFile(manifestPath) ||
                    new FileInfo(manifestPath).Length > 8L * 1024 * 1024)
                    return new(false, "manifesto-invalido", 0, 0, 0);
                using var doc = JsonDocument.Parse(
                    File.ReadAllText(manifestPath));
                var rootEl = doc.RootElement;
                schema = rootEl.TryGetProperty("schema", out var sc) &&
                    sc.ValueKind == JsonValueKind.Number ? sc.GetInt32() : 1;
                if (schema == 2 &&
                    ((rootEl.TryGetProperty("sessionId", out var sid)
                        ? sid.GetString() : null) != sessionId ||
                     (rootEl.TryGetProperty("scope", out var scope)
                        ? scope.GetString() : null) !=
                        "deep-system-known-caches"))
                    return new(false, "manifesto-invalido", 0, 0, 0);
                foreach (var item in rootEl.GetProperty("moved").EnumerateArray())
                    raw.Add((
                        item.GetProperty("category").GetString() ?? "",
                        item.GetProperty("name").GetString() ?? "",
                        item.GetProperty("bytes").GetInt64(),
                        item.TryGetProperty("sha256", out var h)
                            ? h.GetString() ?? "" : ""));
            }
            else
            {
                if (journal!.Scope != "deep-system-known-caches")
                    return new(false, "journal-divergiu", 0, 0, 0);
                foreach (var plan in journal.Planned)
                    if (File.Exists(Path.Combine(sessionDir, plan.Category,
                            plan.Name)))
                        raw.Add((plan.Category, plan.Name, plan.Bytes,
                            plan.Sha256));
            }
            if (raw.Count > MaxFiles ||
                raw.Select(r => r.Category + "|" + r.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() !=
                    raw.Count)
                return new(false, "manifesto-invalido", 0, 0, 0);
            foreach (var (category, name, bytes, sha) in raw)
            {
                var cat = SystemCategoryById(category);
                var path = Path.Combine(sessionDir, category, name);
                var valid = cat is not null &&
                    category == Path.GetFileName(category) &&
                    SafeRelative(name) && bytes >= 0 && bytes <= MaxBytes &&
                    ExtensionAllowed(name, cat.Extensions,
                        requireExtension: true) &&
                    name.StartsWith(
                        cat.RelativePath.TrimEnd(Path.DirectorySeparatorChar) +
                            Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase) &&
                    AncestorsSafe(sessionDir, path);
                if (!valid)
                    return new(false, "manifesto-invalido", 0, 0, 0);
                if (!File.Exists(path))
                    return new(false, "inventario-divergiu", 0, 0, 0);
                var ok = schema == 2 || !hasManifest
                    ? sha.Length == 64 &&
                      CleanupJournal.VerifyStored(path, bytes, sha)
                    : new FileInfo(path).Length == bytes &&
                      IsSingleLinkFile(path) &&
                      (File.GetAttributes(path) &
                       FileAttributes.ReparsePoint) == 0;
                if (!ok)
                    return new(false, "conteudo-divergiu", 0, 0, 0);
            }
            var expected = new HashSet<string>(
                StringComparer.OrdinalIgnoreCase);
            if (hasManifest) expected.Add(ManifestName);
            if (journal is not null) expected.Add(CleanupJournal.JournalName);
            foreach (var r in raw)
                expected.Add(Path.Combine(r.Category, r.Name));
            var found = Directory.EnumerateFiles(sessionDir, "*",
                    SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(sessionDir, f)).ToArray();
            if (found.Length != expected.Count ||
                found.Any(f => !expected.Contains(f)))
                return new(false, "inventario-divergiu", 0, 0, 0);
            var deleted = 0; var skipped = 0; long freed = 0;
            foreach (var (category, name, bytes, _) in raw)
            {
                try
                {
                    File.Delete(Path.Combine(sessionDir, category, name));
                    deleted++; freed += bytes;
                }
                catch { skipped++; }
            }
            if (skipped > 0)
                return new(false, "parcial", deleted, skipped, freed);
            if (hasManifest) File.Delete(manifestPath);
            if (journal is not null)
                File.Delete(Path.Combine(sessionDir,
                    CleanupJournal.JournalName));
            foreach (var sub in Directory.GetDirectories(sessionDir, "*",
                         SearchOption.AllDirectories)
                         .OrderByDescending(d => d.Length))
                if (!Directory.EnumerateFileSystemEntries(sub).Any() &&
                    (File.GetAttributes(sub) &
                     FileAttributes.ReparsePoint) == 0)
                    Directory.Delete(sub);
            if (!Directory.EnumerateFileSystemEntries(sessionDir).Any())
                Directory.Delete(sessionDir);
            return new(true, "excluido-permanente", deleted, 0, freed);
        }
        catch { return new(false, "indisponivel", 0, 0, 0); }
    }

    internal static int RunSystemHelper(string[] args)
    {
        if (!IsAdministrator()) return 1;
        var roots = ProductionRoots();
        var quarantine = SystemQuarantineRoot();
        if (quarantine is null) return 1;
        if (args.Length == 2 && args[0] == SystemUndoFlag)
        {
            // Undo is verify-only: it never creates or re-hardens the
            // roots, so a planted tree is refused, never legitimized.
            var parent = Path.GetDirectoryName(quarantine);
            if (!ValidSystemSessionId(args[1]) || parent is null ||
                !VerifyProtectedAcl(parent) ||
                !VerifyProtectedAcl(quarantine))
                return 1;
            var undo = UndoSystem(roots, quarantine, args[1],
                CancellationToken.None);
            return !undo.Accepted ? 1 : undo.Skipped == 0 ? 0 : 2;
        }
        if (args.Length == 2 && args[0] == SystemPurgeFlag)
        {
            // Purge is likewise verify-only and explicit: legacy
            // sessions are deletable here and nowhere else elevated.
            var parent = Path.GetDirectoryName(quarantine);
            if ((!ValidSystemSessionId(args[1]) &&
                 !ValidLegacySystemSessionId(args[1])) || parent is null ||
                !VerifyProtectedAcl(parent) ||
                !VerifyProtectedAcl(quarantine))
                return 1;
            var purge = PurgeSystemSession(quarantine, args[1]);
            return !purge.Accepted ? 1 : purge.Skipped == 0 ? 0 : 2;
        }
        if (args.Length != 2 || args[0] != SystemFlag ||
            !EnsureSystemQuarantineRoot(quarantine)) return 1;
        var ids = args[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.Ordinal).ToArray();
        if (ids.Length == 0 || ids.Any(id => SystemCategoryById(id) is null)) return 1;
        var now = DateTimeOffset.UtcNow;
        // Phase 1: collect and capture (hash + identity) without moving.
        var planned = new List<(SystemCategory Category, string Root,
            string Relative, long Bytes, string Sha256, string Identity)>();
        long plannedBytes = 0;
        foreach (var id in ids)
        {
            var category = SystemCategoryById(id)!;
            if (!roots.TryGetValue(category.BaseKind, out var root)) continue;
            var dir = Full(root, category.RelativePath);
            if (!Directory.Exists(dir) || !AncestorsSafe(root, dir))
                continue;
            var entries = 0;
            foreach (var file in Walk(dir, CancellationToken.None, () => entries++,
                         () => entries < MaxEntries && planned.Count < MaxFiles))
            {
                try
                {
                    if (!EligibleFile(file, category.MinimumAgeDays,
                            category.Extensions, now) ||
                        plannedBytes + file.Length > MaxBytes) continue;
                    var relative = Path.GetRelativePath(root, file.FullName);
                    if (!SafeRelative(relative) ||
                        !AncestorsSafe(root, file.FullName) ||
                        !CleanupJournal.TryCapture(file.FullName,
                            file.Length, out var sha, out var identity))
                        continue;
                    planned.Add((category, root, relative, file.Length,
                        sha, identity));
                    plannedBytes += file.Length;
                }
                catch { /* locked/in-use system files are skipped, never forced */ }
            }
        }
        if (!CleanupJournal.QuotaAllows(quarantine, plannedBytes, out _))
            return 1;
        var sessionId = "system-" + now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();
        var sessionDir = Path.Combine(quarantine, sessionId);
        var moved = new List<(string, string, long, string, string, string)>();
        try
        {
            if (Directory.Exists(sessionDir) || File.Exists(sessionDir) ||
                !HardenDirectory(sessionDir))
                return 1;
            // Journal first, hardened, before any file moves.
            if (planned.Count > 0 &&
                (!CleanupJournal.WritePrepared(sessionDir, sessionId,
                     "deep-system-known-caches",
                     planned.Select(x => new JournalItem(x.Category.Id,
                         x.Relative, x.Bytes, x.Category.BaseKind, x.Sha256,
                         x.Identity)).ToArray()) ||
                 !HardenFile(Path.Combine(sessionDir,
                     CleanupJournal.JournalName))))
                return 1;
            foreach (var (category, root, relative, bytes, sha, identity)
                     in planned)
            {
                try
                {
                    var source = Full(root, relative);
                    var target = Path.Combine(sessionDir, category.Id, relative);
                    if (File.Exists(target) || Directory.Exists(target) ||
                        !CleanupJournal.VerifyStored(source, bytes, sha,
                            identity.Length > 0 ? identity : null) ||
                        !AncestorsSafe(root, source))
                        continue;
                    if (!HardenSessionSubtree(sessionDir,
                            Path.GetDirectoryName(target)!)) continue;
                    File.Move(source, target);
                    if (File.Exists(target) &&
                        CleanupJournal.VerifyStored(target, bytes, sha) &&
                        HardenFile(target))
                        moved.Add((category.Id, relative, bytes,
                            category.BaseKind, sha,
                            CleanupJournal.IdentityOfFile(target)));
                    else if (File.Exists(target) && !File.Exists(source))
                    {
                        try { File.Move(target, source); } catch { }
                    }
                }
                catch { /* locked/in-use system files are skipped, never forced */ }
            }
            WriteManifest(sessionDir, sessionId, "deep-system-known-caches", moved);
            var manifestPath = Path.Combine(sessionDir, ManifestName);
            var lastPath = Path.Combine(quarantine, "ultima-sessao.txt");
            if (File.Exists(lastPath) &&
                (File.GetAttributes(lastPath) &
                 FileAttributes.ReparsePoint) != 0)
                return 1;
            File.WriteAllText(lastPath, sessionId);
            return HardenFile(manifestPath) && HardenFile(lastPath) &&
                   VerifyProtectedSession(quarantine, sessionDir) ? 0 : 1;
        }
        catch { return 1; }
    }

    internal static string? LastSystemSession()
    {
        try
        {
            var root = SystemQuarantineRoot();
            var path = root is null ? null : Path.Combine(root, "ultima-sessao.txt");
            var id = path is not null && File.Exists(path)
                ? File.ReadAllText(path).Trim() : null;
            return ValidSystemSessionId(id) ? id : null;
        }
        catch { return null; }
    }

    internal static bool LaunchSystemElevated(string[] categoryIds)
    {
        if (categoryIds.Length == 0 ||
            categoryIds.Any(id => SystemCategoryById(id) is null)) return false;
        return LaunchElevated(SystemFlag, string.Join(",", categoryIds));
    }

    internal static DeepUndoResult LaunchSystemUndoElevated(string sessionId)
    {
        if (!ValidSystemSessionId(sessionId))
            return new(false, "sessao-invalida", 0, 0);
        return LaunchElevatedExitCode(SystemUndoFlag, sessionId) switch
        {
            0 => new(true, "concluido", 0, 0),
            2 => new(true, "parcial", 0, 1),
            _ => new(false, "uac-recusado-ou-indisponivel", 0, 0),
        };
    }

    internal static DeepPurgeResult LaunchSystemPurgeElevated(string sessionId)
    {
        if (!ValidSystemSessionId(sessionId) &&
            !ValidLegacySystemSessionId(sessionId))
            return new(false, "sessao-invalida", 0, 0, 0);
        return LaunchElevatedExitCode(SystemPurgeFlag, sessionId) switch
        {
            0 => new(true, "excluido-permanente", 0, 0, 0),
            2 => new(false, "parcial", 0, 1, 0),
            _ => new(false, "uac-recusado-ou-indisponivel", 0, 0, 0),
        };
    }

    private static bool LaunchElevated(string flag, string argument) =>
        LaunchElevatedExitCode(flag, argument) == 0;

    private static int LaunchElevatedExitCode(string flag, string argument)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return 1;
            var start = new ProcessStartInfo(exe)
            { UseShellExecute = true, Verb = "runas" };
            start.ArgumentList.Add(flag);
            start.ArgumentList.Add(argument);
            using var process = Process.Start(start);
            if (process is null) return 1;
            process.WaitForExit();
            return process.ExitCode;
        }
        catch { return 1; } // UAC declined/unavailable: nothing claimed
    }
}

// Disk analyzer: report only. Largest files/folders and exact duplicates
// (size + SHA-256) for user review; it never deletes or moves anything.
internal sealed record DiskEntry(string Path, long Bytes);
internal sealed record DuplicateGroup(long Bytes, string Sha256, string[] Paths);
internal sealed record DiskAnalysis(bool Accepted, string State, string Root,
    int Files, long Bytes, DiskEntry[] LargestFiles, DiskEntry[] LargestFolders,
    DuplicateGroup[] Duplicates, bool Truncated);

internal static class DiskAnalyzer
{
    internal const int MaxEntries = 200000;
    internal const int MaxDepth = 10;
    internal const long DuplicateMinimum = 1L << 20;

    internal static DiskAnalysis Analyze(string root, CancellationToken token,
        Action<int>? progress = null)
    {
        if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root) ||
            !FileIntegrity.IsLocalPath(root))
            return new(false, "indisponivel", root ?? "", 0, 0, [], [], [], false);
        var files = new List<DiskEntry>();
        var folders = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        var entries = 0;
        var truncated = false;
        var stack = new Stack<(string Path, int Depth)>();
        stack.Push((Path.GetFullPath(root), 0));
        while (stack.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            if (entries >= MaxEntries) { truncated = true; break; }
            var (dir, depth) = stack.Pop();
            FileSystemInfo[] items;
            try
            {
                if ((File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0) continue;
                items = new DirectoryInfo(dir).GetFileSystemInfos();
            }
            catch { continue; }
            foreach (var item in items)
            {
                token.ThrowIfCancellationRequested();
                entries++;
                if (entries % 5000 == 0) progress?.Invoke(entries);
                if (entries > MaxEntries) { truncated = true; break; }
                if ((item.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                if (item is DirectoryInfo sub)
                {
                    if (depth < MaxDepth) stack.Push((sub.FullName, depth + 1));
                    continue;
                }
                if (item is not FileInfo file) continue;
                try
                {
                    files.Add(new(file.FullName, file.Length));
                    var parent = file.DirectoryName ?? root;
                    folders[parent] = folders.GetValueOrDefault(parent) + file.Length;
                }
                catch { }
            }
        }
        var duplicates = new List<DuplicateGroup>();
        var hashed = 0;
        foreach (var group in files.Where(f => f.Bytes >= DuplicateMinimum)
                     .GroupBy(f => f.Bytes).Where(g => g.Count() > 1)
                     .OrderByDescending(g => g.Key).Take(100))
        {
            var byHash = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            foreach (var file in group.Take(20))
            {
                token.ThrowIfCancellationRequested();
                if (++hashed > 200) { truncated = true; break; }
                try
                {
                    using var stream = File.OpenRead(file.Path);
                    var hash = Convert.ToHexString(SHA256.HashData(stream))
                        .ToLowerInvariant();
                    if (!byHash.TryGetValue(hash, out var list))
                        byHash[hash] = list = [];
                    list.Add(file.Path);
                }
                catch { }
            }
            duplicates.AddRange(byHash.Where(kv => kv.Value.Count > 1)
                .Select(kv => new DuplicateGroup(group.Key, kv.Key, kv.Value.ToArray())));
        }
        return new(true, truncated ? "parcial" : "concluido", root, files.Count,
            files.Sum(f => f.Bytes),
            files.OrderByDescending(f => f.Bytes).Take(50).ToArray(),
            folders.Select(kv => new DiskEntry(kv.Key, kv.Value))
                .OrderByDescending(f => f.Bytes).Take(30).ToArray(),
            duplicates.OrderByDescending(d => d.Bytes * (d.Paths.Length - 1)).Take(50).ToArray(),
            truncated);
    }
}
