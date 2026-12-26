using System.IO;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-57: local auditable action history. One append-only JSONL file in
// the current user's LocalAppData records cleanup, quarantine, repair,
// scan and scheduled-maintenance outcomes. It is a local record for the
// user to review/export, NOT an authenticated or tamper-proof audit log:
// any process running as this user can edit it, and absence of an entry
// never proves an action did not happen. Nothing is sent anywhere.
// Export happens only to a new file the user chooses (JSON or CSV).
internal sealed record ActionEvent(int Schema, string Id, DateTimeOffset Utc,
    string Category, string Action, string State, string Detail,
    long? Bytes, int? Count);

internal static class ActionHistory
{
    internal const int MaxEvents = 1000;
    internal const long MaxBytes = 1 << 20;
    internal static readonly string[] Categories =
        ["limpeza", "quarentena", "reparo", "varredura", "manutencao-agendada"];
    private static readonly object Gate = new();
    private static readonly JsonSerializerOptions Options = new();

    internal static string? ProductionPath()
    {
        try
        {
            var local = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrEmpty(local) ? null
                : Path.Combine(local, "SentinelCore", "historico-acoes.jsonl");
        }
        catch { return null; }
    }

    private static string Clean(string? value, int max)
    {
        var text = new string((value ?? "")
            .Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Trim();
        return text.Length <= max ? text : text[..max];
    }

    internal static ActionEvent Create(string category, string action,
        string state, string detail, long? bytes, int? count,
        DateTimeOffset now) => new(1, Guid.NewGuid().ToString("N"),
            now.ToUniversalTime(),
            Categories.Contains(category) ? category : "limpeza",
            Clean(action, 80), Clean(state, 80), Clean(detail, 500),
            bytes is >= 0 ? bytes : null, count is >= 0 ? count : null);

    // Best effort by design: recording must never block or fail the
    // action the user consented to. Returns false when not recorded.
    internal static bool Append(string? path, ActionEvent entry)
    {
        if (path is null) return false;
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                var line = JsonSerializer.Serialize(entry, Options) + "\n";
                File.AppendAllText(path, line, new UTF8Encoding(false));
                if (new FileInfo(path).Length > MaxBytes)
                {
                    var kept = Load(path).Events.TakeLast(MaxEvents).ToArray();
                    var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                    File.WriteAllText(temp, string.Concat(kept.Select(e =>
                        JsonSerializer.Serialize(e, Options) + "\n")),
                        new UTF8Encoding(false));
                    File.Replace(temp, path, null);
                }
                return true;
            }
        }
        catch { return false; }
    }

    internal static bool RecordProduction(string category, string action,
        string state, string detail, long? bytes = null, int? count = null) =>
        Append(ProductionPath(), Create(category, action, state, detail,
            bytes, count, DateTimeOffset.UtcNow));

    internal static (ActionEvent[] Events, int Invalid) Load(string? path)
    {
        var events = new List<ActionEvent>();
        var invalid = 0;
        try
        {
            if (path is null || !File.Exists(path)) return ([], 0);
            if (new FileInfo(path).Length > MaxBytes * 2) return ([], -1);
            foreach (var line in File.ReadLines(path))
            {
                if (string.IsNullOrWhiteSpace(line)) continue;
                try
                {
                    var entry = JsonSerializer.Deserialize<ActionEvent>(line, Options);
                    if (entry is { Schema: 1 } && entry.Id.Length > 0 &&
                        Categories.Contains(entry.Category))
                        events.Add(entry);
                    else invalid++;
                }
                catch { invalid++; }
            }
        }
        catch { return ([], -1); }
        return (events.TakeLast(MaxEvents).ToArray(), invalid);
    }

    internal static string ExportJson(ActionEvent[] events, DateTimeOffset now) =>
        JsonSerializer.Serialize(new
        {
            schema = 1,
            exportedUtc = now.ToUniversalTime(),
            note = "Historico local de acoes do SentinelCore. Registro " +
                   "local nao autenticado: pode ter sido editado por " +
                   "processos do mesmo usuario e a ausencia de um item " +
                   "nao prova que a acao nao ocorreu. Revise antes de " +
                   "compartilhar: detalhes podem conter nomes/caminhos.",
            events
        }, new JsonSerializerOptions { WriteIndented = true });

    private static string CsvCell(string? value)
    {
        var text = value ?? "";
        // Spreadsheet formula-injection guard.
        if (text.Length > 0 && "=+-@\t".Contains(text[0])) text = "'" + text;
        return "\"" + text.Replace("\"", "\"\"") + "\"";
    }

    internal static string ExportCsv(ActionEvent[] events)
    {
        var builder = new StringBuilder();
        builder.Append("utc;categoria;acao;estado;detalhe;bytes;quantidade;id\r\n");
        foreach (var e in events)
            builder.Append(string.Join(";", CsvCell(e.Utc.ToString("o")),
                CsvCell(e.Category), CsvCell(e.Action), CsvCell(e.State),
                CsvCell(e.Detail),
                e.Bytes?.ToString() ?? "", e.Count?.ToString() ?? "",
                CsvCell(e.Id))).Append("\r\n");
        return builder.ToString();
    }

    // User-chosen export target: new file only (never overwrites), local
    // fixed drive, .json/.csv, no redirected (reparse) ancestor. Same
    // best-effort screening as PortableHistory, not an ACL boundary.
    internal static string ExportPath(string path)
    {
        string full = Path.GetFullPath(path);
        string root = Path.GetPathRoot(full) ?? throw new IOException();
        var extension = Path.GetExtension(full);
        if (root.StartsWith(@"\\", StringComparison.Ordinal) ||
            new DriveInfo(root).DriveType != DriveType.Fixed ||
            !(extension.Equals(".json", StringComparison.OrdinalIgnoreCase) ||
              extension.Equals(".csv", StringComparison.OrdinalIgnoreCase)) ||
            full[root.Length..].Contains(':'))
            throw new IOException("Selecione um JSON ou CSV em unidade local fixa.");
        for (DirectoryInfo? dir = new DirectoryInfo(Path.GetDirectoryName(full)!);
             dir is not null; dir = dir.Parent)
            if ((dir.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Diretório redirecionado.");
        return full;
    }

    internal static void SaveExportNew(string path, string content)
    {
        string full = ExportPath(path);
        string temp = Path.Combine(Path.GetDirectoryName(full)!,
            ".sentinelcore-export-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var stream = new FileStream(temp, FileMode.CreateNew,
                       FileAccess.Write, FileShare.None))
            {
                created = true;
                var bytes = new UTF8Encoding(true).GetBytes(content);
                stream.Write(bytes);
                stream.Flush(true);
            }
            File.Move(temp, full, overwrite: false);
            created = false;
        }
        finally { if (created) File.Delete(temp); }
    }

    internal static string Describe(ActionEvent e) =>
        $"{e.Utc.ToLocalTime():yyyy-MM-dd HH:mm} · [{e.Category}] {e.Action} · {e.State}" +
        (e.Count is not null ? $" · {e.Count} item(ns)" : "") +
        (e.Bytes is not null ? $" · {e.Bytes} bytes" : "") +
        (e.Detail.Length > 0 ? $"\n  {e.Detail}" : "");
}
