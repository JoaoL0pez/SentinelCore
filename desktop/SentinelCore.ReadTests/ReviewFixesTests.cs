using SentinelCore.Desktop;
namespace SentinelCore.ReadTests;
internal static class ReviewFixesTests
{
    private static int index;
    private static void Check(bool ok, string label)
    { index++; if (!ok) throw new InvalidOperationException("DESK-35 failed: "+label);
      Console.WriteLine($"PASS: {index:D2}/08 {label}"); }
    internal static void Run()
    {
        Check(!SafeUrl.Analyze("https://user:pass@example.com/").CanOpen,
            "credentials url never openable");
        Check(!SafeUrl.Analyze("https://172.31.0.5/").CanOpen &&
              SafeUrl.Analyze("https://172.32.0.5/").CanOpen,
            "private 172 range complete boundary");
        Check(!SafeUrl.Analyze("https://169.254.1.1/").CanOpen &&
              !SafeUrl.Analyze("https://100.64.1.1/").CanOpen,
            "link local and cgnat never openable");
        Check(!SafeUrl.Analyze("https://[::1]/").CanOpen &&
              !SafeUrl.Analyze("https://[fd00::1]/").CanOpen,
            "ipv6 loopback and unique local never openable");
        var dir = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),
            "sc35-" + Guid.NewGuid().ToString("N"))).FullName;
        try {
            var badSig = Path.Combine(dir, "assinaturas.json");
            File.WriteAllText(badSig, "{invalido");
            var sig = AntivirusScan.LoadLocalSignaturesWithWarning(badSig);
            Check(sig.Warning is not null && sig.Items.Length == 1,
                "malformed signatures json warning not silent");
            var badRules = Path.Combine(dir, "regras.json");
            File.WriteAllText(badRules, "{}");
            var rules = AntivirusRulesSchedule.LoadLocalRulesWithWarning(badRules);
            Check(rules.Warning is not null && rules.Items.Length == 3,
                "malformed rules json warning not silent");
            File.WriteAllText(badSig, "[{\"sha256\":\"x\",\"name\":\"a\"}]");
            Check(AntivirusScan.LoadLocalSignaturesWithWarning(badSig).Warning
                ?.Contains("inválida") == true,
                "invalid signature entries counted warning");
            var file = Path.Combine(dir, "ok.txt");
            File.WriteAllText(file, "hello");
            var scan = AntivirusScan.Scan(file, sig.Items, rules.Items,
                CancellationToken.None, [sig.Warning!, rules.Warning!]);
            Check(scan.Findings.Count(f => f.Rule == "config-local-invalida") == 2 &&
                  scan.Verdict == "sem-sinais",
                "config warnings shown in scan findings");
        } finally { Directory.Delete(dir, true); }
        Console.WriteLine("DESK-35 review fixes url json: 8 tests passed.");
    }
}
