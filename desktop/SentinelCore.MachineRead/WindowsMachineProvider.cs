using System.Management;
using SentinelCore.Core;

namespace SentinelCore.MachineRead;

// Candidate provider: only fixed machine-local queries. Not linked into the desktop or SCM.
internal sealed class WindowsMachineProvider
{
    private readonly MachineCollectorLab collector;
    // 0 = available, 1 = direct collection, 2 = bound to a single session.
    private int ownership;
    internal WindowsMachineProvider(Func<string, string[], Dictionary<string, object?>?> query, string drive)
    {
        ArgumentNullException.ThrowIfNull(query);
        Task<int?> Read(string statement, string[] fields, Func<Dictionary<string, object?>?, int?> project,
            CancellationToken token) => Task.Run(() => {
                token.ThrowIfCancellationRequested();
                var result = project(query(statement, fields));
                token.ThrowIfCancellationRequested();
                return result;
            }, token);
        collector = new(
            token => Read("SELECT PercentProcessorTime FROM Win32_PerfFormattedData_PerfOS_Processor WHERE Name='_Total'",
                ["PercentProcessorTime"], row => Percent(Number(row,"PercentProcessorTime"), 100), token),
            token => Read("SELECT TotalVisibleMemorySize,FreePhysicalMemory FROM Win32_OperatingSystem",
                ["TotalVisibleMemorySize","FreePhysicalMemory"], row => {
                    var total = Number(row,"TotalVisibleMemorySize"); var free = Number(row,"FreePhysicalMemory");
                    return free is >= 0 ? Percent(total-free,total) : null;
                }, token),
            token => drive is { Length: 2 } && char.IsAsciiLetter(drive[0]) && drive[1] == ':'
                ? Read("SELECT Size,FreeSpace FROM Win32_LogicalDisk WHERE DriveType=3 AND DeviceID='"+drive+"'",
                    ["Size","FreeSpace"], row => Percent(Number(row,"FreeSpace"),Number(row,"Size")),token)
                : Task.FromResult<int?>(null));
    }

    // No early timeout return: an uncooperative WMI call must finish before another collection.
    internal async Task<MonitoringReading?> CollectAsync(CancellationToken token)
    {
        if (Interlocked.CompareExchange(ref ownership, 1, 0) != 0)
            throw new InvalidOperationException("Provider is already collecting or bound.");
        try { return await collector.CollectAsync(token).ConfigureAwait(false); }
        finally { Volatile.Write(ref ownership, 0); }
    }

    // Laboratory composition only. Once bound, direct reads and a second session are denied.
    internal MonitoringSessionLab? BindSession(TimeProvider clock, Func<TimeSpan, CancellationToken, Task> delay,
        MonitoringSettings settings, MonitoringPolicyLimits limits, byte[]? checkpoint = null)
    {
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(delay);
        if (limits is null || !limits.Allows(settings)) return null;
        if (Interlocked.CompareExchange(ref ownership, 2, 0) != 0)
            throw new InvalidOperationException("Provider is already collecting or bound.");
        // Fail closed: an invalid recovery consumes this provider; use a fresh explicitly chosen instance.
        return checkpoint is null ? new MonitoringSessionLab(collector, clock, delay, settings)
            : MonitoringSessionLab.Recover(collector, clock, delay, settings, checkpoint);
    }
    internal static WindowsMachineProvider Local() => new(QueryLocal,
        (Path.GetPathRoot(Environment.SystemDirectory) ?? "").TrimEnd('\\'));

    private static double? Number(Dictionary<string, object?>? row,string key) =>
        row is not null && row.TryGetValue(key,out var value) ? value switch
        { byte n=>n, ushort n=>n, uint n=>n, ulong n=>n, sbyte n=>n, short n=>n, int n=>n, long n=>n,
          float n when float.IsFinite(n)=>n, double n when double.IsFinite(n)=>n, _=>null } : null;
    private static int? Percent(double? amount,double? total) =>
        amount is double a && total is double t && t>0 && a>=0 && a<=t && double.IsFinite(t)
            ? (int)Math.Round(100*(a/t)) : null;
    private static Dictionary<string, object?>? QueryLocal(string statement,string[] fields)
    {
        using var search = new ManagementObjectSearcher(new ManagementScope(@"\\.\root\cimv2"), new ObjectQuery(statement),
            new System.Management.EnumerationOptions { ReturnImmediately=true, Rewindable=false, Timeout=TimeSpan.FromSeconds(8) });
        using var rows = search.Get();
        Dictionary<string,object?>? result=null;
        foreach (ManagementObject row in rows)
        {
            using (row)
            {
                if (result is not null) return null;
                result=fields.ToDictionary(field=>field,field=>(object?)row[field]);
            }
        }
        return result;
    }
}
