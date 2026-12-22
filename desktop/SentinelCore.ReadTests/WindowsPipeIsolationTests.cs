using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SentinelCore.ReadTests;

// Opt-in disposable access-only probes. No application dispatcher, data, credentials or service.
internal static partial class WindowsPipeLabTests
{
    private static bool TryIsolationName(string id, string? host, out string name)
    {
        name = "";
        if (!Guid.TryParseExact(id, "N", out var instance) || instance == Guid.Empty || instance.ToString("N") != id)
            return false;
        if (host is not null)
        {
            // One explicitly supplied private IPv4 address; no host names, arbitrary UNC paths or discovery.
            if (!IPAddress.TryParse(host, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork || ip.ToString() != host)
                return false;
            byte[] b = ip.GetAddressBytes();
            if (!(b[0] == 10 || (b[0] == 172 && b[1] is >= 16 and <= 31) || (b[0] == 192 && b[1] == 168))) return false;
        }
        name = @"\\" + (host ?? ".") + @"\pipe\SentinelCore.Lab." + id;
        return true;
    }

    internal static async Task<int> RunIsolationServerAsync()
    {
        try
        {
            var own = CurrentLabToken();
            var id = Guid.NewGuid().ToString("N");
            if (!TryIsolationName(id, null, out var name)) return 1;
            using var server = CreateServer(name, own.LogonSid);
            using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(2));
            Console.WriteLine("LAB_READY " + id); // disposable locator, not a secret
            await server.WaitForConnectionAsync(deadline.Token);
            // No data is read or sent. Access is not application authentication.
            Console.WriteLine("LAB_CONNECTION_OBSERVED");
            return 0;
        }
        catch (OperationCanceledException) { Console.WriteLine("LAB_EXPIRED_INCONCLUSIVE"); return 2; }
        catch { Console.WriteLine("LAB_SERVER_INCONCLUSIVE"); return 2; }
    }

    internal static async Task<int> RunIsolationProbeAsync(string id, string? host)
    {
        if (!TryIsolationName(id, host, out var name)) { Console.WriteLine("LAB_INVALID_TARGET"); return 2; }
        try
        {
            _ = CurrentLabToken(); // same non-elevated interactive test preconditions on both ends
            // CreateFile can block in the network redirector. This one-shot test process exits after the wait;
            // this is not cancellation of the native call. No retry or persistent worker.
            int result = await Task.Run(() =>
            {
                using var handle = CreateFileW(name, ClientRights, 0, IntPtr.Zero, 3, Overlapped | IdentificationSqos, IntPtr.Zero);
                int error = Marshal.GetLastWin32Error();
                return handle.IsInvalid ? (error == 0 ? -1 : error) : 0;
            }).WaitAsync(TimeSpan.FromSeconds(8));
            if (result == 0) { Console.WriteLine("LAB_ACCESS_OPENED"); return 0; }
            if (result == 5) { Console.WriteLine("LAB_ACCESS_DENIED 5"); return 5; }
            Console.WriteLine("LAB_INCONCLUSIVE " + result); return 2;
        }
        catch (TimeoutException) { Console.WriteLine("LAB_TIMEOUT_INCONCLUSIVE"); return 2; }
        catch { Console.WriteLine("LAB_PROBE_INCONCLUSIVE"); return 2; }
    }

    private static async Task SendIsolationBootstrap(Process child, Guid instance, int expectedServer, CancellationToken cancel)
    {
        var bootstrap = new byte[21];
        instance.TryWriteBytes(bootstrap.AsSpan(0, 16));
        BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(16, 4), checked((uint)expectedServer));
        bootstrap[20] = (byte)Scenario.Normal;
        await child.StandardInput.BaseStream.WriteAsync(bootstrap.AsMemory(), cancel);
        await child.StandardInput.BaseStream.FlushAsync(cancel);
        child.StandardInput.Close();
    }

    private static void StopIsolationChild(Process child)
    {
        if (!child.HasExited) { child.Kill(); if (!child.WaitForExit(3000)) throw new InvalidOperationException("Lab child cleanup failed."); }
    }

    private static async Task<bool> IsolationImpostor(bool wrongServer)
    {
        var own = CurrentLabToken();
        var instance = Guid.NewGuid();
        if (!TryIsolationName(instance.ToString("N"), null, out var name)) return false;
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var server = CreateServer(name, own.LogonSid);
        var connection = server.WaitForConnectionAsync(deadline.Token);
        // The first child is the separately launched expected process, held at its bootstrap read.
        // The second child is an actual independent claimant with the same logon and known pipe locator.
        using var expected = SpawnLabChild();
        Process? claimant = null;
        try
        {
            claimant = SpawnLabChild();
            await SendIsolationBootstrap(claimant, instance, wrongServer ? expected.Id : Environment.ProcessId, deadline.Token);
            if (!Alive(expected.SafeHandle) || expected.Id == claimant.Id) return false;
            var outcome = await ReceiveLab(server, connection, expected, own, Scenario.Normal, deadline.Token);
            server.Dispose();
            await claimant.WaitForExitAsync(deadline.Token);
            return Alive(expected.SafeHandle) && (wrongServer
                ? outcome == Outcome.NoPreamble && claimant.ExitCode == ChildDeniedServer
                : outcome == Outcome.ClientPidMismatch && claimant.ExitCode == ChildDeniedClient);
        }
        finally
        {
            deadline.Cancel();
            server.Dispose();
            try { if (claimant is not null) { using (claimant) StopIsolationChild(claimant); } }
            finally { StopIsolationChild(expected); }
        }
    }

    internal static async Task RunIsolationTestsAsync()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/3 {label}");
        }
        string id = Guid.NewGuid().ToString("N");
        Check(TryIsolationName(id, null, out var local) && local == @"\\.\pipe\SentinelCore.Lab." + id &&
              TryIsolationName(id, "192.168.5.10", out var remote) && remote == @"\\192.168.5.10\pipe\SentinelCore.Lab." + id &&
              !TryIsolationName("..\\anything", null, out _) && !TryIsolationName(Guid.Empty.ToString("N"), null, out _) &&
              !TryIsolationName(id, "8.8.8.8", out _) && !TryIsolationName(id, "localhost", out _) &&
              !TryIsolationName(id, "192.168.5.10\\share", out _), "probe target constrained to disposable pipe and explicit private IPv4");
        Check(await IsolationImpostor(false), "actual distinct same-logon claimant rejected before application decoding");
        Check(await IsolationImpostor(true), "actual server differs from separate live expected process and is denied");
        if (count != 3) throw new InvalidOperationException("Incomplete isolation lab.");
        Console.WriteLine("DESK-04C3 isolation: 3 tests passed.");
    }
}
