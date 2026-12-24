using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-37: bounded full-system scan over disposable fixture roots only.
internal static class AntivirusSystemTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-37 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/10 {label}");
    }

    internal static void Run()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "sc-desk37-" + Guid.NewGuid().ToString("N"));
        var rootA = Path.Combine(baseDir, "discoA");
        var rootB = Path.Combine(baseDir, "discoB");
        Directory.CreateDirectory(Path.Combine(rootA, "sub"));
        Directory.CreateDirectory(rootB);
        try
        {
            File.WriteAllText(Path.Combine(rootA, "ok.txt"), "ola");
            File.WriteAllBytes(Path.Combine(rootA, "sub", "foto.jpg"), [(byte)'M', (byte)'Z', 1]);
            File.WriteAllBytes(Path.Combine(rootB, "boleto.exe"), [(byte)'M', (byte)'Z', 1]);
            File.WriteAllText(Path.Combine(rootB, "ignorado.xyz"), "x");

            var result = AntivirusScan.ScanSystem([rootA, rootB],
                AntivirusScan.EmbeddedSignatures, default);
            Check(result.Accepted && result.Roots.Length == 2 &&
                  result.Scanned == 3 && result.Flagged.Length == 2 && !result.Truncated,
                "system scan chosen roots recursive flagged counted");
            Check(result.Skipped >= 1 && result.Entries >= 5 && result.BytesScanned > 0,
                "system scan skipped entries bytes declared");

            Check(!AntivirusScan.ScanSystem([Path.Combine(baseDir, "ausente")],
                    AntivirusScan.EmbeddedSignatures, default).Accepted,
                "missing system roots unavailable never clean");
            Check(!AntivirusScan.ScanSystem([],
                    AntivirusScan.EmbeddedSignatures, default).Accepted,
                "empty system roots unavailable never clean");

            var excluded = Path.Combine(rootA, "SentinelCore");
            Directory.CreateDirectory(excluded);
            File.WriteAllBytes(Path.Combine(excluded, "quarentena.jpg"),
                [(byte)'M', (byte)'Z', 1]);
            var withExcluded = AntivirusScan.ScanRoots([rootA],
                AntivirusScan.EmbeddedSignatures,
                AntivirusRulesSchedule.EmbeddedRules, default, [],
                5000, 16, 200000, 2L << 30, [excluded], null);
            Check(withExcluded.Flagged.All(f => !f.Path.StartsWith(excluded)),
                "own quarantine backup excluded never rescanned");

            var many = Path.Combine(baseDir, "muitos");
            Directory.CreateDirectory(many);
            for (int i = 0; i < 12; i++)
                File.WriteAllText(Path.Combine(many, $"f{i}.txt"), "x");
            var fileLimited = AntivirusScan.ScanRoots([many],
                AntivirusScan.EmbeddedSignatures,
                AntivirusRulesSchedule.EmbeddedRules, default, [],
                5, 16, 200000, 2L << 30, [], null);
            Check(fileLimited.Truncated && fileLimited.Scanned == 5 &&
                  fileLimited.State == "truncado",
                "system file limit truncation explicit partial");

            var entryLimited = AntivirusScan.ScanRoots([many],
                AntivirusScan.EmbeddedSignatures,
                AntivirusRulesSchedule.EmbeddedRules, default, [],
                5000, 16, 3, 2L << 30, [], null);
            Check(entryLimited.Truncated && entryLimited.Entries == 4,
                "system entry limit truncation explicit partial");

            var byteLimited = AntivirusScan.ScanRoots([rootA],
                AntivirusScan.EmbeddedSignatures,
                AntivirusRulesSchedule.EmbeddedRules, default, [],
                5000, 16, 200000, 1, [], null);
            Check(byteLimited.Truncated && byteLimited.BytesScanned <= 1,
                "system byte limit truncation explicit partial");

            int progressCalls = 0;
            var progressed = AntivirusScan.ScanRoots([rootA, rootB],
                AntivirusScan.EmbeddedSignatures,
                AntivirusRulesSchedule.EmbeddedRules, default, [],
                5000, 16, 200000, 2L << 30, [],
                (_, _) => progressCalls++);
            Check(progressed.Accepted && progressCalls >= 1,
                "system scan progress reported final counts");

            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var cancelled = false;
            try
            {
                AntivirusScan.ScanSystem([rootA],
                    AntivirusScan.EmbeddedSignatures, cts.Token);
            }
            catch (OperationCanceledException) { cancelled = true; }
            Check(cancelled, "system scan cancellation cooperative");

            Console.WriteLine("DESK-37 antivirus system scan bounded: 10 tests passed.");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
    }
}
