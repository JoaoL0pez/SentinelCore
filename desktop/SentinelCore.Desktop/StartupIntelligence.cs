using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// DESK-54: broader startup inventory + explained recommendations.
// HKCU Run remains the only reversible disable path (existing flow).
// Machine/folders/tasks/services are read-only here. Security, drivers,
// backup and sync essentials are protected by catalog, never recommended
// for disabling by name heuristics alone.
internal sealed record StartupAdvice(string Name, string Source, string State,
    string Category, string Impact, string Recommendation, string Reason,
    bool Protected, bool CanDisableHere, string Publisher);

internal static class StartupIntelligence
{
    private static readonly (string Category, string[] Words, string Impact,
        string Recommendation, string Reason)[] Rules =
    [
        ("seguranca", ["defender", "antivirus", "security", "firewall", "vpn",
            "bitlocker", "credential", "authenticator", "password", "keepass",
            "1password", "bitwarden", "lastpass"], "essencial", "manter",
            "Segurança/autenticação: não desativar sem substituir a proteção."),
        ("driver", ["realtek", "nvidia", "amd", "intel", "audio", "graphics",
            "touchpad", "synaptics", "elan", "printer", "logitech", "razer",
            "corsair", "steelseries"], "essencial", "manter",
            "Driver/utilitário de hardware: pode afetar som, vídeo, rede ou periféricos."),
        ("sincronizacao-backup", ["onedrive", "google drive", "googledrive",
            "dropbox", "icloud", "backup", "sync", "syncthing", "resilio"],
            "essencial", "manter",
            "Sincronização/backup: desativar pode atrasar cópias e proteção de arquivos."),
        ("jogos", ["steam", "epicgames", "epic games", "riot", "battle.net",
            "battlenet", "origin", "ea app", "ubisoft", "gog", "xbox"],
            "alto", "considerar-desativar",
            "Launcher de jogos: pode ser aberto manualmente quando for jogar."),
        ("chat", ["discord", "slack", "teams", "telegram", "whatsapp", "zoom",
            "skype", "signal"], "medio", "considerar-desativar",
            "Comunicação: desative se não precisa receber mensagens ao entrar; abra manualmente."),
        ("adobe", ["adobe", "acrobat", "creative cloud"], "medio",
            "considerar-desativar",
            "Utilitário Adobe: geralmente pode iniciar sob demanda; mantenha se usa fluxo Adobe ao logar."),
        ("atualizador", ["update", "updater", "atualizador", "googleupdate",
            "edgeupdate", "mozilla maintenance", "java update", "adobearm"],
            "baixo", "revisar",
            "Atualizador: revisar; desativar pode atrasar correções de segurança do aplicativo."),
        ("midia", ["spotify", "itunes", "apple music", "deezer", "tidal"],
            "medio", "considerar-desativar",
            "Mídia: pode ser aberta manualmente, sem precisar iniciar com o Windows."),
        ("nuvem-escritorio", ["office", "outlook", "onenote", "notion", "evernote"],
            "medio", "revisar",
            "Produtividade: mantenha se usa todos os dias ao entrar; senão abra manualmente."),
        ("desenvolvimento", ["docker", "visual studio", "vscode", "code", "jetbrains",
            "github desktop", "gitkraken"], "alto", "revisar",
            "Desenvolvimento: pode consumir memória; mantenha apenas se trabalha nele ao logar."),
    ];

    internal static StartupAdvice Classify(string name, string source, string state,
        string publisher = "")
    {
        var text = (name + " " + publisher).ToLowerInvariant();
        foreach (var rule in Rules)
        {
            if (!rule.Words.Any(w => text.Contains(w, StringComparison.Ordinal)))
                continue;
            var protectedItem = rule.Recommendation == "manter";
            return new(name, source, state, rule.Category, rule.Impact,
                protectedItem ? "manter" : rule.Recommendation, rule.Reason,
                protectedItem,
                !protectedItem && source == "user" && state == "habilitado",
                publisher);
        }
        return new(name, source, state, "desconhecido", "desconhecido", "revisar",
            "Sem categoria conhecida: revise o publicador e a necessidade antes de desativar.",
            false, source == "user" && state == "habilitado", publisher);
    }

    // DESK-66/AUD-54: catalogo protegido tambem no caminho de escrita.
    // Nome (e publicador quando conhecido) de seguranca/driver/sync nunca
    // e desativavel aqui; reabilitar continua permitido no plano.
    internal static bool IsProtected(string name, string publisher = "") =>
        Classify(name, "user", "habilitado", publisher).Protected;

    internal static string PublisherForCommand(string? command)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(command)) return "";
            var text = command.Trim();
            string path;
            if (text.StartsWith('"'))
            {
                var end = text.IndexOf('"', 1);
                if (end <= 1) return "";
                path = text[1..end];
            }
            else
            {
                var exe = text.IndexOf(".exe", StringComparison.OrdinalIgnoreCase);
                if (exe < 0) return "";
                path = text[..(exe + 4)].Trim();
            }
            path = Environment.ExpandEnvironmentVariables(path);
            if (!File.Exists(path)) return "";
            var info = FileVersionInfo.GetVersionInfo(path);
            return (info.CompanyName ?? "").Trim();
        }
        catch { return ""; }
    }

    private static IEnumerable<StartupAdvice> RegistryRun(RegistryHive hive,
        RegistryView view, string source, CancellationToken token)
    {
        var result = new List<StartupAdvice>();
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, view);
            using var run = baseKey.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false);
            using var approval = baseKey.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run", false);
            if (run is null) return result;
            foreach (var name in run.GetValueNames().Take(256))
            {
                token.ThrowIfCancellationRequested();
                var state = ReadStartup.ApprovalState(approval?.GetValue(name));
                // Command is used only to derive publisher locally; it is
                // never displayed, stored or executed by this inventory.
                var command = run.GetValue(name, null,
                    RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                result.Add(Classify(name, source, state, PublisherForCommand(command)));
            }
        }
        catch (OperationCanceledException) { throw; }
        catch { }
        return result;
    }

    internal static StartupAdvice[] CollectProduction(CancellationToken token)
    {
        var items = new List<StartupAdvice>();
        items.AddRange(RegistryRun(RegistryHive.CurrentUser, RegistryView.Default,
            "user", token));
        items.AddRange(RegistryRun(RegistryHive.LocalMachine, RegistryView.Registry64,
            "machine64", token));
        if (Environment.Is64BitOperatingSystem)
            items.AddRange(RegistryRun(RegistryHive.LocalMachine, RegistryView.Registry32,
                "machine32", token));
        foreach (var (folder, source) in new[]
        {
            (Environment.SpecialFolder.Startup, "pasta-usuario"),
            (Environment.SpecialFolder.CommonStartup, "pasta-comum")
        })
        {
            try
            {
                var path = Environment.GetFolderPath(folder);
                if (!Directory.Exists(path)) continue;
                foreach (var file in Directory.GetFiles(path).Take(128))
                {
                    token.ThrowIfCancellationRequested();
                    var name = Path.GetFileNameWithoutExtension(file);
                    if (name.Equals("desktop", StringComparison.OrdinalIgnoreCase)) continue;
                    items.Add(Classify(name, source, "habilitado"));
                }
            }
            catch (OperationCanceledException) { throw; }
            catch { }
        }
        // Scheduled tasks (names only) and automatic services: read-only.
        try
        {
            using var tasks = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Schedule\TaskCache\Tree", false);
            void WalkTasks(RegistryKey key, string prefix, int depth)
            {
                if (depth > 6 || items.Count > 1024) return;
                foreach (var name in key.GetSubKeyNames().Take(256))
                {
                    token.ThrowIfCancellationRequested();
                    using var child = key.OpenSubKey(name, false);
                    if (child is null) continue;
                    var full = prefix.Length == 0 ? name : prefix + "\\" + name;
                    if (child.GetValue("Id") is not null)
                        items.Add(Classify(full, "tarefa-agendada", "desconhecido"));
                    WalkTasks(child, full, depth + 1);
                }
            }
            if (tasks is not null) WalkTasks(tasks, "", 0);
        }
        catch (OperationCanceledException) { throw; }
        catch { }
        try
        {
            using var services = Registry.LocalMachine.OpenSubKey(
                @"SYSTEM\CurrentControlSet\Services", false);
            if (services is not null)
                foreach (var name in services.GetSubKeyNames().Take(1024))
                {
                    token.ThrowIfCancellationRequested();
                    using var service = services.OpenSubKey(name, false);
                    if (service?.GetValue("Start") is not int start || start != 2) continue;
                    var display = service.GetValue("DisplayName") as string;
                    var label = string.IsNullOrWhiteSpace(display) ||
                                display.StartsWith('@') ? name : display;
                    items.Add(Classify(label, "servico-automatico", "habilitado"));
                }
        }
        catch (OperationCanceledException) { throw; }
        catch { }
        return items.OrderBy(i => i.Protected)
            .ThenBy(i => i.Recommendation == "considerar-desativar" ? 0 : 1)
            .ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase).Take(1024).ToArray();
    }

    // Global Explorer startup delay (current user, reversible). This is
    // safer than creating per-app scheduled-task persistence.
    private const string SerializePath =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\Serialize";
    internal static int? ReadDelayMilliseconds()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(SerializePath, false);
            return key?.GetValue("StartupDelayInMSec") is int value &&
                   value is >= 0 and <= 120000 ? value : null;
        }
        catch { return null; }
    }

    internal static bool SetDelayMilliseconds(int? milliseconds)
    {
        if (milliseconds is not null and not (0 or 10000 or 30000 or 60000))
            return false;
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(SerializePath, true);
            if (key is null) return false;
            if (milliseconds is null) key.DeleteValue("StartupDelayInMSec", false);
            else key.SetValue("StartupDelayInMSec", milliseconds.Value,
                RegistryValueKind.DWord);
            return ReadDelayMilliseconds() == milliseconds;
        }
        catch { return false; }
    }

    internal static string Describe(StartupAdvice item) =>
        $"{item.Name} · {item.Source} · {item.State}" +
        (item.Publisher.Length > 0 ? $" · {item.Publisher}" : "") +
        $"\n  {item.Category} · impacto por categoria (nao medido) {item.Impact} · " +
        $"{item.Recommendation}: {item.Reason}" +
        (item.Protected ? " [protegido: não recomendado desativar]" :
         item.CanDisableHere ? " [pode selecionar abaixo para desativar reversível]" :
         " [somente leitura aqui]");
}
