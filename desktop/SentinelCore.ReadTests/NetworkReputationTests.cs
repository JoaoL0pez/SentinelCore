using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

// DESK-40: network reputation core over synthetic responses only; no
// network, no real files and no malware samples in tests. The file is
// never sent -- only its SHA-256, by explicit gesture after confirmation.
internal static class NetworkReputationTests
{
    private static int index;
    private static void Check(bool ok, string label)
    {
        index++;
        if (!ok) throw new InvalidOperationException("DESK-40 failed: " + label);
        Console.WriteLine($"PASS: {index:D2}/10 {label}");
    }

    internal static void Run()
    {
        var hash = new string('a', 64);
        var url = NetworkReputation.LookupUrl(hash.ToUpperInvariant());
        Check(url == "https://hashlookup.circl.lu/lookup/sha256/" + hash,
            "valid sha256 lookup url fixed circl host only hash");

        Check(NetworkReputation.LookupUrl("xyz") is null &&
              NetworkReputation.LookupUrl(hash + "/../etc") is null &&
              NetworkReputation.LookupUrl(null) is null &&
              !NetworkReputation.IsValidSha256(new string('g', 64)),
            "invalid hash never builds lookup url");

        var known = NetworkReputation.ParseResponse(hash, 200,
            NetworkReputation.Utf8(NetworkReputation.ResponseJsonForTests(
                hash, "openssl", "snap:teste", 100, null)));
        Check(known is { Accepted: true, Verdict: "conhecido", Trust: 100 } &&
              known.Detail.Contains("não é garantia de arquivo seguro"),
            "known file response conhecido never safe verdict");

        var malicious = NetworkReputation.ParseResponse(hash, 200,
            NetworkReputation.Utf8(NetworkReputation.ResponseJsonForTests(
                hash, "eicar.com", "nsrl_legacy", 100, "malshare.com")));
        Check(malicious is { Accepted: true, Verdict: "alto-risco" } &&
              malicious.Detail.Contains("conhecido malicioso"),
            "known malicious response high risk despite trust");

        var unknown = NetworkReputation.ParseResponse(hash, 404,
            NetworkReputation.Utf8("{\"message\":\"Non existing SHA-256\"}"));
        Check(unknown is { Accepted: true, Verdict: "desconhecido" } &&
              unknown.Detail.Contains("não é malicioso nem é garantia"),
            "not found response desconhecido never clean or malicious");

        var mismatch = NetworkReputation.ParseResponse(hash, 200,
            NetworkReputation.Utf8(NetworkReputation.ResponseJsonForTests(
                new string('b', 64), "outro", "fonte", 50, null)));
        Check(mismatch is { Accepted: false, Verdict: "indisponivel" },
            "hash mismatch response unavailable never presumed");

        Check(NetworkReputation.ParseResponse(hash, 200,
                  NetworkReputation.Utf8("{quebrado")).Verdict == "indisponivel" &&
              NetworkReputation.ParseResponse(hash, 200,
                  new byte[NetworkReputation.MaxResponseBytes + 1]).Verdict == "indisponivel" &&
              NetworkReputation.ParseResponse(hash, 200,
                  NetworkReputation.Utf8(NetworkReputation.ResponseJsonForTests(
                      hash, "x", "y", 101, null))).Verdict == "indisponivel",
            "malformed oversized response unavailable");

        Check(NetworkReputation.ParseResponse(hash, 500,
                  NetworkReputation.Utf8("{}")).Verdict == "indisponivel" &&
              NetworkReputation.ParseResponse(hash, 429,
                  NetworkReputation.Utf8("{}")).Verdict == "indisponivel",
            "error status response unavailable");

        var dirty = NetworkReputation.ParseResponse(hash, 200,
            NetworkReputation.Utf8(NetworkReputation.ResponseJsonForTests(
                hash, "nome\u0001\u0002" + new string('x', 200),
                "fonte\u0007" + new string('y', 200), 50, null)));
        Check(dirty.FileName is { Length: <= 120 } &&
              !dirty.FileName.Any(char.IsControl) &&
              dirty.Source is { Length: <= 120 } &&
              !dirty.Source.Any(char.IsControl),
            "file name source sanitized bounded");

        var described = NetworkReputation.Describe(known);
        Check(described.Contains("Somente o SHA-256 foi enviado") &&
              described.Contains("o arquivo não foi enviado") &&
              described.Contains(hash),
            "describe declares only hash sent file never sent");

        Console.WriteLine(
            "DESK-40 network reputation hash only gesture: 10 tests passed.");
    }
}
