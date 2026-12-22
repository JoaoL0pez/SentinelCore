using System.ComponentModel;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;
using SentinelCore.Core;

namespace SentinelCore.ReadTests;

// Test-only, one process, one pipe instance, no dispatcher, no real data.
internal static partial class WindowsPipeLabTests
{
    private const uint ClientRights = 0x00120183; // read/write data, attributes, READ_CONTROL, SYNCHRONIZE; no append/create instance
    private const uint Overlapped = 0x40000000;
    private const uint FirstInstance = 0x00080000;
    private const uint RejectRemote = 0x00000008;
    private const uint IdentificationSqos = 0x00110000;

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes
    {
        public int Length;
        public IntPtr Descriptor;
        public int Inherit;
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int infoClass,
        IntPtr info, int size, out int needed);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string sddl,
        uint revision, out IntPtr descriptor, IntPtr size);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern IntPtr LocalFree(IntPtr memory);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafePipeHandle CreateNamedPipeW(string name, uint openMode, uint pipeMode,
        uint maxInstances, uint outSize, uint inSize, uint timeout, ref SecurityAttributes attributes);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafePipeHandle CreateFileW(string name, uint access, uint share, IntPtr attributes,
        uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out uint pid);
    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    private static extern bool GetNamedPipeServerProcessId(SafePipeHandle pipe, out uint pid);

    private static Win32Exception NativeError() => new(Marshal.GetLastWin32Error());
    private static string GetLabLogonSid()
    {
        using var identity = WindowsIdentity.GetCurrent(TokenAccessLevels.Query);
        using var token = identity.AccessToken;
        return ReadLabToken(token).LogonSid;
    }

    private static LabToken ReadLabToken(SafeAccessTokenHandle token)
    {
        int session;
        var value = Marshal.AllocHGlobal(4);
        try
        {
            if (!GetTokenInformation(token, 20, value, 4, out int size) || size != 4)
                throw new InvalidOperationException("Cannot verify lab token elevation.");
            if (Marshal.ReadInt32(value) != 0)
                throw new InvalidOperationException("Run the IPC lab from a non-elevated Windows terminal.");
            if (!GetTokenInformation(token, 12, value, 4, out size) || size != 4 || Marshal.ReadInt32(value) <= 0)
                throw new InvalidOperationException("Nonzero lab session required.");
            session = Marshal.ReadInt32(value);
        }
        finally { Marshal.FreeHGlobal(value); }
        if (GetTokenInformation(token, 28, IntPtr.Zero, 0, out int needed) ||
            Marshal.GetLastWin32Error() != 122 || needed < IntPtr.Size * 2 + 4 || needed > 4096)
            throw new InvalidOperationException("Cannot obtain lab logon SID.");
        var buffer = Marshal.AllocHGlobal(needed);
        try
        {
            if (!GetTokenInformation(token, 28, buffer, needed, out int actual) || actual > needed ||
                actual < IntPtr.Size * 2 + 4 || Marshal.ReadInt32(buffer) != 1)
                throw new InvalidOperationException("Invalid lab logon SID evidence.");
            var sidPointer = Marshal.ReadIntPtr(buffer, IntPtr.Size);
            uint flags = unchecked((uint)Marshal.ReadInt32(buffer, IntPtr.Size * 2));
            long offset = sidPointer.ToInt64() - buffer.ToInt64();
            if ((flags & 0xc0000000) != 0xc0000000 || offset < 0 || offset > actual - 8)
                throw new InvalidOperationException("Invalid lab logon group.");
            int sidLength = 8 + 4 * Marshal.ReadByte(sidPointer, 1);
            if (sidLength > actual - offset) throw new InvalidOperationException("Invalid SID size.");
            var sid = new SecurityIdentifier(sidPointer).Value;
            if (!sid.StartsWith("S-1-5-5-", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected lab logon SID.");
            return new LabToken(ReadUserSid(token), sid, session);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static string NewName() => @"\\.\pipe\SentinelCore.Lab." + Guid.NewGuid().ToString("N");
    private static NamedPipeServerStream CreateServer(string name, string logonSid)
    {
        // Protected DACL; no broad group or generic write. Only the lab logon SID is granted data rights.
        string sddl = $"D:P(A;;0x{ClientRights:x8};;;{logonSid})";
        if (!ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl, 1, out var descriptor, IntPtr.Zero))
            throw NativeError();
        try
        {
            var sa = new SecurityAttributes { Length = Marshal.SizeOf<SecurityAttributes>(), Descriptor = descriptor };
            var handle = CreateNamedPipeW(name, 3 | Overlapped | FirstInstance, RejectRemote, 1, 8192, 8192, 1000, ref sa);
            if (handle.IsInvalid) { var error = NativeError(); handle.Dispose(); throw error; }
            try { return new NamedPipeServerStream(PipeDirection.InOut, true, false, handle); }
            catch { handle.Dispose(); throw; }
        }
        finally { _ = LocalFree(descriptor); }
    }

    private static NamedPipeClientStream ConnectClient(string name, uint sqos = IdentificationSqos)
    {
        var handle = CreateFileW(name, ClientRights, 0, IntPtr.Zero, 3, Overlapped | sqos, IntPtr.Zero);
        if (handle.IsInvalid) { var error = NativeError(); handle.Dispose(); throw error; }
        try { return new NamedPipeClientStream(PipeDirection.InOut, true, true, handle); }
        catch { handle.Dispose(); throw; }
    }

    private static async Task Pair(string sid, Func<NamedPipeServerStream, NamedPipeClientStream, Task> test)
    {
        string name = NewName();
        using var server = CreateServer(name, sid);
        using var client = ConnectClient(name);
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await server.WaitForConnectionAsync(deadline.Token);
        // Before any application bytes, require both OS-reported endpoints to be this exact live process.
        // NOT authentication between separate processes or proof of executable integrity.
        if (!GetNamedPipeClientProcessId(server.SafePipeHandle, out uint clientPid) ||
            !GetNamedPipeServerProcessId(client.SafePipeHandle, out uint serverPid) ||
            clientPid != (uint)Environment.ProcessId || serverPid != (uint)Environment.ProcessId)
            throw new InvalidOperationException("Unexpected lab endpoint.");
        await test(server, client);
    }

    private static async Task<bool> Throws<T>(Func<Task> action) where T : Exception
    {
        try { await action(); return false; } catch (T) { return true; }
    }

    internal static async Task RunAsync()
    {
        int count = 0;
        void Check(bool value, string label)
        {
            if (!value) throw new InvalidOperationException("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/10 {label}");
        }
        var sid = GetLabLogonSid();
        Check(sid.Length > 0, "real non-elevated token with nonzero session and logon SID");
        string name = NewName();
        using (var server = CreateServer(name, sid))
        {
            bool collision = false;
            try { using var duplicate = CreateServer(name, sid); }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 5) { collision = true; }
            Check(collision, "first-instance collision rejected");
            using var denied = CreateFileW(name, 0x40000000, 0, IntPtr.Zero, 3, Overlapped | IdentificationSqos, IntPtr.Zero);
            int error = Marshal.GetLastWin32Error();
            Check(denied.IsInvalid && error == 5, "generic write denied by logon DACL");
        }
        await Pair(sid, (server, client) => { Check(server.IsConnected && client.IsConnected, "local handles and OS endpoint PIDs verified"); return Task.CompletedTask; });
        var request = new IpcRequest(Guid.NewGuid(), IpcOperation.GetStatus);
        await Pair(sid, async (server, client) =>
        {
            await IpcFrameStream.WriteRequestAsync(client, request);
            var received = await IpcFrameStream.ReadRequestAsync(server);
            await IpcFrameStream.WriteResponseAsync(server, new(received.RequestId, received.Operation, IpcResponseStatus.Simulated));
            var result = await IpcFrameStream.ReadResponseAsync(client, request);
            Check(received == request && result.Status == IpcResponseStatus.Simulated, "typed simulated roundtrip over real pipe");
        });
        await Pair(sid, async (server, client) =>
        {
            await client.WriteAsync(new byte[] { 1, 16, 0, 0 });
            Check(await Throws<InvalidDataException>(() => IpcFrameStream.ReadRequestAsync(server)), "oversized header rejected without payload");
        });
        await Pair(sid, async (server, client) =>
        {
            await client.WriteAsync(new byte[] { 10, 0, 0, 0, 123 });
            client.Dispose();
            Check(await Throws<EndOfStreamException>(() => IpcFrameStream.ReadRequestAsync(server)), "truncated frame rejected after disconnect");
        });
        await Pair(sid, async (server, client) =>
        {
            await IpcFrameStream.WriteResponseAsync(server, new(Guid.NewGuid(), request.Operation, IpcResponseStatus.Simulated));
            Check(await Throws<InvalidDataException>(() => IpcFrameStream.ReadResponseAsync(client, request)), "mismatched response rejected");
        });
        using (var server = CreateServer(NewName(), sid))
        using (var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200)))
            Check(await Throws<OperationCanceledException>(() => server.WaitForConnectionAsync(cancel.Token)), "pending connection cancellation");
        await Pair(sid, async (server, client) =>
        {
            using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
            Check(await Throws<OperationCanceledException>(() => IpcFrameStream.ReadRequestAsync(server, cancel.Token)), "pending read cancellation");
        });
        if (count != 10) throw new InvalidOperationException("Incomplete Windows pipe lab.");
        Console.WriteLine("DESK-04C2A pipe: 10 tests passed.");
    }
}
