using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-38: optional system-wide real-time monitoring as a per-user agent
// (no elevation, no kernel driver, no Windows service). Off by default;
// enabled only by explicit gesture + confirmation in the antivirus
// window, which creates a per-user logon task running this executable
// with a fixed flag. Fixed local drives accessible to the user are
// watched recursively; new/changed risk/document files are scanned with
// the local rules after settling. A flagged file only raises an alert
// and a local record; reversible quarantine needs separate consent.
// Nothing is executed, sent, deleted or moved automatically. It does
// not intercept execution: a file can run before being scanned. Absence
// of an alert is not a clean verdict; Defender stays the main protection.
internal sealed record RealtimeConfig(bool Enabled, DateTimeOffset ChangedUtc);
internal sealed record RealtimeStatus(bool Running, string[] Roots,
    DateTimeOffset StartedUtc, int Scanned, int Flagged, int Dropped,
    bool PartialCoverage, string Note);
internal sealed record RealtimeAlert(string Path, string Name, string Verdict,
    string Sha256, string[] Findings, DateTimeOffset DetectedUtc);

internal static class RealtimeMonitor
{
    internal const string TaskName = "SentinelCore-TempoReal";
    internal const string AgentFlag = "--monitor-tempo-real";
    internal const int MaxQueue = 512;
    internal const int MaxAlertsStored = 50;

    private static string? AppDataPath(string name)
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrEmpty(local) ? null
                : Path.Combine(local, "SentinelCore", name);
        }
        catch { return null; }
    }

    internal static string? ProductionConfigPath() => AppDataPath("tempo-real.json");
    internal static string? ProductionStatusPath() => AppDataPath("tempo-real-status.json");
    internal static string? ProductionAlertsPath() => AppDataPath("tempo-real-alertas.json");

    internal static string[] ProductionExcludedRoots()
    {
        var data = AppDataPath("");
        return data is null ? [] : [data.TrimEnd(Path.DirectorySeparatorChar)];
    }

    // Eligible: under a watched root, not a partial download, not inside
    // an excluded area (own data, recycle/system folders), risk or
    // document extension only.
    internal static bool IsEligible(string[] roots, string[] excludedRoots, string path)
    {
        try
        {
            if (DownloadsMonitorCore.IsPartialDownload(path)) return false;
            if (!AntivirusScan.IsRiskOrDocumentExtension(Path.GetExtension(path)))
                return false;
            var full = Path.GetFullPath(path);
            var segments = full.Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                StringSplitOptions.RemoveEmptyEntries);
            if (segments.Any(s => s is "$Recycle.Bin" or
                    "System Volume Information" or "Recovery")) return false;
            bool under = roots.Any(r =>
            {
                var root = Path.GetFullPath(r).TrimEnd(
                    Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return full.StartsWith(root + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase);
            });
            if (!under) return false;
            return !excludedRoots.Any(x =>
            {
                var ex = Path.GetFullPath(x).TrimEnd(
                    Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                return full.Equals(ex, StringComparison.OrdinalIgnoreCase) ||
                    full.StartsWith(ex + Path.DirectorySeparatorChar,
                        StringComparison.OrdinalIgnoreCase);
            });
        }
        catch { return false; }
    }

    internal static RealtimeAlert? Evaluate(string[] roots, string[] excludedRoots,
        string path, AntivirusSignature[] signatures, AntivirusRule[] rules,
        CancellationToken token)
    {
        if (!IsEligible(roots, excludedRoots, path)) return null;
        var scan = AntivirusScan.Scan(path, signatures, rules, token, []);
        if (!scan.Accepted || scan.Verdict == "sem-sinais") return null;
        return new(Path.GetFullPath(path), scan.Name, scan.Verdict, scan.Sha256,
            scan.Findings.Select(f => $"[{f.Severity}] {f.Rule}: {f.Detail}").ToArray(),
            DateTimeOffset.UtcNow);
    }

    internal static string[] TaskCreateArguments(string executable) =>
        ["/Create", "/TN", TaskName, "/SC", "ONLOGON", "/RL", "LIMITED",
         "/TR", $"\"{executable}\" {AgentFlag}", "/F"];
    internal static string[] TaskDeleteArguments() =>
        ["/Delete", "/TN", TaskName, "/F"];

    internal static bool SaveConfig(string path, RealtimeConfig config)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(config,
                new JsonSerializerOptions { WriteIndented = true }));
            return true;
        }
        catch { return false; }
    }

    internal static RealtimeConfig? LoadConfig(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return null;
            return JsonSerializer.Deserialize<RealtimeConfig>(File.ReadAllText(path));
        }
        catch { return null; }
    }

    internal static bool IsEnabledProduction() =>
        LoadConfig(ProductionConfigPath()) is { Enabled: true };

    internal static RealtimeStatus? LoadStatus(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return null;
            return JsonSerializer.Deserialize<RealtimeStatus>(File.ReadAllText(path));
        }
        catch { return null; }
    }

    internal static RealtimeAlert[] LoadAlerts(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return [];
            return JsonSerializer.Deserialize<RealtimeAlert[]>(File.ReadAllText(path)) ?? [];
        }
        catch { return []; }
    }

    // Bounded local alert record; oldest entries fall off, never grows.
    internal static bool AppendAlert(string path, RealtimeAlert alert)
    {
        try
        {
            var alerts = LoadAlerts(path).Append(alert)
                .TakeLast(MaxAlertsStored).ToArray();
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(alerts,
                new JsonSerializerOptions { WriteIndented = true }));
            return true;
        }
        catch { return false; }
    }

    private static bool RunSchtasks(string[] args)
    {
        try
        {
            var start = new ProcessStartInfo("schtasks.exe")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
            };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start);
            if (process is null) return false;
            if (!process.WaitForExit(15000)) { process.Kill(); return false; }
            return process.ExitCode == 0;
        }
        catch { return false; }
    }

    // Enable: save config, create the per-user logon task and start the
    // agent now. Disable: save config first (the agent polls and exits),
    // then remove the task. Any failure is reported, never presumed.
    internal static bool SetEnabledProduction(bool enable)
    {
        try
        {
            var exe = Environment.ProcessPath;
            var configPath = ProductionConfigPath();
            if (string.IsNullOrEmpty(exe) || configPath is null) return false;
            if (!SaveConfig(configPath, new(enable, DateTimeOffset.UtcNow)))
                return false;
            if (!RunSchtasks(enable ? TaskCreateArguments(exe) : TaskDeleteArguments()))
            {
                SaveConfig(configPath, new(!enable, DateTimeOffset.UtcNow));
                return false;
            }
            if (enable)
            {
                // Single instance is enforced by the agent mutex; starting
                // a second copy is a harmless no-op exit.
                Process.Start(new ProcessStartInfo(exe, AgentFlag)
                { UseShellExecute = false, CreateNoWindow = true });
            }
            return true;
        }
        catch { return false; }
    }
}

// Bounded deduplicating queue: saturation drops are counted and declared
// as partial coverage, never silently treated as complete.
internal sealed class RealtimeQueue
{
    private readonly int capacity;
    private readonly Queue<string> queue = new();
    private readonly HashSet<string> queued = new(StringComparer.OrdinalIgnoreCase);
    private readonly object gate = new();
    internal int Dropped { get; private set; }

    internal RealtimeQueue(int capacity) => this.capacity = capacity;

    internal bool TryEnqueue(string path)
    {
        lock (gate)
        {
            if (queued.Contains(path)) return true;
            if (queue.Count >= capacity) { Dropped++; return false; }
            queue.Enqueue(path); queued.Add(path); return true;
        }
    }

    internal bool TryDequeue(out string path)
    {
        lock (gate)
        {
            if (queue.Count == 0) { path = ""; return false; }
            path = queue.Dequeue(); queued.Remove(path); return true;
        }
    }
}

// The per-user agent loop. Runs only while the saved config stays
// enabled; a second instance exits immediately (named mutex). Watcher
// overflow marks partial coverage in the status record.
internal static class RealtimeAgent
{
    internal static bool TryAcquireSingleInstance(out Mutex? mutex)
    {
        mutex = new Mutex(false, @"Local\SentinelCore-TempoReal");
        try { return mutex.WaitOne(0); }
        catch (AbandonedMutexException) { return true; }
    }

    internal static void Run(Action<RealtimeAlert> onAlert)
    {
        if (!RealtimeMonitor.IsEnabledProduction()) return;
        if (!TryAcquireSingleInstance(out var mutex)) { mutex?.Dispose(); return; }
        try
        {
            var roots = AntivirusScan.ProductionSystemRoots();
            var excluded = RealtimeMonitor.ProductionExcludedRoots();
            var queue = new RealtimeQueue(RealtimeMonitor.MaxQueue);
            var started = DateTimeOffset.UtcNow;
            int scanned = 0, flagged = 0;
            bool partial = roots.Length == 0;
            string note = roots.Length == 0
                ? "Nenhuma unidade local fixa pronta; cobertura parcial."
                : "Observando unidades locais fixas acessíveis ao usuário.";
            void WriteStatus(bool running)
            {
                var statusPath = RealtimeMonitor.ProductionStatusPath();
                if (statusPath is null) return;
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(statusPath)!);
                    File.WriteAllText(statusPath, JsonSerializer.Serialize(
                        new RealtimeStatus(running, roots, started, scanned,
                            flagged, queue.Dropped, partial || queue.Dropped > 0, note),
                        new JsonSerializerOptions { WriteIndented = true }));
                }
                catch { }
            }
            var watchers = new List<FileSystemWatcher>();
            foreach (var root in roots)
            {
                try
                {
                    var watcher = new FileSystemWatcher(root)
                    {
                        IncludeSubdirectories = true,
                        NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size |
                                       NotifyFilters.LastWrite,
                        InternalBufferSize = 65536,
                        EnableRaisingEvents = true,
                    };
                    void Schedule(string path)
                    {
                        if (RealtimeMonitor.IsEligible(roots, excluded, path))
                            queue.TryEnqueue(path);
                    }
                    watcher.Created += (_, e) => Schedule(e.FullPath);
                    watcher.Changed += (_, e) => Schedule(e.FullPath);
                    watcher.Renamed += (_, e) => Schedule(e.FullPath);
                    watcher.Error += (_, _) =>
                    {
                        partial = true;
                        note = "Erro/overflow de observação; cobertura parcial declarada.";
                        WriteStatus(true);
                    };
                    watchers.Add(watcher);
                }
                catch { partial = true; }
            }
            WriteStatus(true);
            var signatures = AntivirusScan.LoadLocalSignatures(
                AntivirusScan.ProductionSignaturesPath());
            var rules = AntivirusRulesSchedule.LoadLocalRules(
                AntivirusRulesSchedule.ProductionRulesPath());
            var lastStatus = DateTimeOffset.UtcNow;
            while (RealtimeMonitor.IsEnabledProduction())
            {
                if (!queue.TryDequeue(out var path))
                {
                    Thread.Sleep(500);
                    if (DateTimeOffset.UtcNow - lastStatus > TimeSpan.FromSeconds(30))
                    { WriteStatus(true); lastStatus = DateTimeOffset.UtcNow; }
                    continue;
                }
                // Let the write/download settle before scanning.
                Thread.Sleep(2000);
                try
                {
                    var alert = RealtimeMonitor.Evaluate(roots, excluded, path,
                        signatures, rules, default);
                    scanned++;
                    if (alert is not null)
                    {
                        flagged++;
                        var alertsPath = RealtimeMonitor.ProductionAlertsPath();
                        if (alertsPath is not null)
                            RealtimeMonitor.AppendAlert(alertsPath, alert);
                        onAlert(alert);
                    }
                }
                catch { partial = true; }
                WriteStatus(true); lastStatus = DateTimeOffset.UtcNow;
            }
            foreach (var watcher in watchers) watcher.Dispose();
            note = "Desligado pelo usuário.";
            WriteStatus(false);
        }
        finally
        {
            try { mutex?.ReleaseMutex(); } catch { }
            mutex?.Dispose();
        }
    }
}
