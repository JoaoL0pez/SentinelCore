using System.Linq;
using System.Security.Principal;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

// DESK-25: real startup optimization, current user only.
// Writes only HKCU StartupApproved\Run approval bytes for entries that
// already exist in HKCU Run (exact name). The Run command value is never
// read, created, changed or deleted. Machine entries are out of scope.
// Reversible: the session snapshots original approval bytes (or absence)
// and Undo restores them byte for byte after rechecking current state.
internal sealed class StartupRegistryStore : IStartupApprovalFixtureStore
{
    private const string RunPath = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";
    private const string ApprovalPath =
        @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

    public string ScopeProof => StartupSession.HkcuRunScope;

    internal static string CurrentPrincipal()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            return identity.User?.Value ?? Environment.UserName;
        }
        catch { return Environment.UserName; }
    }

    public bool RunEntryExists(string exactName)
    {
        using var run = Registry.CurrentUser.OpenSubKey(RunPath, writable: false);
        return run is not null && run.GetValueNames()
            .Any(name => string.Equals(name, exactName, StringComparison.Ordinal));
    }

    public bool TryReadApproval(string exactName, out byte[]? bytes)
    {
        bytes = null;
        using var approval = Registry.CurrentUser.OpenSubKey(ApprovalPath, writable: false);
        if (approval is null) return false;
        var names = approval.GetValueNames();
        if (!names.Any(name => string.Equals(name, exactName, StringComparison.Ordinal)))
            return false;
        var value = approval.GetValue(exactName, null,
            RegistryValueOptions.DoNotExpandEnvironmentNames);
        // Non-binary or malformed values are present-but-unknown: the
        // session rejects them instead of treating them as enabled.
        bytes = value as byte[] ?? [];
        return true;
    }

    public void WriteApproval(string exactName, byte[] bytes)
    {
        if (!RunEntryExists(exactName))
            throw new InvalidOperationException("Run entry vanished.");
        using var approval = Registry.CurrentUser.CreateSubKey(ApprovalPath, writable: true)
            ?? throw new InvalidOperationException("StartupApproved unavailable.");
        approval.SetValue(exactName, bytes, RegistryValueKind.Binary);
    }

    public void DeleteApproval(string exactName)
    {
        using var approval = Registry.CurrentUser.OpenSubKey(ApprovalPath, writable: true);
        approval?.DeleteValue(exactName, throwOnMissingValue: false);
    }
}
