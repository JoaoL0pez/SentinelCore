using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-57 homologation on disposable fixtures only (--desk57-homolog,
// never in the automated suite, run non-elevated). Exercises the real
// history append/load/export paths and the report-only scheduled
// maintenance over fixture roots, proving files stay in place. It does
// not create a real scheduled task, does not touch the user's real
// history/report files and never cleans, quarantines or repairs.
internal static class Desk57Homologation
{
    private static int passed;
    private static int failed;
    private static void Check(bool ok, string label)
    {
        if (ok) { passed++; Console.WriteLine("PASS: " + label); }
        else { failed++; Console.WriteLine("FAIL: " + label); }
    }

    internal static int Run()
    {
        var now = DateTimeOffset.UtcNow;
        Console.WriteLine("DESK-57 homologation fixtures descartaveis " +
            now.ToString("o"));
        Check(!DeepCleanup.IsAdministrator(),
            "sessao nao elevada (RL LIMITED esperado)");
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-desk57-homolog-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(baseDir);
        try
        {
            var history = Path.Combine(baseDir, "historico-acoes.jsonl");
            foreach (var (category, action) in new[]
            {
                ("limpeza", "limpeza-profunda"), ("quarentena", "restaurar"),
                ("reparo", "dns-flush"), ("varredura", "pasta")
            })
                ActionHistory.Append(history, ActionHistory.Create(category,
                    action, "concluido", "fixture descartavel", 100, 1, now));
            var loaded = ActionHistory.Load(history);
            Check(loaded.Events.Length == 4 && loaded.Invalid == 0,
                "historico registra limpeza quarentena reparo varredura");
            var jsonPath = Path.Combine(baseDir, "exportacao.json");
            var csvPath = Path.Combine(baseDir, "exportacao.csv");
            ActionHistory.SaveExportNew(jsonPath,
                ActionHistory.ExportJson(loaded.Events, now));
            ActionHistory.SaveExportNew(csvPath,
                ActionHistory.ExportCsv(loaded.Events));
            Check(File.ReadAllText(jsonPath).Contains("limpeza-profunda") &&
                  File.ReadAllText(csvPath).Contains("dns-flush"),
                "exportacao json e csv escolhida contem os eventos");
            var refused = false;
            try { ActionHistory.SaveExportNew(jsonPath, "x"); }
            catch { refused = true; }
            Check(refused, "exportacao nunca sobrescreve arquivo existente");

            var local = Path.Combine(baseDir, "Local");
            var cacheFile = Path.Combine(local, "npm-cache", "_cacache", "b");
            Directory.CreateDirectory(Path.GetDirectoryName(cacheFile)!);
            File.WriteAllBytes(cacheFile, new byte[300]);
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
            var reportPath = Path.Combine(baseDir, "ultima-manutencao.json");
            var report = ScheduledMaintenance.RunReportOnly(roots, [],
                reportPath, history, now, CancellationToken.None);
            Check(report.Accepted && report.DeepCandidates >= 1 &&
                  File.Exists(reportPath),
                "manutencao agendada gera relatorio com estimativa");
            Check(File.Exists(cacheFile) &&
                  new FileInfo(cacheFile).Length == 300,
                "manutencao agendada somente relatorio arquivo intacto");
            Check(ActionHistory.Load(history).Events.Length == 5,
                "relatorio registrado no historico de acoes");
            Check(!ScheduledMaintenance.Default.Enabled &&
                  !ScheduledMaintenance.LoadConfig(
                      Path.Combine(baseDir, "ausente.json")).Enabled,
                "manutencao agendada desligada por padrao");
            var config = new MaintenanceScheduleConfig(true, "semanal",
                DayOfWeek.Monday, 9, 0);
            var args = ScheduledMaintenance.TaskCreateArguments(
                "SentinelCore.exe", config);
            Check(args.Contains("LIMITED") &&
                  args.Any(a => a.Contains("--manutencao-agendada")),
                "tarefa seria limitada sem elevacao flag fixa");
            Console.WriteLine($"DESK-57 homologation: {passed} passed, {failed} failed.");
            return failed == 0 ? 0 : 1;
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
            Console.WriteLine("fixtures removidas: " + !Directory.Exists(baseDir));
        }
    }
}
