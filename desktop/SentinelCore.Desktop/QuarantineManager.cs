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
    string Detail, long Bytes, string? QuarantinedUtc, string OriginalPath,
    string State = "pronta", bool Restorable = true);
internal sealed record QuarantineActionResult(bool Accepted, string State, string Name,
    int Deleted = 0, int Skipped = 0, long FreedBytes = 0);
// Honest listing: the entry list stays bounded (MaxEntries) but the
// totals never silently hide sessions beyond the bound, interrupted
// journal-only sessions, or orphan folders without any binding file.
internal sealed record QuarantineListing(QuarantineEntry[] Entries,
    int TotalSessions, bool Truncated, long TotalBytes,
    int InterruptedSessions, int OrphanSessions);

internal static class QuarantineManager
{
    internal const int MaxEntries = 512;
    private const string ManifestName = "manifesto.json";

    internal static QuarantineListing ListProductionDetailed()
    {
        var entries = new List<QuarantineEntry>();
        var totalSessions = 0; long totalBytes = 0;
        var interrupted = 0; var orphans = 0;
        void Merge(QuarantineListing part)
        {
            entries.AddRange(part.Entries);
            totalSessions += part.TotalSessions;
            totalBytes += part.TotalBytes;
            interrupted += part.InterruptedSessions;
            orphans += part.OrphanSessions;
        }
        var antivirus = AntivirusScan.ProductionQuarantineRoot();
        if (antivirus is not null) Merge(ListAntivirusDetailed(antivirus));
        var cleanup = SafeCleanup.ProductionQuarantineRoot();
        if (cleanup is not null) Merge(ListCleanupDetailed(cleanup));
        var system = DeepCleanup.SystemQuarantineRoot();
        if (system is not null) Merge(ListCleanupDetailed(system));
        var shown = entries.Take(MaxEntries).ToArray();
        return new(shown, totalSessions, totalSessions > shown.Length,
            totalBytes, interrupted, orphans);
    }

    internal static QuarantineEntry[] ListProduction() =>
        ListProductionDetailed().Entries;

    internal static QuarantineListing ListAntivirusDetailed(string root)
    {
        var entries = new List<QuarantineEntry>();
        var total = 0; long bytes = 0;
        try
        {
            if (!Directory.Exists(root)) return new([], 0, false, 0, 0, 0);
            foreach (var dir in Directory.GetDirectories(root)
                         .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
            {
                total++;
                try
                {
                    using var doc = JsonDocument.Parse(
                        File.ReadAllText(Path.Combine(dir, ManifestName)));
                    var r = doc.RootElement;
                    var name = r.GetProperty("name").GetString() ?? "";
                    var stored = Path.Combine(dir, name + ".quarentena");
                    if (name != Path.GetFileName(name) || !File.Exists(stored)) continue;
                    var length = new FileInfo(stored).Length;
                    bytes += length;
                    if (entries.Count < MaxEntries)
                        entries.Add(new("antivirus", Path.GetFileName(dir), name,
                            r.TryGetProperty("verdict", out var v) ? v.GetString() ?? "" : "",
                            length,
                            r.TryGetProperty("quarantinedUtc", out var q) ? q.GetString() : null,
                            r.TryGetProperty("originalPath", out var o) ? o.GetString() ?? "" : ""));
                }
                catch { /* manifest unreadable: counted, never touched */ }
            }
        }
        catch { }
        return new(entries.ToArray(), total, total > entries.Count, bytes, 0, 0);
    }

    internal static QuarantineEntry[] ListAntivirus(string root) =>
        ListAntivirusDetailed(root).Entries;

    // Cleanup listing across every session state:
    // - pronta: manifest (+ journal agreeing) — restorable;
    // - interrompida: journal only (crash after journal/moves) —
    //   restorable through the same closed-catalog undo;
    // - legada: system schema-1 / legacy-id session — purge only,
    //   never restored elevated;
    // - divergente: journal and manifest disagree — visible, not
    //   restorable, purge only after explicit consent re-verifies;
    // - orfa: files with neither manifest nor journal — visible with
    //   measured bytes, never restorable, never auto-deleted.
    internal static QuarantineListing ListCleanupDetailed(string root)
    {
        var entries = new List<QuarantineEntry>();
        var total = 0; long totalBytes = 0;
        var interrupted = 0; var orphans = 0;
        try
        {
            if (!Directory.Exists(root)) return new([], 0, false, 0, 0, 0);
            foreach (var dir in Directory.GetDirectories(root)
                         .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase))
            {
                var sessionId = Path.GetFileName(dir);
                try
                {
                    if ((File.GetAttributes(dir) &
                         FileAttributes.ReparsePoint) != 0) continue;
                    var manifestPath = Path.Combine(dir, ManifestName);
                    var journal = CleanupJournal.TryRead(dir, sessionId);
                    if (!File.Exists(manifestPath) && journal is null)
                    {
                        var measure = CleanupJournal.Measure(dir);
                        if (measure.Bytes == 0 &&
                            !Directory.EnumerateFileSystemEntries(dir).Any())
                            continue;
                        total++; orphans++; totalBytes += measure.Bytes;
                        if (entries.Count < MaxEntries)
                            entries.Add(new("limpeza", sessionId,
                                "Sessão sem manifesto nem journal (órfã)",
                                "sem-vinculo", measure.Bytes, null, "",
                                "orfa", false));
                        continue;
                    }
                    total++;
                    var isSystem = sessionId.StartsWith("system-",
                        StringComparison.Ordinal);
                    if (!File.Exists(manifestPath) && journal is not null)
                    {
                        interrupted++;
                        var present = journal.Planned.Where(plan =>
                            File.Exists(Path.Combine(dir, plan.Category,
                                plan.Name))).ToArray();
                        var bytes = present.Sum(x => x.Bytes);
                        totalBytes += bytes;
                        if (entries.Count < MaxEntries)
                            entries.Add(new("limpeza", sessionId,
                                $"{present.Length} arquivo(s) de limpeza " +
                                "(sessão interrompida, recuperável)",
                                journal.Scope, bytes,
                                journal.CreatedUtc.Length > 0
                                    ? journal.CreatedUtc : null, "",
                                "interrompida", true));
                        continue;
                    }
                    using var doc = JsonDocument.Parse(
                        File.ReadAllText(manifestPath));
                    var r = doc.RootElement;
                    var moved = r.GetProperty("moved").EnumerateArray().ToArray();
                    var schema = r.TryGetProperty("schema", out var sc) &&
                        sc.ValueKind == JsonValueKind.Number
                        ? sc.GetInt32() : 1;
                    var bytes2 = moved.Sum(m => m.GetProperty("bytes").GetInt64());
                    totalBytes += bytes2;
                    var legacy = isSystem && (schema != 2 ||
                        DeepCleanup.ValidLegacySystemSessionId(sessionId));
                    var diverged = journal is not null && moved.Any(m =>
                        !journal.Planned.Any(plan =>
                            plan.Category ==
                                (m.TryGetProperty("category", out var c)
                                    ? c.GetString() ?? "" : "") &&
                            plan.Name ==
                                (m.GetProperty("name").GetString() ?? "") &&
                            plan.Bytes == m.GetProperty("bytes").GetInt64() &&
                            string.Equals(plan.Sha256,
                                m.TryGetProperty("sha256", out var h)
                                    ? h.GetString() ?? "" : "",
                                StringComparison.OrdinalIgnoreCase)));
                    var state = legacy ? "legada"
                        : diverged ? "divergente" : "pronta";
                    if (entries.Count < MaxEntries)
                        entries.Add(new("limpeza", sessionId,
                            $"{moved.Length} arquivo(s) de limpeza" +
                            (legacy ? " (legada: só expurgo elevado)" : "") +
                            (diverged ? " (journal divergiu)" : ""),
                            r.TryGetProperty("scope", out var s2)
                                ? s2.GetString() ?? "" : "",
                            bytes2,
                            r.TryGetProperty("createdUtc", out var c2)
                                ? c2.GetString() : null, "",
                            state, state == "pronta"));
                }
                catch { /* unreadable session: counted above when known */ }
            }
        }
        catch { }
        return new(entries.ToArray(), total, total > entries.Count,
            totalBytes, interrupted, orphans);
    }

    internal static QuarantineEntry[] ListCleanup(string root) =>
        ListCleanupDetailed(root).Entries;

    internal static QuarantineActionResult RestoreProduction(
        QuarantineEntry entry, CancellationToken token)
    {
        if (!entry.Restorable)
            return new(false,
                entry.State == "legada" ? "legada-so-expurgo"
                : entry.State == "orfa" ? "orfa-sem-vinculo"
                : "nao-restauravel", entry.Name);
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
            if (entry.SessionId.StartsWith("deep-", StringComparison.Ordinal) ||
                entry.SessionId.StartsWith("system-", StringComparison.Ordinal))
            {
                var deep = entry.SessionId.StartsWith("system-", StringComparison.Ordinal)
                    ? DeepCleanup.LaunchSystemUndoElevated(entry.SessionId)
                    : DeepCleanup.UndoProduction(entry.SessionId, token);
                return new(deep.Accepted && deep.Skipped == 0, deep.State, entry.Name);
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
            var freed = new FileInfo(stored).Length;
            File.Delete(stored);
            File.Delete(Path.Combine(dir, ManifestName));
            if (!Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
            return new(true, "excluido-permanente", name, 1, 0, freed);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", ""); }
    }

    // User-level cleanup purge. Schema-2/journal items are hash-verified
    // before deletion; the manifest/journal are removed only when every
    // listed file is gone, and unlisted extra files are preserved and
    // declared (parcial) instead of being orphaned invisibly.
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
            if (!Directory.Exists(dir) ||
                DeepCleanup.HasReparseComponent(dir))
                return new(false, "indisponivel", "");
            var journal = CleanupJournal.TryRead(dir, sessionId);
            var manifestPath = Path.Combine(dir, ManifestName);
            var hasManifest = File.Exists(manifestPath);
            if (!hasManifest && journal is null)
                return new(false, "sem-manifesto", "");
            var raw = new List<(string Category, string Name, long Bytes,
                string Sha256)>();
            var schema = 2;
            if (hasManifest)
            {
                using var doc = JsonDocument.Parse(
                    File.ReadAllText(manifestPath));
                var rootEl = doc.RootElement;
                schema = rootEl.TryGetProperty("schema", out var sc) &&
                    sc.ValueKind == JsonValueKind.Number ? sc.GetInt32() : 1;
                foreach (var item in rootEl.GetProperty("moved")
                             .EnumerateArray())
                    raw.Add((
                        item.TryGetProperty("category", out var c)
                            ? c.GetString() ?? "" : "",
                        item.GetProperty("name").GetString() ?? "",
                        item.GetProperty("bytes").GetInt64(),
                        item.TryGetProperty("sha256", out var h)
                            ? h.GetString() ?? "" : ""));
            }
            else
            {
                foreach (var plan in journal!.Planned)
                    if (File.Exists(Path.Combine(dir, plan.Category,
                            plan.Name)))
                        raw.Add((plan.Category, plan.Name, plan.Bytes,
                            plan.Sha256));
            }
            var deleted = 0; var skipped = 0; long freed = 0;
            var listed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (category, name, bytes, sha) in raw)
            {
                token.ThrowIfCancellationRequested();
                if (name.Contains("..") || Path.IsPathRooted(name) ||
                    (category.Length > 0 &&
                     category != Path.GetFileName(category)))
                { skipped++; continue; }
                var relative = category.Length > 0
                    ? Path.Combine(category, name) : name;
                listed.Add(relative);
                var path = Path.Combine(dir, relative);
                if (!File.Exists(path)) { skipped++; continue; }
                var ok = (File.GetAttributes(path) &
                          FileAttributes.ReparsePoint) == 0 &&
                    (schema == 2 || !hasManifest
                        ? sha.Length == 64 &&
                          CleanupJournal.VerifyStored(path, bytes, sha)
                        : new FileInfo(path).Length == bytes &&
                          CleanupJournal.IsSingleLinkFile(path));
                if (!ok) { skipped++; continue; }
                File.Delete(path);
                deleted++; freed += bytes;
            }
            var extras = Directory.EnumerateFiles(dir, "*",
                    SearchOption.AllDirectories)
                .Select(f => Path.GetRelativePath(dir, f))
                .Where(f => f != ManifestName &&
                            f != CleanupJournal.JournalName &&
                            !listed.Contains(f))
                .ToArray();
            if (skipped > 0 || extras.Length > 0)
                return new(false, "parcial", $"{deleted} arquivo(s)",
                    deleted, skipped + extras.Length, freed);
            if (hasManifest) File.Delete(manifestPath);
            if (journal is not null)
                File.Delete(Path.Combine(dir, CleanupJournal.JournalName));
            foreach (var sub in Directory.GetDirectories(dir, "*",
                         SearchOption.AllDirectories)
                         .OrderByDescending(d => d.Length))
                if (!Directory.EnumerateFileSystemEntries(sub).Any() &&
                    (File.GetAttributes(sub) &
                     FileAttributes.ReparsePoint) == 0)
                    Directory.Delete(sub);
            if (!Directory.EnumerateFileSystemEntries(dir).Any())
                Directory.Delete(dir);
            return new(deleted > 0,
                deleted > 0 ? "excluido-permanente" : "nada-excluido",
                $"{deleted} arquivo(s)", deleted, 0, freed);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "indisponivel", ""); }
    }

    internal static QuarantineActionResult DeleteProduction(
        QuarantineEntry entry, bool consent, CancellationToken token)
    {
        if (!consent) return new(false, "sem-consentimento", entry.Name);
        if (entry.Kind == "antivirus")
        {
            var root = AntivirusScan.ProductionQuarantineRoot();
            return root is null ? new(false, "indisponivel", entry.Name)
                : DeleteAntivirus(root, entry.SessionId, consent, token);
        }
        if (entry.Kind == "limpeza")
        {
            // System sessions (including legacy) are purged only by the
            // explicit elevated helper after UAC; the non-elevated UI
            // never deletes inside the protected ProgramData tree.
            if (entry.SessionId.StartsWith("system-", StringComparison.Ordinal))
            {
                var purge = DeepCleanup.LaunchSystemPurgeElevated(
                    entry.SessionId);
                return new(purge.Accepted, purge.State, entry.Name,
                    purge.Deleted, purge.Skipped, purge.FreedBytes);
            }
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
        (entry.State != "pronta" ? $" · estado: {entry.State}" : "") +
        (entry.QuarantinedUtc is not null ? $" · {entry.QuarantinedUtc[..Math.Min(10, entry.QuarantinedUtc.Length)]}" : "") +
        (entry.OriginalPath.Length > 0 ? $"\n  origem: {entry.OriginalPath}" : "");
}

internal static class QuarantineRetention
{
    // DESK-54: retention is explicit and consent-based. Moving to
    // quarantine on the same volume does not free space; only this
    // permanent deletion (or the manager) actually releases it.
    internal static QuarantineEntry[] OlderThan(int days, DateTimeOffset now) =>
        QuarantineManager.ListProduction().Where(e =>
            e.State == "pronta" &&
            DateTimeOffset.TryParse(e.QuarantinedUtc, out var created) &&
            created <= now.AddDays(-days)).ToArray();

    internal static (int Deleted, long Bytes) DeleteOlderThan(
        int days, bool consent, CancellationToken token)
    {
        if (!consent || days is < 1 or > 3650) return (0, 0);
        var deleted = 0; long bytes = 0;
        foreach (var entry in OlderThan(days, DateTimeOffset.UtcNow))
        {
            token.ThrowIfCancellationRequested();
            var result = QuarantineManager.DeleteProduction(entry, true, token);
            if (result.Accepted) { deleted++; bytes += entry.Bytes; }
        }
        return (deleted, bytes);
    }
}
