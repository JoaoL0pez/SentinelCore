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
// DESK-65: one choosable backup version. Id is the snapshot directory
// name (closed stamp format), never a path from the page; Complete is
// false for partial/truncated snapshots, declared as such.
internal sealed record BackupVersionInfo(string Id, string Path,
    DateTimeOffset? CreatedUtc, bool Complete, int Files, long Bytes);

internal static class RansomwareBackup
{
    internal const int MaxFiles = 512;
    internal const int MaxDepth = 8;
    internal const long MaxFileBytes = 256L << 20;
    internal const long MaxTotalBytes = 2L << 30;
    internal const int KeepSnapshots = 5;
    internal const int KeepPartialSnapshots = 1;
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
            var pruned = PruneSnapshots(Path.Combine(fullRoot, FolderKey(folder)), truncated);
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

    // DESK-65 retention: complete and partial snapshots are retained
    // independently. A partial snapshot NEVER prunes a complete one:
    // when the newest snapshot is partial, only older partials beyond
    // KeepPartialSnapshots are removed. Creating a complete snapshot
    // prunes complete ones beyond KeepSnapshots and partials beyond
    // KeepPartialSnapshots. Directories without a readable manifest
    // are unknown and never deleted by retention.
    internal static int PruneSnapshots(string folderBackupDir,
        bool newestIsPartial = false)
    {
        try
        {
            if (!Directory.Exists(folderBackupDir)) return 0;
            var versions = Directory.GetDirectories(folderBackupDir)
                .Select(d => (Dir: d, Info: ReadManifestInfo(d)))
                .Where(v => v.Info is not null)
                .OrderByDescending(v => v.Dir, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            var complete = versions.Where(v => v.Info!.Complete).ToArray();
            var partial = versions.Where(v => !v.Info!.Complete).ToArray();
            var doomed = new List<string>();
            if (!newestIsPartial)
                doomed.AddRange(complete.Skip(KeepSnapshots).Select(v => v.Dir));
            doomed.AddRange(partial.Skip(KeepPartialSnapshots).Select(v => v.Dir));
            var pruned = 0;
            foreach (var old in doomed)
            {
                try { Directory.Delete(old, true); pruned++; } catch { }
            }
            return pruned;
        }
        catch { return 0; }
    }

    // Manifest metadata for version listing/retention. Invalid or
    // unreadable manifest returns null (unknown, never trusted).
    internal static BackupVersionInfo? ReadManifestInfo(string snapshot)
    {
        try
        {
            using var doc = JsonDocument.Parse(
                File.ReadAllText(Path.Combine(snapshot, ManifestName)));
            var rootEl = doc.RootElement;
            if (!rootEl.TryGetProperty("files", out var files) ||
                files.ValueKind != JsonValueKind.Array) return null;
            var truncated = rootEl.TryGetProperty("truncated", out var tr) &&
                tr.ValueKind == JsonValueKind.True;
            DateTimeOffset? created = null;
            if (rootEl.TryGetProperty("createdUtc", out var cu) &&
                cu.ValueKind == JsonValueKind.String &&
                DateTimeOffset.TryParse(cu.GetString(), out var parsed))
                created = parsed;
            long bytes = 0;
            foreach (var item in files.EnumerateArray())
                bytes += item.GetProperty("Bytes").GetInt64();
            return new BackupVersionInfo(Path.GetFileName(snapshot), snapshot,
                created, !truncated, files.GetArrayLength(), bytes);
        }
        catch { return null; }
    }

    // DESK-65: choosable versions, newest first, capped and declared
    // by the caller when the cap is hit. Unknown-manifest directories
    // are not offered as versions.
    internal const int MaxListedVersions = 50;
    internal static BackupVersionInfo[] ListVersions(string folder, string backupRoot)
    {
        try
        {
            var dir = Path.Combine(Path.GetFullPath(backupRoot), FolderKey(folder));
            if (!Directory.Exists(dir)) return [];
            return Directory.GetDirectories(dir)
                .Select(ReadManifestInfo)
                .Where(v => v is not null)
                .Select(v => v!)
                .OrderByDescending(v => v.Id, StringComparer.OrdinalIgnoreCase)
                .Take(MaxListedVersions)
                .ToArray();
        }
        catch { return []; }
    }

    // Version ids are closed stamp names; anything else (paths,
    // traversal, separators) is refused before touching the disk.
    internal static bool IsVersionId(string? id)
    {
        if (string.IsNullOrEmpty(id) || id.Length < 15 || id.Length > 24)
            return false;
        var parts = id.Split('-');
        if (parts.Length is < 2 or > 3) return false;
        if (parts[0].Length != 8 || parts[1].Length != 6) return false;
        if (!parts[0].All(char.IsAsciiDigit) || !parts[1].All(char.IsAsciiDigit))
            return false;
        return parts.Length == 2 ||
            (parts[2].Length <= 4 && parts[2].All(char.IsAsciiDigit));
    }

    internal static BackupVersionInfo? ResolveVersion(
        string folder, string backupRoot, string? versionId)
    {
        if (!IsVersionId(versionId)) return null;
        try
        {
            var dir = Path.Combine(Path.GetFullPath(backupRoot), FolderKey(folder));
            var snapshot = Path.Combine(dir, versionId!);
            if (!Directory.Exists(snapshot)) return null;
            return ReadManifestInfo(snapshot);
        }
        catch { return null; }
    }

    // Restore a chosen version (not only the latest). Same consent,
    // verification and preserve-current rules as RestoreSnapshot;
    // partial versions restore what they contain and are declared.
    internal static BackupRestoreResult RestoreVersion(
        string folder, string backupRoot, string? versionId,
        bool consent, DateTimeOffset now, CancellationToken token)
    {
        if (!consent) return new(false, "sem-consentimento", 0, 0, 0);
        var version = ResolveVersion(folder, backupRoot, versionId);
        if (version is null) return new(false, "versao-invalida", 0, 0, 0);
        return RestoreSnapshot(version.Path, folder, backupRoot,
            true, now, token);
    }

    // Latest complete snapshot when one exists; a partial latest
    // never shadows a complete older version for restore/check.
    // Falls back to the latest partial only when no complete exists.
    internal static string? LatestSnapshot(string folder, string backupRoot)
    {
        var versions = ListVersions(folder, backupRoot);
        return (versions.FirstOrDefault(v => v.Complete) ??
            versions.FirstOrDefault())?.Path;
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

    internal static BackupVersionInfo[] ListExternalVersions(
        string folder, string destination)
    {
        var check = ValidateExternalDestination(folder, destination);
        return !check.Accepted ? []
            : ListVersions(folder, ExternalRoot(destination));
    }

    internal static BackupRestoreResult RestoreExternalVersion(
        string folder, string destination, string? versionId,
        bool consent, DateTimeOffset now, CancellationToken token)
    {
        if (!consent) return new(false, "sem-consentimento", 0, 0, 0);
        var check = ValidateExternalDestination(folder, destination);
        if (!check.Accepted) return new(false, check.State, 0, 0, 0);
        return RestoreVersion(folder, ExternalRoot(destination), versionId,
            true, now, token);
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
