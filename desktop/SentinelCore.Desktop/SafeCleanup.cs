using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-24: first real cleanup, deliberately narrow and reversible.
// Scope: only current-user Temp, first level, .tmp/.temp, created and
// modified at least 7 days ago (MaintenanceRead.Classify), physically
// rechecked selection (<=32 files, <=64 MiB). Nothing is deleted:
// files are moved to a per-session quarantine folder with a manifest,
// and Undo moves them back. Personal folders, Windows Temp, subfolders,
// recent files and every other category stay out of scope.
internal sealed record SafeCleanupItem(string Name, long Bytes);
internal sealed record SafeCleanupResult(bool Accepted, string State, string? QuarantineId,
    SafeCleanupItem[] Moved, SafeCleanupItem[] Skipped, long MovedBytes);
internal sealed record SafeCleanupUndoResult(bool Accepted, string State,
    SafeCleanupItem[] Restored, SafeCleanupItem[] Skipped);

internal static class SafeCleanup
{
    internal const string QuarantineFolderName = "QuarentenaLimpeza";
    private const string ManifestName = "manifesto.json";

    internal static string? ProductionTempRoot()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return MaintenanceRead.RootFromKnownFolder(local);
        }
        catch { return null; }
    }

    internal static string? ProductionQuarantineRoot()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(local) || !FileIntegrity.IsLocalPath(local)) return null;
            var root = Path.Combine(local, "SentinelCore", QuarantineFolderName);
            return FileIntegrity.IsLocalPath(root) ? root : null;
        }
        catch { return null; }
    }

    // Production entry: fixed roots only, never renderer-supplied paths.
    internal static SafeCleanupResult ExecuteProduction(IReadOnlyList<TemporaryReviewRow> rows,
        CancellationToken token)
    {
        var temp = ProductionTempRoot();
        var quarantine = ProductionQuarantineRoot();
        if (temp is null || quarantine is null || !MaintenancePhysicalSelection.Check(rows, token))
            return new(false, "indisponivel", null, [], [], 0);
        return Execute(temp, quarantine, rows, DateTimeOffset.UtcNow, token);
    }

    internal static SafeCleanupUndoResult UndoProduction(string sessionId, CancellationToken token)
    {
        var temp = ProductionTempRoot();
        var quarantine = ProductionQuarantineRoot();
        if (temp is null || quarantine is null)
            return new(false, "indisponivel", [], []);
        return Undo(temp, quarantine, sessionId, token);
    }

    private static bool SafeName(string name) =>
        !string.IsNullOrEmpty(name) && name == Path.GetFileName(name) &&
        name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
        (name.EndsWith(".tmp", StringComparison.OrdinalIgnoreCase) ||
         name.EndsWith(".temp", StringComparison.OrdinalIgnoreCase));

    internal static SafeCleanupResult Execute(string tempRoot, string quarantineRoot,
        IReadOnlyList<TemporaryReviewRow> rows, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!MaintenancePhysicalSelection.Eligible(rows) ||
            rows.Any(r => !SafeName(r.Name)) ||
            rows.Select(r => r.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != rows.Count)
            return new(false, "selecao-invalida", null, [], [], 0);
        try { FileIntegrity.CheckDirectoryPath(tempRoot, token); }
        catch { return new(false, "indisponivel", null, [], [], 0); }

        var sessionId = now.UtcDateTime.ToString("yyyyMMddHHmmss") + "-" +
            Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var moved = new List<SafeCleanupItem>();
        var skipped = new List<SafeCleanupItem>();
        try
        {
            Directory.CreateDirectory(sessionDir);
            foreach (var row in rows)
            {
                token.ThrowIfCancellationRequested();
                var item = new SafeCleanupItem(row.Name, row.LogicalBytes);
                var source = Path.Combine(tempRoot, row.Name);
                var target = Path.Combine(sessionDir, row.Name);
                try
                {
                    var info = new FileInfo(source);
                    if (!info.Exists || File.Exists(target) ||
                        MaintenanceRead.Classify(row.Name, info.Attributes, now,
                            info.CreationTimeUtc, info.LastWriteTimeUtc) != TemporaryEntryState.EligibleMetadata ||
                        info.Length != row.LogicalBytes ||
                        (info.Attributes & FileAttributes.ReparsePoint) != 0)
                    { skipped.Add(item); continue; }
                    File.Move(source, target);
                    // Verify the moved file kept its size; otherwise try to put it back.
                    var movedInfo = new FileInfo(target);
                    if (!movedInfo.Exists || movedInfo.Length != row.LogicalBytes)
                    {
                        try { if (movedInfo.Exists && !File.Exists(source)) File.Move(target, source); } catch { }
                        skipped.Add(item); continue;
                    }
                    moved.Add(item);
                }
                catch (OperationCanceledException) { throw; }
                catch { skipped.Add(item); }
            }
            var manifest = new
            {
                sessionId,
                createdUtc = now.ToString("o"),
                scope = "current-user-temp-first-level",
                reversible = true,
                moved = moved.Select(m => new { name = m.Name, bytes = m.Bytes }).ToArray(),
                skipped = skipped.Select(m => new { name = m.Name, bytes = m.Bytes }).ToArray()
            };
            File.WriteAllText(Path.Combine(sessionDir, ManifestName),
                JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }),
                new UTF8Encoding(false));
        }
        catch (OperationCanceledException)
        {
            return new(moved.Count > 0, "cancelado", sessionId, moved.ToArray(), skipped.ToArray(),
                moved.Sum(m => m.Bytes));
        }
        catch
        {
            return new(false, "indisponivel", sessionId, moved.ToArray(), skipped.ToArray(),
                moved.Sum(m => m.Bytes));
        }
        return new(true, moved.Count == rows.Count ? "concluido" : "parcial", sessionId,
            moved.ToArray(), skipped.ToArray(), moved.Sum(m => m.Bytes));
    }

    internal static SafeCleanupUndoResult Undo(string tempRoot, string quarantineRoot,
        string sessionId, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (string.IsNullOrEmpty(sessionId) || sessionId != Path.GetFileName(sessionId) ||
            sessionId.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            return new(false, "sessao-invalida", [], []);
        var sessionDir = Path.Combine(quarantineRoot, sessionId);
        var manifestPath = Path.Combine(sessionDir, ManifestName);
        if (!Directory.Exists(sessionDir) || !File.Exists(manifestPath))
            return new(false, "indisponivel", [], []);
        List<SafeCleanupItem> items;
        try
        {
            using var doc = JsonDocument.Parse(File.ReadAllText(manifestPath));
            items = doc.RootElement.GetProperty("moved").EnumerateArray()
                .Select(e => new SafeCleanupItem(e.GetProperty("name").GetString() ?? "",
                    e.GetProperty("bytes").GetInt64())).ToList();
        }
        catch { return new(false, "manifesto-invalido", [], []); }
        var restored = new List<SafeCleanupItem>();
        var skipped = new List<SafeCleanupItem>();
        foreach (var item in items)
        {
            token.ThrowIfCancellationRequested();
            if (!SafeName(item.Name)) { skipped.Add(item); continue; }
            var source = Path.Combine(sessionDir, item.Name);
            var target = Path.Combine(tempRoot, item.Name);
            try
            {
                var info = new FileInfo(source);
                if (!info.Exists || File.Exists(target) || info.Length != item.Bytes ||
                    (info.Attributes & FileAttributes.ReparsePoint) != 0)
                { skipped.Add(item); continue; }
                File.Move(source, target);
                restored.Add(item);
            }
            catch (OperationCanceledException) { throw; }
            catch { skipped.Add(item); }
        }
        return new(true, skipped.Count == 0 ? "concluido" : "parcial",
            restored.ToArray(), skipped.ToArray());
    }
}
