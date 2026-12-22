using SentinelCore.Desktop;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace SentinelCore.ReadTests;
internal static class FileSignatureTests
{
    internal static void Run()
    {
        int count = 0, calls = 0;
        uint Verify() { calls++; return 0; }
        void Check(bool condition, string label)
        { if (!condition) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/08 {label}"); }
        bool Cancelled(Action action) { try { action(); return false; } catch (OperationCanceledException) { return true; } }
        Check(FileSignature.Evaluate(false, "a.exe", Verify, default) is null && calls == 0, "opt in required before provider");
        Check(FileSignature.Evaluate(true, "a.txt", Verify, default)?.State == "nao_aplicavel" && calls == 0 &&
            FileSignature.Supports("a.EXE") && FileSignature.Supports("a.DLL") && !FileSignature.Supports("a.exe.txt"), "only exe and dll extensions admitted");
        Check(FileSignature.Evaluate(true, "a.exe", Verify, default) == new FileSignatureResult("aceita_politica_local", 0) && calls == 1, "zero means local policy acceptance only");
        Check(FileSignature.Classify(0x800B0100).State == "nao_localizada" && FileSignature.Classify(0x80096010).State == "digest_invalido", "no signature distinct from bad digest");
        Check(new uint[] { 0x800B0101, 0x800B010C, 0x800B0111 }.All(c => FileSignature.Classify(c).State == "rejeitada") &&
            FileSignature.Classify(0x800B0109).State == "indeterminada", "explicit rejection distinct from unknown trust");
        Check(new uint[] { 1, 0x80092013, 0x80096005, 0xFFFFFFFF }.All(c => FileSignature.Classify(c).State == "indeterminada" && FileSignature.Classify(c).Code == c), "unknown and positive nonzero codes not accepted");
        using var cancel = new CancellationTokenSource();
        Check(Cancelled(() => FileSignature.Evaluate(true, "a.dll", () => { calls++; cancel.Cancel(); return 0; }, cancel.Token)) &&
            Cancelled(() => FileSignature.Evaluate(true, "a.dll", Verify, cancel.Token)) && calls == 2, "cancellation prevents provider and publication");
        Check(FileSignature.Describe(FileSignature.Classify(0)).Contains("Sem verificação de revogação atual") &&
            FileSignature.Describe(FileSignature.Classify(0)).Contains("Não é veredito de segurança") && FileSignature.Describe(null).Contains("não solicitada"), "description preserves limitations");
        Console.WriteLine("PROT-04E/F file signature: 8 tests passed.");
    }
    internal static void RunSignerDetails()
    {
        int count = 0;
        void Check(bool condition, string label)
        { if (!condition) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/06 {label}"); }
        var details = new FileSignerDetails("Fixture", "Issuer", "2025-01-01", "2026-01-01", new string('A', 64));
        var accepted = FileSignature.Classify(0) with { Signer = details };
        Check(FileSignature.EvaluateResult(true, "a.exe", () => accepted, default)?.Signer == details, "accepted provider details retained");
        Check(FileSignature.EvaluateResult(true, "a.exe", () => FileSignature.Classify(1) with { Signer = details }, default)?.Signer is null &&
            !FileSignature.Describe(FileSignature.Classify(1) with { Signer = details }).Contains("Fixture"), "nonzero code never exposes signer");
        Check(FileSignature.Describe(FileSignature.Classify(0)).Contains("indisponíveis") &&
            FileSignature.Describe(accepted).Contains("sem validação independente") && FileSignature.Describe(accepted).Contains("SHA-256 do certificado"), "missing data and trust limitations explicit");
        Check(FileSignature.DisplayName("A\nB\u202EC") == "A B C" && FileSignature.DisplayName(new string('X', 300)).Length == 257 &&
            FileSignature.DisplayName("\t") == "Não informado", "display text bounded and controls removed");
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=Sentinel Fixture", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(new DateTimeOffset(2025, 1, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        var data = FileSignature.ReadCertificate(cert.RawData);
        Check(data.Subject.Contains("Sentinel Fixture") && data.Issuer == data.Subject && data.NotBeforeUtc == "2025-01-01 00:00:00 UTC" &&
            data.NotAfterUtc == "2026-01-01 00:00:00 UTC" && data.CertificateSha256 == Convert.ToHexString(SHA256.HashData(cert.RawData)), "ephemeral certificate metadata and hash");
        bool refused = false; try { FileSignature.ReadCertificate(new byte[65537]); } catch (System.IO.InvalidDataException) { refused = true; }
        using var cancellation = new CancellationTokenSource();
        bool cancelled = false; try { FileSignature.EvaluateResult(true, "a.exe", () => { cancellation.Cancel(); return accepted; }, cancellation.Token); } catch (OperationCanceledException) { cancelled = true; }
        Check(refused && cancelled, "oversize and cancelled details not published");
        Console.WriteLine("PROT-04G/H signer details: 6 tests passed.");
    }
}
