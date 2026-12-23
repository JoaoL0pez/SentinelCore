using System.Security.Cryptography;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-29: folder scan and local signatures over disposable fixtures.
internal static class AntivirusFolderTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-29 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/10 {label}");
    }

    internal static void Run()
    {
        var baseDir = Path.Combine(Path.GetTempPath(), "sc-desk29-" + Guid.NewGuid().ToString("N"));
        var folder = Path.Combine(baseDir, "pasta");
        Directory.CreateDirectory(Path.Combine(folder, "sub"));
        try
        {
            File.WriteAllText(Path.Combine(folder, "ok.txt"), "ola");
            File.WriteAllBytes(Path.Combine(folder, "foto.jpg"), [(byte)'M', (byte)'Z', 1]);
            File.WriteAllBytes(Path.Combine(folder, "sub", "boleto.exe"), [(byte)'M', (byte)'Z', 1]);
            File.WriteAllText(Path.Combine(folder, "ignorado.xyz"), "x");

            var result = AntivirusScan.ScanFolder(folder,
                AntivirusScan.EmbeddedSignatures, default);
            Check(result.Accepted && result.Scanned == 3 && result.Flagged.Length == 2,
                "folder scan recursive risk extensions flagged counted");
            Check(result.Skipped >= 1 && !result.Truncated,
                "unlisted extension skipped truncation declared false");

            Check(!AntivirusScan.ScanFolder(Path.Combine(baseDir, "ausente"),
                    AntivirusScan.EmbeddedSignatures, default).Accepted,
                "missing folder unavailable never clean");

            var target = Path.Combine(folder, "assinado.bin");
            File.WriteAllBytes(target, [9, 8, 7]);
            var hash = Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(target)))
                .ToLowerInvariant();
            var sigPath = Path.Combine(baseDir, "assinaturas.json");
            File.WriteAllText(sigPath,
                $"[{{\"sha256\":\"{hash}\",\"name\":\"Teste-Local\",\"severity\":\"alto\"}}," +
                "{\"sha256\":\"invalido\",\"name\":\"X\"}]");
            var signatures = AntivirusScan.LoadLocalSignatures(sigPath);
            Check(signatures.Length == 2 && signatures[1].Name == "Teste-Local",
                "local signatures loaded invalid entries dropped");
            var signed = AntivirusScan.Scan(target, signatures, default);
            Check(signed.Verdict == "alto-risco" &&
                  signed.Findings.Any(f => f.Rule == "assinatura-local"),
                "local signature hash match high risk");

            File.WriteAllText(sigPath, "nao-json");
            Check(AntivirusScan.LoadLocalSignatures(sigPath).Length == 1,
                "malformed signature file falls back embedded only");
            Check(AntivirusScan.LoadLocalSignatures(null).Length == 1,
                "absent signature file embedded only");

            var many = Path.Combine(baseDir, "muitos");
            Directory.CreateDirectory(many);
            for (int i = 0; i < AntivirusScan.MaxFolderFiles + 5; i++)
                File.WriteAllText(Path.Combine(many, $"f{i}.txt"), "x");
            var truncated = AntivirusScan.ScanFolder(many,
                AntivirusScan.EmbeddedSignatures, default);
            Check(truncated.Truncated && truncated.Scanned == AntivirusScan.MaxFolderFiles,
                "folder scan bounded truncation explicit partial");

            using var cts = new CancellationTokenSource();
            cts.Cancel();
            var cancelled = false;
            try { AntivirusScan.ScanFolder(folder, AntivirusScan.EmbeddedSignatures, cts.Token); }
            catch (OperationCanceledException) { cancelled = true; }
            Check(cancelled, "folder scan cancellation cooperative");

            var flagged = result.Flagged[0];
            var quarantine = Path.Combine(baseDir, "QuarentenaAntivirus");
            var moved = AntivirusScan.Quarantine(quarantine, flagged.Path,
                flagged.Scan.Sha256, default);
            Check(moved.Accepted && !File.Exists(flagged.Path),
                "folder flagged quarantine reversible reuse");

            Console.WriteLine("DESK-29 antivirus folder signatures: 10 tests passed.");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
    }
}
