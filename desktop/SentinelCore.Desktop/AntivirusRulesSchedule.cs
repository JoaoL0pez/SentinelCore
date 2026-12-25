using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-32: local YARA-like rules (literal strings, any/all/minimum) and
// optional weekly scheduled scan. Rules are user-maintained JSON, never
// downloaded or executed. Scheduled scan only writes a local report; it
// never quarantines, deletes or executes scanned files.
internal sealed record AntivirusRule(string Name, string Severity, string[] Strings,
    string Condition, int Minimum, string[] Extensions);
internal sealed record ScheduledScanConfig(bool Enabled, string Folder, DayOfWeek Day, int Hour, int Minute)
{
    // DESK-54 additive fields; old config files keep folder/weekly defaults.
    public string Mode { get; init; } = "pasta";
    public string Frequency { get; init; } = "semanal";
}
internal sealed record ScheduledScanReport(bool Accepted, string State, string Folder,
    int Scanned, int Flagged, string[] FlaggedNames, DateTimeOffset CompletedUtc);

internal static class AntivirusRulesSchedule
{
    internal const string TaskName = "SentinelCore-VarreduraSemanal";
    internal const string ScheduledFlag = "--varredura-agendada";

    internal static AntivirusRule[] EmbeddedRules =>
    [
        new("SC-Credential-Theft-Strings", "alto",
            ["sekurlsa::logonpasswords", "mimikatz", "lsass.exe"], "minimum", 2, []),
        new("SC-Download-Execute-Strings", "suspeito",
            ["DownloadString", "Invoke-Expression", "FromBase64String"], "minimum", 2,
            [".ps1", ".bat", ".cmd", ".vbs", ".js", ".hta"]),
        new("SC-Ransom-Note-Strings", "suspeito",
            ["your files have been encrypted", "seus arquivos foram criptografados",
             "decrypt your files"], "any", 1, []),
    ];

    internal static string? ProductionRulesPath() => AppDataPath("regras.json");
    internal static string? ProductionSchedulePath() => AppDataPath("varredura-agendada.json");
    internal static string? ProductionReportPath() => AppDataPath("ultima-varredura-agendada.json");

    private static string? AppDataPath(string name)
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrEmpty(local) ? null : Path.Combine(local, "SentinelCore", name);
        }
        catch { return null; }
    }

    // Format: [{"name":"...","severity":"alto|suspeito","strings":["..."],
    // "condition":"any|all|minimum","minimum":2,"extensions":[".ps1"]}]
    internal static AntivirusRule[] LoadLocalRules(string? path) =>
        LoadLocalRulesWithWarning(path).Items;

    internal static (AntivirusRule[] Items, string? Warning) LoadLocalRulesWithWarning(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return (EmbeddedRules, null);
            if (new FileInfo(path).Length > (1 << 20)) return (EmbeddedRules, "regras.json grande demais; usando só regras embutidas.");
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            if (doc.RootElement.ValueKind != JsonValueKind.Array) return (EmbeddedRules, "regras.json inválido (esperado lista); usando só regras embutidas.");
            var list = new List<AntivirusRule>(EmbeddedRules); int invalid = 0;
            foreach (var item in doc.RootElement.EnumerateArray().Take(256))
            {
                var name = item.GetProperty("name").GetString() ?? "";
                var severity = item.TryGetProperty("severity", out var sev)
                    ? sev.GetString() ?? "suspeito" : "suspeito";
                var strings = item.GetProperty("strings").EnumerateArray()
                    .Select(s => s.GetString() ?? "")
                    .Where(s => s.Length is >= 4 and <= 128).Take(32).ToArray();
                var condition = item.TryGetProperty("condition", out var cond)
                    ? cond.GetString() ?? "any" : "any";
                var minimum = item.TryGetProperty("minimum", out var min) &&
                    min.TryGetInt32(out var m) ? m : 1;
                var extensions = item.TryGetProperty("extensions", out var exts)
                    ? exts.EnumerateArray().Select(s => (s.GetString() ?? "").ToLowerInvariant())
                        .Where(s => s.Length is >= 2 and <= 10 && s[0] == '.').Take(16).ToArray()
                    : [];
                if (name.Length is > 0 and <= 80 && severity is "alto" or "suspeito" &&
                    strings.Length > 0 && condition is "any" or "all" or "minimum" &&
                    minimum >= 1 && minimum <= strings.Length)
                    list.Add(new(name, severity, strings, condition, minimum, extensions));
                else invalid++;
            }
            return (list.ToArray(), invalid > 0 ? $"regras.json: {invalid} entrada(s) inválida(s) ignorada(s)." : null);
        }
        catch { return (EmbeddedRules, "regras.json inválido ou ilegível; usando só regras embutidas."); }
    }

    internal static AntivirusFinding[] Evaluate(AntivirusRule[] rules, string fileName, byte[] head)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        var text = Encoding.Latin1.GetString(head);
        var findings = new List<AntivirusFinding>();
        foreach (var rule in rules)
        {
            if (rule.Extensions.Length > 0 && !rule.Extensions.Contains(ext)) continue;
            int matched = rule.Strings.Count(s =>
                text.Contains(s, StringComparison.OrdinalIgnoreCase));
            bool hit = rule.Condition switch
            {
                "all" => matched == rule.Strings.Length,
                "minimum" => matched >= rule.Minimum,
                _ => matched >= 1,
            };
            if (hit)
                findings.Add(new("regra-local", rule.Severity,
                    $"Regra local {rule.Name}: {matched}/{rule.Strings.Length} texto(s)."));
        }
        return findings.ToArray();
    }

    internal static DateTimeOffset NextRun(ScheduledScanConfig config, DateTimeOffset now)
    {
        var local = now.ToLocalTime();
        var candidate = new DateTimeOffset(local.Year, local.Month, local.Day,
            config.Hour, config.Minute, 0, local.Offset);
        while (candidate.DayOfWeek != config.Day || candidate <= local)
            candidate = candidate.AddDays(1);
        return candidate;
    }

    internal static string[] TaskCreateArguments(string executable, ScheduledScanConfig config) =>
        config.Frequency == "diaria"
            ? ["/Create", "/TN", TaskName, "/SC", "DAILY",
               "/ST", $"{config.Hour:D2}:{config.Minute:D2}",
               "/TR", $"\"{executable}\" {ScheduledFlag}", "/F"]
            : ["/Create", "/TN", TaskName, "/SC", "WEEKLY",
               "/D", config.Day.ToString()[..3].ToUpperInvariant(),
               "/ST", $"{config.Hour:D2}:{config.Minute:D2}",
               "/TR", $"\"{executable}\" {ScheduledFlag}", "/F"];
    internal static string[] TaskDeleteArguments() => ["/Delete", "/TN", TaskName, "/F"];

    internal static bool SaveConfig(string path, ScheduledScanConfig config)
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

    internal static ScheduledScanConfig? LoadConfig(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return null;
            return JsonSerializer.Deserialize<ScheduledScanConfig>(File.ReadAllText(path));
        }
        catch { return null; }
    }

    // Report-only scan: flagged files are named in the local report and
    // left exactly where they are for a later consented decision.
    internal static ScheduledScanReport RunScheduledScan(string folder, string reportPath,
        AntivirusSignature[] signatures, AntivirusRule[] rules, CancellationToken token)
    {
        var config = LoadConfig(ProductionSchedulePath());
        AntivirusFolderResult result;
        if (config?.Mode == "sistema")
        {
            var system = AntivirusScan.ScanSystemProduction(token, null);
            result = new(system.Accepted, system.State, system.Scanned,
                system.Skipped, system.Truncated, system.SignatureCount, system.Flagged);
            folder = "sistema (unidades locais fixas, com limites)";
        }
        else result = AntivirusScan.ScanFolder(folder, signatures, rules, token);
        var report = new ScheduledScanReport(result.Accepted, result.State, folder,
            result.Scanned, result.Flagged.Length,
            result.Flagged.Select(f => f.Scan.Name).ToArray(), DateTimeOffset.UtcNow);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath)!);
            File.WriteAllText(reportPath, JsonSerializer.Serialize(report,
                new JsonSerializerOptions { WriteIndented = true }));
        }
        catch { return report with { Accepted = false, State = "relatorio-indisponivel" }; }
        return report;
    }

    internal static bool SetScheduledProduction(bool enable, ScheduledScanConfig config)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return false;
            var args = enable ? TaskCreateArguments(exe, config) : TaskDeleteArguments();
            var start = new ProcessStartInfo("schtasks.exe")
            {
                UseShellExecute = false, CreateNoWindow = true,
                RedirectStandardOutput = true, RedirectStandardError = true,
            };
            foreach (var arg in args) start.ArgumentList.Add(arg);
            using var process = Process.Start(start);
            if (process is null) return false;
            if (!process.WaitForExit(15000)) { process.Kill(); return false; }
            var configPath = ProductionSchedulePath();
            return process.ExitCode == 0 && configPath is not null &&
                SaveConfig(configPath, config with { Enabled = enable });
        }
        catch { return false; }
    }
}
