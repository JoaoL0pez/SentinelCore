using System.IO;
using System.Security.Cryptography;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-53: manageable quarantine. Lists antivirus and cleanup quarantine
// sessions from their manifests, restores a chosen item through the
// existing consented undo paths, and permanently deletes a chosen item
// only with explicit consent after rechecking identity (SHA-256 for
// antivirus items, manifest-listed files only for cleanup sessions).
// Permanent deletion is irreversible and never happens by default, on
// open, or by age alone. Nothing outside the quarantine roots is touched.
internal sealed record QuarantineEntry(string Kind, string SessionId, string Name,
    string Detail, long Bytes, string? QuarantinedUtc, string OriginalPath);
internal sealed record QuarantineActionResult(bool Accepted, string State, string Name);

internal static class QuarantineManager
{
    internal const int MaxEntries = 512;
    private const string ManifestName = "manifesto.json";

    internal static QuarantineEntry[] ListProduction()
    {
        var entries = new List<QuarantineEntry>();
        var antivirus = AntivirusScan.ProductionQuarantineRoot();
        if (antivirus is not null) entries.AddRange(ListAntivirus(antivirus));
        var cleanup = SafeCleanup.ProductionQuarantineRoot();
        if (cleanup is not null) entries.AddRange(ListCleanup(cleanup));
        return entries.Take(MaxEntries).ToArray();
    }

    internal static QuarantineEntry[] ListAntivirus(string root)
    {
        var entries = new List<QuarantineEntry>();
        try
        {
            if (!Directory.Exists(root)) return [];
            foreach (var dir in Directory.GetDirectories(root)
                         .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
            {
                if (entries.Count >= MaxEntries) break;
                try
                {
                    using var doc = JsonDocument.Parse(
                        File.ReadAllText(Path.Combine(dir, ManifestName)));
                    var r = doc.RootElement;
                    var name = r.GetProperty("name").GetString() ?? "";
                    var stored = Path.Combine(dir, name + ".quarentena");
                    if (name != Path.GetFileName(name) || !File.Exists(stored)) continue;
                    entries.Add(new("antivirus", Path.GetFileName(dir), name,
                        r.TryGetProperty("verdict", out var v) ? v.GetString() ?? "" : "",
                        new FileInfo(stored).Length,
                        r.TryGetProperty("quarantinedUtc", out var q) ? q.GetString() : null,
                        r.TryGetProperty("originalPath", out var o) ? o.GetString() ?? "" : ""));
                }
                catch { /* manifest unreadable: never listed, never touched */ }
            }
        }
        catch { }
        return entries.ToArray();
    }

    internal static QuarantineEntry[] ListCleanup(string root)
    {
        var entries = new List<QuarantineEntry>();
        try
        {
            if (!Directory.Exists(root)) return [];
            foreach (var dir in Directory.GetDirectories(root)
                         .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
            {
                if (entries.Count >= MaxEntries) break;
                try
                {
                    using var doc = JsonDocument.Parse(
                        File.ReadAllText(Path.Combine(dir, ManifestName)));
                    var r = doc.RootElement;
                    var moved = r.GetProperty("moved").EnumerateArray().ToArray();
                    if (moved.Length == 0) continue;
                    var bytes = moved.Sum(m => m.GetProperty("bytes").GetInt64());
                    entries.Add(new("limpeza", Path.GetFileName(dir),
                        $"{moved.Length} arquivo(s) de limpeza",
                        r.TryGetProperty("scope", out var s) ? s.GetString() ?? "" : "",
                        bytes,
                        r.TryGetProperty("createdUtc", out var c) ? c.GetString() : null, ""));
                }
                catch { }
            }
        }
        catch { }
        return entries.ToArray();
    }

    internal static QuarantineActionResult RestoreProduction(
        QuarantineEntry entry, CancellationToken token)
    {
        if (entry.Kind == "antivirus")
        {
            var undo = AntivirusScan.UndoProduction(entry.SessionId, token);
            return new(undo.Accepted, undo.State, entry.Name);
        }
        if (entry.Kind == "limpeza")
        {
            if (entry.SessionId.StartsWith("cache-", StringComparison.Ordinal))
            {
                var undo = CacheCleanup.UndoProduction(entry.SessionId, token);
                return new(undo.Accepted && undo.Skipped.Length == 0, undo.State, entry.Name);
            }
            var undo2 = SafeCleanup.UndoProduction(entry.SessionId, token);
            return new(undo2.Accepted && undo2.Skipped.Length == 0, undo2.State, entry.Name);
        }
        return new(false, "tipo-desconhecido", entry.Name);
    }

    // Permanent deletion: explicit consent required, identity rechecked,
    // only manifest-declared content inside the session folder is removed.
    internal static QuarantineActionResult DeleteAntivirus(
        string root, string sessionId, bool consent, CancellationToken token)
    {
        if (!consent) return new(false, "sem-consentimento", "");
        token.ThrowIfCancellationRequested();
        try
        {
            if (sessionId != Path.GetFileName(sessionId) || sessionId.Contains(".."))
                return new(false, "invalido", "");
            var dir = Path.Combine(root, sessionId);
            using var doc = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(dir, ManifestName)));
            var r = doc.RootElement;
            var name = r.GetProperty("name").GetString() ?? "";
            var sha = r.GetProperty("sha256").GetString() ?? "";
            if (name != Path.GetFileName(name)) return new(false, "invalido", name);
            var stored = Path.Combine(dir, name + ".quarentena");
            var actual = Convert.ToHexString(SHA256.HashData(
                File.ReadAllBytes(stored))).ToLowerInvariant();
            if (!string.Equals(actual, sha, StringComparison.OrdinalIgnoreCase))
                return new(false, "divergiu", name);
            File.Delete(stored);
            File.Delete(Path.Combine(dir, ManifestName));
            if (!Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
            return new(true, "excluido-permanente", name);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", ""); }
    }

    internal static QuarantineActionResult DeleteCleanupSession(
        string root, string sessionId, bool consent, CancellationToken token)
    {
        if (!consent) return new(false, "sem-consentimento", "");
        token.ThrowIfCancellationRequested();
        try
        {
            if (sessionId != Path.GetFileName(sessionId) || sessionId.Contains(".."))
                return new(false, "invalido", "");
            var dir = Path.Combine(root, sessionId);
            using var doc = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(dir, ManifestName)));
            var moved = doc.RootElement.GetProperty("moved").EnumerateArray().ToArray();
            var deleted = 0;
            foreach (var item in moved)
            {
                token.ThrowIfCancellationRequested();
                var name = item.GetProperty("name").GetString() ?? "";
                if (name != Path.GetFileName(name)) continue;
                var category = item.TryGetProperty("category", out var c)
                    ? c.GetString() ?? "" : "";
                var path = category.Length > 0 && category == Path.GetFileName(category)
                    ? Path.Combine(dir, category, name)
                    : Path.Combine(dir, name);
                if (File.Exists(path) &&
                    (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0)
                { File.Delete(path); deleted++; }
            }
            File.Delete(Path.Combine(dir, ManifestName));
            foreach (var sub in Directory.GetDirectories(dir))
                if (!Directory.EnumerateFileSystemEntries(sub).Any())
                    Directory.Delete(sub);
            if (!Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
            return new(deleted > 0, deleted > 0 ? "excluido-permanente" : "nada-excluido",
                $"{deleted} arquivo(s)");
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", ""); }
    }

    internal static QuarantineActionResult DeleteProduction(
        QuarantineEntry entry, bool consent, CancellationToken token)
    {
        if (entry.Kind == "antivirus")
        {
            var root = AntivirusScan.ProductionQuarantineRoot();
            return root is null ? new(false, "indisponivel", entry.Name)
                : DeleteAntivirus(root, entry.SessionId, consent, token);
        }
        if (entry.Kind == "limpeza")
        {
            var root = SafeCleanup.ProductionQuarantineRoot();
            return root is null ? new(false, "indisponivel", entry.Name)
                : DeleteCleanupSession(root, entry.SessionId, consent, token);
        }
        return new(false, "tipo-desconhecido", entry.Name);
    }

    internal static string Describe(QuarantineEntry entry) =>
        $"[{(entry.Kind == "antivirus" ? "antivírus" : "limpeza")}] {entry.Name}" +
        (entry.Detail.Length > 0 ? $" · {entry.Detail}" : "") +
        $" · {entry.Bytes} bytes" +
        (entry.QuarantinedUtc is not null ? $" · {entry.QuarantinedUtc[..Math.Min(10, entry.QuarantinedUtc.Length)]}" : "") +
        (entry.OriginalPath.Length > 0 ? $"\n  origem: {entry.OriginalPath}" : "");
}
