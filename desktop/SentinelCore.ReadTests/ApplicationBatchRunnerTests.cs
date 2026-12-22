using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class ApplicationBatchRunnerTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/08 {label}"); }
        ApplicationCatalogEntry[] entries = [new("A",null,null,"machine64",@"C:\Apps\a.exe"),new("B",null,null,"machine64",@"C:\Apps\b.exe"),new("C",null,null,"machine64",null),new("D",null,null,"machine64",@"C:\Apps\d.exe")];
        var plan = ApplicationBatchPlan.Create(entries,[0,1,2,3],default);
        var calls = new List<string>();
        FileIntegrityResult Good(string path, CancellationToken token, Action<int> report) { calls.Add(path); report(0); report(100); return new(10,new string('a',64),null); }
        bool Reject(BatchPlan p, bool confirmed) { try { ApplicationBatchRunner.Run(p,confirmed,default,read:Good); return false; } catch (InvalidDataException) { return true; } }
        Check(Reject(plan,false) && calls.Count == 0,"confirmation required before reading");
        var dup = plan.Rows.ToArray(); dup[1] = dup[1] with { Path = dup[0].Path };
        Check(Reject(plan with { ReservedBytes = 0 },true) && Reject(plan with { Rows = dup },true) && calls.Count == 0,"invalid reservations and duplicate targets denied");
        var result = ApplicationBatchRunner.Run(plan,true,default,read:Good);
        Check(calls.SequenceEqual(new[]{entries[0].Candidate,entries[1].Candidate,entries[3].Candidate}) && result.Count == 4 && result[2].State == "sem_alvo" && result[2].Result is null && result.Count(x=>x.State=="hash_calculado")==3,"sequential confirmed paths and excluded coverage");
        calls.Clear();
        result = ApplicationBatchRunner.Run(plan,true,default,read:(p,t,report)=>{ if(p==entries[1].Candidate) throw new IOException(); return Good(p,t,report); });
        Check(result[1].State=="indisponivel" && result[1].Result is null && result[3].State=="hash_calculado" && calls.Count==2,"failure isolated without hash");
        calls.Clear(); using var before = new CancellationTokenSource(); before.Cancel();
        result = ApplicationBatchRunner.Run(plan,true,before.Token,read:Good);
        Check(calls.Count==0 && result.Count(x=>x.State=="nao_iniciado")==3,"pre cancelled targets not started");
        using var during = new CancellationTokenSource();
        result = ApplicationBatchRunner.Run(plan,true,during.Token,read:(p,t,report)=>{ var v=Good(p,t,report); if(p==entries[1].Candidate) during.Cancel(); return v; });
        Check(result[0].State=="hash_calculado" && result[1].State=="interrompido" && result[1].Result is null && result[3].State=="nao_iniciado","cancel during read preserves only earlier hashes");
        result = ApplicationBatchRunner.Run(plan,true,default,read:(p,t,report)=>new(-1,"invalid",null));
        Check(result.Count(x=>x.State=="indisponivel")==3 && result.All(x=>x.Result is null),"invalid result suppressed");
        var events = new List<BatchReadProgress>();
        result = ApplicationBatchRunner.Run(plan,true,default,events.Add,Good);
        Check(events.All(x=>x.Total==3 && x.Percent>=0 && x.Percent<=100) && events.Select(x=>x.Completed).SequenceEqual(events.Select(x=>x.Completed).OrderBy(x=>x)) && events.Last().Completed==3,"progress reports actual completed targets");
        Console.WriteLine("PROT-04M-B batch execution: 8 tests passed.");
    }
}
