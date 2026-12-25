using System.IO;
using System.Management;
using System.Text.Json;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// DESK-54: read-only advanced diagnostics/security audit with per-item
// coverage. Unknown is never presented as healthy; no protection is
// changed here.
internal sealed record AuditItem(string Id, string Title, string State,
    string Detail, string Guidance);
internal sealed record AuditResult(AuditItem[] Items, string Coverage);

internal static class SystemAudit
{
    private static AuditItem Item(string id, string title, string state,
        string detail, string guidance) => new(id, title, state, detail, guidance);

    private static List<Dictionary<string, object?>> Wmi(string scope, string query,
        string[] fields, int limit, CancellationToken token)
    {
        var result = new List<Dictionary<string, object?>>();
        using var search = new ManagementObjectSearcher(new ManagementScope(scope),
            new ObjectQuery(query), new System.Management.EnumerationOptions
            { ReturnImmediately = true, Rewindable = false,
              Timeout = TimeSpan.FromSeconds(10) });
        using var rows = search.Get();
        foreach (ManagementObject row in rows)
        {
            using (row)
            {
                token.ThrowIfCancellationRequested();
                if (result.Count >= limit) break;
                result.Add(fields.ToDictionary(f => f, f =>
                {
                    try { return (object?)row[f]; } catch { return null; }
                }));
            }
        }
        return result;
    }

    private static string Text(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var v) && v is string s ? s.Trim() : "";
    private static double? Number(Dictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var v) ? v switch
        {
            byte n => n, ushort n => n, uint n => n, ulong n => n,
            sbyte n => n, short n => n, int n => n, long n => n,
            float n when float.IsFinite(n) => n,
            double n when double.IsFinite(n) => n, _ => null
        } : null;

    private static int? RegistryInt(RegistryHive hive, string path, string name)
    {
        try
        {
            using var baseKey = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = baseKey.OpenSubKey(path, false);
            return key?.GetValue(name) is int value ? value : null;
        }
        catch { return null; }
    }

    internal static AuditResult CollectProduction(CancellationToken token)
    {
        var items = new List<AuditItem>();
        void Add(string id, string title, Func<AuditItem> read)
        {
            token.ThrowIfCancellationRequested();
            try { items.Add(read()); }
            catch (OperationCanceledException) { throw; }
            catch
            {
                items.Add(Item(id, title, "desconhecido",
                    "Fonte indisponível nesta coleta.",
                    "Tente novamente ou consulte o administrador; desconhecido não é saudável."));
            }
        }

        Add("DIAG-DISK", "Discos físicos / SSD", () =>
        {
            var rows = Wmi(@"\\.\root\Microsoft\Windows\Storage",
                "SELECT FriendlyName,MediaType,HealthStatus,OperationalStatus,Size FROM MSFT_PhysicalDisk",
                ["FriendlyName", "MediaType", "HealthStatus", "OperationalStatus", "Size"],
                16, token);
            if (rows.Count == 0)
                return Item("DIAG-DISK", "Discos físicos / SSD", "desconhecido",
                    "Nenhum disco retornado pela fonte de armazenamento.",
                    "Confira no Gerenciamento de Disco; não conclua saúde sem fonte.");
            var lines = rows.Select(r =>
            {
                var media = Number(r, "MediaType") switch
                { 3 => "HDD", 4 => "SSD", 5 => "SCM", _ => "tipo desconhecido" };
                var health = Number(r, "HealthStatus") switch
                { 0 => "saudável informado", 1 => "aviso", 2 => "não saudável",
                  _ => "saúde desconhecida" };
                return $"{Text(r, "FriendlyName")} · {media} · {health}";
            });
            var bad = rows.Any(r => Number(r, "HealthStatus") is 1 or 2);
            var unknown = rows.Any(r => Number(r, "HealthStatus") is not (0 or 1 or 2));
            return Item("DIAG-DISK", "Discos físicos / SSD",
                bad ? "atencao" : unknown ? "desconhecido" : "saudavel",
                string.Join("; ", lines),
                bad ? "Faça backup e procure suporte; aviso de disco pode preceder falha."
                    : "Saúde informada pelo Windows; não substitui backup nem teste do fabricante.");
        });
        Add("DIAG-DISK-RELIABILITY", "Temperatura/desgaste do SSD", () =>
        {
            var rows = Wmi(@"\\.\root\Microsoft\Windows\Storage",
                "SELECT Temperature,Wear,PowerOnHours,ReadErrorsTotal,WriteErrorsTotal FROM MSFT_StorageReliabilityCounter",
                ["Temperature", "Wear", "PowerOnHours", "ReadErrorsTotal", "WriteErrorsTotal"],
                16, token);
            if (rows.Count == 0)
                return Item("DIAG-DISK-RELIABILITY", "Temperatura/desgaste do SSD",
                    "desconhecido", "Contadores não expostos por este disco/controlador.",
                    "Use a ferramenta do fabricante se precisar de SMART detalhado.");
            var lines = rows.Select(r =>
                $"temp. {(Number(r, "Temperature") is double t ? t + " °C" : "?")} · " +
                $"desgaste {(Number(r, "Wear") is double w ? w + "%" : "?")} · " +
                $"horas {(Number(r, "PowerOnHours") is double h ? h : "?")}");
            var hot = rows.Any(r => Number(r, "Temperature") >= 70);
            var worn = rows.Any(r => Number(r, "Wear") >= 80);
            return Item("DIAG-DISK-RELIABILITY", "Temperatura/desgaste do SSD",
                hot || worn ? "atencao" : "saudavel", string.Join("; ", lines),
                hot ? "Temperatura alta: verifique ventilação e carga."
                    : worn ? "Desgaste alto: planeje backup/substituição."
                    : "Contadores dentro dos limites simples desta tela.");
        });
        Add("DIAG-BATTERY", "Bateria", () =>
        {
            var rows = Wmi(@"\\.\root\cimv2",
                "SELECT Name,EstimatedChargeRemaining,BatteryStatus,DesignCapacity,FullChargeCapacity FROM Win32_Battery",
                ["Name", "EstimatedChargeRemaining", "BatteryStatus",
                 "DesignCapacity", "FullChargeCapacity"], 4, token);
            if (rows.Count == 0)
                return Item("DIAG-BATTERY", "Bateria", "desconhecido",
                    "Nenhuma bateria detectada (desktop ou fonte indisponível).",
                    "Em notebook, confira nas configurações de energia.");
            var r = rows[0];
            var charge = Number(r, "EstimatedChargeRemaining");
            var design = Number(r, "DesignCapacity");
            var full = Number(r, "FullChargeCapacity");
            var health = design is > 0 && full is > 0
                ? Math.Round(100 * full.Value / design.Value) : (double?)null;
            return Item("DIAG-BATTERY", "Bateria",
                health is < 70 ? "atencao" : health is null ? "desconhecido" : "saudavel",
                $"{Text(r, "Name")} · carga {(charge is null ? "?" : charge + "%")}" +
                (health is null ? " · capacidade total não exposta"
                    : $" · capacidade atual ≈ {health}% do projeto"),
                health is < 70 ? "Bateria degradada: planeje substituição se a autonomia importa."
                    : "Estimativa do Windows; autonomia real varia com o uso.");
        });
        Add("DIAG-DEVICES", "Dispositivos com erro", () =>
        {
            var rows = Wmi(@"\\.\root\cimv2",
                "SELECT Name,ConfigManagerErrorCode FROM Win32_PnPEntity WHERE ConfigManagerErrorCode <> 0",
                ["Name", "ConfigManagerErrorCode"], 32, token);
            return Item("DIAG-DEVICES", "Dispositivos com erro",
                rows.Count > 0 ? "atencao" : "saudavel",
                rows.Count == 0 ? "Nenhum dispositivo com código de erro nesta coleta."
                    : string.Join("; ", rows.Take(10).Select(r =>
                        $"{Text(r, "Name")} (código {Number(r, "ConfigManagerErrorCode")})")),
                rows.Count > 0
                    ? "Abra o Gerenciador de Dispositivos e atualize/reinstale o driver do fabricante."
                    : "Sem erro de dispositivo informado; driver antigo ainda pode existir.");
        });
        Add("DIAG-UPDATE", "Windows Update / reinício pendente", () =>
        {
            var reboot = RegistryInt(RegistryHive.LocalMachine,
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired",
                "dummy") is not null;
            bool keyExists(string path)
            {
                try
                {
                    using var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,
                        RegistryView.Registry64);
                    using var k = b.OpenSubKey(path, false);
                    return k is not null;
                }
                catch { return false; }
            }
            reboot = keyExists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") ||
                     keyExists(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending");
            string? pendingRename = null;
            try
            {
                using var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,
                    RegistryView.Registry64);
                using var k = b.OpenSubKey(
                    @"SYSTEM\CurrentControlSet\Control\Session Manager", false);
                pendingRename = (k?.GetValue("PendingFileRenameOperations") as string[])
                    ?.FirstOrDefault();
            }
            catch { }
            var pending = reboot || pendingRename is not null;
            return Item("DIAG-UPDATE", "Windows Update / reinício pendente",
                pending ? "atencao" : "saudavel",
                pending ? "Há sinal de reinício pendente para concluir atualização/instalação."
                        : "Sem sinal conhecido de reinício pendente.",
                pending ? "Salve o trabalho e reinicie quando puder; atualizações podem ficar incompletas até lá."
                        : "Isso não comprova que não há atualizações disponíveis; confira no Windows Update.");
        });
        Add("SEC-FIREWALL", "Firewall do Windows (perfis)", () =>
        {
            var states = new[] { "DomainProfile", "PrivateProfile", "PublicProfile" }
                .Select(p => RegistryInt(RegistryHive.LocalMachine,
                    $@"SYSTEM\CurrentControlSet\Services\SharedAccess\Parameters\FirewallPolicy\{p}",
                    "EnableFirewall")).ToArray();
            if (states.All(s => s is null))
                return Item("SEC-FIREWALL", "Firewall do Windows (perfis)",
                    "desconhecido", "Perfis não lidos.", "Confira na Segurança do Windows.");
            var off = states.Count(s => s == 0);
            return Item("SEC-FIREWALL", "Firewall do Windows (perfis)",
                off > 0 ? "atencao" : states.Any(s => s is null) ? "desconhecido" : "saudavel",
                $"Domínio/Privado/Público: {string.Join("/", states.Select(s =>
                    s == 1 ? "ligado" : s == 0 ? "desligado" : "?"))}",
                off > 0 ? "Perfil desligado pode ser política ou outro firewall; confirme com o administrador."
                        : "Configuração lida; regras individuais não foram auditadas aqui.");
        });
        Add("SEC-UAC", "UAC", () =>
        {
            var lua = RegistryInt(RegistryHive.LocalMachine,
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA");
            var consent = RegistryInt(RegistryHive.LocalMachine,
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System",
                "ConsentPromptBehaviorAdmin");
            return Item("SEC-UAC", "UAC",
                lua == 1 ? "saudavel" : lua == 0 ? "atencao" : "desconhecido",
                $"EnableLUA={(lua?.ToString() ?? "?")} · prompt admin={(consent?.ToString() ?? "?")}",
                lua == 0 ? "UAC desligado reduz proteção contra alterações administrativas."
                         : "Configuração não comprova estado efetivo após mudança sem reinício.");
        });
        Add("SEC-SMB", "SMBv1", () =>
        {
            var smb1 = RegistryInt(RegistryHive.LocalMachine,
                @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB1");
            return Item("SEC-SMB", "SMBv1",
                smb1 == 1 ? "atencao" : "saudavel",
                smb1 == 1 ? "SMBv1 habilitado no servidor SMB."
                    : "Sem habilitação explícita de SMBv1 nesta chave.",
                smb1 == 1 ? "SMBv1 é antigo e inseguro; desative se nenhum equipamento legado depender dele."
                          : "Ausência da chave segue o padrão do Windows; cliente SMBv1 não foi confirmado aqui.");
        });
        Add("SEC-RDP", "Área de Trabalho Remota (RDP)", () =>
        {
            var deny = RegistryInt(RegistryHive.LocalMachine,
                @"SYSTEM\CurrentControlSet\Control\Terminal Server", "fDenyTSConnections");
            return Item("SEC-RDP", "Área de Trabalho Remota (RDP)",
                deny == 0 ? "atencao" : deny == 1 ? "saudavel" : "desconhecido",
                deny == 0 ? "RDP permitido nesta máquina."
                    : deny == 1 ? "RDP negado nesta máquina." : "Estado não lido.",
                deny == 0 ? "Se não usa acesso remoto, desligue; se usa, exija rede confiável/VPN e senhas fortes."
                          : "Isso não audita outras ferramentas de acesso remoto.");
        });
        Add("SEC-SHARES", "Pastas compartilhadas", () =>
        {
            var rows = Wmi(@"\\.\root\cimv2",
                "SELECT Name,Path,Type FROM Win32_Share",
                ["Name", "Path", "Type"], 64, token);
            var userShares = rows.Where(r =>
            {
                var name = Text(r, "Name");
                return !name.EndsWith('$') &&
                       name is not ("IPC$" or "ADMIN$");
            }).ToArray();
            return Item("SEC-SHARES", "Pastas compartilhadas",
                userShares.Length > 0 ? "revisar" : "saudavel",
                userShares.Length == 0
                    ? "Sem compartilhamentos de usuário além dos administrativos padrão."
                    : string.Join("; ", userShares.Take(10).Select(r =>
                        $"{Text(r, "Name")} → {Text(r, "Path")}")),
                userShares.Length > 0
                    ? "Confirme se cada compartilhamento ainda é necessário e quem pode acessá-lo."
                    : "Compartilhamentos administrativos padrão não foram listados como achado.");
        });
        Add("SEC-ADMINS", "Administradores locais", () =>
        {
            var rows = Wmi(@"\\.\root\cimv2",
                "SELECT GroupComponent,PartComponent FROM Win32_GroupUser",
                ["GroupComponent", "PartComponent"], 256, token);
            var admins = rows.Where(r => Text(r, "GroupComponent")
                    .Contains("Administrators", StringComparison.OrdinalIgnoreCase) ||
                Text(r, "GroupComponent").Contains("Administradores",
                    StringComparison.OrdinalIgnoreCase))
                .Select(r => Text(r, "PartComponent")).Take(20).ToArray();
            return Item("SEC-ADMINS", "Administradores locais",
                admins.Length > 3 ? "revisar" : admins.Length == 0 ? "desconhecido" : "saudavel",
                admins.Length == 0 ? "Membros não retornados pela fonte."
                    : $"{admins.Length} membro(s) retornado(s) (nomes omitidos nesta tela).",
                "Mantenha só contas necessárias como administradoras; use conta padrão no dia a dia.");
        });
        Add("SEC-EXTENSIONS", "Extensões de navegador", () =>
        {
            var found = BrowserExtensions(token);
            return Item("SEC-EXTENSIONS", "Extensões de navegador",
                found.Length > 0 ? "revisar" : "desconhecido",
                found.Length == 0
                    ? "Nenhuma extensão localizada nos perfis conhecidos."
                    : string.Join("; ", found.Take(20)),
                "Remova extensões desconhecidas/sem uso; extensão pode ler páginas e dados digitados.");
        });
        Add("SEC-AUTORUNS", "Autoruns clássicos", () =>
        {
            var lines = new List<string>();
            foreach (var (hive, label) in new[]
            {
                (RegistryHive.CurrentUser, "HKCU"), (RegistryHive.LocalMachine, "HKLM")
            })
            foreach (var sub in new[] { "Run", "RunOnce" })
            {
                try
                {
                    using var b = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
                    using var k = b.OpenSubKey(
                        $@"SOFTWARE\Microsoft\Windows\CurrentVersion\{sub}", false);
                    if (k is not null)
                        lines.Add($"{label} {sub}: {k.GetValueNames().Length} entrada(s)");
                }
                catch { }
            }
            try
            {
                using var b = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,
                    RegistryView.Registry64);
                using var winlogon = b.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Winlogon", false);
                var shell = winlogon?.GetValue("Shell") as string;
                var userinit = winlogon?.GetValue("Userinit") as string;
                lines.Add($"Shell={(shell ?? "?")} · Userinit presente={userinit is not null}");
                var suspicious = shell is not null &&
                    !shell.Trim().Equals("explorer.exe", StringComparison.OrdinalIgnoreCase);
                return Item("SEC-AUTORUNS", "Autoruns clássicos",
                    suspicious ? "atencao" : "revisar", string.Join(" · ", lines),
                    suspicious
                        ? "Shell diferente de explorer.exe merece investigação imediata."
                        : "Use a janela de inicialização para revisar nomes/publicadores e desativar só o necessário.");
            }
            catch
            {
                return Item("SEC-AUTORUNS", "Autoruns clássicos", "desconhecido",
                    string.Join(" · ", lines), "Fonte Winlogon indisponível.");
            }
        });
        var coverage = items.All(i => i.State != "desconhecido") ? "completa"
            : items.All(i => i.State == "desconhecido") ? "indisponivel" : "parcial";
        return new(items.ToArray(), coverage);
    }

    internal static string[] BrowserExtensions(CancellationToken token)
    {
        var names = new List<string>();
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        var roots = new[]
        {
            Path.Combine(local, "Google", "Chrome", "User Data"),
            Path.Combine(local, "Microsoft", "Edge", "User Data"),
            Path.Combine(local, "BraveSoftware", "Brave-Browser", "User Data"),
        };
        foreach (var root in roots)
        {
            try
            {
                if (!Directory.Exists(root)) continue;
                foreach (var profile in Directory.GetDirectories(root).Take(32))
                {
                    token.ThrowIfCancellationRequested();
                    var extRoot = Path.Combine(profile, "Extensions");
                    if (!Directory.Exists(extRoot)) continue;
                    foreach (var ext in Directory.GetDirectories(extRoot).Take(128))
                    {
                        var manifest = Directory.GetDirectories(ext)
                            .Select(d => Path.Combine(d, "manifest.json"))
                            .FirstOrDefault(File.Exists);
                        var label = Path.GetFileName(ext);
                        try
                        {
                            if (manifest is not null &&
                                new FileInfo(manifest).Length <= 1 << 20)
                            {
                                using var doc = JsonDocument.Parse(File.ReadAllText(manifest));
                                var name = doc.RootElement.TryGetProperty("name", out var n)
                                    ? n.GetString() : null;
                                if (!string.IsNullOrWhiteSpace(name) &&
                                    !name.StartsWith("__MSG_")) label = name;
                            }
                        }
                        catch { }
                        names.Add(label);
                    }
                }
            }
            catch (OperationCanceledException) { throw; }
            catch { }
        }
        try
        {
            var profiles = Path.Combine(roaming, "Mozilla", "Firefox", "Profiles");
            if (Directory.Exists(profiles))
                foreach (var profile in Directory.GetDirectories(profiles).Take(32))
                {
                    var file = Path.Combine(profile, "extensions.json");
                    if (!File.Exists(file) || new FileInfo(file).Length > 4 << 20) continue;
                    using var doc = JsonDocument.Parse(File.ReadAllText(file));
                    if (!doc.RootElement.TryGetProperty("addons", out var addons)) continue;
                    foreach (var addon in addons.EnumerateArray().Take(128))
                    {
                        var name = addon.TryGetProperty("defaultLocale", out var locale) &&
                                   locale.TryGetProperty("name", out var n)
                            ? n.GetString() : null;
                        if (!string.IsNullOrWhiteSpace(name)) names.Add(name);
                    }
                }
        }
        catch (OperationCanceledException) { throw; }
        catch { }
        return names.Distinct(StringComparer.OrdinalIgnoreCase).Take(128).ToArray();
    }

    internal static string Describe(AuditResult result) =>
        $"Cobertura: {result.Coverage} · {result.Items.Length} item(ns). " +
        "Desconhecido não é saudável; nada foi alterado.\n\n" +
        string.Join("\n\n", result.Items.Select(i =>
            $"[{i.State}] {i.Title} ({i.Id})\n{i.Detail}\n→ {i.Guidance}"));
}
