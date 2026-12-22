using SentinelCore.Core;
using SentinelCore.MachineRead;

namespace SentinelCore.ReadTests;

internal static class MonitoringPublicationTests
{
    private static readonly DateTimeOffset Origin = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly MonitoringSettings Settings = MonitoringSettings.Default with { Capacity=2, RetentionMinutes=1 };
    private static readonly MonitoringPolicyLimits Limits = MonitoringPolicyLimits.ProductBounds;
    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = Origin;
        public override DateTimeOffset GetUtcNow() => Now;
        public override long GetTimestamp() => 0;
    }
    private static Action<bool,string> Ledger(int total)
    {
        int count=0;
        return (ok,label)=> { if(!ok) throw new Exception("FAIL: "+label); Console.WriteLine($"PASS: {++count:00}/{total:00} {label}"); };
    }
    private static byte[] Candidate(long sequence, int second, int watermark)
    {
        var h=new MonitoringHistoryLab(2,TimeSpan.FromMinutes(1));
        var start=Origin.AddSeconds(second);
        if(!h.TryAppend(new(sequence,start,start.AddSeconds(1),TimeSpan.FromSeconds(1),MonitoringOutcome.Complete,new(0,85,70)),Origin.AddSeconds(watermark)))
            throw new Exception("Invalid fixture");
        return MonitoringDataLab.EncodeCheckpoint(h,Origin.AddSeconds(watermark));
    }
    public static async Task ProviderAsync()
    {
        var check=Ledger(6);
        var clock=new Clock(); int queries=0;
        Dictionary<string,object?>? Query(string q,string[] f)
        {
            queries++;
            if(q.Contains("PerfOS")) return new(){["PercentProcessorTime"]=0ul};
            if(q.Contains("OperatingSystem")) return new(){["TotalVisibleMemorySize"]=1000ul,["FreePhysicalMemory"]=150ul};
            return new(){["Size"]=1000ul,["FreeSpace"]=700ul};
        }
        var source=new WindowsMachineProvider(Query,"C:");
        using var stop=new CancellationTokenSource();
        Task Delay(TimeSpan _,CancellationToken token) { stop.Cancel(); return Task.CompletedTask; }
        check(source.BindSession(clock,Delay,Settings,Limits with {MaximumCapacity=1}) is null && queries==0,"policy rejection precedes binding");
        var session=source.BindSession(clock,Delay,Settings,Limits)!;
        check(session is not null && queries==0,"binding does not collect");
        bool directDenied=false, secondDenied=false;
        try { await source.CollectAsync(CancellationToken.None); } catch(InvalidOperationException) { directDenied=true; }
        try { source.BindSession(clock,Delay,Settings,Limits); } catch(InvalidOperationException) { secondDenied=true; }
        check(directDenied && secondDenied,"bound provider denies direct and second session");
        await session!.RunAsync(stop.Token);
        check(queries==3 && session.History().Single().Sample.Reading is {CpuPercent:0,RamPercent:85,DiskFreePercent:70},"bound provider records complete sample");
        var bytes=session.Checkpoint(); clock.Now=Origin.AddSeconds(2);
        using var stop2=new CancellationTokenSource();
        var next=new WindowsMachineProvider(Query,"C:").BindSession(clock,(_,_)=>{stop2.Cancel();return Task.CompletedTask;},Settings,Limits,bytes)!;
        await next.RunAsync(stop2.Token);
        check(next.History().Select(x=>x.Sample.Sequence).SequenceEqual(new long[]{1,2}),"fresh provider resumes validated sequence");
        var invalid=new WindowsMachineProvider(Query,"C:");
        bool blocked=false;
        var rejected=invalid.BindSession(clock,Delay,Settings,Limits,[1,2,3]);
        try { await invalid.CollectAsync(CancellationToken.None); } catch(InvalidOperationException) {blocked=true;}
        check(rejected is null && blocked,"invalid recovery fails closed without direct fallback");
        Console.WriteLine("SVC-02F provider composition lab: 6 tests passed.");
    }
    public static void Publication()
    {
        var check=Ledger(8); var now=Origin.AddSeconds(20);
        var store=new MonitoringCheckpointStoreLab(Settings,Limits);
        check(store.Read() is {Current:null,Previous:null},"empty store is explicit");
        var a=Candidate(1,0,5); var b=Candidate(2,6,10);
        check(store.Publish(0,a,now)==CheckpointPublication.Accepted && store.Read().Current?.Generation==1,"first publication establishes generation");
        a[0]=0; var read=store.Read(); read.Current!.Bytes[0]=0;
        check(store.Read().Current!.Bytes[0]==(byte)'{',"input and read buffers detached");
        check(store.Publish(1,[1,2,3],now)==CheckpointPublication.Invalid && store.Read().Current?.Generation==1,"invalid candidate preserves current");
        check(store.Publish(0,b,now)==CheckpointPublication.Conflict && store.Read().Previous is null,"stale generation denied");
        check(store.Publish(1,b,now)==CheckpointPublication.Accepted && store.Read() is {Current.Generation:2,Previous.Generation:1},"replacement retains previous generation");
        check(store.Publish(2,Candidate(1,0,5),now)==CheckpointPublication.Stale && store.Publish(2,Candidate(3,1,4),now)==CheckpointPublication.Stale,"sequence and watermark rollback denied");
        var c=Candidate(3,12,15); var d=Candidate(4,14,17);
        var results=new CheckpointPublication[2];
        Parallel.Invoke(()=>results[0]=store.Publish(2,c,now),()=>results[1]=store.Publish(2,d,now));
        check(results.Count(x=>x==CheckpointPublication.Accepted)==1 && results.Count(x=>x==CheckpointPublication.Conflict)==1 && store.Read() is {Current.Generation:3,Previous.Generation:2},"concurrent publishers one winner");
        Console.WriteLine("SVC-05E checkpoint publication lab: 8 tests passed.");
    }
}
