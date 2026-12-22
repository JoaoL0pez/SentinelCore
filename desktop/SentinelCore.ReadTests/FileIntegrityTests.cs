using System.IO;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class FileIntegrityTests
{
    private sealed class ShortStream(byte[] bytes) : MemoryStream(bytes)
    { public override int Read(byte[] buffer, int offset, int count) => 0; }
    private sealed class CancelStream(byte[] bytes, CancellationTokenSource cancel) : MemoryStream(bytes)
    { public override int Read(byte[] buffer, int offset, int count) { int read = base.Read(buffer, offset, count); cancel.Cancel(); return read; } }
    internal static void Run()
    {
        int count = 0;
        void Check(bool condition, string label)
        { if (!condition) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/08 {label}"); }
        bool Reject(Action action) { try { action(); return false; } catch (InvalidDataException) { return true; } }
        bool Cancelled(Action action) { try { action(); return false; } catch (OperationCanceledException) { return true; } }
        byte[] bytes = Encoding.ASCII.GetBytes("abc");
        const string expected = "ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad";
        FileIntegrityResult Hash(byte[] data, string? reference = null)
        { using var stream = new MemoryStream(data); return FileIntegrity.HashStream(stream, data.Length, reference, default); }
        Check(Hash(bytes) == new FileIntegrityResult(3, expected, null) && Hash(bytes, expected.ToUpperInvariant()).Matches == true,
            "known SHA-256 and optional reference");
        Check(Hash([]) == new FileIntegrityResult(0, "e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855", null),
            "empty file distinct from failure");
        Check(Hash(bytes, new string('0', 64)).Matches == false && Reject(() => Hash(bytes, "bad")) && !FileIntegrity.IsReference(new string('g',64)),
            "reference mismatch and malformed input");
        Check(FileIntegrity.IsLocalPath(@"C:\Temp\file.txt") && FileIntegrity.IsLocalPath(@"D:\A B\file.txt") &&
            new[] { @"\\server\share\x", @"\\?\C:\x", @"\\.\C:\x", @"C:x", @"C:\a\..\x", @"C:\a\.\x", @"C:\x:stream", @"C:\x.", @"C:\x ", @"C:\NUL.txt", @"C:\COM1.txt", @"C:\a\\x", @"C:/x", @"C:\", @"C:\CONIN$", @"C:\a?" }.All(x => !FileIntegrity.IsLocalPath(x)),
            "local path lexical restrictions");
        Check(FileIntegrity.IsEligibleAttributes(FileAttributes.Normal,false) && FileIntegrity.IsEligibleAttributes(FileAttributes.Directory,true) &&
            !FileIntegrity.IsEligibleAttributes(FileAttributes.Directory,false) && !FileIntegrity.IsEligibleAttributes(FileAttributes.ReparsePoint | FileAttributes.Directory,true) &&
            !FileIntegrity.IsEligibleAttributes(FileAttributes.Offline,false) && !FileIntegrity.IsEligibleAttributes((FileAttributes)0x00400000,false) &&
            !FileIntegrity.IsEligibleAttributes((FileAttributes)0x00040000,false), "directory and offline attributes refused");
        using var positioned = new MemoryStream(bytes); positioned.Position = 1;
        using var oversized = new MemoryStream(bytes);
        Check(Reject(() => FileIntegrity.HashStream(positioned, 3, null, default)) && Reject(() => FileIntegrity.HashStream(oversized, FileIntegrity.MaxBytes + 1L, null, default)) && FileIntegrity.MaxBytes == 67108864 && FileIntegrity.MaxSignatureBytes == 16777216,
            "size and stream position bounded");
        using var shortRead = new ShortStream(bytes); using var changed = new MemoryStream(bytes);
        Check(Reject(() => FileIntegrity.HashStream(shortRead, 3, null, default)) && Reject(() => FileIntegrity.HashStream(changed, 2, null, default)), "short read and changed size refused");
        using var cancel = new CancellationTokenSource(); using var during = new CancelStream(bytes,cancel);
        Check(Cancelled(() => FileIntegrity.HashStream(during, 3, null, cancel.Token)) && Cancelled(() => FileIntegrity.HashStream(new MemoryStream(bytes), 3, null, cancel.Token)),
            "cancellation prevents digest publication");
        Console.WriteLine("PROT-04C/D file integrity: 8 tests passed.");
    }
}
