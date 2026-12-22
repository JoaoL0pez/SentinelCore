using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class ApplicationBatchPlanTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/08 {label}"); }
        ApplicationCatalogEntry Entry(string name, string? path) => new(name, null, null, "machine64", path);
        ApplicationCatalogEntry[] entries = [Entry("A", @"C:\Apps\a.exe"), Entry("B", @"C:\Apps\b.exe"), Entry("A copy", @"c:\apps\A.EXE"), Entry("Unknown", null), Entry("Remote", @"\\server\share\x.exe"), Entry("C", @"C:\Apps\c.exe"), Entry("D", @"C:\Apps\d.exe"), Entry("E", @"C:\Apps\e.exe")];
        var empty = ApplicationBatchPlan.Create(entries, [], default);
        Check(empty.Rows.Count == 0 && empty.ReservedBytes == 0, "empty selection reserves nothing");
        var plan = ApplicationBatchPlan.Create(entries, [7,6,5,4,3,2,1,0], default);
        Check(plan.Rows.Select(x => x.Index).SequenceEqual(Enumerable.Range(0,8)), "catalog order and selected coverage");
        Check(plan.Rows[2].State == "duplicado" && plan.Rows[2].Path is null, "duplicate lexical target skipped");
        Check(plan.Rows[3].State == "sem_alvo" && plan.Rows[4].State == "sem_alvo", "missing and remote targets excluded");
        Check(plan.EligibleCount == 4 && plan.ReservedBytes == 256L * 1024 * 1024 && plan.Rows[7].State == "limite_lote", "aggregate worst case reservation and limit");
        Check(plan.Rows.Where(x => x.Path is not null).All(x => x.State == "a_confirmar") && ApplicationBatchPlan.Create(entries,[1],default).Rows.Single().Name == "B", "only selected candidates require confirmation");
        bool Reject(int[] indexes) { try { ApplicationBatchPlan.Create(entries,indexes,default); return false; } catch (InvalidDataException) { return true; } }
        Check(Reject([1,1]) && Reject([-1]) && Reject([8]), "invalid selection fails closed");
        using var cancel = new CancellationTokenSource(); cancel.Cancel(); bool stopped = false;
        try { ApplicationBatchPlan.Create(entries,[0],cancel.Token); } catch (OperationCanceledException) { stopped = true; }
        Check(stopped, "cancel before planning");
        Console.WriteLine("PROT-04M-A batch planning: 8 tests passed.");
    }
}
