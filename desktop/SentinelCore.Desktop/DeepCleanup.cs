using System.Diagnostics;
using System.IO;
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
    int Moved, int Skipped, long MovedBytes);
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
    private const string ManifestName = "manifesto.json";
    private static readonly string[] BlockedExtensions =
        [".exe", ".dll", ".sys", ".msi", ".bat", ".cmd", ".ps1", ".vbs", ".js",
         ".jse", ".wsf", ".scr", ".com", ".jar", ".lnk", ".url", ".reg", ".ocx", ".cpl"];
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
                        if (!SafeRelative(relative)) continue;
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
        return category.Patterns.SelectMany(p => ExpandPattern(root, p)).Any(prefix =>
            candidate.RelativePath.StartsWith(
                prefix.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase));
    }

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
        var sessionId = "deep-" + now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var moved = new List<DeepCandidate>();
        var skipped = 0;
        try
        {
            Directory.CreateDirectory(sessionDir);
            for (var i = 0; i < selection.Count; i++)
            {
                token.ThrowIfCancellationRequested();
                progress?.Invoke(i, selection.Count);
                var item = selection[i];
                var category = Category(item.CategoryId);
                if (category is null ||
                    !roots.TryGetValue(category.BaseKind, out var root) ||
                    !CandidateBelongs(category, root, item) ||
                    (category.Processes.Length > 0 && ProcessRunning(category.Processes)))
                { skipped++; continue; }
                var source = Full(root, item.RelativePath);
                var target = Path.Combine(sessionDir, category.Id, item.RelativePath);
                try
                {
                    var info = new FileInfo(source);
                    if (!Inside(root, source) || !info.Exists || File.Exists(target) ||
                        info.Length != item.Bytes ||
                        !EligibleFile(info, category.MinimumAgeDays,
                            category.Extensions, now))
                    { skipped++; continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Move(source, target);
                    if (!File.Exists(target) || new FileInfo(target).Length != item.Bytes)
                    {
                        try { if (File.Exists(target) && !File.Exists(source)) File.Move(target, source); }
                        catch { }
                        skipped++; continue;
                    }
                    moved.Add(item);
                }
                catch (OperationCanceledException) { throw; }
                catch { skipped++; }
            }
            WriteManifest(sessionDir, sessionId, "deep-user-known-caches", moved
                .Select(m => (m.CategoryId, m.RelativePath, m.Bytes, m.BaseKind)));
            progress?.Invoke(selection.Count, selection.Count);
        }
        catch (OperationCanceledException)
        {
            try
            {
                WriteManifest(sessionDir, sessionId, "deep-user-known-caches-cancelled", moved
                    .Select(m => (m.CategoryId, m.RelativePath, m.Bytes, m.BaseKind)));
            }
            catch { }
            return new(moved.Count > 0, "cancelado", sessionId, moved.Count,
                skipped, moved.Sum(m => m.Bytes));
        }
        catch { return new(false, "indisponivel", sessionId, moved.Count, skipped,
            moved.Sum(m => m.Bytes)); }
        return new(true, skipped == 0 ? "concluido" : "parcial", sessionId,
            moved.Count, skipped, moved.Sum(m => m.Bytes));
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

    private static void WriteManifest(string sessionDir, string sessionId, string scope,
        IEnumerable<(string Category, string Name, long Bytes, string BaseKind)> moved)
    {
        var manifest = new
        {
            sessionId, createdUtc = DateTimeOffset.UtcNow.ToString("o"), scope,
            reversible = true,
            moved = moved.Select(m => new
            { category = m.Category, name = m.Name, bytes = m.Bytes, baseKind = m.BaseKind })
                .ToArray()
        };
        File.WriteAllText(Path.Combine(sessionDir, ManifestName),
            JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }),
            new UTF8Encoding(false));
    }

    internal static DeepUndoResult Undo(IReadOnlyDictionary<string, string> roots,
        string quarantineRoot, string sessionId, CancellationToken token)
    {
        if (sessionId != Path.GetFileName(sessionId) ||
            !(sessionId.StartsWith("deep-", StringComparison.Ordinal) ||
              sessionId.StartsWith("system-", StringComparison.Ordinal)))
            return new(false, "sessao-invalida", 0, 0);
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var restored = 0; var skipped = 0;
        try
        {
            using var doc = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(sessionDir, ManifestName)));
            foreach (var item in doc.RootElement.GetProperty("moved").EnumerateArray())
            {
                token.ThrowIfCancellationRequested();
                var category = item.GetProperty("category").GetString() ?? "";
                var name = item.GetProperty("name").GetString() ?? "";
                var bytes = item.GetProperty("bytes").GetInt64();
                var baseKind = item.TryGetProperty("baseKind", out var b)
                    ? b.GetString() ?? "" : "";
                if (category != Path.GetFileName(category) || !SafeRelative(name) ||
                    !roots.TryGetValue(baseKind, out var root))
                { skipped++; continue; }
                var source = Path.Combine(sessionDir, category, name);
                var target = Full(root, name);
                try
                {
                    var info = new FileInfo(source);
                    if (!Inside(root, target) || !info.Exists || File.Exists(target) ||
                        info.Length != bytes ||
                        (info.Attributes & FileAttributes.ReparsePoint) != 0)
                    { skipped++; continue; }
                    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                    File.Move(source, target);
                    restored++;
                }
                catch (OperationCanceledException) { throw; }
                catch { skipped++; }
            }
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", restored, skipped); }
        return new(true, skipped == 0 ? "concluido" : "parcial", restored, skipped);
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

    // Runs only in the elevated helper after in-app confirmation + UAC.
    internal static bool RunSystemHelper(string[] args)
    {
        if (!IsAdministrator()) return false;
        var roots = ProductionRoots();
        var quarantine = SystemQuarantineRoot();
        if (quarantine is null) return false;
        if (args.Length == 2 && args[0] == SystemUndoFlag)
            return Undo(roots, quarantine, args[1], CancellationToken.None).Accepted;
        if (args.Length != 2 || args[0] != SystemFlag) return false;
        var ids = args[1].Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Distinct(StringComparer.Ordinal).ToArray();
        if (ids.Length == 0 || ids.Any(id => SystemCategoryById(id) is null)) return false;
        var now = DateTimeOffset.UtcNow;
        var sessionId = "system-" + now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        var sessionDir = Path.Combine(quarantine, sessionId);
        var moved = new List<(string, string, long, string)>();
        try
        {
            Directory.CreateDirectory(sessionDir);
            foreach (var id in ids)
            {
                var category = SystemCategoryById(id)!;
                if (!roots.TryGetValue(category.BaseKind, out var root)) continue;
                var dir = Full(root, category.RelativePath);
                if (!Directory.Exists(dir)) continue;
                var entries = 0;
                foreach (var file in Walk(dir, CancellationToken.None, () => entries++,
                             () => entries < MaxEntries && moved.Count < MaxFiles))
                {
                    try
                    {
                        if (!EligibleFile(file, category.MinimumAgeDays,
                                category.Extensions, now) ||
                            moved.Sum(m => m.Item3) + file.Length > MaxBytes) continue;
                        var relative = Path.GetRelativePath(root, file.FullName);
                        if (!SafeRelative(relative)) continue;
                        var target = Path.Combine(sessionDir, category.Id, relative);
                        if (File.Exists(target)) continue;
                        Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                        var bytes = file.Length;
                        File.Move(file.FullName, target);
                        if (File.Exists(target) && new FileInfo(target).Length == bytes)
                            moved.Add((category.Id, relative, bytes, category.BaseKind));
                    }
                    catch { /* locked/in-use system files are skipped, never forced */ }
                }
            }
            WriteManifest(sessionDir, sessionId, "deep-system-known-caches", moved);
            File.WriteAllText(Path.Combine(quarantine, "ultima-sessao.txt"), sessionId);
            return true;
        }
        catch { return false; }
    }

    internal static string? LastSystemSession()
    {
        try
        {
            var root = SystemQuarantineRoot();
            var path = root is null ? null : Path.Combine(root, "ultima-sessao.txt");
            var id = path is not null && File.Exists(path)
                ? File.ReadAllText(path).Trim() : null;
            return id is not null && id.StartsWith("system-", StringComparison.Ordinal) &&
                   id == Path.GetFileName(id) ? id : null;
        }
        catch { return null; }
    }

    internal static bool LaunchSystemElevated(string[] categoryIds)
    {
        if (categoryIds.Length == 0 ||
            categoryIds.Any(id => SystemCategoryById(id) is null)) return false;
        return LaunchElevated(SystemFlag, string.Join(",", categoryIds));
    }

    internal static bool LaunchSystemUndoElevated(string sessionId) =>
        sessionId.StartsWith("system-", StringComparison.Ordinal) &&
        sessionId == Path.GetFileName(sessionId) &&
        LaunchElevated(SystemUndoFlag, sessionId);

    private static bool LaunchElevated(string flag, string argument)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return false;
            var start = new ProcessStartInfo(exe)
            { UseShellExecute = true, Verb = "runas" };
            start.ArgumentList.Add(flag);
            start.ArgumentList.Add(argument);
            using var process = Process.Start(start);
            if (process is null) return false;
            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch { return false; } // UAC declined/unavailable: nothing claimed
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
