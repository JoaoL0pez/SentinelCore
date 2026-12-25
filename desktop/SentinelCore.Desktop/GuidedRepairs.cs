using System.Diagnostics;
using System.IO;
using System.Text;

namespace SentinelCore.Desktop;

// DESK-54: guided repairs with fixed catalog. Every item needs explicit
// confirmation; elevated items ask UAC only for that item. Output/exit
// code are logged locally and never presented as proof of a fix.
internal sealed record GuidedRepair(string Id, string Title, string Description,
    bool Elevated, string Warning);
internal sealed record GuidedRepairResult(bool Accepted, string State, int? ExitCode,
    string LogPath);

internal static class GuidedRepairs
{
    internal const string HelperFlag = "--reparo-guiado";
    internal static readonly GuidedRepair[] Catalog =
    [
        new("dns-flush", "Limpar cache DNS",
            "Executa ipconfig /flushdns para descartar resoluções antigas.", false,
            "Sites podem levar alguns segundos a mais no primeiro acesso."),
        new("time-sync", "Sincronizar horário do Windows",
            "Pede ressincronização ao serviço de horário (w32tm /resync).", false,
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
        var logPath = Path.Combine(logDir,
            $"{id}-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.log");
        try
        {
            Directory.CreateDirectory(logDir);
            var log = new StringBuilder();
            log.AppendLine($"SentinelCore reparo guiado {id} {DateTimeOffset.UtcNow:o}");
            int exit = 0;
            if (id == "windows-update-cache") exit = ResetWindowsUpdateCache(log, token);
            else if (id == "print-queue") exit = ClearPrintQueue(log, token);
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
                    log.AppendLine($"> {file} {string.Join(' ', args)}");
                    log.AppendLine(stdout.GetAwaiter().GetResult());
                    log.AppendLine(stderr.GetAwaiter().GetResult());
                    log.AppendLine($"exit={process.ExitCode}");
                    if (process.ExitCode != 0) exit = process.ExitCode;
                }
            }
            File.WriteAllText(logPath, log.ToString(), new UTF8Encoding(false));
            return new(true, exit == 0 ? "concluido" : "falhou", exit, logPath);
        }
        catch (OperationCanceledException)
        {
            return new(false, "cancelado", null, logPath);
        }
        catch (Exception ex)
        {
            try
            {
                Directory.CreateDirectory(logDir);
                File.WriteAllText(logPath, ex.ToString(), new UTF8Encoding(false));
            }
            catch { }
            return new(false, "indisponivel", null, logPath);
        }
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
            var latest = Directory.Exists(logDir)
                ? Directory.GetFiles(logDir, repair.Id + "-*.log")
                    .OrderByDescending(File.GetLastWriteTimeUtc).FirstOrDefault() ?? ""
                : "";
            return new(true, process.ExitCode == 0 ? "concluido" : "falhou",
                process.ExitCode, latest);
        }
        catch { return new(false, "uac-recusado-ou-indisponivel", null, ""); }
    }

    internal static bool RunElevatedHelper(string[] args) =>
        args.Length == 2 && args[0] == HelperFlag && ById(args[1]) is { Elevated: true } &&
        DeepCleanup.IsAdministrator() &&
        Run(args[1], CancellationToken.None).State == "concluido";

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
            return output.Contains("RUNNING", StringComparison.OrdinalIgnoreCase);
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

    private static int ResetWindowsUpdateCache(StringBuilder log, CancellationToken token)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var download = Path.Combine(windows, "SoftwareDistribution", "Download");
        var backup = Path.Combine(windows, "SoftwareDistribution",
            "SentinelCoreBackup-" + DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"));
        var wasWuauserv = ServiceRunning("wuauserv");
        var wasBits = ServiceRunning("bits");
        var exit = 0;
        try
        {
            if (wasWuauserv) Service("stop", "wuauserv", log);
            if (wasBits) Service("stop", "bits", log);
            token.ThrowIfCancellationRequested();
            if (Directory.Exists(download))
            {
                Directory.Move(download, backup);
                log.AppendLine($"Download movido para {backup}");
            }
            Directory.CreateDirectory(download);
        }
        catch (Exception ex) { log.AppendLine(ex.ToString()); exit = 1; }
        finally
        {
            if (wasBits) Service("start", "bits", log);
            if (wasWuauserv) Service("start", "wuauserv", log);
        }
        return exit;
    }

    private static int ClearPrintQueue(StringBuilder log, CancellationToken token)
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var printers = Path.Combine(windows, "System32", "spool", "PRINTERS");
        var backup = Path.Combine(printers,
            "SentinelCoreBackup-" + DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"));
        var wasRunning = ServiceRunning("Spooler");
        var exit = 0;
        try
        {
            if (wasRunning) Service("stop", "Spooler", log);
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
        catch (Exception ex) { log.AppendLine(ex.ToString()); exit = 1; }
        finally { if (wasRunning) Service("start", "Spooler", log); }
        return exit;
    }
}
