using System.Diagnostics;
using System.IO;
using System.Text;

namespace SentinelCore.Desktop;

// DESK-54: guided repairs with fixed catalog. Every item needs explicit
// confirmation; elevated items ask UAC only for that item.
// DESK-66/AUD-56+58: exit code alone is never "concluido". Outcome is
// "verificado" only when a cheap post-condition is confirmed (service
// back running + queue/cache state, or the tool's own known verdict
// phrase); otherwise "concluido-sem-prova" (or "aguarda-reinicio" in
// Verification). Service stop/start are checked and awaited; a service
// that does not stop aborts before moving anything, and one that does
// not come back is failure, never success.
internal sealed record GuidedRepair(string Id, string Title, string Description,
    bool Elevated, string Warning);
internal sealed record GuidedRepairResult(bool Accepted, string State, int? ExitCode,
    string LogPath, string Verification = "nao-aplicavel",
    string Retention = "nao-aplicavel", int RetentionRemoved = 0);

internal static class GuidedRepairs
{
    internal const string HelperFlag = "--reparo-guiado";
    internal static readonly GuidedRepair[] Catalog =
    [
        new("dns-flush", "Limpar cache DNS",
            "Executa ipconfig /flushdns para descartar resoluções antigas.", true,
            "Sites podem levar alguns segundos a mais no primeiro acesso."),
        new("time-sync", "Sincronizar horário do Windows",
            "Pede ressincronização ao serviço de horário (w32tm /resync).", true,
            "Se o serviço estiver parado ou sem rede, o reparo falha sem alterar o relógio."),
        new("store-cache", "Limpar cache da Microsoft Store",
            "Abre wsreset.exe, ferramenta oficial da Store.", false,
            "A Store pode abrir ao final; downloads em andamento podem ser interrompidos."),
        new("sfc", "Verificar arquivos do sistema (SFC)",
            "Executa sfc /scannow com log local.", true,
            "Pode levar vários minutos. Não feche a janela do reparo."),
        new("dism-check", "Verificar imagem do Windows (DISM CheckHealth)",
            "Executa DISM /Online /Cleanup-Image /CheckHealth.", true,
            "Somente verificação; não repara a imagem."),
        new("dism-restore", "Reparar imagem do Windows (DISM RestoreHealth)",
            "Executa DISM /Online /Cleanup-Image /RestoreHealth.", true,
            "Pode levar bastante tempo e usar Windows Update como fonte."),
        new("windows-update-cache", "Reiniciar cache do Windows Update",
            "Move SoftwareDistribution\\Download para pasta de backup datada e religa serviços que estavam ativos.", true,
            "Downloads de atualização pendentes serão baixados novamente. Backup fica em SoftwareDistribution\\SentinelCoreBackup-* para reversão manual."),
        new("network-reset", "Redefinir Winsock e TCP/IP",
            "Executa netsh winsock reset e netsh int ip reset com log.", true,
            "Exige reinício e pode remover configurações de rede/VPN que dependem de LSP; use só com sintoma de rede."),
        new("print-queue", "Limpar fila de impressão travada",
            "Para o Spooler, move trabalhos da fila para backup datado e religa o serviço.", true,
            "Trabalhos movidos não imprimem; ficam em PRINTERS\\SentinelCoreBackup-* para reversão manual."),
    ];

    internal static GuidedRepair? ById(string id) =>
        Catalog.FirstOrDefault(r => r.Id == id);

    // DESK-66: closed outcome mapping (pure, fixture-tested). postConfirmed
    // is the host-checked post-condition; output phrases are the tools' own
    // verdicts in EN/PT-BR. Unknown output never upgrades to verified.
    internal static (string State, string Verification) OutcomeFor(
        string id, int exit, string output, bool? postConfirmed)
    {
        if (exit != 0) return ("falhou", "nao-aplicavel");
        if (postConfirmed == true) return ("verificado", "pos-condicao-confirmada");
        if (postConfirmed == false) return ("falhou", "pos-condicao-nao-confirmada");
        var text = output ?? "";
        bool Has(params string[] phrases) => phrases.Any(ph =>
            text.Contains(ph, StringComparison.OrdinalIgnoreCase));
        return id switch
        {
            "sfc" when Has("did not find any integrity violations",
                    "não encontrou nenhuma violação de integridade",
                    "found corrupt files and successfully repaired",
                    "encontrou arquivos corrompidos e os reparou com êxito")
                => ("verificado", "pos-condicao-confirmada"),
            "sfc" when Has("found corrupt files but was unable",
                    "encontrou arquivos corrompidos, mas não conseguiu")
                => ("falhou", "pos-condicao-nao-confirmada"),
            "dism-check" when Has("No component store corruption detected",
                    "Nenhuma corrupção do repositório de componentes foi detectada")
                => ("verificado", "pos-condicao-confirmada"),
            "dism-check" when Has("component store is repairable",
                    "repositório de componentes pode ser reparado",
                    "component store is non-repairable")
                => ("concluido-sem-prova", "sem-pos-condicao"),
            "network-reset" => ("concluido-sem-prova", "aguarda-reinicio"),
            _ => ("concluido-sem-prova", "sem-pos-condicao"),
        };
    }

    // Helper exit codes carry the distinction across UAC: 0 verified,
    // 2 completed without proof, 1 failed/refused.
    internal static int HelperExitCode(string state) => state switch
    {
        "verificado" => 0,
        "concluido-sem-prova" => 2,
        _ => 1,
    };
    internal static (string State, string Verification) FromHelperExit(int code) => code switch
    {
        0 => ("verificado", "pos-condicao-confirmada"),
        2 => ("concluido-sem-prova", "sem-pos-condicao"),
        _ => ("falhou", "nao-aplicavel"),
    };

    // sc.exe STATE code is locale-independent: 1 stopped, 4 running.
    internal static int? ServiceStateCode(string output)
    {
        var m = System.Text.RegularExpressions.Regex.Match(output ?? "",
            @"STATE\s*:\s*(\d+)");
        return m.Success && int.TryParse(m.Groups[1].Value, out var code)
            ? code : null;
    }

    internal static string? LogDirectory()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return string.IsNullOrEmpty(local) ? null
                : Path.Combine(local, "SentinelCore", "logs-reparos");
        }
        catch { return null; }
    }

    private static (string File, string[] Args)[] Commands(string id) => id switch
    {
        "dns-flush" => [("ipconfig.exe", ["/flushdns"])],
        "time-sync" => [("w32tm.exe", ["/resync", "/force"])],
        "store-cache" => [("wsreset.exe", [])],
        "sfc" => [("sfc.exe", ["/scannow"])],
        "dism-check" => [("DISM.exe",
            ["/Online", "/Cleanup-Image", "/CheckHealth"])],
        "dism-restore" => [("DISM.exe",
            ["/Online", "/Cleanup-Image", "/RestoreHealth"])],
        "network-reset" => [("netsh.exe", ["winsock", "reset"]),
                            ("netsh.exe", ["int", "ip", "reset"])],
        _ => []
    };

    internal static GuidedRepairResult Run(string id, CancellationToken token)
    {
        var repair = ById(id);
        var logDir = LogDirectory();
        if (repair is null || logDir is null)
            return new(false, "indisponivel", null, "");
        if (repair.Elevated && !DeepCleanup.IsAdministrator())
            return LaunchElevated(repair);
        // DESK-71: pasta de logs redirecionada (junction) recusa antes
        // de qualquer comando: o helper elevado nunca escreve log
        // atraves de redirecionamento plantado.
        if (RepairLogRetention.PrepareDirectory(logDir) is { } refused)
            return new(false,
                refused == "recusada-reparse"
                    ? "indisponivel-log-redirecionado" : "indisponivel",
                null, "", Retention: refused);
        string logPath = "";
        try
        {
            var log = new StringBuilder();
            log.AppendLine($"SentinelCore reparo guiado {id} {DateTimeOffset.UtcNow:o}");
            int exit = 0;
            bool? postConfirmed = null;
            var output = new StringBuilder();
            if (id == "windows-update-cache")
                (exit, postConfirmed) = ResetWindowsUpdateCache(log, token);
            else if (id == "print-queue")
                (exit, postConfirmed) = ClearPrintQueue(log, token);
            else
            {
                foreach (var (file, args) in Commands(id))
                {
                    token.ThrowIfCancellationRequested();
                    var system = Path.Combine(Environment.SystemDirectory, file);
                    var start = new ProcessStartInfo(
                        File.Exists(system) ? system : file)
                    {
                        UseShellExecute = false, CreateNoWindow = true,
                        RedirectStandardOutput = true, RedirectStandardError = true
                    };
                    foreach (var arg in args) start.ArgumentList.Add(arg);
                    using var process = Process.Start(start)
                        ?? throw new InvalidOperationException("processo nao iniciou");
                    var stdout = process.StandardOutput.ReadToEndAsync(token);
                    var stderr = process.StandardError.ReadToEndAsync(token);
                    process.WaitForExit();
                    var outText = stdout.GetAwaiter().GetResult();
                    var errText = stderr.GetAwaiter().GetResult();
                    output.Append(outText).Append(errText);
                    log.AppendLine($"> {file} {string.Join(' ', args)}");
                    log.AppendLine(outText);
                    log.AppendLine(errText);
                    log.AppendLine($"exit={process.ExitCode}");
                    if (process.ExitCode != 0) exit = process.ExitCode;
                }
            }
            var (state, verification) = OutcomeFor(id, exit, output.ToString(),
                postConfirmed);
            log.AppendLine($"resultado={state} verificacao={verification}");
            logPath = RepairLogRetention.WriteNewLog(logDir, id,
                log.ToString(), DateTimeOffset.UtcNow);
            // Retencao depois do log gravado, preservando o atual; a
            // falha dela nunca muda o resultado do reparo.
            var retention = RepairLogRetention.Apply(logDir, logPath);
            AppendRetentionLine(logPath, retention);
            return new(true, state, exit, logPath, verification,
                retention.State, retention.Removed);
        }
        catch (OperationCanceledException)
        {
            return new(false, "cancelado", null, "");
        }
        catch (Exception ex)
        {
            var retention = new RepairLogRetentionResult("falhou", 0, 0, 0, 1, 0);
            try
            {
                logPath = RepairLogRetention.WriteNewLog(logDir, id,
                    ex.ToString(), DateTimeOffset.UtcNow);
                retention = RepairLogRetention.Apply(logDir, logPath);
                AppendRetentionLine(logPath, retention);
            }
            catch { logPath = ""; }
            return new(false, "indisponivel", null, logPath,
                Retention: retention.State,
                RetentionRemoved: retention.Removed);
        }
    }

    private static void AppendRetentionLine(string logPath,
        RepairLogRetentionResult retention)
    {
        try
        {
            File.AppendAllText(logPath,
                $"retencao-logs={retention.State} " +
                $"removidos={retention.Removed} mantidos={retention.Kept}\n",
                new UTF8Encoding(false));
        }
        catch { /* o estado ja vai no resultado; log nao e presumido */ }
    }

    private static GuidedRepairResult LaunchElevated(GuidedRepair repair)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exe)) return new(false, "indisponivel", null, "");
            var start = new ProcessStartInfo(exe) { UseShellExecute = true, Verb = "runas" };
            start.ArgumentList.Add(HelperFlag);
            start.ArgumentList.Add(repair.Id);
            using var process = Process.Start(start);
            if (process is null) return new(false, "indisponivel", null, "");
            process.WaitForExit();
            var logDir = LogDirectory() ?? "";
            // DESK-71: log mais recente so pelo nome fechado e arquivo
            // regular (nada de glob seguindo nome plantado/reparse).
            var latest = "";
            if (Directory.Exists(logDir) &&
                RepairLogRetention.PrepareDirectory(logDir) is null)
            {
                latest = Directory.GetFiles(logDir)
                    .Where(f => RepairLogRetention.IsLogName(
                            Path.GetFileName(f), out _) &&
                        Path.GetFileName(f).StartsWith(
                            repair.Id + "-", StringComparison.Ordinal) &&
                        (File.GetAttributes(f) &
                         (FileAttributes.Directory |
                          FileAttributes.ReparsePoint)) == 0)
                    .OrderByDescending(f =>
                    {
                        RepairLogRetention.IsLogName(
                            Path.GetFileName(f), out var stamp);
                        return stamp;
                    })
                    .FirstOrDefault() ?? "";
            }
            var (state, verification) = FromHelperExit(process.ExitCode);
            // O helper ja aplicou a retencao; reaplicar aqui (idempotente,
            // preservando o log atual) traz o estado honesto para a
            // superficie sem mudar o resultado do reparo.
            var retention = logDir.Length > 0
                ? RepairLogRetention.Apply(logDir,
                    latest.Length > 0 ? latest : null)
                : new RepairLogRetentionResult("falhou", 0, 0, 0, 1, 0);
            return new(true, state, process.ExitCode, latest, verification,
                retention.State, retention.Removed);
        }
        catch { return new(false, "uac-recusado-ou-indisponivel", null, ""); }
    }

    internal static int RunElevatedHelper(string[] args) =>
        args.Length == 2 && args[0] == HelperFlag && ById(args[1]) is { Elevated: true } &&
        DeepCleanup.IsAdministrator()
            ? HelperExitCode(Run(args[1], CancellationToken.None).State)
            : 1;

    private static bool ServiceRunning(string name)
    {
        try
        {
            var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe"))
            { UseShellExecute = false, CreateNoWindow = true,
              RedirectStandardOutput = true, RedirectStandardError = true };
            start.ArgumentList.Add("query");
            start.ArgumentList.Add(name);
            using var p = Process.Start(start);
            if (p is null) return false;
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return ServiceStateCode(output) == 4;
        }
        catch { return false; }
    }

    private static int Service(string verb, string name, StringBuilder log)
    {
        var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe"))
        { UseShellExecute = false, CreateNoWindow = true,
          RedirectStandardOutput = true, RedirectStandardError = true };
        start.ArgumentList.Add(verb);
        start.ArgumentList.Add(name);
        using var p = Process.Start(start);
        if (p is null) return 1;
        log.AppendLine(p.StandardOutput.ReadToEnd());
        log.AppendLine(p.StandardError.ReadToEnd());
        p.WaitForExit();
        return p.ExitCode;
    }

    // DESK-66/AUD-58: await the exact service state (bounded); timeout or
    // unknown state is not success.
    private static bool WaitServiceState(string name, int wanted, StringBuilder log,
        CancellationToken token)
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(30);
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                var start = new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "sc.exe"))
                { UseShellExecute = false, CreateNoWindow = true,
                  RedirectStandardOutput = true, RedirectStandardError = true };
                start.ArgumentList.Add("query");
                start.ArgumentList.Add(name);
                using var p = Process.Start(start);
                if (p is null) return false;
                var output = p.StandardOutput.ReadToEnd();
                p.WaitForExit();
                var code = ServiceStateCode(output);
                if (code == wanted) return true;
                if (code is null) return false;
            }
            catch (OperationCanceledException) { throw; }
            catch { return false; }
            if (DateTimeOffset.UtcNow >= deadline)
            {
                log.AppendLine($"servico {name}: estado {wanted} nao alcancado em 30s");
                return false;
            }
            Thread.Sleep(500);
        }
    }

    private static bool StopService(string name, StringBuilder log, CancellationToken token) =>
        Service("stop", name, log) == 0 && WaitServiceState(name, 1, log, token);
    private static bool StartService(string name, StringBuilder log, CancellationToken token) =>
        Service("start", name, log) == 0 && WaitServiceState(name, 4, log, token);

    private static (int Exit, bool? PostConfirmed) ResetWindowsUpdateCache(StringBuilder log, CancellationToken token)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var download = Path.Combine(windows, "SoftwareDistribution", "Download");
        var backup = Path.Combine(windows, "SoftwareDistribution",
            "SentinelCoreBackup-" + DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"));
        var wasWuauserv = ServiceRunning("wuauserv");
        var wasBits = ServiceRunning("bits");
        var exit = 0;
        var moved = false;
        var stopped = true;
        try
        {
            // Nao move nada com servico ainda ativo: parar e aguardar.
            if (wasWuauserv && !StopService("wuauserv", log, token)) stopped = false;
            if (stopped && wasBits && !StopService("bits", log, token)) stopped = false;
            if (!stopped) { exit = 1; log.AppendLine("servico nao parou; nada movido"); }
            else
            {
                token.ThrowIfCancellationRequested();
                if (Directory.Exists(download))
                {
                    Directory.Move(download, backup);
                    moved = true;
                    log.AppendLine($"Download movido para {backup}");
                }
                Directory.CreateDirectory(download);
            }
        }
        catch (Exception ex) { log.AppendLine(ex.ToString()); exit = 1; }
        var back = true;
        if (wasBits && !StartService("bits", log, CancellationToken.None)) back = false;
        if (wasWuauserv && !StartService("wuauserv", log, CancellationToken.None)) back = false;
        if (!back) exit = 1;
        bool? post = exit == 0
            ? Directory.Exists(download) && (!moved || Directory.Exists(backup)) && back
            : null;
        return (exit, post);
    }

    private static (int Exit, bool? PostConfirmed) ClearPrintQueue(StringBuilder log, CancellationToken token)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var printers = Path.Combine(windows, "System32", "spool", "PRINTERS");
        var backup = Path.Combine(printers,
            "SentinelCoreBackup-" + DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"));
        var wasRunning = ServiceRunning("Spooler");
        var exit = 0;
        try
        {
            if (wasRunning && !StopService("Spooler", log, token))
            {
                log.AppendLine("Spooler nao parou; nada movido");
                exit = 1;
            }
            else
            {
                token.ThrowIfCancellationRequested();
                Directory.CreateDirectory(backup);
                var moved = 0;
                if (Directory.Exists(printers))
                    foreach (var file in Directory.GetFiles(printers))
                    {
                        var ext = Path.GetExtension(file);
                        if (ext is not (".shd" or ".spl" or ".tmp")) continue;
                        File.Move(file, Path.Combine(backup, Path.GetFileName(file)));
                        moved++;
                    }
                log.AppendLine($"{moved} trabalho(s) movido(s) para {backup}");
            }
        }
        catch (Exception ex) { log.AppendLine(ex.ToString()); exit = 1; }
        var back = !wasRunning || StartService("Spooler", log, CancellationToken.None);
        if (!back) exit = 1;
        bool? post = null;
        if (exit == 0)
        {
            var remaining = Directory.Exists(printers)
                ? Directory.GetFiles(printers).Count(f =>
                    Path.GetExtension(f) is ".shd" or ".spl" or ".tmp")
                : 0;
            post = remaining == 0 && back;
        }
        return (exit, post);
    }
}
