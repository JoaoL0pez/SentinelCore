using System.IO.Compression;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-54 fixtures only: disposable roots, no real registry/system writes.
internal static class AdvancedMaintenanceTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-54 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/25 {label}");
    }

    internal static void Run()
    {
        var now = DateTimeOffset.UtcNow;
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-desk54-" + Guid.NewGuid().ToString("N"));
        var local = Path.Combine(baseDir, "Local");
        var roaming = Path.Combine(baseDir, "Roaming");
        var home = Path.Combine(baseDir, "Home");
        var quarantine = Path.Combine(baseDir, "QuarentenaLimpeza");
        var roots = new Dictionary<string, string>
        {
            ["local"] = local, ["roaming"] = roaming, ["home"] = home,
            ["windows"] = Path.Combine(baseDir, "Windows"),
            ["programdata"] = Path.Combine(baseDir, "ProgramData")
        };
        string Make(string root, string relative, int bytes, int ageDays)
        {
            var path = Path.Combine(root, relative);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllBytes(path, new byte[bytes]);
            var when = now.UtcDateTime.AddDays(-ageDays);
            File.SetCreationTimeUtc(path, when);
            File.SetLastWriteTimeUtc(path, when);
            return path;
        }
        try
        {
            var chrome = Make(local, Path.Combine("Google", "Chrome", "User Data",
                "Default", "Cache", "Cache_Data", "a.bin"), 100, 3);
            var chromeExe = Make(local, Path.Combine("Google", "Chrome", "User Data",
                "Default", "Cache", "Cache_Data", "evil.exe"), 100, 30);
            var npm = Make(local, Path.Combine("npm-cache", "_cacache", "b"), 200, 10);
            var recent = Make(local, Path.Combine("npm-cache", "recent"), 200, 1);
            var scan = DeepCleanup.Scan(roots, now, CancellationToken.None,
                _ => false);
            Check(scan.Accepted && scan.Candidates.Length == 2 &&
                  scan.Estimates.Any(e => e.CategoryId == "chrome" && e.Files == 1),
                "deep cleanup recursive known caches estimated per category");
            Check(!scan.Candidates.Any(c => c.RelativePath.EndsWith(".exe")) &&
                  File.Exists(chromeExe) && File.Exists(recent),
                "deep cleanup recent and executable files never candidates");
            var blocked = DeepCleanup.Scan(roots, now, CancellationToken.None,
                _ => true);
            Check(blocked.Estimates.Any(e => e.CategoryId == "chrome" &&
                  e.State == "app-aberto") &&
                  !blocked.Candidates.Any(c => c.CategoryId == "chrome"),
                "browser cache skipped while browser open");
            var moved = DeepCleanup.Execute(roots, quarantine, scan.Candidates,
                now, CancellationToken.None);
            Check(moved.Accepted && moved.Moved == 2 && !File.Exists(chrome) &&
                  !File.Exists(npm), "deep cleanup moves selection to quarantine");
            var undo = DeepCleanup.Undo(roots, quarantine, moved.SessionId!,
                CancellationToken.None);
            Check(undo.Accepted && undo.Restored == 2 && File.Exists(chrome) &&
                  File.Exists(npm), "deep cleanup undo restores nested paths");
            var traversal = DeepCleanup.Execute(roots, quarantine,
                [new DeepCandidate("npm", "local", @"..\fora", 1)], now,
                CancellationToken.None);
            Check(!traversal.Accepted || traversal.Moved == 0,
                "deep cleanup traversal refused");

            var big1 = Make(home, "a.bin", 2 << 20, 1);
            var big2 = Make(home, Path.Combine("sub", "b.bin"), 2 << 20, 1);
            var analysis = DiskAnalyzer.Analyze(home, CancellationToken.None);
            Check(analysis.Accepted && analysis.LargestFiles.Length >= 2 &&
                  analysis.Duplicates.Length == 1 &&
                  analysis.Duplicates[0].Paths.Length == 2,
                "disk analyzer largest and exact duplicates report only");
            Check(File.Exists(big1) && File.Exists(big2),
                "disk analyzer never deletes or moves");

            var steam = StartupIntelligence.Classify("Steam", "user", "habilitado");
            Check(steam.Category == "jogos" &&
                  steam.Recommendation == "considerar-desativar" &&
                  steam.CanDisableHere, "startup launcher recommendation explained");
            var defender = StartupIntelligence.Classify(
                "Windows Defender", "user", "habilitado");
            Check(defender.Protected && !defender.CanDisableHere,
                "startup security protected never recommended disable");
            var onedrive = StartupIntelligence.Classify("OneDrive", "user", "habilitado");
            Check(onedrive.Protected && onedrive.Category == "sincronizacao-backup",
                "startup sync protected");
            var machine = StartupIntelligence.Classify("Discord", "machine64", "habilitado");
            Check(!machine.CanDisableHere,
                "startup machine entry read only here");
            Check(StartupIntelligence.Classify("Mystery", "user", "habilitado")
                    .Recommendation == "revisar",
                "startup unknown reviewed not auto disabled");

            var exclusionsPath = Path.Combine(baseDir, "exclusoes.json");
            var hash = new string('a', 64);
            Check(AntivirusExtras.SaveExclusions(exclusionsPath,
                [new AntivirusExclusion("hash", hash, "fixture", now, now.AddDays(30))]) &&
                  AntivirusExtras.ActiveExclusion(
                      AntivirusExtras.LoadExclusions(exclusionsPath),
                      big1, hash, now) is not null,
                "antivirus hash exclusion active recorded");
            Check(AntivirusExtras.ActiveExclusion(
                    [new AntivirusExclusion("hash", hash, "fixture",
                        now.AddDays(-40), now.AddDays(-1))], big1, hash, now) is null,
                "antivirus expired exclusion never applies");
            Check(AntivirusExtras.ContextMenuCommand(@"C:\Program Files\SentinelCore.exe")
                    .Contains("\"%1\""),
                "explorer context command quotes selected path");

            var zipPath = Path.Combine(baseDir, "sample.zip");
            using (var archive = ZipFile.Open(zipPath, ZipArchiveMode.Create))
            {
                var entry = archive.CreateEntry("run.ps1");
                using var writer = new StreamWriter(entry.Open());
                writer.Write("Invoke-Expression DownloadString");
            }
            var archiveFindings = AntivirusExtras.InspectArchive(
                zipPath, ".zip", CancellationToken.None);
            Check(archiveFindings.Any(f => f.Rule == "arquivo-compactado"),
                "zip script entry inspected without extraction");

            var daily = new ScheduledScanConfig(true, home, DayOfWeek.Monday, 9, 0)
            { Mode = "sistema", Frequency = "diaria" };
            Check(AntivirusRulesSchedule.TaskCreateArguments("SentinelCore.exe", daily)
                    .Contains("DAILY") && daily.Mode == "sistema",
                "scheduled scan daily system configurable");
            var weekly = new ScheduledScanConfig(true, home, DayOfWeek.Friday, 18, 0);
            Check(AntivirusRulesSchedule.TaskCreateArguments("SentinelCore.exe", weekly)
                    .Contains("WEEKLY"),
                "scheduled scan weekly folder remains compatible");

            Check(GuidedRepairs.Catalog.Length >= 9 &&
                  GuidedRepairs.ById("sfc") is { Elevated: true } &&
                  GuidedRepairs.ById("dns-flush") is { Elevated: false },
                "guided repairs fixed catalog elevation declared");
            Check(GuidedRepairs.ById("arbitrary-command") is null,
                "guided repairs arbitrary command refused");
            Check(DeepCleanup.SystemCategories.Any(c => c.Id == "windows-update") &&
                  DeepCleanup.SystemCategoryById("recycle") is null &&
                  DeepCleanup.SystemCategoryById("windows-old") is null,
                "system cleanup recycle windows old report only");
            var systemScan = DeepCleanup.ScanSystem(roots, now, CancellationToken.None);
            Check(systemScan.Any(e => e.CategoryId == "recycle" &&
                  e.State is "somente-relatorio" or "parcial" or "indisponivel"),
                "system scan reports recycle without offering deletion");
            Check(QuarantineRetention.DeleteOlderThan(30, false,
                    CancellationToken.None).Deleted == 0,
                "quarantine retention without consent deletes nothing");
            Check(AntivirusScan.IsRiskOrDocumentExtension(".iso") &&
                  AntivirusScan.IsRiskOrDocumentExtension(".msix") &&
                  AntivirusScan.MaxFolderFiles >= 2048,
                "antivirus coverage extensions and folder limits expanded");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
        Console.WriteLine("DESK-54 advanced maintenance complete effective: 25 tests passed.");
    }
}
