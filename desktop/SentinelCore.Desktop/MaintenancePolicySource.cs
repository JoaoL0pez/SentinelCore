using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Win32;
using Microsoft.Win32.SafeHandles;

namespace SentinelCore.Desktop;

// Candidate read-only administrative source. The local administrator is the authority in
// personal use; a managed installation must provision this via its administrator instead.
// No enrollment, registry mutation or production enablement in this version.
internal sealed record MaintenancePolicyObservation(MaintenanceAuthority Authority, long Floor, string Digest, string KeyDigest);
internal static class MaintenancePolicySource
{
    private const int MaxEnvelope = 4096;
    internal const string KeyPath = @"SOFTWARE\Policies\SentinelCore\Maintenance";
    internal const string ValueName = "PolicyEnvelopeV1";
    private static bool Trusted(string sid) => sid is "S-1-5-18" or "S-1-5-32-544" or
        "S-1-5-80-956008885-3418522649-1831038044-1853292631-2271478464";

    internal static bool ProtectedDescriptor(byte[] bytes)
    {
        try
        {
            var sd = new RawSecurityDescriptor(bytes, 0);
            if (sd.Owner is null || !Trusted(sd.Owner.Value) || sd.DiscretionaryAcl is null ||
                (sd.ControlFlags & ControlFlags.DiscretionaryAclPresent) == 0) return false;
            foreach (GenericAce entry in sd.DiscretionaryAcl)
            {
                if (entry is not CommonAce ace || ace.IsCallback ||
                    ace.AceQualifier is not (AceQualifier.AccessAllowed or AceQualifier.AccessDenied)) return false;
                // Deny ACEs cannot grant rights. Untrusted allows must be a subset of read rights.
                if (ace.AceQualifier == AceQualifier.AccessAllowed && !Trusted(ace.SecurityIdentifier.Value) &&
                    (unchecked((uint)ace.AccessMask) & ~0x80120019u) != 0) return false;
            }
            return true;
        }
        catch (Exception ex) when (ex is SystemException)
        { return false; }
    }

    [DllImport("advapi32.dll", ExactSpelling = true)]
    private static extern int RegGetKeySecurity(SafeRegistryHandle key, int information, [Out] byte[] descriptor, ref uint length);
    [DllImport("advapi32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int RegQueryValueExW(SafeRegistryHandle key, string name, IntPtr reserved, out uint kind, [Out] byte[] data, ref uint length);
    internal static bool ProtectedKey(RegistryKey key)
    {
        var bytes = new byte[16384]; uint size = (uint)bytes.Length;
        return RegGetKeySecurity(key.Handle, 5, bytes, ref size) == 0 && size > 0 && size <= bytes.Length &&
            ProtectedDescriptor(bytes[..(int)size]);
    }

    // A single bounded REG_BINARY value is read from the fixed 64-bit machine policy path.
    // No HKCU or environment fallback. Strict ACL checks may refuse normal configurations.
    internal static MaintenancePolicyObservation? ReadMachine(DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        try
        {
            using var machine = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
            var chain = new List<RegistryKey>();
            try
            {
                RegistryKey parent = machine;
                foreach (string part in KeyPath.Split('\\'))
                {
                    token.ThrowIfCancellationRequested();
                    var key = parent.OpenSubKey(part, false);
                    if (key is null) return null;
                    chain.Add(key);
                    if (!ProtectedKey(key)) return null;
                    parent = key;
                }
                byte[]? Read()
                {
                    var bytes = new byte[MaxEnvelope]; uint size = (uint)bytes.Length;
                    return RegQueryValueExW(parent.Handle, ValueName, IntPtr.Zero, out uint kind, bytes, ref size) == 0 &&
                        kind == 3 && size > 0 && size <= bytes.Length ? bytes[..(int)size] : null;
                }
                var first = Read(); var second = Read();
                token.ThrowIfCancellationRequested();
                return first is not null && second is not null && first.AsSpan().SequenceEqual(second) && chain.All(ProtectedKey)
                    ? Parse(first, now, token) : null;
            }
            finally { for (int i = chain.Count - 1; i >= 0; i--) chain[i].Dispose(); }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException or ArgumentException or InvalidOperationException)
        { token.ThrowIfCancellationRequested(); return null; }
    }

    // The floor and pin are authoritative only if the containing source is trusted.
    // Same source replacement by an administrator, registry rollback or VM rollback is not prevented.
    internal static MaintenancePolicyObservation? Parse(byte[] bytes, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (bytes.Length is < 1 or > MaxEnvelope) return null;
        bytes = (byte[])bytes.Clone();
        if (bytes.Any(x => x > 127)) return null;
        try
        {
            var f = Encoding.ASCII.GetString(bytes).Split('\n');
            if (f.Length != 7 || f[0] != "SentinelCore-machine-authority-v1" || f[6] != "" ||
                !long.TryParse(f[1], NumberStyles.None, CultureInfo.InvariantCulture, out long floor) || floor < 1 ||
                floor.ToString(CultureInfo.InvariantCulture) != f[1]) return null;
            byte[] Canonical(int i)
            {
                var b = Convert.FromBase64String(f[i]);
                if (Convert.ToBase64String(b) != f[i]) throw new FormatException();
                return b;
            }
            var authority = MaintenanceAuthority.Verify(Canonical(4), Canonical(5), Canonical(3), Canonical(2), floor, now, token);
            return authority is null ? null : new(authority, floor, Convert.ToHexString(SHA256.HashData(bytes)), Convert.ToHexString(Canonical(2)));
        }
        catch (FormatException) { return null; }
    }
}
