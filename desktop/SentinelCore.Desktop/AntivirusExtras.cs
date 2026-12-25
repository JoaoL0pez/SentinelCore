using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// DESK-54: auditable exclusions (hash preferred, path with expiry),
// Explorer context-menu scan and bounded ZIP inspection. Exclusions are
// local user records, not protection; expired entries never apply.
internal sealed record AntivirusExclusion(string Kind, string Value, string Reason,
    DateTimeOffset CreatedUtc, DateTimeOffset ExpiresUtc);

internal static class AntivirusExtras
{
    internal const string ScanFlag = "--analisar";
    private const string VerbName = "SentinelCoreScan";

    internal static string? ProductionExclusionsPath()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return string.IsNullOrEmpty(local) ? null
                : Path.Combine(local, "SentinelCore", "exclusoes-antivirus.json");
        }
        catch { return null; }
    }

    internal static AntivirusExclusion[] LoadExclusions(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path) ||
                new FileInfo(path).Length > 1 << 20) return [];
            var items = JsonSerializer.Deserialize<AntivirusExclusion[]>(
                File.ReadAllText(path)) ?? [];
            return items.Where(i =>
                (i.Kind == "hash" && i.Value.Length == 64 &&
                 i.Value.All(Uri.IsHexDigit)) ||
                (i.Kind == "caminho" && Path.IsPathRooted(i.Value))).Take(256).ToArray();
        }
        catch { return []; }
    }

    internal static bool SaveExclusions(string path, AntivirusExclusion[] items)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            var temp = path + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(items.Take(256),
                new JsonSerializerOptions { WriteIndented = true }), new UTF8Encoding(false));
            File.Move(temp, path, true);
            return true;
        }
        catch { return false; }
    }

    internal static AntivirusExclusion? ActiveExclusion(
        AntivirusExclusion[] items, string path, string sha256, DateTimeOffset now)
    {
        string full;
        try { full = Path.GetFullPath(path); } catch { full = path; }
        return items.FirstOrDefault(i => i.ExpiresUtc > now &&
            ((i.Kind == "hash" &&
              string.Equals(i.Value, sha256, StringComparison.OrdinalIgnoreCase)) ||
             (i.Kind == "caminho" &&
              (full.Equals(Path.GetFullPath(i.Value), StringComparison.OrdinalIgnoreCase) ||
               full.StartsWith(Path.GetFullPath(i.Value)
                   .TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar,
                   StringComparison.OrdinalIgnoreCase)))));
    }

    internal static bool AddExclusion(string kind, string value, string reason,
        int days = 30)
    {
        var path = ProductionExclusionsPath();
        if (path is null || days is < 1 or > 365) return false;
        if (kind == "hash" && !(value.Length == 64 && value.All(Uri.IsHexDigit)))
            return false;
        if (kind == "caminho" && !Path.IsPathRooted(value)) return false;
        if (kind is not ("hash" or "caminho")) return false;
        var now = DateTimeOffset.UtcNow;
        var items = LoadExclusions(path)
            .Where(i => !(i.Kind == kind &&
                string.Equals(i.Value, value, StringComparison.OrdinalIgnoreCase)))
            .Append(new AntivirusExclusion(kind,
                kind == "hash" ? value.ToLowerInvariant() : Path.GetFullPath(value),
                string.IsNullOrWhiteSpace(reason) ? "falso positivo confirmado pelo usuário"
                    : reason[..Math.Min(200, reason.Length)],
                now, now.AddDays(days))).ToArray();
        return SaveExclusions(path, items);
    }

    internal static bool RemoveExclusion(string kind, string value)
    {
        var path = ProductionExclusionsPath();
        if (path is null) return false;
        var items = LoadExclusions(path).Where(i => !(i.Kind == kind &&
            string.Equals(i.Value, value, StringComparison.OrdinalIgnoreCase))).ToArray();
        return SaveExclusions(path, items);
    }

    internal static string DescribeExclusions()
    {
        var items = LoadExclusions(ProductionExclusionsPath());
        if (items.Length == 0) return "Nenhuma exclusão registrada.";
        var now = DateTimeOffset.UtcNow;
        return string.Join("\n", items.Select(i =>
            $"• {i.Kind}: {i.Value} · expira {i.ExpiresUtc.ToLocalTime():g}" +
            (i.ExpiresUtc <= now ? " (expirada, não aplicada)" : "") +
            $" · {i.Reason}"));
    }

    // HKCU only: no admin, removable, command quotes the selected path.
    internal static bool ContextMenuInstalled()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                $@"Software\Classes\*\shell\{VerbName}\command", false);
            return key?.GetValue("") is string value &&
                   value.Contains(ScanFlag, StringComparison.Ordinal);
        }
        catch { return false; }
    }

    internal static string ContextMenuCommand(string executable) =>
        $"\"{executable}\" {ScanFlag} \"%1\"";

    internal static bool SetContextMenu(bool install)
    {
        try
        {
            var exe = Environment.ProcessPath;
            if (install && string.IsNullOrEmpty(exe)) return false;
            foreach (var root in new[] { "*", "Directory" })
            {
                var path = $@"Software\Classes\{root}\shell\{VerbName}";
                if (!install)
                {
                    Registry.CurrentUser.DeleteSubKeyTree(path, false);
                    continue;
                }
                using var verb = Registry.CurrentUser.CreateSubKey(path, true);
                verb?.SetValue("", "Analisar com SentinelCore");
                verb?.SetValue("Icon", exe!);
                using var command = Registry.CurrentUser.CreateSubKey(
                    path + @"\command", true);
                command?.SetValue("", ContextMenuCommand(exe!));
            }
            return ContextMenuInstalled() == install;
        }
        catch { return false; }
    }

    // Bounded ZIP-family inspection: entry names + small text/script
    // entries only; never extracts to disk or executes anything.
    internal static AntivirusFinding[] InspectArchive(string path, string extension,
        CancellationToken token)
    {
        if (extension is not (".zip" or ".docx" or ".xlsx" or ".pptx" or
            ".jar" or ".msix" or ".appx")) return [];
        var findings = new List<AntivirusFinding>();
        try
        {
            using var archive = ZipFile.OpenRead(path);
            if (archive.Entries.Count > 10000)
                findings.Add(new("arquivo-compactado", "suspeito",
                    $"Arquivo compactado com {archive.Entries.Count} entradas (acima do limite de inspeção)."));
            long total = 0;
            foreach (var entry in archive.Entries.Take(1000))
            {
                token.ThrowIfCancellationRequested();
                total += entry.Length;
                if (total > 1L << 30)
                {
                    findings.Add(new("arquivo-compactado", "suspeito",
                        "Tamanho descompactado declarado acima de 1 GiB (possível zip bomb)."));
                    break;
                }
                var name = entry.FullName.Replace('\\', '/');
                if (name.Contains("../") || name.StartsWith('/'))
                    findings.Add(new("arquivo-compactado", "alto",
                        $"Entrada com caminho de travessia: {name}"));
                var ext = Path.GetExtension(name).ToLowerInvariant();
                if (ext is ".exe" or ".dll" or ".scr" or ".bat" or ".cmd" or
                    ".ps1" or ".vbs" or ".js" or ".hta" or ".lnk")
                    findings.Add(new("arquivo-compactado", "suspeito",
                        $"Executável/script dentro do compactado: {name}"));
                if (entry.Length is > 0 and <= 1 << 20 &&
                    ext is ".ps1" or ".bat" or ".cmd" or ".vbs" or ".js" or ".txt")
                {
                    using var stream = entry.Open();
                    using var reader = new StreamReader(stream, Encoding.Latin1);
                    var text = reader.ReadToEnd();
                    if (text.Contains("DownloadString", StringComparison.OrdinalIgnoreCase) ||
                        text.Contains("Invoke-Expression", StringComparison.OrdinalIgnoreCase) ||
                        text.Contains("FromBase64String", StringComparison.OrdinalIgnoreCase))
                        findings.Add(new("arquivo-compactado", "suspeito",
                            $"Padrão de download/execução em entrada compactada: {name}"));
                }
                if (findings.Count >= 32) break;
            }
        }
        catch (OperationCanceledException) { throw; }
        catch (InvalidDataException)
        {
            findings.Add(new("arquivo-compactado", "info",
                "Arquivo com extensão compactada não pôde ser lido como ZIP."));
        }
        catch { }
        return findings.ToArray();
    }
}
