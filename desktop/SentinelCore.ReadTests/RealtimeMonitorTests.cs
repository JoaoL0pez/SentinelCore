using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-38: optional system-wide real-time agent core over disposable
// fixture roots only; no real task, watcher or quarantine in tests.
internal static class RealtimeMonitorTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-38 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/10 {label}");
    }

    internal static void Run()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "sc-desk38-" + Guid.NewGuid().ToString("N"));
        var root = Path.Combine(baseDir, "disco");
        var own = Path.Combine(root, "SentinelCore");
        Directory.CreateDirectory(Path.Combine(root, "sub"));
        Directory.CreateDirectory(own);
        Directory.CreateDirectory(Path.Combine(root, "$Recycle.Bin"));
        try
        {
            var flaggedPath = Path.Combine(root, "sub", "foto.jpg");
            File.WriteAllBytes(flaggedPath, [(byte)'M', (byte)'Z', 1]);
            var benignPath = Path.Combine(root, "ok.txt");
            File.WriteAllText(benignPath, "ola");

            var alert = RealtimeMonitor.Evaluate([root], [own], flaggedPath,
                AntivirusScan.EmbeddedSignatures,
                AntivirusRulesSchedule.EmbeddedRules, default);
            Check(alert is not null && File.Exists(flaggedPath),
                "flagged realtime file alert only never moved");
            Check(RealtimeMonitor.Evaluate([root], [own], benignPath,
                    AntivirusScan.EmbeddedSignatures,
                    AntivirusRulesSchedule.EmbeddedRules, default) is null,
                "benign realtime file raises no alert");
            Check(!RealtimeMonitor.IsEligible([root], [own],
                    Path.Combine(root, "setup.exe.crdownload")),
                "partial download never realtime eligible");
            Check(!RealtimeMonitor.IsEligible([root], [own],
                    Path.Combine(own, "quarentena.jpg")),
                "own data excluded from realtime watch");
            Check(!RealtimeMonitor.IsEligible([root], [own],
                    Path.Combine(root, "$Recycle.Bin", "x.exe")),
                "recycle system folders excluded realtime");
            Check(!RealtimeMonitor.IsEligible([root], [own],
                    Path.Combine(baseDir, "fora.exe")),
                "file outside watched roots never eligible");

            var queue = new RealtimeQueue(2);
            queue.TryEnqueue("a.exe"); queue.TryEnqueue("a.exe");
            queue.TryEnqueue("b.exe");
            bool third = queue.TryEnqueue("c.exe");
            Check(!third && queue.Dropped == 1 &&
                  queue.TryDequeue(out var first) && first == "a.exe",
                "bounded queue dedupe saturation drop declared");

            var create = RealtimeMonitor.TaskCreateArguments(@"C:\App\SentinelCore.exe");
            Check(create.Contains("ONLOGON") && create.Contains("LIMITED") &&
                  create.Any(a => a.Contains(RealtimeMonitor.AgentFlag)) &&
                  RealtimeMonitor.TaskDeleteArguments().Contains(RealtimeMonitor.TaskName),
                "logon task arguments fixed limited flag only");

            var configPath = Path.Combine(baseDir, "tempo-real.json");
            Check(RealtimeMonitor.LoadConfig(configPath) is null &&
                  RealtimeMonitor.SaveConfig(configPath, new(true, DateTimeOffset.UtcNow)) &&
                  RealtimeMonitor.LoadConfig(configPath) is { Enabled: true },
                "realtime config off by default round trips");

            var alertsPath = Path.Combine(baseDir, "alertas.json");
            for (int i = 0; i < RealtimeMonitor.MaxAlertsStored + 5; i++)
                RealtimeMonitor.AppendAlert(alertsPath, new(
                    flaggedPath, "foto.jpg", "alto-risco", "abc", [],
                    DateTimeOffset.UtcNow));
            Check(RealtimeMonitor.LoadAlerts(alertsPath).Length ==
                    RealtimeMonitor.MaxAlertsStored,
                "alert record bounded oldest falls off");

            Console.WriteLine("DESK-38 realtime system monitor optional: 10 tests passed.");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
    }
}
