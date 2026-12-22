using System.Diagnostics;

namespace SentinelCore.ReadTests;

internal static class MonitoringProcessTests
{
    private const byte Start = 0x51, Stop = 0x52, First = 0x61, Second = 0x62, Terminal = 0x63;
    private const int Disconnected = 2, Invalid = 3;

    private static Process Spawn(string[] args)
    {
        string executable = Path.Combine(AppContext.BaseDirectory, "ServiceLab", "SentinelCore.ServiceLab.exe");
        if (!File.Exists(executable)) throw new InvalidOperationException("Missing dedicated lab executable.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardInput = true, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        return Process.Start(start) ?? throw new InvalidOperationException("Cannot start fixture worker.");
    }

    private static async Task Send(Process child, byte value, CancellationToken token)
    {
        await child.StandardInput.BaseStream.WriteAsync(new byte[] { value }, token);
        await child.StandardInput.BaseStream.FlushAsync(token);
    }
    private static async Task<int> Receive(Process child, CancellationToken token)
    {
        var data = new byte[1];
        return await child.StandardOutput.BaseStream.ReadAsync(data.AsMemory(), token).AsTask().WaitAsync(token) == 0 ? -1 : data[0];
    }
    internal static async Task<bool> Finish(Process child, int expected, CancellationToken token)
    {
        await child.WaitForExitAsync(token);
        return child.ExitCode == expected && await Receive(child, token) == -1 &&
            (await child.StandardError.ReadToEndAsync(token)).Length == 0;
    }
    internal static async Task<bool> Scenario(Func<Process, CancellationToken, Task<bool>> run, string[]? args = null)
    {
        using var child = Spawn(args ?? ["--monitoring-lab-child"]);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        try { return child.Id != Environment.ProcessId && await run(child, deadline.Token); }
        finally
        {
            // Cleanup only our own disposable child, never a service or arbitrary PID.
            if (!child.HasExited) { child.Kill(); if (!child.WaitForExit(3000)) throw new InvalidOperationException("Fixture child cleanup failed."); }
        }
    }

    public static async Task RunAsync()
    {
        int n = 0;
        void Check(bool ok, string label)
        { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++n:00}/06 {label}"); }
        Check(await Scenario(async (p, t) => {
            await Send(p, Start, t);
            if (await Receive(p,t) != First || p.HasExited || await Receive(p,t) != Second || p.HasExited) return false;
            await Send(p, Stop, t);
            return await Receive(p,t) == Terminal && await Finish(p, 0,t);
        }), "distinct child produces two cycles and stops cleanly");
        Check(await Scenario(async (p,t) => {
            await Send(p, Start,t);
            if (await Receive(p,t) != First) return false;
            await Send(p, Stop,t);
            int response = await Receive(p,t);
            if (response == Second) response = await Receive(p,t);
            return response == Terminal && await Finish(p,0,t);
        }), "stop after first observation preserves terminal evidence");
        Check(await Scenario(async (p,t) => {
            await Send(p, 0xff,t);
            return await Finish(p,Invalid,t);
        }), "invalid start rejected before observation");
        Check(await Scenario(async (p,t) => {
            p.StandardInput.Close();
            return await Finish(p,Disconnected,t);
        }), "missing bootstrap rejected before observation");
        Check(await Scenario(async (p,t) => {
            await Send(p,Start,t);
            if (await Receive(p,t) != First || await Receive(p,t) != Second) return false;
            await Send(p,0xff,t);
            return await Finish(p,Invalid,t);
        }), "invalid stop never confirms terminal checkpoint");
        Check(await Scenario(async (p,t) => {
            await Send(p,Start,t);
            if (await Receive(p,t) != First || await Receive(p,t) != Second) return false;
            p.StandardInput.Close();
            return await Finish(p,Disconnected,t);
        }), "parent disconnect stops child without success");
        Console.WriteLine("SVC-01D/E process lifecycle lab: 6 tests passed.");
    }
}
