using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class MaintenanceReadTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13B/C failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/12 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        var old = now.UtcDateTime.AddDays(-14);
        var recent = now.UtcDateTime.AddDays(-1);
        var user = TemporaryScope.CurrentUser;
        var token = CancellationToken.None;
        TemporaryEntryState Classify(string name, FileAttributes attr = FileAttributes.Normal, DateTime? created = null, DateTime? modified = null) =>
            MaintenanceRead.Classify(name, attr, now, created ?? old, modified ?? old);
        Check(MaintenanceRead.RootFromKnownFolder(@"C:\Users\Fixture\AppData\Local") == @"C:\Users\Fixture\AppData\Local\Temp" &&
            MaintenanceRead.RootFromKnownFolder(@"\\host\share") is null && MaintenanceRead.RootFromKnownFolder(@"C:\..\Windows") is null, "fixed known folder lexical boundary");
        Check(Classify("old.tmp") == TemporaryEntryState.EligibleMetadata && Classify("old.TEMP") == TemporaryEntryState.EligibleMetadata &&
            Classify("personal.docx") == TemporaryEntryState.Excluded, "only explicitly allowed extensions");
        Check(Classify("old.tmp", created: recent) == TemporaryEntryState.Recent && Classify("old.tmp", modified: recent) == TemporaryEntryState.Recent &&
            MaintenanceRead.Classify("old.tmp", FileAttributes.Normal, now, null, old) == TemporaryEntryState.Unknown, "both timestamps required and recent excluded");
        Check(Classify("old.tmp", FileAttributes.ReparsePoint) == TemporaryEntryState.Redirected &&
            Classify("old.tmp", FileAttributes.Offline) == TemporaryEntryState.Redirected &&
            Classify("old.tmp", FileAttributes.Hidden) == TemporaryEntryState.Excluded &&
            Classify("backup.tmp") == TemporaryEntryState.Evidence, "protected names and attributes excluded");
        Check(Classify("nested", FileAttributes.Directory) == TemporaryEntryState.Unknown && Classify("logs", FileAttributes.Directory) == TemporaryEntryState.Evidence,
            "nested directories not scanned");
        var refused = MaintenanceRead.ScanRoot(user, @"\\fixture.invalid\share", now, token);
        var invalid = MaintenanceRead.ScanRoot(user, @"C:\..\Windows", now, token);
        Check(!refused.Available && !refused.Complete && refused.Entries.Length == 0 &&
            !invalid.Available && !invalid.Complete && invalid.Entries.Length == 0 &&
            !MaintenanceRead.ScanRoot(user, null, now, token).Available, "remote or missing root unavailable");
        string root = Path.Combine(Path.GetTempPath(), "sc-maintenance-fixture-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var empty = MaintenancePlanLab.Estimate(MaintenanceRead.ScanRoot(user, root, now, token));
            Check(empty.LogicalBytes == 0 && empty.Coverage == "completa", "physical empty fixture known zero");
            void Add(string path, int size, DateTime when)
            {
                File.WriteAllBytes(path, new byte[size]);
                File.SetCreationTimeUtc(path, when); File.SetLastWriteTimeUtc(path, when);
            }
            string candidate = Path.Combine(root, "eligible.tmp");
            Add(candidate, 9, old); Add(Path.Combine(root, "recent.tmp"), 11, recent);
            Add(Path.Combine(root, "backup.tmp"), 13, old); Add(Path.Combine(root, "document.txt"), 15, old);
            var result = MaintenancePlanLab.Estimate(MaintenanceRead.ScanRoot(user, root, now, token));
            Check(result.LogicalBytes == 9 && result.Candidates == 1 && result.Excluded == 3 && result.Coverage == "completa", "physical fixture counts only eligible metadata");
            string child = Directory.CreateDirectory(Path.Combine(root, "nested")).FullName;
            Add(Path.Combine(child, "nested.tmp"), 17, old);
            result = MaintenancePlanLab.Estimate(MaintenanceRead.ScanRoot(user, root, now, token));
            Check(result.LogicalBytes == 9 && result.Coverage == "parcial" && result.Excluded == 4, "physical subdirectory never traversed");
            var bounded = MaintenanceRead.ScanRoot(user, root, now, token, 1);
            Check(bounded.Available && !bounded.Complete && bounded.Entries.Length == 1 && File.ReadAllBytes(candidate).Length == 9 &&
                Directory.GetFiles(root).Length == 4 && File.Exists(Path.Combine(child, "nested.tmp")), "entry budget and fixture preservation");
            using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool stopped = false;
            try { MaintenanceRead.ScanRoot(user, root, now, cancelled.Token); } catch (OperationCanceledException) { stopped = true; }
            Check(stopped && File.Exists(candidate), "pre cancellation before scan");
        }
        finally { Directory.Delete(root, true); } // test-owned disposable tree only; no links created
        var report = new ReportSnapshot(2, Guid.NewGuid(), now, "fixture", 2,
            [new("CPU-001", "CPU", "atencao", now, 85), new("RAM-001", "RAM", "desconhecido", now, null), new("DISK-001", "Disk", "critico", now, 9)], []);
        var advice = MaintenanceRead.Advice(report);
        Check(advice[0].State == "atencao" && advice[1].State == "desconhecido" && advice[2].State == "critico" &&
            advice[3].State == "desconhecido" && MaintenanceRead.Advice(null)[0].State == "desconhecido", "advice uses completed sample and unknown policy");
        Console.WriteLine("DESK-13B/C maintenance read: 12 tests passed.");
    }
}
