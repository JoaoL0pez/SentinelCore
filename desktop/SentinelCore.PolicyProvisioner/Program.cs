using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;
using SentinelCore.Desktop;
using SentinelCore.PolicyProvisioner;

// Dedicated candidate. Not installed, launched or elevated by SentinelCore. Publication requires
// an existing protected machine key; no key creation, ACL change, deletion or recovery fallback.
if (args.Length != 6 || args[0] is not ("--preview" or "--publish-isolated")) return 2;
try
{
    bool publish = args[0] == "--publish-isolated";
    if (publish && !IsAdministrator()) return 2;
    var pin = Convert.FromHexString(args[2]);
    if (pin.Length != 32 || new SecurityIdentifier(args[3]).Value != args[3] ||
        !long.TryParse(args[4], NumberStyles.None, CultureInfo.InvariantCulture, out long floor) || floor < 1) return 2;
    if (!LocalPolicyFile(args[1])) return 2;
    using var input = new FileStream(args[1], FileMode.Open, FileAccess.Read, FileShare.Read);
    if (input.Length is < 1 or > 4096) return 2;
    byte[] candidate = new byte[(int)input.Length]; input.ReadExactly(candidate);
    if (input.ReadByte() != -1) return 2;
    using var reservation = new Mutex(false, @"Global\SentinelCore-MaintenancePolicyPublication-v1");
    bool held = false, writeAttempted = false;
    try
    {
        held = reservation.WaitOne(0);
        if (!held) return 2;
        using var store = new MachinePolicyStore(publish);
        var result = PolicyPublication.Run(store.Read, bytes =>
        {
            if (!publish || !IsAdministrator()) return false;
            writeAttempted = true;
            return store.Write(bytes, args[5]);
        }, candidate, pin,
            args[3], floor, args[5], publish, CancellationToken.None);
        Console.WriteLine(result);
        return result is PublicationState.Preview or PublicationState.Confirmed ? 0 : result == PublicationState.Indeterminate ? 3 : 2;
    }
    catch (AbandonedMutexException) { held = true; return 2; }
    catch (Exception) { Console.WriteLine(writeAttempted ? "Indeterminate" : "Refused"); return writeAttempted ? 3 : 2; }
    finally { if (held) reservation.ReleaseMutex(); }
}
catch (Exception) { Console.WriteLine("Refused"); return 2; }

// Best-effort local path preflight; signed bytes remain the trust boundary.
static bool LocalPolicyFile(string path)
{
    if (path.Length < 4 || !char.IsAsciiLetter(path[0]) || path[1] != ':' || path[2] != '\\' ||
        Path.GetFullPath(path) != path || path[2..].Contains(':') || new DriveInfo(path[..3]).DriveType != DriveType.Fixed) return false;
    string current = path;
    while (true)
    {
        if ((File.GetAttributes(current) & (FileAttributes.ReparsePoint | FileAttributes.Offline | FileAttributes.Device)) != 0) return false;
        var parent = Path.GetDirectoryName(current);
        if (parent is null) return true;
        current = parent;
    }
}

static bool IsAdministrator()
{
    using var thread = WindowsIdentity.GetCurrent(true);
    if (thread is not null) return false;
    using var identity = WindowsIdentity.GetCurrent(TokenAccessLevels.Query | TokenAccessLevels.Duplicate);
    return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
}

internal sealed class MachinePolicyStore : IDisposable
{
    private readonly RegistryKey machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
    private readonly List<RegistryKey> chain = [];
    private readonly bool writable;
    private bool ready;
    internal MachinePolicyStore(bool writable)
    {
        this.writable = writable;
        RegistryKey parent = machine;
        var parts = MaintenancePolicySource.KeyPath.Split('\\');
        try
        {
            for (int i = 0; i < parts.Length; i++)
            {
                var key = writable && i == parts.Length - 1
                    ? parent.OpenSubKey(parts[i], RegistryKeyPermissionCheck.ReadWriteSubTree, RegistryRights.ReadKey | RegistryRights.SetValue)
                    : parent.OpenSubKey(parts[i], false);
                if (key is null) return;
                chain.Add(key); parent = key;
                if (!MaintenancePolicySource.ProtectedKey(key)) return;
            }
            ready = true;
        }
        catch { Dispose(); throw; }
    }
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int RegQueryValueExW(SafeRegistryHandle key, string name, IntPtr reserved, out uint kind, [Out] byte[] data, ref uint length);
    private bool Protected() => ready && chain.All(MaintenancePolicySource.ProtectedKey);
    internal PolicyValue Read()
    {
        if (!Protected()) return new(false, null);
        var bytes = new byte[4096]; uint size = (uint)bytes.Length;
        int result = RegQueryValueExW(chain[^1].Handle, MaintenancePolicySource.ValueName, IntPtr.Zero, out uint kind, bytes, ref size);
        if (!Protected()) return new(false, null);
        if (result == 2) return new(true, null); // existing key, missing value only
        return result == 0 && kind == 3 && size > 0 && size <= bytes.Length ? new(true, bytes[..(int)size]) : new(false, null);
    }
    internal bool Write(byte[] bytes, string expected)
    {
        if (!writable || !Protected() || bytes.Length is < 1 or > 4096) return false;
        var predecessor = Read();
        if (!predecessor.Known || (predecessor.Bytes is null ? "ABSENT" : Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(predecessor.Bytes))) != expected) return false;
        chain[^1].SetValue(MaintenancePolicySource.ValueName, bytes, RegistryValueKind.Binary);
        chain[^1].Flush();
        var observed = MaintenancePolicySource.ReadMachine(DateTimeOffset.UtcNow, CancellationToken.None);
        return Protected() && observed?.Digest == Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    }
    public void Dispose()
    {
        ready = false;
        for (int i = chain.Count - 1; i >= 0; i--) chain[i].Dispose();
        machine.Dispose();
    }
}
