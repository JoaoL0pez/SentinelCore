using SentinelCore.MachineRead;

namespace SentinelCore.ReadTests;

internal static class WindowsMachineProviderTests
{
    internal static async Task RunAsync()
    {
        int count=0;
        void Check(bool ok,string label)
        {
            if (!ok) throw new Exception("FAIL: "+label);
            Console.WriteLine($"PASS: {++count:00}/06 {label}");
        }
        var queries=new List<string>();
        string mode="good";
        Dictionary<string,object?>? Fake(string q,string[] fields)
        {
            queries.Add(q);
            if(q.Contains("PerfOS")) return new(){["PercentProcessorTime"]=0ul};
            if(q.Contains("OperatingSystem")) return mode=="bad" ? throw new UnauthorizedAccessException() :
                new(){["TotalVisibleMemorySize"]=1000ul,["FreePhysicalMemory"]=150ul};
            if(q.Contains("LogicalDisk")) return new(){["Size"]=1000ul,["FreeSpace"]=mode=="bad"?1001ul:700ul};
            throw new InvalidOperationException();
        }
        var source=new WindowsMachineProvider(Fake,"C:");
        var sample=await source.CollectAsync(CancellationToken.None);
        Check(queries.SequenceEqual(new[]{
            "SELECT PercentProcessorTime FROM Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'",
            "SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem",
            "SELECT Size,FreeSpace FROM Win32_LogicalDisk WHERE DriveType=3 AND DeviceID='C:'"}),"fixed local machine queries");
        Check(sample is { CpuPercent:0, RamPercent:85, DiskFreePercent:70 },"known zero and free disk semantics");
        mode="bad"; sample=await source.CollectAsync(CancellationToken.None);
        Check(sample is { CpuPercent:0, RamPercent:null, DiskFreePercent:null },"isolated denied and invalid sources");
        queries.Clear(); mode="good";
        sample=await new WindowsMachineProvider(Fake,"C:' OR 1=1").CollectAsync(CancellationToken.None);
        Check(queries.Count==2 && sample is { DiskFreePercent:null },"invalid volume skips query");
        using var cancelled=new CancellationTokenSource(); cancelled.Cancel(); queries.Clear();
        bool stopped=false;
        try { await source.CollectAsync(cancelled.Token); } catch(OperationCanceledException) { stopped=true; }
        Check(stopped && queries.Count==0,"pre cancellation avoids query");
        var entered=new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var release=new ManualResetEventSlim(false);
        var blocked=new WindowsMachineProvider((q,f)=>{entered.TrySetResult(true); if(!release.Wait(TimeSpan.FromSeconds(5))) throw new TimeoutException(); return Fake(q,f);},"C:");
        using var stop=new CancellationTokenSource();
        var active=blocked.CollectAsync(stop.Token);
        bool denied=false, cancelledActive=false;
        try {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(5)); stop.Cancel();
            try { await blocked.CollectAsync(CancellationToken.None); } catch(InvalidOperationException) {denied=true;}
        } finally {release.Set();}
        try { await active; } catch(OperationCanceledException) {cancelledActive=true;}
        Check(denied && cancelledActive,"cancelled active query forbids overlap");
        Console.WriteLine("SVC-02E machine provider: 6 tests passed.");
    }
}
