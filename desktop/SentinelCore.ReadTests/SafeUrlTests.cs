using SentinelCore.Desktop;
namespace SentinelCore.ReadTests;
internal static class SafeUrlTests
{
    private static int index;
    private static void Check(bool ok, string label)
    { index++; if (!ok) throw new InvalidOperationException("DESK-34 failed: "+label);
      Console.WriteLine($"PASS: {index:D2}/10 {label}"); }
    internal static void Run()
    {
        var ok = SafeUrl.Analyze("https://www.microsoft.com/pt-br/windows");
        Check(ok.Accepted && ok.Verdict == "sem-sinais" && ok.CanOpen &&
            SafeUrl.Describe(ok).Contains("não é garantia"),
            "official https no signals never safe verdict");
        var brand = SafeUrl.Analyze("https://microsoft-login.example.com/entrar");
        Check(brand.Verdict == "alto-risco" &&
            brand.Findings.Any(f => f.Rule == "marca-imitada"),
            "brand impersonation subdomain high risk");
        var creds = SafeUrl.Analyze("https://www.paypal.com@evil.example.net/");
        Check(creds.Host == "evil.example.net" &&
            creds.Findings.Any(f => f.Rule == "credenciais-na-url"),
            "credentials in url real host after at sign");
        var ip = SafeUrl.Analyze("http://192.168.0.1/admin");
        Check(ip.Findings.Any(f => f.Rule == "ip-local") &&
            ip.Findings.Any(f => f.Rule == "sem-https"),
            "private ip http flagged");
        var shortener = SafeUrl.Analyze("https://bit.ly/abc123");
        Check(shortener.Verdict == "suspeito" &&
            shortener.Findings.Any(f => f.Rule == "encurtador"),
            "shortener hidden destination suspected");
        var exe = SafeUrl.Analyze("https://cdn.example.com/fatura.pdf.exe");
        Check(exe.Verdict == "alto-risco" &&
            exe.Findings.Any(f => f.Rule == "download-executavel"),
            "executable download link high risk");
        var scheme = SafeUrl.Analyze("javascript://example.com/%0aalert(1)");
        Check(!scheme.CanOpen && scheme.Verdict == "alto-risco",
            "non web scheme never openable");
        var puny = SafeUrl.Analyze("https://xn--pypal-4ve.example.com/");
        Check(puny.Findings.Any(f => f.Rule == "punycode"),
            "punycode homograph suspected");
        var bare = SafeUrl.Analyze("www.google.com.br");
        Check(bare.Accepted && bare.Scheme == "https" && bare.Verdict == "sem-sinais",
            "bare official host analyzed as https");
        var bad = SafeUrl.Analyze("https://exa mple.com/");
        Check(!bad.Accepted && !bad.CanOpen && bad.Verdict == "alto-risco",
            "malformed url unavailable never openable");
        Console.WriteLine("DESK-34 safe url local analysis: 10 tests passed.");
    }
}
