using System.Text;
using SentinelCore.Desktop;
namespace SentinelCore.ReadTests;
internal static class AntivirusRulesScheduleTests
{
    private static int index;
    private static void Check(bool ok, string label)
    { index++; if (!ok) throw new InvalidOperationException("DESK-32 failed: "+label);
      Console.WriteLine($"PASS: {index:D2}/10 {label}"); }
    internal static void Run()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sc-desk32-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var rule = new AntivirusRule("Teste", "alto", ["alpha", "beta"], "minimum", 2, [".ps1"]);
            Check(AntivirusRulesSchedule.Evaluate([rule], "x.ps1",
                Encoding.ASCII.GetBytes("ALPHA beta")).Length == 1, "yara like minimum strings matched case insensitive");
            Check(AntivirusRulesSchedule.Evaluate([rule], "x.ps1",
                Encoding.ASCII.GetBytes("alpha only")).Length == 0, "yara like below minimum never flagged");
            Check(AntivirusRulesSchedule.Evaluate([rule], "x.txt",
                Encoding.ASCII.GetBytes("alpha beta")).Length == 0, "yara like extension scope enforced");
            var rulesPath = Path.Combine(dir, "regras.json");
            File.WriteAllText(rulesPath,
                """[{"name":"Local","severity":"suspeito","strings":["gamma"],"condition":"any"},{"name":"","strings":["x"]}]""");
            var loaded = AntivirusRulesSchedule.LoadLocalRules(rulesPath);
            Check(loaded.Length == AntivirusRulesSchedule.EmbeddedRules.Length + 1,
                "local rules loaded invalid entries dropped");
            File.WriteAllText(rulesPath, "not json");
            Check(AntivirusRulesSchedule.LoadLocalRules(rulesPath).Length ==
                AntivirusRulesSchedule.EmbeddedRules.Length, "malformed rules fall back embedded only");
            var config = new ScheduledScanConfig(true, dir, DayOfWeek.Monday, 9, 0);
            var now = new DateTimeOffset(2026,12,23,10,0,0,TimeSpan.FromHours(-3)); // Wednesday
            Check(AntivirusRulesSchedule.NextRun(config, now).DayOfWeek == DayOfWeek.Monday,
                "scheduled next run weekly day computed");
            var args = AntivirusRulesSchedule.TaskCreateArguments(@"C:\App\SentinelCore.exe", config);
            Check(args.Contains("/SC") && args.Contains("WEEKLY") &&
                args.Any(a => a.Contains(AntivirusRulesSchedule.ScheduledFlag)),
                "scheduled task arguments fixed weekly flag only");
            var configPath = Path.Combine(dir, "config.json");
            Check(AntivirusRulesSchedule.SaveConfig(configPath, config) &&
                AntivirusRulesSchedule.LoadConfig(configPath) == config,
                "scheduled config round trips local only");
            var flagged = Path.Combine(dir, "nota.pdf.exe");
            File.WriteAllBytes(flagged, [(byte)'M', (byte)'Z', 1, 2, 3]);
            var reportPath = Path.Combine(dir, "relatorio.json");
            var report = AntivirusRulesSchedule.RunScheduledScan(dir, reportPath,
                AntivirusScan.EmbeddedSignatures, AntivirusRulesSchedule.EmbeddedRules, default);
            Check(report.Accepted && report.Flagged >= 1 && File.Exists(flagged),
                "scheduled scan report only flagged file untouched");
            Check(File.Exists(reportPath) && File.ReadAllText(reportPath).Contains("nota.pdf.exe"),
                "scheduled report local names flagged only");
            Console.WriteLine("DESK-32 antivirus yara rules scheduled scan: 10 tests passed.");
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}
