using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-57 fixtures only: disposable temp roots, no real user history,
// no scheduled task creation and no cleanup/repair execution. The
// report-only maintenance run must leave every fixture file in place.
internal static class ActionHistoryTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-57 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/16 {label}");
    }

    internal static void Run()
    {
        var now = new DateTimeOffset(2026, 12, 25, 12, 0, 0, TimeSpan.Zero);
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-desk57-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(baseDir);
        try
        {
            var history = Path.Combine(baseDir, "historico-acoes.jsonl");
            Check(ActionHistory.Append(history, ActionHistory.Create(
                      "limpeza", "limpeza-profunda", "concluido",
                      "sessao deep-fixture", 2048, 3, now)) &&
                  ActionHistory.Append(history, ActionHistory.Create(
                      "reparo", "dns-flush", "concluido", "log local",
                      null, null, now.AddMinutes(1))),
                "action history appends cleanup and repair events");
            var loaded = ActionHistory.Load(history);
            Check(loaded.Events.Length == 2 && loaded.Invalid == 0 &&
                  loaded.Events[0].Category == "limpeza" &&
                  loaded.Events[1].Action == "dns-flush",
                "action history loads recorded events in order");
            File.AppendAllText(history, "linha-corrompida\n{\"Schema\":99}\n");
            var withInvalid = ActionHistory.Load(history);
            Check(withInvalid.Events.Length == 2 && withInvalid.Invalid == 2,
                "action history invalid lines counted never trusted");
            var sanitized = ActionHistory.Create("categoria-inventada",
                new string('a', 200), "ok\r\ninjetado", new string('d', 900),
                -5, -1, now);
            Check(sanitized.Category == "limpeza" &&
                  sanitized.Action.Length == 80 &&
                  !sanitized.State.Contains('\n') &&
                  sanitized.Detail.Length == 500 &&
                  sanitized.Bytes is null && sanitized.Count is null,
                "action history sanitizes category lengths controls negatives");
            var json = ActionHistory.ExportJson(loaded.Events, now);
            Check(json.Contains("\"exportedUtc\"") &&
                  json.Contains("nao autenticado") &&
                  json.Contains("limpeza-profunda"),
                "action history json export declares unauthenticated local record");
            var csv = ActionHistory.ExportCsv(
                [ActionHistory.Create("varredura", "pasta", "concluido",
                    "=cmd|calc;\"x\"", 10, 1, now)]);
            Check(csv.StartsWith("utc;categoria;acao;estado;") &&
                  csv.Contains("\"'=cmd|calc;\"\"x\"\"\""),
                "action history csv export quotes and guards formula injection");
            var exportPath = Path.Combine(baseDir, "export.csv");
            ActionHistory.SaveExportNew(exportPath, csv);
            var overwriteRefused = false;
            try { ActionHistory.SaveExportNew(exportPath, csv); }
            catch { overwriteRefused = true; }
            Check(File.Exists(exportPath) && overwriteRefused,
                "action history export creates new file never overwrites");
            var extensionRefused = false;
            try { ActionHistory.ExportPath(Path.Combine(baseDir, "x.exe")); }
            catch { extensionRefused = true; }
            Check(extensionRefused,
                "action history export refuses non json csv extension");

            Check(!ScheduledMaintenance.Default.Enabled &&
                  !ScheduledMaintenance.LoadConfig(
                      Path.Combine(baseDir, "ausente.json")).Enabled,
                "scheduled maintenance off by default absent config");
            var configPath = Path.Combine(baseDir, "manutencao.json");
            File.WriteAllText(configPath, "{\"Enabled\":true,\"Frequency\":\"sempre\",\"Hour\":99,\"Minute\":0,\"Day\":1}");
            Check(!ScheduledMaintenance.LoadConfig(configPath).Enabled,
                "scheduled maintenance invalid config falls back off");
            var weekly = new MaintenanceScheduleConfig(true, "semanal",
                DayOfWeek.Friday, 18, 30);
            Check(ScheduledMaintenance.SaveConfig(configPath, weekly) &&
                  ScheduledMaintenance.LoadConfig(configPath) == weekly,
                "scheduled maintenance config round trips local only");
            var args = ScheduledMaintenance.TaskCreateArguments(
                @"C:\Program Files\SentinelCore.exe", weekly);
            Check(args.Contains("WEEKLY") && args.Contains("FRI") &&
                  args.Contains("LIMITED") &&
                  args.Any(a => a.Contains("--manutencao-agendada")) &&
                  !args.Any(a => a.Contains("limpeza", StringComparison.OrdinalIgnoreCase)),
                "scheduled maintenance task arguments fixed limited report flag");
            var daily = weekly with { Frequency = "diaria" };
            Check(ScheduledMaintenance.TaskCreateArguments("SentinelCore.exe", daily)
                      .Contains("DAILY") &&
                  ScheduledMaintenance.NextRun(daily, now) > now,
                "scheduled maintenance daily next run computed");

            // Report-only run over disposable roots: estimates only.
            var local = Path.Combine(baseDir, "Local");
            var cacheFile = Path.Combine(local, "npm-cache", "_cacache", "b");
            Directory.CreateDirectory(Path.GetDirectoryName(cacheFile)!);
            File.WriteAllBytes(cacheFile, new byte[200]);
            var old = DateTime.UtcNow.AddDays(-10);
            File.SetCreationTimeUtc(cacheFile, old);
            File.SetLastWriteTimeUtc(cacheFile, old);
            var roots = new Dictionary<string, string>
            {
                ["local"] = local,
                ["roaming"] = Path.Combine(baseDir, "Roaming"),
                ["home"] = Path.Combine(baseDir, "Home"),
                ["windows"] = Path.Combine(baseDir, "Windows"),
                ["programdata"] = Path.Combine(baseDir, "ProgramData")
            };
            var reportPath = Path.Combine(baseDir, "relatorio.json");
            var reportHistory = Path.Combine(baseDir, "hist2.jsonl");
            var report = ScheduledMaintenance.RunReportOnly(roots,
                [new QuarantineEntry("limpeza", "deep-fixture", "1 arquivo",
                    "profunda", 200, null, "")],
                reportPath, reportHistory, DateTimeOffset.UtcNow,
                CancellationToken.None);
            Check(report.Accepted && report.DeepCandidates >= 1 &&
                  report.QuarantineItems == 1 && File.Exists(reportPath),
                "scheduled maintenance report estimates cleanup and quarantine");
            Check(File.Exists(cacheFile) &&
                  new FileInfo(cacheFile).Length == 200,
                "scheduled maintenance report only never moves or deletes");
            var recorded = ActionHistory.Load(reportHistory);
            Check(recorded.Events.Length == 1 &&
                  recorded.Events[0].Category == "manutencao-agendada" &&
                  report.Note.Contains("Somente relatorio"),
                "scheduled maintenance records history with honest limit note");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
        Console.WriteLine("DESK-57 action history scheduled maintenance: 16 tests passed.");
    }
}
