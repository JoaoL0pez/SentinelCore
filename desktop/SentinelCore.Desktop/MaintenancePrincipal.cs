using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32.SafeHandles;

namespace SentinelCore.Desktop;

// Own token only; no impersonation, adjustment, elevation or persistence.
internal sealed record MaintenancePrincipal(string UserSid, string LogonSid, int Session)
{
    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool GetTokenInformation(SafeAccessTokenHandle token, int infoClass,
        IntPtr info, int size, out int needed);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern IntPtr GetCurrentThread();
    [DllImport("advapi32.dll", SetLastError = true, ExactSpelling = true)]
    private static extern bool OpenThreadToken(IntPtr thread, uint access, bool openAsSelf, out SafeAccessTokenHandle token);

    internal static MaintenancePrincipal? Observe()
    {
        try
        {
            RequireNoThreadToken();
            using var identity = WindowsIdentity.GetCurrent(TokenAccessLevels.Query | TokenAccessLevels.Duplicate);
            var evidence = ReadMaintenancePrincipal(identity.AccessToken);
            if (!new WindowsPrincipal(identity).IsInRole(new SecurityIdentifier(WellKnownSidType.InteractiveSid, null))) return null;
            RequireNoThreadToken();
            return evidence;
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException)
        { return null; }
    }

    private static void RequireNoThreadToken()
    {
        bool opened = OpenThreadToken(GetCurrentThread(), 8, true, out var token);
        int error = Marshal.GetLastWin32Error();
        token?.Dispose();
        if (opened || error != 1008) throw new InvalidOperationException("Thread impersonation refused.");
    }

    private static string ReadUserSid(SafeAccessTokenHandle token)
    {
        if (GetTokenInformation(token, 1, IntPtr.Zero, 0, out int needed) ||
            Marshal.GetLastWin32Error() != 122 || needed < IntPtr.Size + 8 || needed > 4096)
            throw new InvalidOperationException("Cannot obtain maintenance user SID.");
        var buffer = Marshal.AllocHGlobal(needed);
        try
        {
            if (!GetTokenInformation(token, 1, buffer, needed, out int actual) || actual > needed || actual < IntPtr.Size + 8)
                throw new InvalidOperationException("Invalid maintenance user SID evidence.");
            var pointer = Marshal.ReadIntPtr(buffer);
            long offset = pointer.ToInt64() - buffer.ToInt64();
            if (offset < 0 || offset > actual - 8 || 8 + 4 * Marshal.ReadByte(pointer, 1) > actual - offset)
                throw new InvalidOperationException("Invalid maintenance user SID size.");
            return new SecurityIdentifier(pointer).Value;
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

    private static MaintenancePrincipal ReadMaintenancePrincipal(SafeAccessTokenHandle token)
    {
        int session;
        var value = Marshal.AllocHGlobal(4);
        try
        {
            if (!GetTokenInformation(token, 20, value, 4, out int size) || size != 4)
                throw new InvalidOperationException("Cannot verify maintenance token elevation.");
            if (Marshal.ReadInt32(value) != 0)
                throw new InvalidOperationException("Run the maintenance candidate from a non-elevated Windows terminal.");
            if (!GetTokenInformation(token, 12, value, 4, out size) || size != 4 || Marshal.ReadInt32(value) <= 0)
                throw new InvalidOperationException("Nonzero maintenance session required.");
            session = Marshal.ReadInt32(value);
        }
        finally { Marshal.FreeHGlobal(value); }
        if (GetTokenInformation(token, 28, IntPtr.Zero, 0, out int needed) ||
            Marshal.GetLastWin32Error() != 122 || needed < IntPtr.Size * 2 + 4 || needed > 4096)
            throw new InvalidOperationException("Cannot obtain maintenance logon SID.");
        var buffer = Marshal.AllocHGlobal(needed);
        try
        {
            if (!GetTokenInformation(token, 28, buffer, needed, out int actual) || actual > needed ||
                actual < IntPtr.Size * 2 + 4 || Marshal.ReadInt32(buffer) != 1)
                throw new InvalidOperationException("Invalid maintenance logon SID evidence.");
            var sidPointer = Marshal.ReadIntPtr(buffer, IntPtr.Size);
            uint flags = unchecked((uint)Marshal.ReadInt32(buffer, IntPtr.Size * 2));
            long offset = sidPointer.ToInt64() - buffer.ToInt64();
            if ((flags & 0xc0000000) != 0xc0000000 || offset < 0 || offset > actual - 8)
                throw new InvalidOperationException("Invalid maintenance logon group.");
            int sidLength = 8 + 4 * Marshal.ReadByte(sidPointer, 1);
            if (sidLength > actual - offset) throw new InvalidOperationException("Invalid SID size.");
            var sid = new SecurityIdentifier(sidPointer).Value;
            if (!sid.StartsWith("S-1-5-5-", StringComparison.Ordinal))
                throw new InvalidOperationException("Unexpected maintenance logon SID.");
            return new MaintenancePrincipal(ReadUserSid(token), sid, session);
        }
        finally { Marshal.FreeHGlobal(buffer); }
    }

}
