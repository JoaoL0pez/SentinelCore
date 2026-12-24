using SentinelCore.Desktop;
namespace SentinelCore.ReadTests;
internal static class RansomwareBackupTests
{
    private static int index;
    private static void Check(bool ok, string label)
    { index++; if (!ok) throw new InvalidOperationException("DESK-33 failed: "+label);
      Console.WriteLine($"PASS: {index:D2}/10 {label}"); }
    internal static void Run()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sc-desk33-" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(dir, "Documentos");
        var backup = Path.Combine(dir, "Backup");
        Directory.CreateDirectory(Path.Combine(source, "sub"));
        try
        {
            File.WriteAllText(Path.Combine(source, "a.txt"), "alpha");
            File.WriteAllText(Path.Combine(source, "sub", "b.txt"), "beta");
            var now = new DateTimeOffset(2026,12,23,20,0,0,TimeSpan.FromHours(-3));
            var snap = RansomwareBackup.CreateSnapshot(source, backup, now, default);
            Check(snap.Accepted && snap.Files == 2 && snap.SnapshotPath is not null &&
                File.Exists(Path.Combine(source, "a.txt")),
                "snapshot versioned copies chosen folder originals untouched");
            Check(RansomwareBackup.VerifySnapshot(snap.SnapshotPath!, default),
                "snapshot manifest hashes verify");
            var snap2 = RansomwareBackup.CreateSnapshot(source, backup,
                now.AddHours(1), default);
            Check(snap2.Accepted && snap2.SnapshotPath != snap.SnapshotPath &&
                RansomwareBackup.LatestSnapshot(source, backup) == snap2.SnapshotPath,
                "second snapshot versioned latest resolved");
            Check(!RansomwareBackup.CreateSnapshot(source,
                    Path.Combine(source, "backup"), now, default).Accepted,
                "backup inside protected folder refused");
            var noConsent = RansomwareBackup.RestoreSnapshot(
                snap.SnapshotPath!, source, backup, false, now, default);
            Check(!noConsent.Accepted && noConsent.State == "sem-consentimento",
                "restore without consent nothing changed");
            File.WriteAllText(Path.Combine(source, "a.txt"), "ENCRYPTED");
            File.Delete(Path.Combine(source, "sub", "b.txt"));
            var changes = RansomwareBackup.CheckChanges(source, snap.SnapshotPath!, default);
            Check(changes.Accepted && changes.Changed == 1 && changes.Deleted == 1,
                "changed and deleted files detected against snapshot");
            File.WriteAllText(Path.Combine(source, "README_DECRYPT.txt"), "pay");
            File.WriteAllText(Path.Combine(source, "c.txt.locked"), "x");
            var suspicious = RansomwareBackup.CheckChanges(source, snap.SnapshotPath!, default);
            Check(suspicious.Suspicious && suspicious.Signals.Length >= 2,
                "ransom note and locked extension suspicious");
            var restored = RansomwareBackup.RestoreSnapshot(
                snap.SnapshotPath!, source, backup, true, now.AddHours(2), default);
            Check(restored.Accepted && restored.Restored == 2 &&
                File.ReadAllText(Path.Combine(source, "a.txt")) == "alpha" &&
                File.Exists(Path.Combine(source, "sub", "b.txt")),
                "consented restore recovers snapshot files");
            Check(restored.Preserved == 1 && Directory.GetDirectories(backup, "pre-restore-*")
                    .Any(d => File.Exists(Path.Combine(d, "a.txt"))),
                "replaced file preserved before restore overwrite");
            for (var i = 0; i < 6; i++)
                RansomwareBackup.CreateSnapshot(source, backup, now.AddDays(i + 1), default);
            var kept = Directory.GetDirectories(
                Directory.GetDirectories(backup).First(d =>
                    !Path.GetFileName(d).StartsWith("pre-restore-"))).Length;
            Check(kept == RansomwareBackup.KeepSnapshots,
                "retention keeps bounded own snapshots only");
            Console.WriteLine("DESK-33 ransomware versioned backup restore: 10 tests passed.");
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}
