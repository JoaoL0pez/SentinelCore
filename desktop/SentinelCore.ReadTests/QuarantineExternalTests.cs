using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-53: manageable quarantine + external backup over disposable
// fixtures only; no real quarantine, personal folders or malware.
internal static class QuarantineExternalTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-53 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/12 {label}");
    }

    internal static void Run()
    {
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-desk53-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(baseDir);
        try
        {
            var quarantineRoot = Path.Combine(baseDir, "QuarentenaAntivirus");
            var sample = Path.Combine(baseDir, "suspeito.txt");
            File.WriteAllText(sample, "conteudo de teste desk53");
            var scan = AntivirusScan.Scan(sample, default);
            var quarantined = AntivirusScan.Quarantine(
                quarantineRoot, sample, scan.Sha256, default);
            var listed = QuarantineManager.ListAntivirus(quarantineRoot);
            Check(quarantined.Accepted && listed.Length == 1 &&
                  listed[0].Name == "suspeito.txt" &&
                  listed[0].OriginalPath == sample,
                "quarantine manager lists antivirus item with origin");

            var noConsent = QuarantineManager.DeleteAntivirus(
                quarantineRoot, quarantined.SessionId!, false, default);
            Check(!noConsent.Accepted &&
                  QuarantineManager.ListAntivirus(quarantineRoot).Length == 1,
                "permanent delete without consent never deletes");

            var restored = AntivirusScan.Undo(
                quarantineRoot, quarantined.SessionId!, default);
            Check(restored.Accepted && File.Exists(sample),
                "quarantine manager restore path returns file");

            var scan2 = AntivirusScan.Scan(sample, default);
            var again = AntivirusScan.Quarantine(
                quarantineRoot, sample, scan2.Sha256, default);
            var stored = Path.Combine(quarantineRoot, again.SessionId!,
                "suspeito.txt.quarentena");
            File.AppendAllText(stored, "adulterado");
            var diverged = QuarantineManager.DeleteAntivirus(
                quarantineRoot, again.SessionId!, true, default);
            Check(!diverged.Accepted && diverged.State == "divergiu" &&
                  File.Exists(stored),
                "permanent delete rechecks hash diverged never deletes");

            File.WriteAllText(stored, "conteudo de teste desk53");
            var deleted = QuarantineManager.DeleteAntivirus(
                quarantineRoot, again.SessionId!, true, default);
            Check(deleted.Accepted && !File.Exists(stored) &&
                  QuarantineManager.ListAntivirus(quarantineRoot).Length == 0,
                "permanent delete with consent removes only quarantined item");

            var cleanupRoot = Path.Combine(baseDir, "QuarentenaLimpeza");
            var session = Path.Combine(cleanupRoot, "20261225120000-abcd1234");
            Directory.CreateDirectory(session);
            File.WriteAllText(Path.Combine(session, "velho.tmp"), "tmp");
            File.WriteAllText(Path.Combine(session, "manifesto.json"),
                "{\"sessionId\":\"20261225120000-abcd1234\",\"createdUtc\":\"2026-12-25T12:00:00Z\",\"scope\":\"current-user-temp-first-level\",\"moved\":[{\"name\":\"velho.tmp\",\"bytes\":3}],\"skipped\":[]}");
            var cleanupListed = QuarantineManager.ListCleanup(cleanupRoot);
            Check(cleanupListed.Length == 1 && cleanupListed[0].Kind == "limpeza",
                "quarantine manager lists cleanup session");

            var cleanupDeleted = QuarantineManager.DeleteCleanupSession(
                cleanupRoot, "20261225120000-abcd1234", true, default);
            Check(cleanupDeleted.Accepted && !Directory.Exists(session),
                "cleanup session permanent delete manifest files only");

            var folder = Path.Combine(baseDir, "documentos");
            Directory.CreateDirectory(folder);
            File.WriteAllText(Path.Combine(folder, "a.txt"), "externo");
            var inside = RansomwareBackup.ValidateExternalDestination(folder, folder);
            Check(!inside.Accepted,
                "external backup destination inside protected folder refused");

            var destination = Path.Combine(baseDir, "disco-externo");
            Directory.CreateDirectory(destination);
            var check = RansomwareBackup.ValidateExternalDestination(folder, destination);
            Check(check.Accepted && check.SameDrive,
                "external backup same drive declared honestly");

            var snap = RansomwareBackup.CreateSnapshotExternal(
                folder, destination, default);
            Check(snap.Accepted && snap.Files == 1 &&
                  Directory.Exists(Path.Combine(destination,
                      RansomwareBackup.ExternalFolderName)),
                "external backup snapshot created in dedicated subfolder");

            File.WriteAllText(Path.Combine(folder, "a.txt"), "alterado");
            var latest = RansomwareBackup.LatestExternalSnapshot(folder, destination);
            var restore = latest is null
                ? new BackupRestoreResult(false, "sem-backup", 0, 0, 0)
                : RansomwareBackup.RestoreSnapshot(latest, folder,
                    RansomwareBackup.ExternalRoot(destination), true,
                    DateTimeOffset.Now, default);
            Check(restore.Accepted && restore.Preserved == 1 &&
                  File.ReadAllText(Path.Combine(folder, "a.txt")) == "externo",
                "external backup restore preserves current differing file");

            Check(QuarantineManager.Describe(new QuarantineEntry(
                      "antivirus", "s", "x.exe", "alto-risco", 10,
                      "2026-12-25T00:00:00Z", @"C:\origem\x.exe"))
                  .Contains("alto-risco"),
                "quarantine entry description honest verdict origin");

            Console.WriteLine(
                "DESK-53 quarantine manager external backup: 12 tests passed.");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
    }
}
