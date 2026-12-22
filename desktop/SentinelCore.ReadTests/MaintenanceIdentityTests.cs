using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32.SafeHandles;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// Test executable only. No production entry point or arbitrary file selection.
// Metadata handles are not an authorization or a race-free deletion primitive.
internal static partial class MaintenanceIdentityTests
{
    private const uint ReadAttributes = 0x80, ShareRead = 1, ShareWrite = 2, OpenExisting = 3;
    private const uint OpenReparsePoint = 0x00200000, BackupSemantics = 0x02000000;
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeInfo
    {
        public uint Attributes, CreationLow, CreationHigh, AccessLow, AccessHigh, WriteLow, WriteHigh;
        public uint Volume, SizeHigh, SizeLow, Links, IndexHigh, IndexLow;
    }
    private sealed record Identity(uint Volume, ulong Index);
    private sealed record Snapshot(Identity Root, Identity Parent, Identity File, long Bytes, long Created, long Written, uint Attributes);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern SafeFileHandle CreateFileW(string path, uint access, uint share, IntPtr security,
        uint disposition, uint flags, IntPtr template);
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileInformationByHandle(SafeFileHandle handle, out NativeInfo info);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle, StringBuilder path, uint capacity, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CreateHardLinkW(string newName, string existing, IntPtr security);

    private static ulong Join(uint hi, uint lo) => ((ulong)hi << 32) | lo;
    private static Identity Key(NativeInfo info) => new(info.Volume, Join(info.IndexHigh, info.IndexLow));
    private static bool Exact(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    private static NativeInfo InspectHandle(SafeFileHandle handle, string expected, bool directory)
    {
        if (handle.IsInvalid || !GetFileInformationByHandle(handle, out var info) || Key(info).Index == 0 ||
            !FileIntegrity.IsEligibleAttributes((FileAttributes)info.Attributes, directory)) throw new InvalidDataException("Fixture handle refused.");
        var buffer = new StringBuilder(512);
        uint n = GetFinalPathNameByHandleW(handle, buffer, (uint)buffer.Capacity, 0);
        if (n == 0 || n >= buffer.Capacity || !Exact(buffer.ToString().TrimEnd('\\'), ( @"\\?\" + expected).TrimEnd('\\')))
            throw new InvalidDataException("Fixture path refused.");
        return info;
    }

    // The caller is this test's own newly created directory. Closed slot catalogue, no renderer input.
    private static Snapshot? Observe(string root, string slot, DateTimeOffset now, CancellationToken token = default, Snapshot? removalExpected = null, RemovalTrace? trace = null, Func<Snapshot, bool>? admitFixture = null)
    {
        token.ThrowIfCancellationRequested();
        if (slot is not ("a.tmp" or "b.tmp" or "saved.tmp" or "recent.tmp" or "note.txt" or "alias.tmp" or @"child\c.tmp")) return null;
        if (removalExpected is not null && slot is not ("a.tmp" or "b.tmp")) return null;
        var path = Path.Combine(root, slot);
        if (!FileIntegrity.IsLocalPath(path) || !FileIntegrity.IsLocalPath(root)) return null;
        var handles = new List<(SafeFileHandle Handle, string Path, Identity Key)>();
        try
        {
            string drive = path[..3];
            var volume = new DriveInfo(drive);
            if (volume.DriveType != DriveType.Fixed || !Exact(volume.DriveFormat, "NTFS")) return null;
            string folder = drive;
            Identity? rootKey = null;
            void Hold(string directory)
            {
                token.ThrowIfCancellationRequested();
                var h = CreateFileW(directory, ReadAttributes, ShareRead | ShareWrite, IntPtr.Zero, OpenExisting,
                    OpenReparsePoint | BackupSemantics, IntPtr.Zero);
                try
                {
                    var id = Key(InspectHandle(h, directory, true));
                    if (handles.Count > 0 && id.Volume != handles[0].Key.Volume) throw new InvalidDataException("Fixture volume refused.");
                    handles.Add((h, directory, id));
                    if (Exact(directory, root)) rootKey = id;
                }
                catch { h.Dispose(); throw; }
            }
            Hold(folder);
            var parent = Path.GetDirectoryName(path)!;
            foreach (var part in parent[3..].Split('\\')) { folder = Path.Combine(folder, part); Hold(folder); }
            if (rootKey is null) return null;
            token.ThrowIfCancellationRequested();
            using var target = CreateFileW(path, ReadAttributes | (removalExpected is null ? 0u : FixtureDeleteAccess), removalExpected is null ? ShareRead : 0u, IntPtr.Zero, OpenExisting, OpenReparsePoint, IntPtr.Zero);
            var info = InspectHandle(target, path, false);
            var bytes = Join(info.SizeHigh, info.SizeLow);
            if (info.Links != 1 || info.Volume != rootKey.Volume || bytes > (ulong)MaintenanceExecutionLab.MaxBytes) return null;
            long created = checked((long)Join(info.CreationHigh, info.CreationLow));
            long written = checked((long)Join(info.WriteHigh, info.WriteLow));
            if (MaintenanceRead.Classify(Path.GetFileName(path), (FileAttributes)info.Attributes, now,
                DateTime.FromFileTimeUtc(created), DateTime.FromFileTimeUtc(written)) != TemporaryEntryState.EligibleMetadata) return null;
            foreach (var item in handles)
            {
                token.ThrowIfCancellationRequested();
                if (Key(InspectHandle(item.Handle, item.Path, true)) != item.Key) return null;
            }
            var after = InspectHandle(target, path, false);
            if (Key(after) != Key(info) || after.Links != info.Links || after.Attributes != info.Attributes ||
                Join(after.SizeHigh, after.SizeLow) != bytes || Join(after.CreationHigh, after.CreationLow) != (ulong)created ||
                Join(after.WriteHigh, after.WriteLow) != (ulong)written) return null;
            token.ThrowIfCancellationRequested();
            var snapshot = new Snapshot(rootKey, handles[^1].Key, Key(info), (long)bytes, created, written, info.Attributes);
            if (removalExpected is not null)
            {
                if (snapshot != removalExpected || (admitFixture is not null && !admitFixture(snapshot))) return null;
                token.ThrowIfCancellationRequested();
                if (!RemoveOwnedFixture(target, path, trace)) return null;
                // No cancellation after the disposition was requested: verify the actual outcome.
            }
            return snapshot;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or OverflowException or System.Security.SecurityException)
        { return null; }
        finally { for (int i = handles.Count - 1; i >= 0; i--) handles[i].Handle.Dispose(); }
    }

    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13F failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/10 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        var old = now.UtcDateTime.AddDays(-14);
        string temp = Path.GetTempPath().TrimEnd('\\');
        FileIntegrity.CheckDirectoryPath(temp, CancellationToken.None);
        if (!Exact(new DriveInfo(temp[..3]).DriveFormat, "NTFS")) throw new InvalidOperationException("DESK-13F requires local NTFS fixtures.");
        string root = Directory.CreateTempSubdirectory("sc-id-").FullName;
        string P(string slot) => Path.Combine(root, slot);
        Snapshot? Read(string slot) => Observe(root, slot, now);
        void Add(string slot, bool aged = true)
        {
            using (var stream = new FileStream(P(slot), FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(new byte[8]);
            if (aged) { File.SetCreationTimeUtc(P(slot), old); File.SetLastWriteTimeUtc(P(slot), old); }
        }
        try
        {
            Directory.CreateDirectory(P("child"));
            Add("a.tmp"); Add("b.tmp"); Add("recent.tmp", false); Add("note.txt"); Add(@"child\c.tmp");
            var a = Read("a.tmp"); var b = Read("b.tmp");
            Check(a is not null && a.Bytes == 8 && Read("a.tmp") == a && a.Root == a.Parent, "stable handle metadata and root identity");
            Check(b is not null && b.Bytes == a!.Bytes && b.File != a.File && b.Root == a.Root, "distinct files with equal logical size");
            var child = Read(@"child\c.tmp");
            Check(child is not null && child.Root == a!.Root && child.Parent != a.Parent && child.File.Volume == a.File.Volume, "nested parent identity bound");
            Check(Read("recent.tmp") is null && Read("note.txt") is null, "age and extension still enforced");
            Check(Read("saved.tmp") is null && Read(@"..\a.tmp") is null && Read(@"C:\a.tmp") is null, "missing and unlisted slots denied");
            if (!CreateHardLinkW(P("alias.tmp"), P("a.tmp"), IntPtr.Zero)) throw new InvalidOperationException("DESK-13F fixture hardlink creation failed.");
            Check(Read("a.tmp") is null && Read("alias.tmp") is null, "hardlink aliases denied");
            File.Delete(P("alias.tmp")); // this test's exact link only
            Check(Read("a.tmp") == a, "single link fixture returns to original observation");
            File.SetLastWriteTimeUtc(P("b.tmp"), old.AddDays(1));
            var changed = Read("b.tmp");
            Check(changed is not null && changed.File == b!.File && changed != b, "metadata change invalidates review");
            File.Move(P("a.tmp"), P("saved.tmp")); // test-owned paths only; no overwrite
            File.Move(P("b.tmp"), P("a.tmp"));
            var replacement = Read("a.tmp");
            File.Move(P("a.tmp"), P("b.tmp"));
            File.Move(P("saved.tmp"), P("a.tmp"));
            Check(replacement is not null && replacement.File != a!.File && Read("a.tmp") == a, "replacement detected and fixture restored");
            using var stopped = new CancellationTokenSource(); stopped.Cancel(); bool cancelled = false;
            try { Observe(root, "a.tmp", now, stopped.Token); } catch (OperationCanceledException) { cancelled = true; }
            Check(cancelled && File.Exists(P("a.tmp")) && File.Exists(P("b.tmp")) && File.Exists(P(@"child\c.tmp")), "pre cancellation and fixture preservation");
        }
        finally
        {
            // Only exact test-owned slots; never recursive deletion or a production temp sweep.
            foreach (var slot in new[] { "alias.tmp", "saved.tmp", "a.tmp", "b.tmp", "recent.tmp", "note.txt", @"child\c.tmp" }) File.Delete(P(slot));
            Directory.Delete(P("child")); Directory.Delete(root);
        }
        Console.WriteLine("DESK-13F physical identity fixture: 10 tests passed.");
    }
}
