using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-27: expanded cache cleanup over disposable fixture roots only.
internal static class CacheCleanupTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-27 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/10 {label}");
    }

    internal static void Run()
    {
        var now = DateTimeOffset.UtcNow;
        var baseDir = Path.Combine(Path.GetTempPath(), "sc-desk27-" + Guid.NewGuid().ToString("N"));
        var local = Path.Combine(baseDir, "Local");
        var quarantine = Path.Combine(baseDir, "QuarentenaLimpeza");
        try
        {
            string Make(string relative, string name, int bytes, int ageDays)
            {
                var dir = Path.Combine(local, relative);
                Directory.CreateDirectory(dir);
                var path = Path.Combine(dir, name);
                File.WriteAllBytes(path, new byte[bytes]);
                var when = now.UtcDateTime.AddDays(-ageDays);
                File.SetCreationTimeUtc(path, when);
                File.SetLastWriteTimeUtc(path, when);
                return path;
            }
            var dump = Make("CrashDumps", "app.dmp", 100, 40);
            var recentDump = Make("CrashDumps", "novo.dmp", 100, 10);
            var inet = Make(Path.Combine("Microsoft", "Windows", "INetCache"), "cache.dat", 200, 10);
            var exe = Make(Path.Combine("Microsoft", "Windows", "INetCache"), "programa.exe", 200, 40);
            var shader = Make("D3DSCache", "shader.cache", 300, 10);
            var thumb = Make(Path.Combine("Microsoft", "Windows", "Explorer"), "thumbcache_32.db", 400, 10);
            var personal = Make(Path.Combine("Microsoft", "Windows", "Explorer"), "documento.db", 400, 40);

            var scan = CacheCleanup.Scan(local, now, CancellationToken.None);
            Check(scan.Accepted && scan.Candidates.Length == 4 &&
                scan.Candidates.Any(c => c.CategoryId == "crash-dumps") &&
                scan.Candidates.Any(c => c.CategoryId == "thumbnail-cache"),
                "closed cache categories scanned old files only");
            Check(!scan.Candidates.Any(c => c.Name is "novo.dmp" or "programa.exe" or "documento.db"),
                "recent executable and unlisted names never candidates");

            var selection = scan.Candidates;
            var result = CacheCleanup.Execute(local, quarantine, selection, now, CancellationToken.None);
            Check(result.Accepted && result.Moved.Length == 4 && result.MovedBytes == 1000 &&
                !File.Exists(dump) && !File.Exists(inet) && !File.Exists(shader) && !File.Exists(thumb),
                "cache selection moved to quarantine nothing deleted");
            Check(File.Exists(recentDump) && File.Exists(exe) && File.Exists(personal),
                "recent executable and personal files untouched");
            var sessionDir = Path.Combine(quarantine, result.QuarantineId!);
            Check(File.Exists(Path.Combine(sessionDir, "manifesto.json")) &&
                File.Exists(Path.Combine(sessionDir, "crash-dumps", "app.dmp")),
                "cache quarantine manifest per category preserved");

            var undo = CacheCleanup.Undo(local, quarantine, result.QuarantineId!, CancellationToken.None);
            Check(undo.Accepted && undo.Restored.Length == 4 && File.Exists(dump) &&
                File.Exists(thumb) && new FileInfo(shader).Length == 300,
                "cache undo restores exact category files");

            var traversal = CacheCleanup.Execute(local, quarantine,
                new[] { new CacheCandidate("crash-dumps", "../fora.dmp", 1) }, now, CancellationToken.None);
            Check(!traversal.Accepted && traversal.State == "selecao-invalida",
                "cache traversal selection refused");
            var unknown = CacheCleanup.Execute(local, quarantine,
                new[] { new CacheCandidate("documentos", "app.dmp", 1) }, now, CancellationToken.None);
            Check(!unknown.Accepted, "unknown cache category refused");
            var changed = CacheCleanup.Execute(local, quarantine,
                new[] { new CacheCandidate("crash-dumps", "app.dmp", 999) }, now, CancellationToken.None);
            Check(changed.Moved.Length == 0 && File.Exists(dump),
                "cache size divergence skipped never moved");
            var badUndo = CacheCleanup.Undo(local, quarantine, "../fora", CancellationToken.None);
            Check(!badUndo.Accepted, "cache undo traversal session refused");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
        Console.WriteLine("DESK-27 expanded cache cleanup quarantine: 10 tests passed.");
    }
}
