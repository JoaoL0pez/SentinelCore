using System.IO;
using System.Buffers.Binary;
using System.ComponentModel;
using System.Diagnostics;
using System.Reflection;
using System.Security.Principal;

namespace SentinelCore.ReadTests;

// DESK-13M/N: reuse the test-only token and first-instance local pipe primitives.
// The pipe is an exclusive lifetime reservation, not a transport or production lock.
internal static partial class WindowsPipeLabTests
{
    internal const int LeaseBusy = 41;
    private const int LeaseRejected = 42, LeaseDisconnected = 43;
    private const byte LeaseReady = 0x61, LeaseRelease = 0x62;

    private static LabToken MaintenanceToken()
    {
        RequireNoThreadToken();
        var processToken = CurrentLabToken();
        // IsInRole duplicates a primary token at Identification level internally.
        // Grant only query and duplicate on our own token handle; no impersonation or elevation.
        using var identity = WindowsIdentity.GetCurrent(TokenAccessLevels.Query | TokenAccessLevels.Duplicate);
        if (ReadLabToken(identity.AccessToken) != processToken ||
            !new WindowsPrincipal(identity).IsInRole(new SecurityIdentifier(WellKnownSidType.InteractiveSid, null)))
            throw new InvalidOperationException("Interactive maintenance fixture token required.");
        RequireNoThreadToken();
        return processToken;
    }

    internal static LabToken? TryMaintenanceToken()
    {
        try { return MaintenanceToken(); }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or UnauthorizedAccessException or System.Security.SecurityException)
        { return null; }
    }

    internal static System.IO.Pipes.NamedPipeServerStream? TryReserveMaintenanceFixture(Guid id, LabToken expected)
    {
        if (id == Guid.Empty || TryMaintenanceToken() != expected) return null;
        try
        {
            var lease = CreateServer(LeaseName(id), expected.LogonSid);
            if (TryMaintenanceToken() == expected) return lease;
            lease.Dispose(); return null;
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or IOException or UnauthorizedAccessException or System.Security.SecurityException)
        { return null; }
    }

    private static string LeaseName(Guid id) => id != Guid.Empty
        ? @"\\.\pipe\SentinelCore.MaintenanceLab." + id.ToString("N")
        : throw new InvalidOperationException("Empty fixture lease identifier.");

    internal static async Task<int> RunMaintenanceLeaseChildAsync()
    {
        try
        {
            using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var input = Console.OpenStandardInput();
            var bytes = new byte[21];
            await input.ReadExactlyAsync(bytes.AsMemory(), deadline.Token);
            var id = new Guid(bytes.AsSpan(0, 16));
            uint parentPid = BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(16, 4));
            byte mode = bytes[20];
            if (id == Guid.Empty || parentPid == 0 || parentPid == (uint)Environment.ProcessId || mode > 1)
                return LeaseRejected;
            var own = MaintenanceToken();
            using var parent = OpenProcess(0x101000, false, parentPid);
            if (!Alive(parent) || ProcessToken(parent) != own) return LeaseRejected;
            System.IO.Pipes.NamedPipeServerStream lease;
            try { lease = CreateServer(LeaseName(id), own.LogonSid); }
            catch (Win32Exception ex) when (ex.NativeErrorCode == 5) { return LeaseBusy; }
            using (lease)
            {
                if (!Alive(parent) || ProcessToken(parent) != own || MaintenanceToken() != own) return LeaseRejected;
                if (mode == 0) return 0;
                // No pipe client, connection, application data or file operation.
                var output = Console.OpenStandardOutput();
                await output.WriteAsync(new byte[] { LeaseReady }, deadline.Token);
                await output.FlushAsync(deadline.Token);
                var release = new byte[1];
                if (await input.ReadAsync(release.AsMemory(), deadline.Token) != 1) return LeaseDisconnected;
                return release[0] == LeaseRelease && Alive(parent) && ProcessToken(parent) == own && MaintenanceToken() == own
                    ? 0 : LeaseRejected;
            }
        }
        catch { return LeaseRejected; }
    }

    private static Process SpawnMaintenanceLeaseChild()
    {
        var executable = Environment.ProcessPath ?? throw new InvalidOperationException("Missing test host.");
        var start = new ProcessStartInfo(executable) { UseShellExecute = false, RedirectStandardInput = true,
            RedirectStandardOutput = true, CreateNoWindow = true };
        if (string.Equals(Path.GetFileName(executable), "dotnet.exe", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetExecutingAssembly().Location);
        start.ArgumentList.Add("--maintenance-lease-fixture-child");
        return Process.Start(start) ?? throw new InvalidOperationException("Cannot start maintenance fixture child.");
    }

    private static async Task BootstrapLease(Process child, Guid id, byte mode, CancellationToken token)
    {
        var bytes = new byte[21];
        id.TryWriteBytes(bytes.AsSpan(0, 16));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(16, 4), (uint)Environment.ProcessId);
        bytes[20] = mode;
        await child.StandardInput.BaseStream.WriteAsync(bytes.AsMemory(), token);
        await child.StandardInput.BaseStream.FlushAsync(token);
    }

    // Only a Process returned by SpawnMaintenanceLeaseChild is passed here.
    private static void StopOwnedLeaseChild(Process child)
    {
        if (!child.HasExited)
        {
            try { child.Kill(); }
            catch (InvalidOperationException) when (child.HasExited) { }
            if (!child.WaitForExit(5000)) throw new InvalidOperationException("Fixture child did not terminate.");
        }
    }

    internal static async Task<int> ProbeLease(Guid id, byte mode = 0)
    {
        using var child = SpawnMaintenanceLeaseChild();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        try
        {
            await BootstrapLease(child, id, mode, deadline.Token);
            child.StandardInput.Close();
            await child.WaitForExitAsync(deadline.Token);
            return child.ExitCode;
        }
        finally { StopOwnedLeaseChild(child); }
    }

    internal static async Task RunMaintenanceLeaseFixtureAsync()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13M/N failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/10 {label}");
        }
        var own = MaintenanceToken();
        Check(own.UserSid.Length > 0 && own.LogonSid.Length > 0 && own.Session > 0, "real interactive non elevated process token");
        Check(MaintenanceToken() == own, "fresh token evidence matches review");
        Check(MaintenanceToken() != (own with { UserSid = "S-1-5-18" }) &&
            MaintenanceToken() != (own with { LogonSid = "S-1-5-5-0-0" }) &&
            MaintenanceToken() != (own with { Session = 0 }), "wrong user logon and session evidence rejected");
        Check(await ProbeLease(Guid.Empty) == LeaseRejected && await ProbeLease(Guid.NewGuid(), 2) == LeaseRejected,
            "invalid fixture bootstrap refused");
        var id = Guid.NewGuid();
        using (var lease = CreateServer(LeaseName(id), own.LogonSid))
        {
            Check(await ProbeLease(id) == LeaseBusy, "distinct process denied while reservation held");
            Check(await ProbeLease(Guid.NewGuid()) == 0, "independent fixture reservation admitted");
            Check(await ProbeLease(id) == LeaseBusy && MaintenanceToken() == own, "reservation retained across observations");
        }
        Check(await ProbeLease(id) == 0, "fresh process admitted after release");
        using var child = SpawnMaintenanceLeaseChild();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(12));
        try
        {
            await BootstrapLease(child, id, 1, deadline.Token);
            var ready = new byte[1];
            await child.StandardOutput.BaseStream.ReadExactlyAsync(ready.AsMemory(), deadline.Token);
            Check(ready[0] == LeaseReady && !child.HasExited && ProcessToken(child.SafeHandle) == own &&
                await ProbeLease(id) == LeaseBusy, "live child token matches and parent sees held reservation");
            // End only this spawned fixture child, never an external process or a service.
            StopOwnedLeaseChild(child);
            Check(child.HasExited && await ProbeLease(id) == 0, "fresh reservation after owned child termination");
        }
        finally { StopOwnedLeaseChild(child); }
        Console.WriteLine("DESK-13M/N maintenance identity lease fixture: 10 tests passed.");
    }
}
