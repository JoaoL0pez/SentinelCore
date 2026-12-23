using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-30: optional Downloads monitoring over disposable fixtures only.
internal static class DownloadsMonitorTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-30 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/08 {label}");
    }

    internal static void Run()
    {
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-desk30-" + Guid.NewGuid().ToString("N"));
        var downloads = Path.Combine(baseDir, "Downloads");
        Directory.CreateDirectory(Path.Combine(downloads, "sub"));
        try
        {
            var flagged = Path.Combine(downloads, "boleto.pdf.exe");
            File.WriteAllBytes(flagged, [(byte)'M', (byte)'Z', 1]);
            var alert = DownloadsMonitorCore.Evaluate(downloads, flagged,
                AntivirusScan.EmbeddedSignatures, default);
            Check(alert is not null && alert.Scan.Verdict == "alto-risco",
                "flagged downloads file raises alert only");

            var benign = Path.Combine(downloads, "nota.txt");
            File.WriteAllText(benign, "ola");
            Check(DownloadsMonitorCore.Evaluate(downloads, benign,
                    AntivirusScan.EmbeddedSignatures, default) is null,
                "benign downloads file raises no alert");

            var partial = Path.Combine(downloads, "boleto.pdf.exe.crdownload");
            File.WriteAllBytes(partial, [(byte)'M', (byte)'Z', 1]);
            Check(DownloadsMonitorCore.IsPartialDownload(partial) &&
                  DownloadsMonitorCore.Evaluate(downloads, partial,
                    AntivirusScan.EmbeddedSignatures, default) is null,
                "partial download never scanned or alerted");

            var nested = Path.Combine(downloads, "sub", "boleto.pdf.exe");
            File.WriteAllBytes(nested, [(byte)'M', (byte)'Z', 1]);
            Check(!DownloadsMonitorCore.IsEligible(downloads, nested),
                "subfolder file outside watched top level");

            var outside = Path.Combine(baseDir, "boleto.pdf.exe");
            File.WriteAllBytes(outside, [(byte)'M', (byte)'Z', 1]);
            Check(!DownloadsMonitorCore.IsEligible(downloads, outside),
                "file outside downloads root never eligible");

            var unlisted = Path.Combine(downloads, "dados.xyz");
            File.WriteAllText(unlisted, "x");
            Check(!DownloadsMonitorCore.IsEligible(downloads, unlisted),
                "unlisted extension never eligible");

            Check(DownloadsMonitorCore.Evaluate(downloads,
                    Path.Combine(downloads, "ausente.exe"),
                    AntivirusScan.EmbeddedSignatures, default) is null,
                "missing file unavailable raises no alert");

            using var watcher = new DownloadsWatcher(downloads, _ => { }, _ => { });
            using var missing = new DownloadsWatcher(
                Path.Combine(baseDir, "nada"), _ => { }, _ => { });
            Check(watcher.Start() && !missing.Start(),
                "watcher starts only on existing downloads folder");

            Console.WriteLine("DESK-30 downloads monitor alert consent: 8 tests passed.");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
    }
}
