using System.Text.Json;
using System.IO;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;
internal static class ApplicationCatalogTests
{
    private sealed class ZeroStream(long length) : Stream
    {
        public int Calls { get; private set; }
        public int LargestBuffer { get; private set; }
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => length;
        public override long Position { get; set; }
        public override int Read(byte[] buffer, int offset, int count)
        {
            Calls++; LargestBuffer = Math.Max(LargestBuffer, buffer.Length);
            int n = (int)Math.Min(count, Length - Position);
            Array.Clear(buffer, offset, n); Position += n; return n;
        }
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }

    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/08 {label}");
        }
        const string path = @"C:\Program Files\Lab\Lab.exe";
        Check(ApplicationCatalog.CandidateFromIcon(path) == path && ApplicationCatalog.CandidateFromIcon("\"" + path + "\",0") == path,
            "literal local executable hint only");
        Check(new object?[] { null, 7, @"\\server\share\lab.exe", @"%TEMP%\lab.exe", @"C:\x\..\lab.exe", path + " /arg", path + " -arg.exe", path + ",1", @"C:\x\lab.dll", "\"" + path + "\" -arg.exe", "C:\\x\\\u202Eabc.exe" }.All(x => ApplicationCatalog.CandidateFromIcon(x) is null),
            "reject ambiguous or unsupported hint");
        var row = new SoftwareRaw(" Lab ", "1.0", "Vendor", null, 0, path + ",0");
        ApplicationCatalogSnapshot Collect(Func<string, SoftwareScan> fixture, CancellationToken token = default) => ApplicationCatalog.Collect((id, _) => fixture(id), true, token);
        var good = Collect(id => new([row, row with { Name = "Hidden", SystemComponent = 1 }, row with { Name = "No target", DisplayIcon = null }], false));
        Check(good.Entries.Length == 6 && good.Entries.Count(x => x.Candidate == path) == 3 && good.Entries.Count(x => x.Candidate is null) == 3, "bounded projection preserves entries without target");
        Check(ApplicationCatalog.Filter(good.Entries, " lab ").Length == 3 && ApplicationCatalog.Filter(good.Entries, "VENDOR").Length == 6 && ApplicationCatalog.Filter(good.Entries, "missing").Length == 0, "case insensitive metadata search");
        var limited = Collect(id => id == "machine64" ? throw new UnauthorizedAccessException() : new(Enumerable.Repeat(row, ReadSoftware.Limit + 1).ToArray(), false));
        Check(limited.Entries.Length == 2 * ReadSoftware.Limit && limited.Sources[0].Estado == "indisponivel" && limited.Sources.Skip(1).All(x => x.Estado == "parcial"), "coverage and source limits preserved");
        var normal = ReadSoftware.Collect((_, _) => new([row], false), true, CancellationToken.None);
        Check(!JsonSerializer.Serialize(normal).Contains("Lab.exe") && !JsonSerializer.Serialize(normal).Contains("Candidate"), "ordinary inventory excludes path hint");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool invoked = false, stopped = false;
        try { Collect(_ => { invoked = true; return new([], false); }, cancelled.Token); } catch (OperationCanceledException) { stopped = true; }
        Check(stopped && !invoked, "catalog cancellation before source");
        Check(ApplicationCatalog.SignatureSummary(null).Contains("não solicitada") && ApplicationCatalog.SignatureSummary(FileSignature.Classify(0x800B0100)).Contains("não significa") && ApplicationCatalog.SignatureSummary(FileSignature.Classify(0)).Contains("política local") && ApplicationCatalog.SignatureSummary(FileSignature.Classify(1)).Contains("Não foi possível"), "simple signature states preserve uncertainty");
        Console.WriteLine("PROT-04I/J/K/L catalog foundation: 8 tests passed.");
        n = 0;
        void VisualCheck(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/04 {label}");
        }
        VisualCheck(ApplicationCatalog.ParseIcon("\"" + path + "\",3") == new CatalogIconHint(path, 3) &&
            ApplicationCatalog.ParseIcon(@"C:\Program Files\Lab\lab.dll,-101")?.Index == -101 &&
            ApplicationCatalog.ParseIcon(@"C:\Program Files\Lab\lab.ico")?.Index == 0, "explicit icon resources and indices");
        VisualCheck(new object?[] { path + ",-1", path + ",256", path + ",-32768", path + ",01", path + ",+1", path + ", 0", @"C:\x\lab.ico,2", @"\\server\share\lab.ico", @"%TEMP%\lab.ico", path + " -arg.exe" }.All(x => ApplicationCatalog.ParseIcon(x) is null), "deny ambiguous icon resources");
        VisualCheck(ApplicationCatalog.IsWithinIconRoot(path, [@"C:\Program Files"]) &&
            !ApplicationCatalog.IsWithinIconRoot(@"C:\Program FilesElse\Lab.exe", [@"C:\Program Files"]) &&
            !ApplicationCatalog.IsWithinIconRoot(@"C:\Program Files\..\Lab.exe", [@"C:\Program Files"]) &&
            !ApplicationCatalog.IsWithinIconRoot(path, [""]), "icon root boundaries");
        var iconOnly = Collect(_ => new([row with { DisplayIcon = @"C:\Program Files\Lab\lab.dll,-101" }], false));
        VisualCheck(iconOnly.Entries.All(x => x.IconHint?.Index == -101 && x.Candidate is null) &&
            !JsonSerializer.Serialize(normal).Contains("IconHint"), "icon hint never becomes executable identity");
        Console.WriteLine("PROT-04J/L local icons: 4 tests passed.");
        n = 0;
        void ExpandedCheck(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/10 {label}");
        }
        const string dir = @"C:\Program Files\Lab";
        ExpandedCheck(ApplicationCatalog.CandidateFromLocation(dir + "\\", "Lab") == path &&
            ApplicationCatalog.CandidateFromLocation(dir, "Lab Pro") == dir + @"\Lab Pro.exe", "exact local installation filename only");
        ExpandedCheck(new object?[] { null, 1, @"\\server\share", @"%TEMP%\Lab", @"C:\x\..\Lab", @"C:\", dir + ",0" }.All(x => ApplicationCatalog.CandidateFromLocation(x, "Lab") is null) &&
            new[] { "Lab.exe", "..", "a/b", @"a\b", "Lab%", "CON", "Lab:arg", "Lab,1", "Lab\u202e" }.All(x => ApplicationCatalog.CandidateFromLocation(dir, x) is null), "location rejects ambiguous or unsafe syntax");
        var loc = row with { DisplayIcon = null, InstallLocation = dir };
        ApplicationCatalogSnapshot WithProbe(SoftwareRaw[] rows, Func<string,CancellationToken,bool> probe, CancellationToken token = default, string? root = null) =>
            ApplicationCatalog.Collect((_, _) => new(rows, false), false, token, probe, [root ?? @"C:\Program Files"]);
        int calls = 0;
        var fallback = WithProbe([loc], (p, _) => { calls++; return p == path; });
        var outside = WithProbe([loc], (_, _) => throw new Exception("outside root"), root: @"D:\Apps");
        var absent = WithProbe([loc], (_, _) => false);
        ExpandedCheck(calls == 2 && fallback.Entries.All(e => e.Candidate == path && e.CandidateSource.StartsWith("InstallLocation")) && outside.Entries.All(e => e.Candidate is null) && absent.Entries.All(e => e.Candidate is null) &&
            !JsonSerializer.Serialize(ReadSoftware.Collect((_, _) => new([loc], false), false, default)).Contains("InstallLocation"), "location probe gated by roots and preserves inventory");
        var conflict = WithProbe([loc with { DisplayIcon = dir + @"\Other.exe" }], (_, _) => true);
        var agree = WithProbe([loc with { DisplayIcon = path }], (_, _) => true);
        ExpandedCheck(conflict.Entries.All(e => e.Candidate is null && e.CandidateSource.Contains("ambíguo")) && agree.Entries.All(e => e.Candidate == path && e.CandidateSource.Contains("DisplayIcon + InstallLocation")), "conflicting candidates fail closed");
        calls = 0;
        var budget = WithProbe(Enumerable.Repeat(loc, 100).ToArray(), (_, _) => { calls++; return true; });
        using var probeCancel = new CancellationTokenSource(); bool cancelledProbe = false;
        try { WithProbe([loc], (_, _) => { probeCancel.Cancel(); return true; }, probeCancel.Token); } catch (OperationCanceledException) { cancelledProbe = true; }
        ExpandedCheck(calls <= ApplicationCatalog.MaxCandidateProbes && budget.SkippedProbes == 200 - calls && budget.Entries.Length == 200 && cancelledProbe, "candidate probe budget and cancellation");
        using var large = new ZeroStream(FileIntegrity.MaxBytes); var progress = new List<int>(101);
        using var largeDeadline = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        long allocationStart = GC.GetAllocatedBytesForCurrentThread();
        var hash = FileIntegrity.HashStream(large, large.Length, null, largeDeadline.Token, progress.Add);
        long allocation = GC.GetAllocatedBytesForCurrentThread() - allocationStart;
        ExpandedCheck(hash.Bytes == 67108864 && hash.Sha256 == "3b6a07d0d404fab4e23b6d34bc6696a6a312dd92821332385e5af7c01c421351" && large.LargestBuffer == 65536 && large.Calls == 1024 && allocation < 1024 * 1024, "large stream hash and bounded buffer");
        using var empty = new ZeroStream(0); var emptyProgress = new List<int>();
        FileIntegrity.HashStream(empty, 0, null, default, emptyProgress.Add);
        ExpandedCheck(progress.SequenceEqual(Enumerable.Range(0,101)) && emptyProgress.SequenceEqual(new[] { 0,100 }), "progress is monotonic and bounded");
        using var tooLarge = new ZeroStream(FileIntegrity.MaxBytes + 1L); bool rejected = false;
        try { FileIntegrity.HashStream(tooLarge, tooLarge.Length, null, default); } catch (InvalidDataException) { rejected = true; }
        ExpandedCheck(rejected && tooLarge.Calls == 0, "oversized stream rejected before read");
        using var hashCancel = new CancellationTokenSource(); using var during = new ZeroStream(FileIntegrity.MaxBytes); bool cancelledHash = false;
        try { FileIntegrity.HashStream(during, during.Length, null, hashCancel.Token, p => { if (p >= 5) hashCancel.Cancel(); }); } catch (OperationCanceledException) { cancelledHash = true; }
        ExpandedCheck(cancelledHash && during.Position < during.Length, "cancellation suppresses digest during progress");
        int providerCalls = 0;
        FileSignatureResult Provider() { providerCalls++; return FileSignature.Classify(0); }
        var sizeLimited = FileIntegrity.EvaluateSignature(true, path, FileIntegrity.MaxSignatureBytes + 1L, Provider, default);
        var atLimit = FileIntegrity.EvaluateSignature(true, path, FileIntegrity.MaxSignatureBytes, Provider, default);
        ExpandedCheck(sizeLimited is { State: "limite_tamanho", Code: null, Signer: null } && atLimit?.Code == 0 && providerCalls == 1 &&
            FileIntegrity.EvaluateSignature(false, path, FileIntegrity.MaxBytes, Provider, default) is null &&
            FileIntegrity.EvaluateSignature(true, dir + @"\x.txt", FileIntegrity.MaxBytes, Provider, default)?.State == "nao_aplicavel" && providerCalls == 1 &&
            ApplicationCatalog.SignatureSummary(sizeLimited).Contains("não avaliada") && FileSignature.Describe(sizeLimited).Contains("16 MiB"), "large signature request is explicitly not evaluated");
        Console.WriteLine("PROT-04K/L bounded resolution and hash: 10 tests passed.");
    }
}
