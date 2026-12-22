using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// Test-only continuation of DESK-13F. No production caller, no arbitrary input.
internal static partial class MaintenanceIdentityTests
{
    private const uint FixtureDeleteAccess = 0x00010000;
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFileInformationByHandle(SafeFileHandle handle, int infoClass, ref byte disposition, uint size);

    // The exclusive handle has already been matched against the fixture review.
    private static bool RemoveOwnedFixture(SafeFileHandle target, string path, RemovalTrace? trace = null)
    {
        byte disposition = 1; // FILE_DISPOSITION_INFO contains one BOOLEAN
        if (trace is not null) trace.Outcome = BatchOutcome.Indeterminate;
        if (!SetFileInformationByHandle(target, 4, ref disposition, 1))
        {
            if (trace is not null) trace.Outcome = BatchOutcome.NativeRejected;
            return false;
        }
        target.Dispose();
        // Only explicit ERROR_FILE_NOT_FOUND is a confirmed absent name. No fallback delete.
        using var check = CreateFileW(path, ReadAttributes, ShareRead | ShareWrite, IntPtr.Zero, OpenExisting, OpenReparsePoint, IntPtr.Zero);
        int error = Marshal.GetLastWin32Error();
        bool absent = check.IsInvalid && error == 2;
        if (absent && trace is not null) trace.Outcome = BatchOutcome.Removed;
        return absent;
    }

    internal static void RunRemovalFixture()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("DESK-13H failed: " + label);
            Console.WriteLine($"PASS: {++count:00}/07 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        var old = now.UtcDateTime.AddDays(-14);
        var temp = Path.GetTempPath().TrimEnd('\\');
        FileIntegrity.CheckDirectoryPath(temp, CancellationToken.None);
        if (!Exact(new DriveInfo(temp[..3]).DriveFormat, "NTFS")) throw new InvalidOperationException("DESK-13H requires NTFS.");
        string root = Directory.CreateTempSubdirectory("sc-remove-").FullName;
        string P(string slot) => Path.Combine(root, slot);
        void Add(string slot)
        {
            using (var stream = new FileStream(P(slot), FileMode.CreateNew, FileAccess.Write, FileShare.None)) stream.Write(new byte[8]);
            File.SetCreationTimeUtc(P(slot), old); File.SetLastWriteTimeUtc(P(slot), old);
        }
        Snapshot Read(string slot) => Observe(root, slot, now) ?? throw new InvalidOperationException("Fixture observation unavailable.");
        try
        {
            Add("a.tmp"); Add("b.tmp"); Add("note.txt");
            var a = Read("a.tmp"); var b = Read("b.tmp");
            Check(Observe(root, "note.txt", now, removalExpected: a) is null && File.Exists(P("note.txt")), "closed removal slots preserve unrelated fixture");
            Check(Observe(root, "b.tmp", now, removalExpected: a) is null && Read("b.tmp") == b, "different identity denied");
            File.SetLastWriteTimeUtc(P("b.tmp"), old.AddDays(1));
            Check(Observe(root, "b.tmp", now, removalExpected: b) is null && File.Exists(P("b.tmp")), "changed metadata denied");
            using (var held = new FileStream(P("a.tmp"), FileMode.Open, FileAccess.Read, FileShare.Read))
                Check(Observe(root, "a.tmp", now, removalExpected: a) is null, "exclusive handle unavailable while file held");
            using var stop = new CancellationTokenSource(); stop.Cancel(); bool cancelled = false;
            try { Observe(root, "a.tmp", now, stop.Token, a); } catch (OperationCanceledException) { cancelled = true; }
            Check(cancelled && Read("a.tmp") == a, "cancel before disposition preserves fixture");
            Check(Observe(root, "a.tmp", now, removalExpected: a) == a && !File.Exists(P("a.tmp")) && File.Exists(P("b.tmp")) && File.Exists(P("note.txt")), "same handle disposition and absence verified");
            Add("a.tmp"); // fresh fixture, no promise to recover deleted data
            File.SetLastWriteTimeUtc(P("a.tmp"), old.AddDays(2));
            var fresh = Read("a.tmp");
            Check(Observe(root, "a.tmp", now, removalExpected: a) is null && Read("a.tmp") == fresh, "recreated fixture is not authorized by old review");
        }
        finally
        {
            foreach (var slot in new[] { "a.tmp", "b.tmp", "note.txt" }) File.Delete(P(slot));
            Directory.Delete(root);
        }
        Console.WriteLine("DESK-13H handle removal fixture: 7 tests passed.");
    }
}
