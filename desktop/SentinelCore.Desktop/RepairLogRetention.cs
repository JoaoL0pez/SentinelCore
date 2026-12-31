using System.Globalization;
using System.IO;
using System.Text;

namespace SentinelCore.Desktop;

// DESK-71: retencao dos logs de reparos guiados (logs-reparos).
// Contrato fechado e previsivel:
// - so arquivos regulares com nome do catalogo
//   "<id>-yyyyMMddHHmmss[-8hex].log" sao candidatos; qualquer outro
//   nome, pasta ou reparse/junction nunca e apagado;
// - pasta de logs (ou a pasta pai) redirecionada (reparse/junction)
//   recusa a retencao e a escrita do log: o helper elevado nunca
//   escreve nem apaga atraves de um redirecionamento plantado;
// - teto: 20 logs mais recentes e 8 MiB no total, ordenados pelo
//   carimbo do nome (nao pelo mtime, que outro programa pode mexer);
// - o log do reparo atual e o log mais recente nunca sao apagados,
//   mesmo que um deles sozinho passe do teto de bytes;
// - falha de retencao e honesta (parcial/falhou/recusada-reparse) e
//   nunca muda o resultado do reparo nem o bloqueia depois de feito.
internal sealed record RepairLogRetentionResult(string State, int Removed,
    int Kept, int Skipped, int Failed, long KeptBytes);

internal static class RepairLogRetention
{
    internal const int MaxLogs = 20;
    internal const long MaxBytes = 8L * 1024 * 1024;
    private const int MaxScan = 5000;

    internal static bool IsLogName(string name, out DateTime stamp)
    {
        stamp = default;
        if (!name.EndsWith(".log", StringComparison.Ordinal)) return false;
        var body = name[..^4];
        foreach (var repair in GuidedRepairs.Catalog)
        {
            var prefix = repair.Id + "-";
            if (!body.StartsWith(prefix, StringComparison.Ordinal)) continue;
            var rest = body[prefix.Length..];
            // "yyyyMMddHHmmss" ou "yyyyMMddHHmmss-8hex" (colisao de segundo)
            if (rest.Length == 23 && rest[14] == '-' &&
                rest[15..].All(c => c is >= '0' and <= '9' or >= 'a' and <= 'f'))
                rest = rest[..14];
            if (rest.Length != 14 || !rest.All(char.IsAsciiDigit)) return false;
            return DateTime.TryParseExact(rest, "yyyyMMddHHmmss",
                CultureInfo.InvariantCulture, DateTimeStyles.None, out stamp);
        }
        return false;
    }

    private static bool IsReparse(string path)
    {
        try
        {
            return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;
        }
        catch { return false; }
    }

    // Null = pasta pronta e nao redirecionada. Caso contrario, o estado
    // fechado da recusa. Confere pai e pasta antes e depois de criar:
    // junction plantada em qualquer um dos dois recusa.
    internal static string? PrepareDirectory(string logDir)
    {
        try
        {
            var parent = Path.GetDirectoryName(Path.GetFullPath(logDir));
            if (parent is not null && Directory.Exists(parent) &&
                IsReparse(parent))
                return "recusada-reparse";
            if (File.Exists(logDir)) return "falhou";
            if (Directory.Exists(logDir) && IsReparse(logDir))
                return "recusada-reparse";
            Directory.CreateDirectory(logDir);
            if (IsReparse(logDir) ||
                (parent is not null && IsReparse(parent)))
                return "recusada-reparse";
            return null;
        }
        catch { return "falhou"; }
    }

    // Escrita CREATE_NEW: nunca sobrescreve log anterior do mesmo
    // segundo nem segue arquivo plantado com o nome previsivel; em
    // colisao usa sufixo -8hex, ainda dentro do nome fechado.
    internal static string WriteNewLog(string logDir, string id,
        string content, DateTimeOffset now)
    {
        var stamp = now.UtcDateTime.ToString("yyyyMMddHHmmss",
            CultureInfo.InvariantCulture);
        for (int attempt = 0; attempt < 4; attempt++)
        {
            var name = attempt == 0
                ? $"{id}-{stamp}.log"
                : $"{id}-{stamp}-{Guid.NewGuid().ToString("N")[..8]}.log";
            var path = Path.Combine(logDir, name);
            try
            {
                using var stream = new FileStream(path, FileMode.CreateNew,
                    FileAccess.Write, FileShare.None);
                var bytes = new UTF8Encoding(false).GetBytes(content);
                stream.Write(bytes);
                stream.Flush(true);
                return path;
            }
            catch (IOException) when (File.Exists(path) ||
                                      Directory.Exists(path))
            {
                // nome ocupado (log do mesmo segundo ou plantado): tenta
                // o proximo nome fechado sem tocar no existente
            }
        }
        throw new IOException("nome de log indisponivel");
    }

    internal static RepairLogRetentionResult Apply(string logDir,
        string? preservePath)
    {
        if (!Directory.Exists(logDir))
            return new("ok", 0, 0, 0, 0, 0);
        if (PrepareDirectory(logDir) is { } refused)
            return new(refused, 0, 0, 0, 0, 0);

        var candidates = new List<(string Path, DateTime Stamp,
            DateTime Written, long Bytes)>();
        int skipped = 0, conformingSkipped = 0;
        try
        {
            int scanned = 0;
            foreach (var entry in Directory.EnumerateFileSystemEntries(logDir))
            {
                // Varredura limitada: pasta lotada de itens estranhos nao
                // vira exclusao as cegas; recusa honesta, nada apagado.
                if (++scanned > MaxScan)
                    return new("falhou", 0, 0, skipped, 1, 0);
                var name = Path.GetFileName(entry);
                if (!IsLogName(name, out var stamp)) { skipped++; continue; }
                FileAttributes attrs;
                long bytes;
                DateTime written;
                try
                {
                    var info = new FileInfo(entry);
                    attrs = info.Attributes;
                    bytes = info.Length;
                    written = info.LastWriteTimeUtc;
                }
                catch { conformingSkipped++; skipped++; continue; }
                if ((attrs & (FileAttributes.Directory |
                              FileAttributes.ReparsePoint)) != 0)
                { conformingSkipped++; skipped++; continue; }
                candidates.Add((Path.GetFullPath(entry), stamp, written,
                    bytes));
            }
        }
        catch { return new("falhou", 0, 0, skipped, 1, 0); }

        var ordered = candidates
            .OrderByDescending(c => c.Stamp)
            .ThenByDescending(c => c.Written)
            .ThenByDescending(c => c.Path, StringComparer.Ordinal)
            .ToList();
        string? preserve = string.IsNullOrEmpty(preservePath)
            ? null : Path.GetFullPath(preservePath);

        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long keptBytes = 0;
        // Log atual primeiro: ocupa vaga no teto, nunca e apagado.
        var current = ordered.FirstOrDefault(c =>
            preserve is not null &&
            string.Equals(c.Path, preserve, StringComparison.OrdinalIgnoreCase));
        if (current.Path is not null)
        { keep.Add(current.Path); keptBytes += current.Bytes; }
        for (int i = 0; i < ordered.Count; i++)
        {
            var c = ordered[i];
            if (keep.Contains(c.Path)) continue;
            bool newest = i == 0;
            if (newest || (keep.Count < MaxLogs &&
                           keptBytes + c.Bytes <= MaxBytes))
            { keep.Add(c.Path); keptBytes += c.Bytes; }
        }

        int removed = 0, failed = 0;
        foreach (var c in ordered)
        {
            if (keep.Contains(c.Path)) continue;
            try
            {
                // Reconferencia imediatamente antes de apagar: nome
                // fechado, arquivo regular, pasta nao redirecionada.
                if (IsReparse(logDir) ||
                    !IsLogName(Path.GetFileName(c.Path), out _) ||
                    (File.GetAttributes(c.Path) &
                     (FileAttributes.Directory |
                      FileAttributes.ReparsePoint)) != 0)
                { conformingSkipped++; skipped++; continue; }
                File.Delete(c.Path);
                if (File.Exists(c.Path)) failed++;
                else removed++;
            }
            catch { failed++; }
        }

        var state = failed > 0
            ? (removed > 0 ? "parcial" : "falhou")
            : conformingSkipped > 0 ? "parcial" : "ok";
        return new(state, removed, keep.Count, skipped, failed, keptBytes);
    }

    // Frase curta para a superficie; vazia quando nada ha a declarar.
    internal static string Describe(RepairLogRetentionResult result) =>
        result.State switch
        {
            "ok" when result.Removed > 0 =>
                $"Logs antigos de reparo: {result.Removed} removido(s) " +
                $"pela retenção (últimos {MaxLogs}).",
            "parcial" =>
                $"Retenção de logs antigos parcial: {result.Removed} " +
                "removido(s); o restante ficou. O reparo não foi afetado.",
            "falhou" =>
                "Não foi possível aplicar a retenção de logs antigos; " +
                "nenhum log foi presumido removido. O reparo não foi afetado.",
            "recusada-reparse" =>
                "Pasta de logs redirecionada: retenção recusada por " +
                "segurança, nada foi apagado. O reparo não foi afetado.",
            _ => "",
        };
}
