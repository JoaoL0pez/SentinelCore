using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// Transactional cleanup/quarantine core (post DESK-62 audit front).
// Contract: before ANY file moves, a journal (journal.json) is created
// with CREATE_NEW and flushed to disk inside the fresh session folder,
// binding every planned item to category, relative name, size, base
// kind, pre-move SHA-256 and physical identity (volume + file index).
// The manifest (manifesto.json, schema 2) is only written after the
// moves and records what actually moved, with post-move identity.
// A crash/power loss between move and manifest therefore leaves a
// journal-only session that stays visible and recoverable through the
// same closed-catalog undo validation instead of invisible orphans.
// Moving to quarantine frees no space; only explicit permanent purge
// does, and every result says so with structured per-item outcomes.
internal sealed record CleanupItemOutcome(string Name, string State,
    string Reason, long Bytes);
internal sealed record JournalItem(string Category, string Name, long Bytes,
    string BaseKind, string Sha256, string Identity);
internal sealed record CleanupJournalData(string SessionId, string Scope,
    string CreatedUtc, JournalItem[] Planned);

internal static class CleanupJournal
{
    internal const string JournalName = "journal.json";
    internal const string ManifestName = "manifesto.json";
    // Total quarantine ceiling per root (user and system separately).
    // Per-session limits stay as they were (deep/system 4 GiB, cache and
    // temp far smaller); this cap stops unbounded accumulation across
    // sessions. Refusal is whole-operation and moves nothing.
    internal const long MaxQuarantineBytes = 8L << 30;
    internal const int MaxPlannedItems = 5000;
    private const long MaxJournalBytes = 8L * 1024 * 1024;
    private const int MaxMeasureEntries = 200000;

    [StructLayout(LayoutKind.Sequential)]
    private struct FileHandleInfo
    {
        public uint Attributes, CreationLow, CreationHigh, AccessLow,
            AccessHigh, WriteLow, WriteHigh, Volume, SizeHigh, SizeLow,
            Links, IndexHigh, IndexLow;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(
        SafeFileHandle handle, out FileHandleInfo info);

    // Physical identity of one open file: volume serial + 64-bit file
    // index. Empty when unavailable; callers treat empty as unknown and
    // fall back to SHA-256, never as a match.
    internal static string IdentityOf(SafeFileHandle handle) =>
        GetFileInformationByHandle(handle, out var info)
            ? $"{info.Volume:x8}:{info.IndexHigh:x8}{info.IndexLow:x8}"
            : "";

    internal static bool IsSingleLink(SafeFileHandle handle) =>
        GetFileInformationByHandle(handle, out var info) && info.Links == 1 &&
        (info.Attributes & (uint)FileAttributes.ReparsePoint) == 0 &&
        (info.Attributes & (uint)FileAttributes.Directory) == 0;

    internal static bool IsSingleLinkFile(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open,
                FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return IsSingleLink(stream.SafeFileHandle);
        }
        catch { return false; }
    }

    internal static string IdentityOfFile(string path)
    {
        try
        {
            using var stream = new FileStream(path, FileMode.Open,
                FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            return IdentityOf(stream.SafeFileHandle);
        }
        catch { return ""; }
    }

    // Pre-move capture: hash + identity + single-link proof from one
    // handle opened denying write/delete sharing, so the bytes hashed
    // are the bytes whose identity was recorded. A file another process
    // holds open for writing fails here and is skipped, never forced.
    internal static bool TryCapture(string path, long expectedBytes,
        out string sha256, out string identity)
    {
        sha256 = ""; identity = "";
        try
        {
            using var stream = new FileStream(path, FileMode.Open,
                FileAccess.Read, FileShare.Read);
            if (!IsSingleLink(stream.SafeFileHandle) ||
                stream.Length != expectedBytes) return false;
            identity = IdentityOf(stream.SafeFileHandle);
            sha256 = Convert.ToHexString(SHA256.HashData(stream))
                .ToLowerInvariant();
            return sha256.Length == 64;
        }
        catch { sha256 = ""; identity = ""; return false; }
    }

    // Stored-file verification against journal/manifest binding. Hash is
    // always required; identity is required only when the caller passes
    // the post-move identity recorded in the manifest (a cross-volume
    // move legitimately changes identity, so journal-only recovery
    // binds by hash alone and says so).
    internal static bool VerifyStored(string path, long bytes, string sha256,
        string? identity = null)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length != bytes ||
                (info.Attributes & FileAttributes.ReparsePoint) != 0 ||
                sha256.Length != 64) return false;
            using var stream = new FileStream(path, FileMode.Open,
                FileAccess.Read, FileShare.Read);
            if (!IsSingleLink(stream.SafeFileHandle)) return false;
            if (!string.IsNullOrEmpty(identity) &&
                !string.Equals(IdentityOf(stream.SafeFileHandle), identity,
                    StringComparison.Ordinal)) return false;
            return string.Equals(
                Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant(),
                sha256, StringComparison.OrdinalIgnoreCase);
        }
        catch { return false; }
    }

    internal static bool WritePrepared(string sessionDir, string sessionId,
        string scope, IReadOnlyList<JournalItem> planned)
    {
        try
        {
            if (planned.Count is < 1 or > MaxPlannedItems) return false;
            var journal = new
            {
                schema = 1, sessionId,
                createdUtc = DateTimeOffset.UtcNow.ToString("o"), scope,
                state = "preparado",
                planned = planned.Select(p => new
                {
                    category = p.Category, name = p.Name, bytes = p.Bytes,
                    baseKind = p.BaseKind, sha256 = p.Sha256,
                    identity = p.Identity
                }).ToArray()
            };
            var bytes = new UTF8Encoding(false).GetBytes(
                JsonSerializer.Serialize(journal,
                    new JsonSerializerOptions { WriteIndented = true }));
            // CREATE_NEW: a planted journal name (symlink included) is
            // refused instead of followed, exactly like the manifest.
            using var stream = new FileStream(
                Path.Combine(sessionDir, JournalName), FileMode.CreateNew,
                FileAccess.Write, FileShare.None);
            stream.Write(bytes, 0, bytes.Length);
            stream.Flush(flushToDisk: true);
            return true;
        }
        catch { return false; }
    }

    // Strict journal read: bounded size, single-link regular file, exact
    // schema/session/scope shape, bounded plan, hex hashes, no duplicate
    // category+name. Anything else is not a journal and recovers nothing.
    internal static CleanupJournalData? TryRead(string sessionDir,
        string expectedSessionId)
    {
        try
        {
            var path = Path.Combine(sessionDir, JournalName);
            var info = new FileInfo(path);
            if (!info.Exists || info.Length is < 2 or > MaxJournalBytes ||
                (info.Attributes & FileAttributes.ReparsePoint) != 0 ||
                !IsSingleLinkFile(path)) return null;
            using var doc = JsonDocument.Parse(File.ReadAllText(path));
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("schema", out var schema) ||
                schema.ValueKind != JsonValueKind.Number ||
                schema.GetInt32() != 1 ||
                (root.TryGetProperty("sessionId", out var sid)
                    ? sid.GetString() : null) != expectedSessionId ||
                (root.TryGetProperty("state", out var state)
                    ? state.GetString() : null) != "preparado")
                return null;
            var scope = root.TryGetProperty("scope", out var sc)
                ? sc.GetString() ?? "" : "";
            if (scope.Length is < 1 or > 64) return null;
            var created = root.TryGetProperty("createdUtc", out var c)
                ? c.GetString() : null;
            var planned = new List<JournalItem>();
            long total = 0;
            foreach (var item in root.GetProperty("planned").EnumerateArray())
            {
                var category = item.GetProperty("category").GetString() ?? "";
                var name = item.GetProperty("name").GetString() ?? "";
                var bytes = item.GetProperty("bytes").GetInt64();
                var baseKind = item.TryGetProperty("baseKind", out var b)
                    ? b.GetString() ?? "" : "";
                var sha = item.TryGetProperty("sha256", out var h)
                    ? h.GetString() ?? "" : "";
                var identity = item.TryGetProperty("identity", out var id)
                    ? id.GetString() ?? "" : "";
                if (bytes < 0 || sha.Length != 64 || !sha.All(Uri.IsHexDigit) ||
                    name.Length == 0 || planned.Count >= MaxPlannedItems)
                    return null;
                total += bytes;
                if (total < 0) return null;
                planned.Add(new(category, name, bytes, baseKind, sha, identity));
            }
            if (planned.Count == 0 ||
                planned.Select(p => p.Category + "|" + p.Name)
                    .Distinct(StringComparer.OrdinalIgnoreCase).Count() !=
                    planned.Count)
                return null;
            return new(expectedSessionId, scope, created ?? "",
                planned.ToArray());
        }
        catch { return null; }
    }

    internal sealed record QuarantineMeasure(long Bytes, int Sessions,
        bool Truncated);

    // Bounded accounting of one quarantine root. Reparse directories are
    // never followed; when the entry budget is exhausted the measure is
    // declared truncated (unknown), never presented as an exact total.
    internal static QuarantineMeasure Measure(string root)
    {
        long bytes = 0; var sessions = 0; var entries = 0;
        var truncated = false;
        try
        {
            if (!Directory.Exists(root) ||
                (File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                return new(0, 0, false);
            var stack = new Stack<string>();
            foreach (var dir in Directory.GetDirectories(root))
            {
                sessions++;
                stack.Push(dir);
            }
            foreach (var file in Directory.GetFiles(root))
            {
                entries++;
                try { bytes += new FileInfo(file).Length; } catch { }
            }
            while (stack.Count > 0)
            {
                if (entries >= MaxMeasureEntries) { truncated = true; break; }
                var dir = stack.Pop();
                FileSystemInfo[] items;
                try
                {
                    if ((File.GetAttributes(dir) &
                         FileAttributes.ReparsePoint) != 0) continue;
                    items = new DirectoryInfo(dir).GetFileSystemInfos();
                }
                catch { continue; }
                foreach (var item in items)
                {
                    if (++entries > MaxMeasureEntries)
                    { truncated = true; break; }
                    if ((item.Attributes & FileAttributes.ReparsePoint) != 0)
                        continue;
                    if (item is DirectoryInfo sub) stack.Push(sub.FullName);
                    else if (item is FileInfo file)
                    {
                        try { bytes += file.Length; } catch { }
                    }
                }
            }
        }
        catch { truncated = true; }
        return new(bytes, sessions, truncated);
    }

    // Whole-operation quota gate, checked before the session is created
    // and before anything moves. Unknown (truncated) accounting refuses:
    // a ceiling that cannot be measured is not silently waived.
    internal static bool QuotaAllows(string quarantineRoot, long plannedBytes,
        out QuarantineMeasure measure)
    {
        measure = Measure(quarantineRoot);
        return plannedBytes >= 0 && !measure.Truncated &&
            measure.Bytes + plannedBytes <= MaxQuarantineBytes;
    }

    // Structured, honest outcome text shared by the windows: moved vs
    // refused with reasons, bytes now in quarantine, and the explicit
    // fact that quarantine frees zero bytes until permanent purge.
    internal static string DescribeOutcome(string state, int moved,
        int skipped, long movedBytes, CleanupItemOutcome[]? details,
        string? sessionId)
    {
        var text = $"Resultado {state}: {moved} movido(s) para quarentena " +
            $"({movedBytes} bytes), {skipped} recusado(s)/ignorado(s). " +
            "Espaço liberado agora: 0 bytes — a quarentena guarda os " +
            "arquivos; o espaço só é liberado na exclusão permanente " +
            "confirmada.";
        if (sessionId is not null)
            text += $" Sessão: {sessionId} (Desfazer disponível).";
        if (details is { Length: > 0 })
        {
            var refused = details.Where(d => d.State != "movido")
                .Take(10).ToArray();
            if (refused.Length > 0)
                text += "\nRecusas: " + string.Join("; ", refused.Select(
                    d => $"{d.Name} ({d.Reason})")) +
                    (details.Count(d => d.State != "movido") > refused.Length
                        ? "; …" : "");
        }
        return text;
    }
}
