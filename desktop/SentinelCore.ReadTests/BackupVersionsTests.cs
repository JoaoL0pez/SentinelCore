using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using SentinelCore.Desktop;
namespace SentinelCore.ReadTests;
// DESK-65: choosable backup versions; partial never prunes complete.
internal static class BackupVersionsTests
{
    private static int index;
    private static void Check(bool ok, string label)
    { index++; if (!ok) throw new InvalidOperationException("DESK-65 failed: "+label);
      Console.WriteLine($"PASS: {index:D2}/12 {label}"); }

    private static string MakeSnapshot(string folderDir, string stamp,
        bool truncated, string content)
    {
        var snap = Path.Combine(folderDir, stamp);
        Directory.CreateDirectory(snap);
        File.WriteAllText(Path.Combine(snap, "a.txt"), content);
        var hash = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(content))).ToLowerInvariant();
        var manifest = new
        {
            schema = 1, source = "fixture",
            createdUtc = "2026-12-30T00:00:00.0000000Z", truncated,
            files = new[] { new { RelativePath = "a.txt",
                Bytes = (long)content.Length, Sha256 = hash } }
        };
        File.WriteAllText(Path.Combine(snap, "manifesto-backup.json"),
            JsonSerializer.Serialize(manifest));
        return snap;
    }

    internal static void Run()
    {
        var dir = Path.Combine(Path.GetTempPath(), "sc-desk65-" + Guid.NewGuid().ToString("N"));
        var source = Path.Combine(dir, "Documentos");
        var backup = Path.Combine(dir, "Backup");
        Directory.CreateDirectory(source);
        try
        {
            File.WriteAllText(Path.Combine(source, "a.txt"), "v1");
            var now = new DateTimeOffset(2026,12,30,10,0,0,TimeSpan.FromHours(-3));
            var s1 = RansomwareBackup.CreateSnapshot(source, backup, now, default);
            File.WriteAllText(Path.Combine(source, "a.txt"), "v2");
            var s2 = RansomwareBackup.CreateSnapshot(source, backup, now.AddHours(1), default);
            var versions = RansomwareBackup.ListVersions(source, backup);
            Check(versions.Length == 2 && versions[0].Id == Path.GetFileName(s2.SnapshotPath!)
                && versions[1].Complete && versions[0].Files == 1,
                "versions listed newest first complete declared");
            File.WriteAllText(Path.Combine(source, "a.txt"), "atual");
            var older = RansomwareBackup.RestoreVersion(source, backup,
                versions[1].Id, true, now.AddHours(2), default);
            Check(older.Accepted && File.ReadAllText(Path.Combine(source, "a.txt")) == "v1",
                "chosen older version restored not only latest");
            Check(!RansomwareBackup.RestoreVersion(source, backup,
                    "../20261230-100000", true, now, default).Accepted &&
                !RansomwareBackup.IsVersionId("..\\evil") &&
                !RansomwareBackup.IsVersionId("20261230") &&
                RansomwareBackup.IsVersionId("20261230-100000-2"),
                "version id closed format traversal refused");
            Check(RansomwareBackup.RestoreVersion(source, backup,
                    versions[0].Id, false, now, default).State == "sem-consentimento",
                "chosen version restore without consent refused");
            // Retention fixtures: 6 complete + partials, crafted manifests.
            var folderDir = Directory.GetDirectories(backup)
                .First(d => !Path.GetFileName(d).StartsWith("pre-restore-"));
            foreach (var d in Directory.GetDirectories(folderDir))
                Directory.Delete(d, true);
            for (var i = 1; i <= 6; i++)
                MakeSnapshot(folderDir, $"2026120{i}-100000", false, "c" + i);
            MakeSnapshot(folderDir, "20261207-100000", true, "p1");
            MakeSnapshot(folderDir, "20261208-100000", true, "p2");
            var prunedPartial = RansomwareBackup.PruneSnapshots(folderDir, newestIsPartial: true);
            var afterPartial = RansomwareBackup.ListVersions(source, backup);
            Check(prunedPartial == 1 && afterPartial.Count(v => v.Complete) == 6
                && afterPartial.Count(v => !v.Complete) == 1,
                "partial retention never prunes complete versions");
            var prunedComplete = RansomwareBackup.PruneSnapshots(folderDir);
            var afterComplete = RansomwareBackup.ListVersions(source, backup);
            Check(prunedComplete == 1 && afterComplete.Count(v => v.Complete) == 5
                && afterComplete.Count(v => !v.Complete) == 1,
                "complete retention keeps five complete plus newest partial");
            Check(RansomwareBackup.LatestSnapshot(source, backup) ==
                afterComplete.First(v => v.Complete).Path,
                "latest prefers complete over newer partial");
            var unknown = Path.Combine(folderDir, "20261209-100000");
            Directory.CreateDirectory(unknown);
            File.WriteAllText(Path.Combine(unknown, "manifesto-backup.json"), "{invalido");
            RansomwareBackup.PruneSnapshots(folderDir);
            Check(Directory.Exists(unknown) &&
                RansomwareBackup.ListVersions(source, backup)
                    .All(v => v.Id != "20261209-100000"),
                "unknown manifest version never listed or pruned");
            var partial = afterComplete.First(v => !v.Complete);
            File.WriteAllText(Path.Combine(source, "a.txt"), "antes-parcial");
            var restoredPartial = RansomwareBackup.RestoreVersion(source, backup,
                partial.Id, true, now.AddHours(3), default);
            Check(restoredPartial.Accepted &&
                File.ReadAllText(Path.Combine(source, "a.txt")) == "p2",
                "chosen partial version restores contained files");
            // External chosen version.
            var destination = Path.Combine(dir, "Externo");
            Directory.CreateDirectory(destination);
            File.WriteAllText(Path.Combine(source, "a.txt"), "ext1");
            RansomwareBackup.CreateSnapshotExternal(source, destination, default);
            var extVersions = RansomwareBackup.ListExternalVersions(source, destination);
            File.WriteAllText(Path.Combine(source, "a.txt"), "mudou");
            var extRestored = extVersions.Length == 1 &&
                RansomwareBackup.RestoreExternalVersion(source, destination,
                    extVersions[0].Id, true, now, default).Accepted;
            Check(extRestored && File.ReadAllText(Path.Combine(source, "a.txt")) == "ext1",
                "external chosen version listed and restored");
            Check(!RansomwareBackup.RestoreExternalVersion(source, destination,
                    "../../evil", true, now, default).Accepted,
                "external invalid version id refused");
            Check(RansomwareBackup.ResolveVersion(source, backup, "20261230-999999") is null,
                "nonexistent version resolves null never invented");
            Console.WriteLine("DESK-65 backup choosable versions partial retention: 12 tests passed.");
        }
        finally { try { Directory.Delete(dir, true); } catch { } }
    }
}
