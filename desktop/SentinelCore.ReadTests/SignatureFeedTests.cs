using System.Security.Cryptography;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-39: signature feed core over disposable fixtures only; no network,
// no real app-data feed and no malware samples in tests.
internal static class SignatureFeedTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-39 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/10 {label}");
    }

    internal static void Run()
    {
        var baseDir = Path.Combine(Path.GetTempPath(),
            "sc-desk39-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(baseDir);
        try
        {
            var hashA = new string('a', 64);
            var hashB = new string('b', 64);
            var valid = SignatureFeed.Utf8(SignatureFeed.FeedJsonForTests(
                "2026.12.24.1", (hashA, "Teste-A", "alto"),
                (hashB, "Teste-B", "suspeito")));
            var parsed = SignatureFeed.ParseFeed(valid);
            Check(parsed is { Version: "2026.12.24.1" } &&
                  parsed.Signatures.Length == 2,
                "valid feed parsed version and signatures");

            var invalidEntry = SignatureFeed.Utf8(SignatureFeed.FeedJsonForTests(
                "2026.12.24.2", (hashA, "Teste-A", "alto"),
                ("xyz", "Quebrada", "alto")));
            Check(SignatureFeed.ParseFeed(invalidEntry) is null &&
                  SignatureFeed.ParseFeed(SignatureFeed.Utf8(
                      "{\"schema\":2,\"version\":\"1.0\"," +
                      "\"publishedUtc\":\"2026-12-24T00:00:00Z\",\"signatures\":[]}")) is null,
                "invalid entry or schema rejects whole feed");

            Check(SignatureFeed.ParseFeed(new byte[SignatureFeed.MaxFeedBytes + 1]) is null &&
                  SignatureFeed.ParseFeed(Array.Empty<byte>()) is null &&
                  !SignatureFeed.IsValidVersion("2026.beta") &&
                  SignatureFeed.CompareVersions("2026.12.24.2", "2026.12.24.1") > 0,
                "oversized empty and bad version feed refused");

            var feedPath = Path.Combine(baseDir, "dados", "assinaturas-feed.json");
            var stored = SignatureFeed.StoreFeed(feedPath, valid);
            var status = SignatureFeed.LoadStatus(feedPath);
            Check(stored is { Accepted: true, State: "atualizado" } &&
                  status is { Present: true, Version: "2026.12.24.1", Count: 2 },
                "newer feed stored atomically status visible");

            var older = SignatureFeed.Utf8(SignatureFeed.FeedJsonForTests(
                "2026.12.23.9", (hashB, "Teste-B", "alto")));
            var downgrade = SignatureFeed.StoreFeed(feedPath, older);
            Check(downgrade is { Accepted: false, State: "feed-mais-antigo" } &&
                  SignatureFeed.LoadStatus(feedPath).Version == "2026.12.24.1",
                "older feed downgrade refused previous kept");

            var same = SignatureFeed.StoreFeed(feedPath, valid);
            Check(same is { Accepted: true, State: "ja-atualizado" } &&
                  SignatureFeed.LoadStatus(feedPath).Count == 2,
                "same version feed already updated kept");

            var rejected = SignatureFeed.StoreFeed(feedPath, invalidEntry);
            Check(rejected is { Accepted: false, State: "feed-invalido" } &&
                  SignatureFeed.LoadStatus(feedPath).Version == "2026.12.24.1" &&
                  !Directory.EnumerateFiles(Path.GetDirectoryName(feedPath)!, "*.tmp").Any(),
                "invalid feed update keeps previous no temp left");

            var merged = SignatureFeed.Merge(
                [new(hashA, "Fraca", "suspeito")],
                [new(hashA, "Forte", "alto"), new(hashB, "Outra", "suspeito")]);
            Check(merged.Length == 2 &&
                  merged.Single(s => s.Sha256 == hashA).Severity == "alto",
                "merge dedupes hash keeping strongest severity");

            var sample = Path.Combine(baseDir, "amostra.txt");
            File.WriteAllText(sample, "conteudo de teste desk39");
            var sampleHash = Convert.ToHexString(
                SHA256.HashData(File.ReadAllBytes(sample))).ToLowerInvariant();
            var sampleFeedPath = Path.Combine(baseDir, "feed-amostra.json");
            SignatureFeed.StoreFeed(sampleFeedPath, SignatureFeed.Utf8(
                SignatureFeed.FeedJsonForTests("1.0",
                    (sampleHash, "Amostra-Teste", "alto"))));
            var feedSignatures = SignatureFeed.LoadFeedSignatures(sampleFeedPath);
            var scan = AntivirusScan.Scan(sample,
                SignatureFeed.Merge(AntivirusScan.EmbeddedSignatures,
                    feedSignatures.Items), default);
            Check(feedSignatures.Warning is null &&
                  scan.Verdict == "alto-risco" &&
                  scan.Findings.Count(f => f.Rule == "assinatura-local") == 1,
                "feed signature matches scan flagged once");

            var absent = SignatureFeed.LoadStatus(
                Path.Combine(baseDir, "sem-feed.json"));
            Check(SignatureFeed.FeedUrl.StartsWith(
                      "https://raw.githubusercontent.com/JoaoL0pez/SentinelCore/",
                      StringComparison.Ordinal) &&
                  !absent.Present &&
                  SignatureFeed.DescribeStatus(absent).Contains("nenhum feed local"),
                "official feed url fixed absent status honest");

            Console.WriteLine(
                "DESK-39 signature feed gesture update local: 10 tests passed.");
        }
        finally
        {
            try { Directory.Delete(baseDir, true); } catch { }
        }
    }
}
