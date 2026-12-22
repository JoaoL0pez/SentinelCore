using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.IO.Pipes;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

// Test-only parent/child with a common non-elevated logon. Never a production authorization boundary.
internal static partial class WindowsPipeLabTests
{
    internal sealed record LabToken(string UserSid, string LogonSid, int Session);
    private enum Scenario : byte { Normal, WrongServer, WrongClient, WrongSession, WrongUser, BadPreamble, Disconnect, Anonymous }
    private enum Outcome { Accepted, NoPreamble, InvalidPreamble, ClientPidMismatch, TokenMismatch, IdentificationFailed }
    private const byte Preamble = 0x51;
    private const byte Accepted = 0x52;
    private const int ChildDeniedServer = 21, ChildDeniedClient = 22, ChildDisconnected = 23, ChildFailed = 24;

    [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern SafeProcessHandle OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern uint WaitForSingleObject(SafeProcessHandle handle, uint milliseconds);
    [DllImport("advapi32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern bool OpenProcessToken(SafeProcessHandle process, uint access, out SafeAccessTokenHandle token);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern IntPtr GetCurrentThread();
    [DllImport("advapi32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern bool OpenThreadToken(IntPtr thread, uint access, bool openAsSelf, out SafeAccessTokenHandle token);
    [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern bool GetNamedPipeClientSessionId(SafePipeHandle pipe, out uint session);
    [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern bool GetNamedPipeServerSessionId(SafePipeHandle pipe, out uint session);

    private static string ReadUserSid(SafeAccessTokenHandle token)
    {
        if (GetTokenInformation(token, 1, IntPtr.Zero, 0, out int needed) ||
            Marshal.GetLastWin32Error() != 122 || needed < IntPtr.Size + 8 || needed > 4096)
            throw new InvalidOperationException("Cannot obtain lab user SID.");
        var buffer = Marshal.AllocHGlobal(needed);
        try
        {
            if (!GetTokenInformation(token, 1, buffer, needed, out int actual) || actual > needed || actual < IntPtr.Size + 8)
                throw new InvalidOperationException("Invalid lab user SID evidence.");
            var pointer = Marshal.ReadIntPtr(buffer);
            long offset = pointer.ToInt64() - buffer.ToInt64();
            if (offset < 0 || offset > actual - 8 || 8 + 4 * Marshal.ReadByte(pointer, 1) > actual - offset)
                throw new InvalidOperationException("Invalid lab user SID size.");
            return new SecurityIdentifier(pointer).Value;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static LabToken CurrentLabToken()
    {
        using var process = OpenProcess(0x101000, false, (uint)Environment.ProcessId); // query limited + synchronize
        return ProcessToken(process);
    }

    private static bool Alive(SafeProcessHandle process) => !process.IsInvalid && WaitForSingleObject(process, 0) == 258;
    private static LabToken ProcessToken(SafeProcessHandle process)
    {
        if (!Alive(process) || !OpenProcessToken(process, 8, out var token))
            throw new InvalidOperationException("Cannot verify live lab process token.");
        using (token)
        {
            var evidence = ReadLabToken(token);
            if (!Alive(process)) throw new InvalidOperationException("Lab process exited.");
            return evidence;
        }
    }

    private static void RequireNoThreadToken()
    {
        bool opened = OpenThreadToken(GetCurrentThread(), 8, true, out var token);
        int error = Marshal.GetLastWin32Error();
        token?.Dispose();
        if (opened || error != 1008) throw new InvalidOperationException("Lab thread token not restored.");
    }

    private static LabToken? ReadPipeClientToken(NamedPipeServerStream server)
    {
        RequireNoThreadToken();
        LabToken? result = null;
        try
        {
            // Identification only. No async or I/O inside the callback. Never dispatch in client context.
            server.RunAsClient(() =>
            {
                if (!OpenThreadToken(GetCurrentThread(), 8, true, out var token)) throw NativeError();
                using (token)
                {
                    var value = Marshal.AllocHGlobal(4);
                    try
                    {
                        if (!GetTokenInformation(token, 9, value, 4, out int size) || size != 4 || Marshal.ReadInt32(value) != 1)
                            throw new InvalidOperationException("Lab identification token required.");
                    }
                    finally { Marshal.FreeHGlobal(value); }
                    result = ReadLabToken(token);
                }
            });
        }
        catch (Exception ex) when (ex is Win32Exception or IOException or UnauthorizedAccessException or InvalidOperationException)
        { result = null; }
        finally { RequireNoThreadToken(); }
        return result;
    }

    private static bool ServerMatches(NamedPipeClientStream client, SafeProcessHandle expected, uint pid, LabToken own)
    {
        return Alive(expected) && GetNamedPipeServerProcessId(client.SafePipeHandle, out uint actual) && actual == pid &&
            GetNamedPipeServerSessionId(client.SafePipeHandle, out uint session) && session == (uint)own.Session &&
            ProcessToken(expected) == own && Alive(expected);
    }

    internal static async Task<int> RunChildAsync()
    {
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
            var cancel = deadline.Token;
            // Fixed-size bootstrap via redirected stdin from the spawning test; never a secret or command argument.
            var bootstrap = new byte[21];
            await Console.OpenStandardInput().ReadExactlyAsync(bootstrap.AsMemory(), cancel);
            var instance = new Guid(bootstrap.AsSpan(0, 16));
            uint parentPid = BinaryPrimitives.ReadUInt32LittleEndian(bootstrap.AsSpan(16, 4));
            var scenario = (Scenario)bootstrap[20];
            if (instance == Guid.Empty || parentPid == 0 || parentPid == (uint)Environment.ProcessId || !Enum.IsDefined(scenario)) return ChildFailed;
            var own = CurrentLabToken();
            uint expectedPid = scenario == Scenario.WrongServer ? (uint)Environment.ProcessId : parentPid;
            using var parent = OpenProcess(0x101000, false, expectedPid);
            if (!Alive(parent)) return ChildFailed;
            string name = @"\\.\pipe\SentinelCore.Lab." + instance.ToString("N");
            using var client = ConnectClient(name, scenario == Scenario.Anonymous ? 0x00100000u : IdentificationSqos);
            if (!ServerMatches(client, parent, expectedPid, own)) return ChildDeniedServer;
            if (scenario == Scenario.Disconnect) return ChildDisconnected;
            await client.WriteAsync(new byte[] { scenario == Scenario.BadPreamble ? (byte)0 : Preamble }, cancel);
            var ack = new byte[1];
            if (await client.ReadAsync(ack.AsMemory(), cancel) != 1 || ack[0] != Accepted) return ChildDeniedClient;
            if (!ServerMatches(client, parent, expectedPid, own)) return ChildDeniedServer;
            var request = new IpcRequest(Guid.NewGuid(), IpcOperation.GetStatus);
            await IpcFrameStream.WriteRequestAsync(client, request, cancel);
            var reply = await IpcFrameStream.ReadResponseAsync(client, request, cancel);
            return reply.Status == IpcResponseStatus.Simulated ? 0 : ChildFailed;
        }
        catch { return ChildFailed; } // no identity/payload in diagnostics; parent requires exact exit codes
    }

    private static Process SpawnLabChild()
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Missing test host.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardInput = true, CreateNoWindow = true };
        if (string.Equals(Path.GetFileName(executable), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--ipc-lab-child");
        return Process.Start(start) ?? throw new InvalidOperationException("Cannot start lab child.");
    }

    private static async Task<Outcome> ReceiveLab(NamedPipeServerStream server, Task connection, Process child, LabToken own, Scenario scenario, CancellationToken cancel)
    {
        await connection;
        var preamble = new byte[1];
        // Only this fixed public byte is read before authentication. No application decoding or response.
        if (await server.ReadAsync(preamble.AsMemory(), cancel) != 1) return Outcome.NoPreamble;
        if (preamble[0] != Preamble) return Outcome.InvalidPreamble;
        uint expectedPid = scenario == Scenario.WrongClient ? (uint)Environment.ProcessId : (uint)child.Id;
        if (!Alive(child.SafeHandle) || !GetNamedPipeClientProcessId(server.SafePipeHandle, out uint pid) || pid != expectedPid || pid == (uint)Environment.ProcessId)
            return Outcome.ClientPidMismatch;
        var expected = scenario switch
        {
            Scenario.WrongSession => own with { Session = own.Session == 1 ? 2 : 1 },
            Scenario.WrongUser => own with { UserSid = "S-1-0-0" },
            _ => own
        };
        if (!GetNamedPipeClientSessionId(server.SafePipeHandle, out uint session) || session != (uint)expected.Session || ProcessToken(child.SafeHandle) != expected)
            return Outcome.TokenMismatch;
        var peer = ReadPipeClientToken(server);
        if (peer is null) return Outcome.IdentificationFailed;
        if (peer != expected || !Alive(child.SafeHandle)) return Outcome.TokenMismatch;
        await server.WriteAsync(new byte[] { Accepted }, cancel);
        var request = await IpcFrameStream.ReadRequestAsync(server, cancel);
        // A second check binds the token associated with the application frame, not only the preamble.
        if (!GetNamedPipeClientProcessId(server.SafePipeHandle, out pid) || pid != expectedPid || !Alive(child.SafeHandle) || ReadPipeClientToken(server) != expected)
            return Outcome.TokenMismatch;
        await IpcFrameStream.WriteResponseAsync(server, new(request.RequestId, request.Operation, IpcResponseStatus.Simulated), cancel);
        return Outcome.Accepted;
    }

    private static async Task<(Outcome, int)> PeerScenario(Scenario scenario)
    {
        var own = CurrentLabToken();
        var instance = Guid.NewGuid();
        string name = @"\\.\pipe\SentinelCore.Lab." + instance.ToString("N");
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var server = CreateServer(name, own.LogonSid);
        // Queue acceptance before the child can connect and immediately disconnect.
        var connection = server.WaitForConnectionAsync(deadline.Token);
        using var child = SpawnLabChild();
        try
        {
            var bootstrap = new byte[21];
            instance.TryWriteBytes(bootstrap.AsSpan(0, 16));
            BinaryPrimitives.WriteUInt32LittleEndian(bootstrap.AsSpan(16, 4), (uint)Environment.ProcessId);
            bootstrap[20] = (byte)scenario;
            await child.StandardInput.BaseStream.WriteAsync(bootstrap.AsMemory(), deadline.Token);
            await child.StandardInput.BaseStream.FlushAsync(deadline.Token);
            child.StandardInput.Close();
            var outcome = await ReceiveLab(server, connection, child, own, scenario, deadline.Token);
            if (outcome != Outcome.Accepted) server.Dispose(); // signal rejection by closure; no ack
            await child.WaitForExitAsync(deadline.Token);
            return (outcome, child.ExitCode);
        }
        finally
        {
            deadline.Cancel();
            server.Dispose();
            // Only the disposable process started by this test. No process enumeration or external termination.
            if (!child.HasExited) { child.Kill(); if (!child.WaitForExit(3000)) throw new InvalidOperationException("Lab child cleanup failed."); }
        }
    }

    internal static async Task RunPeerTestsAsync()
    {
        int count = 0;
        async Task Check(Scenario scenario, Outcome outcome, int exit, string label)
        {
            if (await PeerScenario(scenario) != (outcome, exit)) throw new InvalidOperationException("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/8 {label}");
        }
        await Check(Scenario.Normal, Outcome.Accepted, 0, "distinct live processes and OS tokens with simulated roundtrip");
        await Check(Scenario.WrongServer, Outcome.NoPreamble, ChildDeniedServer, "child denies unexpected server PID before application data");
        await Check(Scenario.WrongClient, Outcome.ClientPidMismatch, ChildDeniedClient, "server denies unexpected client PID");
        await Check(Scenario.WrongSession, Outcome.TokenMismatch, ChildDeniedClient, "real session evidence compared against wrong expectation");
        await Check(Scenario.WrongUser, Outcome.TokenMismatch, ChildDeniedClient, "real user evidence compared against wrong expectation");
        await Check(Scenario.BadPreamble, Outcome.InvalidPreamble, ChildDeniedClient, "invalid public preamble rejected without application decoding");
        await Check(Scenario.Disconnect, Outcome.NoPreamble, ChildDisconnected, "child disconnects before identification");
        await Check(Scenario.Anonymous, Outcome.IdentificationFailed, ChildDeniedClient, "anonymous pipe token rejected without fallback");
        if (count != 8) throw new InvalidOperationException("Incomplete peer lab.");
        Console.WriteLine("DESK-04C2B peers: 8 tests passed.");
    }
}
