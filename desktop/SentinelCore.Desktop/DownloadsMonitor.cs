using System.IO;

namespace SentinelCore.Desktop;

// DESK-30: optional real-time monitoring of the current user's Downloads
// folder only. Off by default; starts only from an explicit user toggle
// and stops when toggled off or the window closes. New/changed top-level
// files with risk/document extensions are scanned with the local rules;
// a flagged file only raises an alert. Quarantine always needs separate
// user consent in the UI and stays reversible. Nothing is executed,
// sent over the network, or deleted. Complements Defender; absence of
// an alert is not a clean verdict.
internal sealed record DownloadsAlert(string Path, AntivirusScanResult Scan);

internal static class DownloadsMonitorCore
{
    private static readonly string[] PartialSuffixes =
        [".crdownload", ".part", ".partial", ".download", ".opdownload"];

    internal static string? ProductionDownloadsPath()
    {
        try
        {
            var profile = Environment.GetFolderPath(
                Environment.SpecialFolder.UserProfile,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(profile) || !FileIntegrity.IsLocalPath(profile))
                return null;
            var downloads = Path.Combine(profile, "Downloads");
            return Directory.Exists(downloads) ? downloads : null;
        }
        catch { return null; }
    }

    internal static bool IsPartialDownload(string path)
    {
        var lower = Path.GetFileName(path).ToLowerInvariant();
        return PartialSuffixes.Any(s => lower.EndsWith(s, StringComparison.Ordinal));
    }

    // Eligible: direct child of the watched root, not a partial download,
    // risk/document extension only. Subfolders are never watched.
    internal static bool IsEligible(string root, string path)
    {
        try
        {
            if (IsPartialDownload(path)) return false;
            var fullRoot = Path.GetFullPath(root).TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var fullPath = Path.GetFullPath(path);
            var parent = Path.GetDirectoryName(fullPath);
            if (parent is null || !string.Equals(parent, fullRoot,
                    StringComparison.OrdinalIgnoreCase)) return false;
            return AntivirusScan.IsRiskOrDocumentExtension(
                Path.GetExtension(fullPath));
        }
        catch { return false; }
    }

    // Returns an alert only for an eligible flagged file; benign,
    // ineligible, partial or unavailable files raise nothing.
    internal static DownloadsAlert? Evaluate(string root, string path,
        AntivirusSignature[] signatures, CancellationToken token)
    {
        if (!IsEligible(root, path)) return null;
        var scan = AntivirusScan.Scan(path, signatures, token);
        return scan.Accepted && scan.Verdict != "sem-sinais"
            ? new DownloadsAlert(Path.GetFullPath(path), scan) : null;
    }

    internal static DownloadsAlert? EvaluateProduction(string root, string path,
        CancellationToken token) => Evaluate(root, path,
            AntivirusScan.LoadLocalSignatures(
                AntivirusScan.ProductionSignaturesPath()), token);
}

// Thin FileSystemWatcher wrapper: top level only, debounced so a file
// still being written is scanned once it settles. Callback runs on a
// thread-pool thread; the UI marshals to its dispatcher.
internal sealed class DownloadsWatcher : IDisposable
{
    private readonly string root;
    private readonly Action<DownloadsAlert> onAlert;
    private readonly Action<string> onError;
    private readonly CancellationTokenSource lifetime = new();
    private readonly object gate = new();
    private readonly Dictionary<string, CancellationTokenSource> pending =
        new(StringComparer.OrdinalIgnoreCase);
    private FileSystemWatcher? watcher;
    private bool disposed;

    internal DownloadsWatcher(string root, Action<DownloadsAlert> onAlert,
        Action<string> onError)
    {
        this.root = root; this.onAlert = onAlert; this.onError = onError;
    }

    internal bool Start()
    {
        try
        {
            if (!Directory.Exists(root)) return false;
            watcher = new FileSystemWatcher(root)
            {
                IncludeSubdirectories = false,
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.Size |
                               NotifyFilters.LastWrite,
                EnableRaisingEvents = true,
            };
            watcher.Created += (_, e) => Schedule(e.FullPath);
            watcher.Changed += (_, e) => Schedule(e.FullPath);
            watcher.Renamed += (_, e) => Schedule(e.FullPath);
            watcher.Error += (_, _) => onError(
                "Monitoramento interrompido por erro do sistema; ligue novamente.");
            return true;
        }
        catch { return false; }
    }

    private void Schedule(string path)
    {
        if (!DownloadsMonitorCore.IsEligible(root, path)) return;
        CancellationTokenSource cts;
        lock (gate)
        {
            if (disposed) return;
            if (pending.TryGetValue(path, out var old)) old.Cancel();
            cts = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
            pending[path] = cts;
        }
        _ = Task.Run(async () =>
        {
            try
            {
                // Wait for the download/write to settle before scanning.
                await Task.Delay(2000, cts.Token);
                var alert = DownloadsMonitorCore.EvaluateProduction(
                    root, path, cts.Token);
                if (alert is not null && !cts.IsCancellationRequested)
                    onAlert(alert);
            }
            catch (OperationCanceledException) { }
            catch { /* scan failure never alerts nor acts */ }
            finally
            {
                lock (gate)
                {
                    if (pending.TryGetValue(path, out var current) &&
                        ReferenceEquals(current, cts))
                        pending.Remove(path);
                }
                cts.Dispose();
            }
        });
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            foreach (var cts in pending.Values) cts.Cancel();
            pending.Clear();
        }
        lifetime.Cancel();
        watcher?.Dispose();
        lifetime.Dispose();
    }
}
