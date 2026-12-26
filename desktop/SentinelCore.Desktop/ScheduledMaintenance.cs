using System.Diagnostics;
using System.IO;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-57: optional scheduled maintenance, REPORT ONLY and off by
// default. When the user explicitly enables it, a per-user scheduled
// task (limited, no elevation) periodically estimates deep/system
// cleanup candidates and summarizes quarantine, writing one local JSON
// report plus an action-history entry. It never deletes, moves,
// quarantines, repairs, disables or executes anything; acting on the
// report always requires a later consented action in the app. The
// separate scheduled antivirus scan (DESK-32/54) is unchanged.
internal sealed record MaintenanceScheduleConfig(bool Enabled,
    string Frequency, DayOfWeek Day, int Hour, int Minute);
internal sealed record MaintenanceReport(bool Accepted, string State,
    DateTimeOffset CompletedUtc, int DeepCandidates, long DeepBytes,
    bool DeepTruncated, string[] DeepCategories, int SystemFiles,
    long SystemBytes, string[] SystemCategories, int QuarantineItems,
    long QuarantineBytes, string Note);

internal static class ScheduledMaintenance
{
    internal const string TaskName = "SentinelCore-ManutencaoAgendada";
    internal const string ScheduledFlag = "--manutencao-agendada";
    internal static readonly MaintenanceScheduleConfig Default =
        new(false, "semanal", DayOfWeek.Monday, 9, 0);
    internal const string ReportNote =
        "Somente relatorio: nada foi limpo, movido, quarentenado ou " +
        "reparado. Estimativas sao dos caches/areas conhecidos com os " +
        "limites de cada analise; Lixeira e Windows.old sao apenas " +
        "relatados. Agir exige confirmacao posterior no aplicativo.";

    internal static bool Valid(MaintenanceScheduleConfig? config) =>
        config is not null &&
        config.Frequency is "diaria" or "semanal" &&
        config.Hour is >= 0 and <= 23 && config.Minute is >= 0 and <= 59 &&
        Enum.IsDefined(config.Day);

    private static string? AppDataPath(string name)
    {
        try
        {
            var local = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrEmpty(local) ? null
                : Path.Combine(local, "SentinelCore", name);
        }
        catch { return null; }
    }
    internal static string? ProductionConfigPath() =>
        AppDataPath("manutencao-agendada.json");
    internal static string? ProductionReportPath() =>
        AppDataPath("ultima-manutencao-agendada.json");

    internal static bool SaveConfig(string path, MaintenanceScheduleConfig config)
    {
        if (!Valid(config)) return false;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(config,
                new JsonSerializerOptions { WriteIndented = true }));
            return true;
        }
        catch { return false; }
    }

    // Absent or invalid config means OFF, never an implicit schedule.
    internal static MaintenanceScheduleConfig LoadConfig(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return Default;
            var config = JsonSerializer.Deserialize<MaintenanceScheduleConfig>(
                File.ReadAllText(path));
            return Valid(config) ? config! : Default;
        }
        catch { return Default; }
    }

    internal static DateTimeOffset NextRun(MaintenanceScheduleConfig config,
        DateTimeOffset now)
    {
        var local = now.ToLocalTime();
        var candidate = new DateTimeOffset(local.Year, local.Month, local.Day,
            config.Hour, config.Minute, 0, local.Offset);
        if (config.Frequency == "diaria")
        {
            if (candidate <= local) candidate = candidate.AddDays(1);
            return candidate;
        }
        while (candidate.DayOfWeek != config.Day || candidate <= local)
            candidate = candidate.AddDays(1);
        return candidate;
    }

    internal static string[] TaskCreateArguments(string executable,
        MaintenanceScheduleConfig config) =>
        config.Frequency == "diaria"
            ? ["/Create", "/TN", TaskName, "/SC", "DAILY",
               "/ST", $"{config.Hour:D2}:{config.Minute:D2}",
               "/TR", $"\"{executable}\" {ScheduledFlag}",
               "/RL", "LIMITED", "/F"]
            : ["/Create", "/TN", TaskName, "/SC", "WEEKLY",
               "/D", config.Day.ToString()[..3].ToUpperInvariant(),
               "/ST", $"{config.Hour:D2}:{config.Minute:D2}",
               "/TR", $"\"{executable}\" {ScheduledFlag}",
               "/RL", "LIMITED", "/F"];
    internal static string[] TaskDeleteArguments() =>
        ["/Delete", "/TN", TaskName, "/F"];

    internal static MaintenanceReport BuildReport(DeepScanResult deep,
        SystemEstimate[] system, QuarantineEntry[] quarantine,
        DateTimeOffset now)
    {
        var systemFiles = system.Sum(e => e.Files);
        var systemBytes = system.Sum(e => e.Bytes);
        return new(deep.Accepted, deep.Accepted ? "concluido" : deep.State,
            now.ToUniversalTime(), deep.Candidates.Length,
            deep.Candidates.Sum(c => c.Bytes), deep.Truncated,
            deep.Estimates.Where(e => e.Files > 0)
                .Select(e => $"{e.CategoryId}:{e.Files}:{e.Bytes}").ToArray(),
            systemFiles, systemBytes,
            system.Where(e => e.Files > 0)
                .Select(e => $"{e.CategoryId}:{e.Files}:{e.Bytes}").ToArray(),
            quarantine.Length, quarantine.Sum(e => e.Bytes), ReportNote);
    }

    private static MaintenanceReport WriteReport(string reportPath,
        MaintenanceReport report, string? historyPath)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            var temp = reportPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(report,
                new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, reportPath, overwrite: true);
        }
        catch
        {
            return report with { Accepted = false, State = "relatorio-indisponivel" };
        }
        ActionHistory.Append(historyPath, ActionHistory.Create(
            "manutencao-agendada", "relatorio", report.State,
            $"limpeza profunda estimada {report.DeepCandidates} arquivo(s); " +
            $"sistema estimado {report.SystemFiles} arquivo(s); " +
            $"quarentena {report.QuarantineItems} item(ns). Somente relatorio.",
            report.DeepBytes + report.SystemBytes, report.DeepCandidates,
            report.CompletedUtc));
        return report;
    }

    // Fixture entry point: same report logic over disposable roots.
    internal static MaintenanceReport RunReportOnly(
        IReadOnlyDictionary<string, string> roots,
        QuarantineEntry[] quarantine, string reportPath, string? historyPath,
        DateTimeOffset now, CancellationToken token)
    {
        var deep = DeepCleanup.Scan(roots, now, token, _ => false);
        var system = DeepCleanup.ScanSystem(roots, now, token);
        return WriteReport(reportPath,
            BuildReport(deep, system, quarantine, now), historyPath);
    }

    internal static MaintenanceReport RunProductionReportOnly(
        CancellationToken token)
    {
        var reportPath = ProductionReportPath()
            ?? throw new IOException("Dados locais indisponíveis.");
        var deep = DeepCleanup.ScanProduction(token);
        var system = DeepCleanup.ScanSystem(
            DeepCleanup.ProductionRoots(), DateTimeOffset.UtcNow, token);
        var quarantine = QuarantineManager.ListProduction();
        return WriteReport(reportPath, BuildReport(deep, system, quarantine,
            DateTimeOffset.UtcNow), ActionHistory.ProductionPath());
    }

    internal static MaintenanceReport? LoadLastReport(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return null;
            return JsonSerializer.Deserialize<MaintenanceReport>(
                File.ReadAllText(path));
        }
        catch { return null; }
    }

    internal static bool SetScheduledProduction(bool enable,
        MaintenanceScheduleConfig config)
    {
        if (!Valid(config)) return false;
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return false;
            var args = enable ? TaskCreateArguments(exe, config)
                              : TaskDeleteArguments();
            var start = new ProcessStartInfo("schtasks.exe")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
            };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start);
            if (process is null) return false;
            if (!process.WaitForExit(15000)) { process.Kill(); return false; }
            var configPath = ProductionConfigPath();
            // Removing a task that does not exist is already the desired
            // end state; still record the disabled config honestly.
            var taskOk = process.ExitCode == 0 || !enable;
            return taskOk && configPath is not null &&
                SaveConfig(configPath, config with { Enabled = enable });
        }
        catch { return false; }
    }
}
