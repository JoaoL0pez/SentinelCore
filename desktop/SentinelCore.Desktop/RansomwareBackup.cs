using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-33: optional ransomware protection for user-chosen folders.
// Versioned local snapshots with SHA-256 manifest, bounded retention of
// our own snapshots only, consented restore that preserves replaced files,
// and mass-change / ransom-note detection against the latest snapshot.
// Nothing runs by default, nothing is uploaded, no file is executed and
// the original folder is never modified by backup or verification.
// Complements Defender; a snapshot is not a guarantee against ransomware,
// especially if the backup disk is reachable by the attacker.
internal sealed record BackupFileEntry(string RelativePath, long Bytes, string Sha256);
internal sealed record BackupSnapshotResult(bool Accepted, string State,
    string? SnapshotPath, int Files, long Bytes, bool Truncated, int Pruned);
internal sealed record BackupRestoreResult(bool Accepted, string State,
    int Restored, int Skipped, int Preserved);
internal sealed record BackupChangeResult(bool Accepted, string State,
    int Changed, int Deleted, int Added, bool Suspicious, string[] Signals);

internal static class RansomwareBackup
{
    internal const int MaxFiles = 512;
    internal const int MaxDepth = 8;
    internal const long MaxFileBytes = 256L << 20;
    internal const long MaxTotalBytes = 2L << 30;
    internal const int KeepSnapshots = 5;
    private const string ManifestName = "manifesto-backup.json";

    private static readonly string[] RansomwareExtensions =
        [".locked", ".encrypted", ".crypt", ".crypto", ".ransom", ".enc",
         ".locky", ".cerber", ".zepto", ".odin", ".thor", ".aesir", ".zzzzz"];
    private static readonly string[] RansomNoteNames =
        ["readme_decrypt", "how_to_decrypt", "decrypt_instructions",
         "your_files_are_encrypted", "recuperar_arquivos", "como_descriptografar"];

    internal static string? ProductionBackupRoot()
    {
        try
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            if (string.IsNullOrEmpty(local) || !FileIntegrity.IsLocalPath(local)) return null;
            return Path.Combine(local, "SentinelCore", "BackupRansomware");
        }
        catch { return null; }
    }

    private static string FolderKey(string folder)
    {
        var full = Path.GetFullPath(folder).TrimEnd(
            Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        var name = Path.GetFileName(full);
        if (string.IsNullOrEmpty(name)) name = "pasta";
        foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
        var hash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(full.ToLowerInvariant())))[..8].ToLowerInvariant();
        return $"{name}-{hash}";
    }

    private static string Sha256File(string path)
    {
        using var stream = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(stream)).ToLowerInvariant();
    }

    private static IEnumerable<(string Full, string Relative)> Enumerate(
        string root, CancellationToken token)
    {
        var stack = new Stack<(string Dir, int Depth)>();
        stack.Push((root, 0));
        while (stack.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var (dir, depth) = stack.Pop();
            string[] entries;
            try { entries = Directory.GetFileSystemEntries(dir); }
            catch { continue; }
            Array.Sort(entries, StringComparer.OrdinalIgnoreCase);
            foreach (var entry in entries)
            {
                FileAttributes attrs;
                try { attrs = File.GetAttributes(entry); } catch { continue; }
                if ((attrs & FileAttributes.ReparsePoint) != 0) continue;
                if ((attrs & FileAttributes.Directory) != 0)
                {
                    if (depth < MaxDepth) stack.Push((entry, depth + 1));
                    continue;
                }
                yield return (entry, Path.GetRelativePath(root, entry));
            }
        }
    }

    private static bool SafeRelative(string relative)
    {
        if (string.IsNullOrEmpty(relative) || Path.IsPathRooted(relative)) return false;
        foreach (var part in relative.Split(
            Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar))
            if (part is "" or "." or "..") return false;
        return true;
    }

    internal static BackupSnapshotResult CreateSnapshot(
        string folder, string backupRoot, DateTimeOffset now, CancellationToken token)
    {
        if (!Directory.Exists(folder) || string.IsNullOrEmpty(backupRoot))
            return new(false, "pasta-indisponivel", null, 0, 0, false, 0);
        var fullFolder = Path.GetFullPath(folder);
        var fullRoot = Path.GetFullPath(backupRoot);
        if (fullRoot.StartsWith(fullFolder + Path.DirectorySeparatorChar,
                StringComparison.OrdinalIgnoreCase) ||
            string.Equals(fullRoot, fullFolder, StringComparison.OrdinalIgnoreCase))
            return new(false, "backup-dentro-da-pasta-protegida", null, 0, 0, false, 0);
        var stamp = now.UtcDateTime.ToString("yyyyMMdd-HHmmss");
        var snapshot = Path.Combine(fullRoot, FolderKey(folder), stamp);
        var suffix = 0;
        while (Directory.Exists(snapshot))
            snapshot = Path.Combine(fullRoot, FolderKey(folder), $"{stamp}-{++suffix}");
        try
        {
            Directory.CreateDirectory(snapshot);
            var entries = new List<BackupFileEntry>();
            long total = 0;
            var truncated = false;
            foreach (var (full, relative) in Enumerate(fullFolder, token))
            {
                if (!SafeRelative(relative)) continue;
                long size;
                try { size = new FileInfo(full).Length; } catch { continue; }
                if (size > MaxFileBytes) { truncated = true; continue; }
                if (entries.Count >= MaxFiles || total + size > MaxTotalBytes)
                { truncated = true; break; }
                var dest = Path.Combine(snapshot, relative);
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(full, dest, overwrite: false);
                var hash = Sha256File(dest);
                if (!string.Equals(hash, Sha256File(full), StringComparison.Ordinal))
                { try { File.Delete(dest); } catch { } truncated = true; continue; }
                entries.Add(new BackupFileEntry(relative, size, hash));
                total += size;
            }
            var manifest = new
            {
                schema = 1, source = fullFolder, createdUtc = now.UtcDateTime.ToString("o"),
                truncated, files = entries
            };
            File.WriteAllText(Path.Combine(snapshot, ManifestName),
                JsonSerializer.Serialize(manifest,
                    new JsonSerializerOptions { WriteIndented = true }));
            var pruned = PruneSnapshots(Path.Combine(fullRoot, FolderKey(folder)));
            return new(true, truncated ? "parcial" : "ok", snapshot,
                entries.Count, total, truncated, pruned);
        }
        catch (OperationCanceledException)
        {
            try { Directory.Delete(snapshot, true); } catch { }
            throw;
        }
        catch { return new(false, "falha-ao-criar-backup", null, 0, 0, false, 0); }
    }

    // Retention deletes only our own snapshot directories (with manifest)
    // beyond KeepSnapshots, oldest first. Original files are never touched.
    internal static int PruneSnapshots(string folderBackupDir)
    {
        try
        {
            if (!Directory.Exists(folderBackupDir)) return 0;
            var snapshots = Directory.GetDirectories(folderBackupDir)
                .Where(d => File.Exists(Path.Combine(d, ManifestName)))
                .OrderBy(d => d, StringComparer.OrdinalIgnoreCase).ToArray();
            var pruned = 0;
            foreach (var old in snapshots.Take(Math.Max(0, snapshots.Length - KeepSnapshots)))
            {
                try { Directory.Delete(old, true); pruned++; } catch { }
            }
            return pruned;
        }
        catch { return 0; }
    }

    internal static string? LatestSnapshot(string folder, string backupRoot)
    {
        try
        {
            var dir = Path.Combine(Path.GetFullPath(backupRoot), FolderKey(folder));
            if (!Directory.Exists(dir)) return null;
            return Directory.GetDirectories(dir)
                .Where(d => File.Exists(Path.Combine(d, ManifestName)))
                .OrderByDescending(d => d, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();
        }
        catch { return null; }
    }

    internal static BackupFileEntry[]? ReadManifest(string snapshot)
    {
        try
        {
            using var doc = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(snapshot, ManifestName)));
            if (!doc.RootElement.TryGetProperty("files", out var files) ||
                files.ValueKind != JsonValueKind.Array) return null;
            var entries = new List<BackupFileEntry>();
            foreach (var item in files.EnumerateArray())
            {
                var rel = item.GetProperty("RelativePath").GetString();
                var bytes = item.GetProperty("Bytes").GetInt64();
                var sha = item.GetProperty("Sha256").GetString();
                if (rel is null || sha is null || !SafeRelative(rel) ||
                    sha.Length != 64) return null;
                entries.Add(new BackupFileEntry(rel, bytes, sha.ToLowerInvariant()));
            }
            return [.. entries];
        }
        catch { return null; }
    }

    internal static bool VerifySnapshot(string snapshot, CancellationToken token)
    {
        var entries = ReadManifest(snapshot);
        if (entries is null) return false;
        foreach (var entry in entries)
        {
            token.ThrowIfCancellationRequested();
            var path = Path.Combine(snapshot, entry.RelativePath);
            try
            {
                if (!File.Exists(path) || new FileInfo(path).Length != entry.Bytes ||
                    Sha256File(path) != entry.Sha256) return false;
            }
            catch { return false; }
        }
        return true;
    }

    // Restore requires explicit consent. Differing existing files are first
    // preserved under backupRoot/pre-restore-<stamp>; nothing is deleted.
    internal static BackupRestoreResult RestoreSnapshot(
        string snapshot, string targetFolder, string backupRoot,
        bool consent, DateTimeOffset now, CancellationToken token)
    {
        if (!consent) return new(false, "sem-consentimento", 0, 0, 0);
        var entries = ReadManifest(snapshot);
        if (entries is null) return new(false, "manifesto-invalido", 0, 0, 0);
        if (!VerifySnapshot(snapshot, token))
            return new(false, "backup-divergente", 0, 0, 0);
        var preservedRoot = Path.Combine(Path.GetFullPath(backupRoot),
            "pre-restore-" + now.UtcDateTime.ToString("yyyyMMdd-HHmmss"));
        int restored = 0, skipped = 0, preserved = 0;
        try
        {
            Directory.CreateDirectory(targetFolder);
            foreach (var entry in entries)
            {
                token.ThrowIfCancellationRequested();
                var source = Path.Combine(snapshot, entry.RelativePath);
                var dest = Path.Combine(targetFolder, entry.RelativePath);
                if (File.Exists(dest))
                {
                    if (Sha256File(dest) == entry.Sha256) { skipped++; continue; }
                    var keep = Path.Combine(preservedRoot, entry.RelativePath);
                    Directory.CreateDirectory(Path.GetDirectoryName(keep)!);
                    File.Copy(dest, keep, overwrite: false);
                    preserved++;
                }
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(source, dest, overwrite: true);
                if (Sha256File(dest) != entry.Sha256)
                    return new(false, "restauracao-divergente", restored, skipped, preserved);
                restored++;
            }
            return new(true, "ok", restored, skipped, preserved);
        }
        catch (OperationCanceledException) { throw; }
        catch { return new(false, "falha-ao-restaurar", restored, skipped, preserved); }
    }

    internal static BackupChangeResult CheckChanges(
        string folder, string snapshot, CancellationToken token)
    {
        var entries = ReadManifest(snapshot);
        if (entries is null || !Directory.Exists(folder))
            return new(false, "indisponivel", 0, 0, 0, false, []);
        var known = entries.ToDictionary(e => e.RelativePath, StringComparer.OrdinalIgnoreCase);
        var signals = new List<string>();
        int changed = 0, added = 0;
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var (full, relative) in Enumerate(Path.GetFullPath(folder), token))
        {
            seen.Add(relative);
            var ext = Path.GetExtension(relative).ToLowerInvariant();
            var name = Path.GetFileNameWithoutExtension(relative).ToLowerInvariant();
            if (RansomwareExtensions.Contains(ext))
                signals.Add($"extensao-suspeita:{relative}");
            if (RansomNoteNames.Any(n => name.Contains(n)))
                signals.Add($"nota-de-resgate:{relative}");
            if (!known.TryGetValue(relative, out var entry)) { added++; continue; }
            try
            {
                if (new FileInfo(full).Length != entry.Bytes ||
                    Sha256File(full) != entry.Sha256) changed++;
            }
            catch { changed++; }
        }
        var deleted = known.Keys.Count(k => !seen.Contains(k));
        var mass = entries.Length >= 10 &&
            (changed + deleted) >= Math.Max(10, entries.Length / 2);
        if (mass) signals.Add($"alteracao-em-massa:{changed + deleted}/{entries.Length}");
        return new(true, "ok", changed, deleted, added,
            signals.Count > 0, [.. signals.Take(32)]);
    }

    // DESK-53: external backup destination chosen by the user (external
    // drive or another folder). Snapshots live under a dedicated
    // subfolder so retention only ever prunes our own snapshots there.
    // Same-drive destinations are allowed but declared: they do not
    // protect against that disk failing or being reached by ransomware.
    internal const string ExternalFolderName = "SentinelCore-BackupRansomware";

    internal static string ExternalRoot(string destination) =>
        Path.Combine(Path.GetFullPath(destination), ExternalFolderName);

    internal static (bool Accepted, string State, bool SameDrive) ValidateExternalDestination(
        string folder, string destination)
    {
        try
        {
            if (!Directory.Exists(folder) || !Directory.Exists(destination))
                return (false, "pasta-ou-destino-indisponivel", false);
            var fullFolder = Path.GetFullPath(folder).TrimEnd(
                Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            var root = ExternalRoot(destination);
            if (string.Equals(root, fullFolder, StringComparison.OrdinalIgnoreCase) ||
                root.StartsWith(fullFolder + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase) ||
                fullFolder.StartsWith(root + Path.DirectorySeparatorChar,
                    StringComparison.OrdinalIgnoreCase))
                return (false, "destino-dentro-ou-contendo-a-pasta-protegida", false);
            var sameDrive = string.Equals(Path.GetPathRoot(fullFolder),
                Path.GetPathRoot(root), StringComparison.OrdinalIgnoreCase);
            return (true, sameDrive ? "ok-mesmo-disco" : "ok", sameDrive);
        }
        catch { return (false, "destino-indisponivel", false); }
    }

    internal static BackupSnapshotResult CreateSnapshotExternal(
        string folder, string destination, CancellationToken token)
    {
        var check = ValidateExternalDestination(folder, destination);
        return !check.Accepted
            ? new(false, check.State, null, 0, 0, false, 0)
            : CreateSnapshot(folder, ExternalRoot(destination),
                DateTimeOffset.Now, token);
    }

    internal static string? LatestExternalSnapshot(string folder, string destination)
    {
        var check = ValidateExternalDestination(folder, destination);
        return !check.Accepted ? null
            : LatestSnapshot(folder, ExternalRoot(destination));
    }

    internal static BackupSnapshotResult CreateSnapshotProduction(
        string folder, CancellationToken token)
    {
        var root = ProductionBackupRoot();
        return root is null
            ? new(false, "backup-indisponivel", null, 0, 0, false, 0)
            : CreateSnapshot(folder, root, DateTimeOffset.Now, token);
    }
}
