using System.Buffers.Binary;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;

namespace SentinelCore.Desktop;

// Desktop root guard is read-only. The isolated disposition candidate is compiled only in ReadTests.
// Hold the complete directory chain; refusing share-delete is not a proof against every race.
internal sealed class MaintenanceRootGuard : IDisposable
{
    internal readonly record struct DirectoryIdentity(uint Volume, ulong Index);
    private readonly List<(SafeFileHandle Handle, string Path, DirectoryIdentity Key)> chain = [];
    private bool closed;
    internal DirectoryIdentity RootKey => chain[^1].Key;
    private MaintenanceRootGuard() { }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeInfo
    {
        public uint Attributes, CreationLow, CreationHigh, AccessLow, AccessHigh, WriteLow, WriteHigh;
        public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security,
        uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out NativeInfo info);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, StringBuilder path, uint capacity, uint flags);

    private static bool Exact(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static bool Overlaps(string a, string b) => Exact(a, b) || a.StartsWith(b + "\\", StringComparison.OrdinalIgnoreCase) ||
        b.StartsWith(a + "\\", StringComparison.OrdinalIgnoreCase);

    // First release candidate deliberately excludes redirected/nonstandard local app data and Windows scope.
    internal static string? SelectRoot(TemporaryScope scope, string profile, string local, string windows)
    {
        if (scope != TemporaryScope.CurrentUser || !FileIntegrity.IsLocalPath(profile) ||
            !FileIntegrity.IsLocalPath(local) || !FileIntegrity.IsLocalPath(windows) || Overlaps(profile, windows) ||
            !Exact(local, Path.Combine(profile, "AppData", "Local"))) return null;
        return MaintenanceRead.RootFromKnownFolder(local);
    }

    internal static MaintenanceRootGuard? TryOpenCurrentUser(TemporaryScope scope, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (scope != TemporaryScope.CurrentUser) return null;
        try
        {
            string Folder(Environment.SpecialFolder f) => Environment.GetFolderPath(f, Environment.SpecialFolderOption.DoNotVerify);
            var root = SelectRoot(scope, Folder(Environment.SpecialFolder.UserProfile), Folder(Environment.SpecialFolder.LocalApplicationData), Folder(Environment.SpecialFolder.Windows));
            return root is null ? null : OpenDirectory(root, token);
        }
        catch (Exception ex) when (Expected(ex)) { return null; }
    }

    private static bool Expected(Exception ex) => ex is IOException or InvalidDataException or UnauthorizedAccessException or
        ArgumentException or NotSupportedException or System.Security.SecurityException;
    private static DirectoryIdentity Inspect(SafeFileHandle handle, string path)
    {
        if (handle.IsInvalid || handle.IsClosed || !GetFileInformationByHandle(handle, out var info) ||
            !FileIntegrity.IsEligibleAttributes((FileAttributes)info.Attributes, true)) throw new InvalidDataException("Root handle refused.");
        var key = new DirectoryIdentity(info.Volume, ((ulong)info.IndexHigh << 32) | info.IndexLow);
        var buffer = new StringBuilder(512);
        uint n = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, 0);
        if (key.Index == 0 || n == 0 || n >= buffer.Capacity ||
            !Exact(buffer.ToString().TrimEnd('\\'), (@"\\?\" + path).TrimEnd('\\')))
            throw new InvalidDataException("Root path refused.");
        return key;
    }

    // Internal metadata seam for disposable test directories. No file enumeration or content access.
    internal static MaintenanceRootGuard? OpenDirectory(string path, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (!FileIntegrity.IsLocalPath(path)) return null;
        var guard = new MaintenanceRootGuard();
        bool success = false;
        try
        {
            var volume = new DriveInfo(path[..3]);
            if (volume.DriveType != DriveType.Fixed || !Exact(volume.DriveFormat, "NTFS")) return null;
            string folder = path[..3];
            void Hold(string directory)
            {
                token.ThrowIfCancellationRequested();
                // FILE_READ_ATTRIBUTES, FILE_SHARE_READ | FILE_SHARE_WRITE, OPEN_EXISTING,
                // FILE_FLAG_OPEN_REPARSE_POINT | FILE_FLAG_BACKUP_SEMANTICS. No DELETE access.
                var handle = CreateFileW(directory, 0x80, 3, IntPtr.Zero, 3, 0x02200000, IntPtr.Zero);
                try
                {
                    var key = Inspect(handle, directory);
                    if (guard.chain.Count > 0 && key.Volume != guard.chain[0].Key.Volume)
                        throw new InvalidDataException("Volume changed.");
                    guard.chain.Add((handle, directory, key));
                }
                catch { handle.Dispose(); throw; }
            }
            Hold(folder);
            foreach (var part in path[3..].Split('\\')) { folder = Path.Combine(folder, part); Hold(folder); }
            success = guard.Recheck(token);
            return success ? guard : null;
        }
        catch (Exception ex) when (Expected(ex)) { return null; }
        finally { if (!success) guard.Dispose(); }
    }

    internal bool MatchesRoot(string path, CancellationToken token) => Recheck(token) && Exact(chain[^1].Path, path);

    internal bool Recheck(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (closed || chain.Count == 0) return false;
        try
        {
            foreach (var item in chain)
            {
                token.ThrowIfCancellationRequested();
                if (Inspect(item.Handle, item.Path) != item.Key) return false;
            }
            token.ThrowIfCancellationRequested();
            return true;
        }
        catch (Exception ex) when (Expected(ex)) { return false; }
    }

    internal sealed record LeafSnapshot(string Name, DirectoryIdentity Root, DirectoryIdentity File,
        long Bytes, long Created, long Written, uint Attributes);

    private LeafSnapshot? ReadLeaf(SafeFileHandle handle, string path, string name, DateTimeOffset now)
    {
        if (handle.IsInvalid || !GetFileInformationByHandle(handle, out var info) || info.Links != 1 ||
            info.Volume != RootKey.Volume || !FileIntegrity.IsEligibleAttributes((FileAttributes)info.Attributes, false)) return null;
        var key = new DirectoryIdentity(info.Volume, ((ulong)info.IndexHigh << 32) | info.IndexLow);
        var buffer = new StringBuilder(512);
        uint n = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, 0);
        if (key.Index == 0 || n == 0 || n >= buffer.Capacity || !Exact(buffer.ToString(), @"\\?\" + path) ||
            Path.GetFileName(buffer.ToString()) != name) return null;
        long bytes = checked((long)(((ulong)info.SizeHigh << 32) | info.SizeLow));
        long created = checked((long)(((ulong)info.CreationHigh << 32) | info.CreationLow));
        long written = checked((long)(((ulong)info.WriteHigh << 32) | info.WriteLow));
        if (bytes > 64L * 1024 * 1024 || MaintenanceRead.Classify(name, (FileAttributes)info.Attributes, now,
            DateTime.FromFileTimeUtc(created), DateTime.FromFileTimeUtc(written)) != TemporaryEntryState.EligibleMetadata) return null;
        return new(name, RootKey, key, bytes, created, written, info.Attributes);
    }

    // First-level leaf only. No content access or deletion; handle closes before returning.
    internal LeafSnapshot? ObserveLeaf(string name, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (string.IsNullOrEmpty(name) || name.Contains('\\') || name.Contains('/') || !Recheck(token)) return null;
        try
        {
            string path = Path.Combine(chain[^1].Path, name);
            if (!FileIntegrity.IsLocalPath(path)) return null;
            using var handle = CreateFileW(path, 0x80, 1, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
            LeafSnapshot? Read() => ReadLeaf(handle, path, name, now);
            var before = Read();
            if (before is null || !Recheck(token) || Read() != before) return null;
            token.ThrowIfCancellationRequested(); return before;
        }
        catch (Exception ex) when (Expected(ex) || ex is OverflowException) { return null; }
    }

#if SENTINELCORE_EXECUTOR_FIXTURE
    // This native mutation candidate is compiled only into ReadTests, not the desktop binary.
    // Exact snapshot is obtained from the consumed review, never an arbitrary external path.
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int infoClass, ref byte disposition, uint size);

    internal MaintenanceRemovalState RemoveReviewedLeaf(LeafSnapshot expected, Func<bool> authorize, CancellationToken token)
    {
        bool attempted = false;
        try
        {
            token.ThrowIfCancellationRequested();
            if (!Recheck(token) || expected.Root != RootKey || string.IsNullOrEmpty(expected.Name) ||
                expected.Name.Contains('\\') || expected.Name.Contains('/')) return MaintenanceRemovalState.Blocked;
            string path = Path.Combine(chain[^1].Path, expected.Name);
            if (!FileIntegrity.IsLocalPath(path)) return MaintenanceRemovalState.Blocked;
            using var handle = CreateFileW(path, 0x00010080, 0, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
            if (ReadLeaf(handle, path, expected.Name, DateTimeOffset.UtcNow) != expected || !Recheck(token) || !authorize() ||
                !Recheck(token) || ReadLeaf(handle, path, expected.Name, DateTimeOffset.UtcNow) != expected)
                return MaintenanceRemovalState.Blocked;
            token.ThrowIfCancellationRequested();
            byte disposition = 1;
            attempted = true;
            if (!SetFileInformationByHandle(handle, 4, ref disposition, 1)) return MaintenanceRemovalState.NativeRejected;
            handle.Dispose();
            // Cancellation cannot erase a disposition already attempted. Verify before returning.
            using var check = CreateFileW(path, 0x80, 3, IntPtr.Zero, 3, 0x00200000, IntPtr.Zero);
            int error = Marshal.GetLastWin32Error();
            return check.IsInvalid && error == 2 && Recheck(CancellationToken.None)
                ? MaintenanceRemovalState.Removed : MaintenanceRemovalState.Indeterminate;
        }
        catch (OperationCanceledException) { return attempted ? MaintenanceRemovalState.Indeterminate : MaintenanceRemovalState.Cancelled; }
        catch (Exception ex) when (Expected(ex) || ex is OverflowException || ex is InvalidOperationException)
        { return attempted ? MaintenanceRemovalState.Indeterminate : MaintenanceRemovalState.Blocked; }
    }
#endif

    // Same physical root => same candidate reservation key across reviews, users and sessions.
    // Serial/index is not globally unique; collisions deny work conservatively. Not a trust anchor.
    internal static Guid ScopeReservationId(DirectoryIdentity key)
    {
        if (key.Index == 0) throw new ArgumentException("Invalid root identity.");
        Span<byte> bytes = stackalloc byte[12];
        BinaryPrimitives.WriteUInt32LittleEndian(bytes, key.Volume);
        BinaryPrimitives.WriteUInt64LittleEndian(bytes[4..], key.Index);
        return new Guid(SHA256.HashData(bytes)[..16]);
    }

    public void Dispose()
    {
        if (closed) return;
        closed = true;
        for (int i = chain.Count - 1; i >= 0; i--) chain[i].Handle.Dispose();
    }
}
