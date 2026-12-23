using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-24: real cleanup executor over disposable fixture roots only.
// No personal file is ever a target in tests.
internal static class SafeCleanupTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-24 failed: " + label);
        Console.WriteLine($"PASS: {index:02d}/08 {label}");
    }

    private static TemporaryReviewRow Row(string name, long bytes, ulong id) =>
        new(TemporaryScope.CurrentUser, name, 0, bytes)
        {
            Physical = new MaintenanceRootGuard.LeafSnapshot(name,
                new MaintenanceRootGuard.DirectoryIdentity(1, 1),
                new MaintenanceRootGuard.DirectoryIdentity(1, id), bytes, 0, 0, 0)
        };

    internal static void Run()
    {
        var now = DateTimeOffset.UtcNow;
        var baseDir = Path.Combine(Path.GetTempPath(), "sc-desk24-" + Guid.NewGuid().ToString("N"));
        var temp = Path.Combine(baseDir, "Temp");
        var quarantine = Path.Combine(baseDir, "QuarentenaLimpeza");
        Directory.CreateDirectory(temp);
        try
        {
            string Make(string name, int bytes, int ageDays)
            {
                var path = Path.Combine(temp, name);
                File.WriteAllBytes(path, new byte[bytes]);
                var when = now.UtcDateTime.AddDays(-ageDays);
                File.SetCreationTimeUtc(path, when);
                File.SetLastWriteTimeUtc(path, when);
                return path;
            }
            var old1 = Make("antigo1.tmp", 100, 10);
            var old2 = Make("antigo2.temp", 200, 30);
            var recent = Make("recente.tmp", 50, 1);
            var personal = Make("documento.txt", 50, 30);

            var rows = new[] { Row("antigo1.tmp", 100, 11), Row("antigo2.temp", 200, 12) };
            var result = SafeCleanup.Execute(temp, quarantine, rows, now, CancellationToken.None);
            Check(result.Accepted && result.State == "concluido" && result.Moved.Length == 2 &&
                result.MovedBytes == 300 && !File.Exists(old1) && !File.Exists(old2),
                "eligible old temp moved to quarantine nothing deleted");
            Check(File.Exists(recent) && File.Exists(personal),
                "recent and non temp files untouched");
            var sessionDir = Path.Combine(quarantine, result.QuarantineId!);
            Check(File.Exists(Path.Combine(sessionDir, "manifesto.json")) &&
                File.Exists(Path.Combine(sessionDir, "antigo1.tmp")),
                "quarantine manifest preserved for undo");

            var undo = SafeCleanup.Undo(temp, quarantine, result.QuarantineId!, CancellationToken.None);
            Check(undo.Accepted && undo.Restored.Length == 2 && File.Exists(old1) && File.Exists(old2) &&
                new FileInfo(old1).Length == 100,
                "undo restores exact files");

            // Recent file selected by mistake is skipped, never moved.
            var recentResult = SafeCleanup.Execute(temp, quarantine,
                new[] { Row("recente.tmp", 50, 13) }, now, CancellationToken.None);
            Check(recentResult.Moved.Length == 0 && recentResult.Skipped.Length == 1 && File.Exists(recent),
                "recent temp skipped on recheck");

            // Changed size after selection is skipped.
            File.AppendAllText(old1, "x");
            var changed = SafeCleanup.Execute(temp, quarantine,
                new[] { Row("antigo1.tmp", 100, 14) }, now, CancellationToken.None);
            Check(changed.Moved.Length == 0 && File.Exists(old1),
                "size divergence skipped never moved");

            // Invalid selection shapes are refused before touching disk.
            var invalid = SafeCleanup.Execute(temp, quarantine,
                new[] { Row("../fora.tmp", 1, 15) }, now, CancellationToken.None);
            Check(!invalid.Accepted && invalid.State == "selecao-invalida",
                "path traversal selection refused");
            var badUndo = SafeCleanup.Undo(temp, quarantine, "../fora", CancellationToken.None);
            Check(!badUndo.Accepted, "undo traversal session refused");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
        Console.WriteLine("DESK-24 safe cleanup quarantine: 8 tests passed.");
    }
}
