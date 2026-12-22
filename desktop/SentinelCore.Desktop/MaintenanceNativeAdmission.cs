using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace SentinelCore.Desktop;

// Native preflight only. No target content, DELETE access, disposition, UI or dispatch.
// First instance and one local pipe instance reserve the physical root; no connection or transport.
internal sealed class MaintenanceNativeAdmission : IDisposable
{
    private readonly SafePipeHandle lease;
    private readonly MaintenanceRootGuard root;
    private readonly MaintenancePrincipal principal;
    private readonly MaintenanceAuthority policy;
    private readonly long generationFloor;
    private readonly DateTimeOffset started;
    private readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
    private bool closed, sealedReview;
    private DateTimeOffset lastObserved;
    private MaintenanceNativeAdmission(SafePipeHandle lease, MaintenanceRootGuard root, MaintenancePrincipal principal,
        MaintenanceAuthority policy, long generationFloor, DateTimeOffset started)
    { this.lease = lease; this.root = root; this.principal = principal; this.policy = policy; this.generationFloor = generationFloor; this.started = started; lastObserved = started; }

    [StructLayout(LayoutKind.Sequential)]
    private struct SecurityAttributes { public int Length; public IntPtr Descriptor; public int Inherit; }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ConvertStringSecurityDescriptorToSecurityDescriptorW(string sddl, uint revision, out IntPtr descriptor, IntPtr size);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern IntPtr LocalFree(IntPtr memory);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafePipeHandle CreateNamedPipeW(string name, uint openMode, uint pipeMode,
        uint maxInstances, uint outSize, uint inSize, uint timeout, ref SecurityAttributes attributes);

    // Only entry intended for a future production caller. Until protected authority provisioning,
    // no native observation, reservation or executor can be reached through this entry.
    internal static MaintenanceNativeAdmission? TryOpenCurrentUser(bool consent, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var policy = MaintenanceAuthority.LoadProduction();
        if (policy is null || !consent) return null;
        // Durable generation floor and policy refresh are not yet provisioned. Never substitute a fixture.
        return null;
    }

    // Internal preflight component; tested with verified fixture policy and disposable roots only.
    // Caller owns and must retain root; this object owns the native reservation only.
    internal static MaintenanceNativeAdmission? TryPrepare(MaintenanceRootGuard root, MaintenanceAuthority? policy,
        MaintenancePrincipal expected, bool consent, long generationFloor, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var now = DateTimeOffset.UtcNow;
        if (policy is null || !policy.Allows(expected, TemporaryScope.CurrentUser, consent, now, generationFloor) ||
            MaintenancePrincipal.Observe() != expected || !root.Recheck(token)) return null;
        string name = @"\\.\pipe\SentinelCore.MaintenanceScope.v1." + MaintenanceRootGuard.ScopeReservationId(root.RootKey).ToString("N");
        // Same protected logon DACL and first-instance semantics as DESK-13M/N; no generic write or create-instance right.
        string sddl = $"D:P(A;;0x00120183;;;{expected.LogonSid})";
        if (!ConvertStringSecurityDescriptorToSecurityDescriptorW(sddl, 1, out var descriptor, IntPtr.Zero)) return null;
        SafePipeHandle? handle = null;
        try
        {
            var sa = new SecurityAttributes { Length = Marshal.SizeOf<SecurityAttributes>(), Descriptor = descriptor };
            handle = CreateNamedPipeW(name, 3 | 0x40000000 | 0x00080000, 0x00000008, 1, 8192, 8192, 1000, ref sa);
            if (handle.IsInvalid) return null;
            var admission = new MaintenanceNativeAdmission(handle, root, expected, policy, generationFloor, now);
            if (!admission.Recheck(token)) return null;
            handle = null; // transfer ownership only after the recheck
            return admission;
        }
        finally { handle?.Dispose(); _ = LocalFree(descriptor); }
    }

    internal bool Recheck(CancellationToken token)
    {
        if (token.IsCancellationRequested) sealedReview = true;
        token.ThrowIfCancellationRequested();
        var now = DateTimeOffset.UtcNow;
        // Budget is cooperative; no authorization of deletion, even if this returns true.
        bool ok = !closed && !sealedReview && !lease.IsClosed && !lease.IsInvalid && now >= started && now >= lastObserved &&
            clock.Elapsed < TimeSpan.FromSeconds(30) && MaintenancePrincipal.Observe() == principal &&
            policy.Allows(principal, TemporaryScope.CurrentUser, true, now, generationFloor);
        try { ok = ok && root.Recheck(token); token.ThrowIfCancellationRequested(); }
        catch (OperationCanceledException) { sealedReview = true; throw; }
        if (!ok) sealedReview = true;
        else lastObserved = now;
        return ok;
    }
    public void Dispose() { if (closed) return; closed = true; lease.Dispose(); }
}
