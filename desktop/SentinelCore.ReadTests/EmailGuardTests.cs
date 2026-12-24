using System.Text;
using SentinelCore.Desktop;
namespace SentinelCore.ReadTests;
internal static class EmailGuardTests
{
    private static int index;
    private static void Check(bool ok, string label)
    { index++; if (!ok) throw new InvalidOperationException("DESK-36 failed: "+label);
      Console.WriteLine($"PASS: {index:D2}/10 {label}"); }
    internal static void Run()
    {
        var ok = EmailGuard.Analyze(
            "From: Equipe <contato@empresa.com.br>\n" +
            "Reply-To: contato@empresa.com.br\n" +
            "Authentication-Results: mx; spf=pass; dkim=pass; dmarc=pass\n" +
            "Subject: Reuniao amanha\n\nSegue a pauta. https://www.empresa.com.br/pauta");
        Check(ok.Accepted && ok.Verdict == "sem-sinais" &&
            EmailGuard.Describe(ok).Contains("não é garantia"),
            "aligned authenticated email no signals never safe verdict");
        var reply = EmailGuard.Analyze(
            "From: Banco <aviso@banco.com.br>\nReply-To: suporte@evil.example.net\n\nOla");
        Check(reply.Verdict == "alto-risco" &&
            reply.Findings.Any(f => f.Rule == "reply-to-divergente"),
            "reply to divergent domain high risk");
        var brand = EmailGuard.Analyze(
            "From: \"PayPal Suporte\" <aviso@pagamento-seguro.example.com>\n\nOla");
        Check(brand.Findings.Any(f => f.Rule == "nome-remetente-imitado"),
            "display name brand impersonation flagged");
        var auth = EmailGuard.Analyze(
            "From: a@empresa.com\nAuthentication-Results: mx; spf=fail; dmarc=fail\n\nOla");
        Check(auth.Verdict == "alto-risco" &&
            auth.Findings.Any(f => f.Rule == "spf-falhou") &&
            auth.Findings.Any(f => f.Rule == "dmarc-falhou"),
            "spf dmarc fail high risk");
        var bait = EmailGuard.Analyze(
            "Subject: URGENTE\n\nSua conta sera bloqueada. Clique aqui e confirme sua senha.");
        Check(bait.Findings.Any(f => f.Rule == "pedido-de-senha") &&
            bait.Verdict == "alto-risco",
            "urgency password bait high risk");
        var link = EmailGuard.Analyze(
            "From: a@empresa.com\n\nAcesse https://microsoft-login.example.com/entrar");
        Check(link.LinkCount == 1 &&
            link.Findings.Any(f => f.Rule == "link-alto-risco"),
            "embedded phishing link analyzed locally");
        var eml = EmailGuard.AnalyzeEmlBytes(Encoding.ASCII.GetBytes(
            "From: a@empresa.com\nMIME-Version: 1.0\n" +
            "Content-Type: multipart/mixed; boundary=x\n\n--x\n" +
            "Content-Disposition: attachment; filename=\"fatura.pdf.exe\"\n\nAAAA\n--x--"));
        Check(eml.Accepted && eml.Attachments.Contains("fatura.pdf.exe") &&
            eml.Findings.Any(f => f.Rule == "anexo-extensao-dupla"),
            "eml double extension attachment never extracted");
        var macro = EmailGuard.Analyze(
            "Content-Disposition: attachment; filename=\"relatorio.xlsm\"");
        Check(macro.Findings.Any(f => f.Rule == "anexo-macro") &&
            macro.Verdict == "alto-risco",
            "macro attachment high risk");
        var html = EmailGuard.Analyze(
            "Content-Disposition: attachment; filename=\"login.html\"");
        Check(html.Findings.Any(f => f.Rule == "anexo-html"),
            "html attachment credential page flagged");
        var bad = EmailGuard.AnalyzeEmlBytes(new byte[] { 1, 2, 3, 4 });
        Check(!bad.Accepted && bad.Verdict == "indisponivel" &&
            !EmailGuard.Analyze("  ").Accepted,
            "non eml and empty unavailable never safe");
        Console.WriteLine("DESK-36 email attachment local analysis: 10 tests passed.");
    }
}
