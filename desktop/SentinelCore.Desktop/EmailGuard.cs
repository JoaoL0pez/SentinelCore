using System.Text.RegularExpressions;

namespace SentinelCore.Desktop;

// DESK-36: local-only e-mail / attachment analysis.
// The user pastes message text (headers and/or body) or picks an .eml
// file. Nothing is sent, fetched, opened or executed; attachments are
// judged by declared name/type only and are never extracted to disk.
// "sem-sinais" is never a safety verdict; Defender/provider filters
// remain the primary protection.
internal sealed record EmailFinding(string Severity, string Rule, string Detail);
internal sealed record EmailResult(
    bool Accepted, string State, string Verdict, string FromDomain,
    int LinkCount, string[] Attachments, EmailFinding[] Findings);

internal static class EmailGuard
{
    internal const int MaxTextChars = 200_000;
    internal const long MaxEmlBytes = 5L * 1024 * 1024;
    private const int MaxLinks = 50;
    private const int MaxAttachments = 32;

    private static readonly string[] DangerousExtensions =
        { ".exe", ".msi", ".scr", ".bat", ".cmd", ".ps1", ".vbs", ".js",
          ".jse", ".wsf", ".wsh", ".jar", ".apk", ".com", ".pif", ".hta",
          ".lnk", ".reg", ".cpl", ".gadget", ".msc", ".msp", ".scf" };
    private static readonly string[] MacroExtensions =
        { ".docm", ".xlsm", ".pptm", ".dotm", ".xltm", ".potm", ".xlsb" };
    private static readonly string[] ArchiveExtensions =
        { ".zip", ".rar", ".7z", ".iso", ".img", ".cab", ".tar", ".gz" };
    private static readonly string[] DocumentExtensions =
        { ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx",
          ".txt", ".jpg", ".jpeg", ".png" };
    private static readonly string[] Brands =
        { "paypal", "microsoft", "google", "apple", "amazon", "netflix",
          "facebook", "instagram", "whatsapp", "itau", "bradesco",
          "santander", "caixa", "correios", "receita federal", "gov.br" };
    private static readonly string[] BaitPhrases =
        { "conta sera bloqueada", "conta será bloqueada", "account will be closed",
          "verifique agora", "verify now", "acao imediata", "ação imediata",
          "urgente", "ultima chance", "última chance", "voce ganhou",
          "você ganhou", "premio", "prêmio", "clique aqui", "click here",
          "confirme sua senha", "confirm your password", "dados bancarios",
          "dados bancários", "atualize seu cadastro", "boleto em anexo",
          "fatura em anexo", "nota fiscal em anexo", "pix pendente" };

    private static string Normalize(string text) =>
        text.ToLowerInvariant();

    private static string? HeaderValue(string text, string name)
    {
        // Unfold continuation lines, then take the first matching header.
        var unfolded = Regex.Replace(text, @"\r?\n[ \t]+", " ");
        var match = Regex.Match(unfolded,
            $@"(?im)^{Regex.Escape(name)}:[ \t]*(.+)$");
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static string? DomainOf(string? addressHeader)
    {
        if (string.IsNullOrWhiteSpace(addressHeader)) return null;
        var match = Regex.Match(addressHeader,
            @"[\w.+-]+@([\w-]+(?:\.[\w-]+)+)");
        return match.Success
            ? match.Groups[1].Value.ToLowerInvariant().TrimEnd('.')
            : null;
    }

    private static string DisplayNameOf(string? addressHeader)
    {
        if (string.IsNullOrWhiteSpace(addressHeader)) return "";
        var lt = addressHeader.IndexOf('<');
        var name = lt > 0 ? addressHeader[..lt] : "";
        return name.Trim().Trim('"');
    }

    private static bool SameRegistrable(string a, string b)
    {
        string Reg(string d)
        {
            var labels = d.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (labels.Length < 2) return d;
            var take = labels[^1].Length == 2 && labels[^2].Length <= 3 ? 3 : 2;
            return string.Join(".", labels.TakeLast(Math.Min(take, labels.Length)));
        }
        return Reg(a) == Reg(b);
    }

    internal static string[] ExtractAttachmentNames(string text)
    {
        var names = new List<string>();
        foreach (Match m in Regex.Matches(text,
            @"(?i)(?:filename\*?|name)\s*=\s*(?:UTF-8''|""?)([^"";\r\n]+)"))
        {
            var name = Uri.UnescapeDataString(m.Groups[1].Value.Trim().Trim('"'));
            // Keep only the leaf name; never a path from the message.
            name = name.Replace('\\', '/');
            name = name[(name.LastIndexOf('/') + 1)..].Trim();
            if (name.Length is > 0 and <= 255 &&
                !names.Contains(name, StringComparer.OrdinalIgnoreCase))
                names.Add(name);
            if (names.Count >= MaxAttachments) break;
        }
        return names.ToArray();
    }

    private static void CheckAttachment(string name, Action<string, string, string> add)
    {
        var lower = name.ToLowerInvariant();
        var parts = lower.Split('.', StringSplitOptions.RemoveEmptyEntries);
        var ext = parts.Length >= 2 ? "." + parts[^1] : "";
        if (parts.Length >= 3 &&
            DocumentExtensions.Contains("." + parts[^2]) &&
            DangerousExtensions.Contains(ext))
            add("alto", "anexo-extensao-dupla",
                $"Anexo '{name}' finge ser documento, mas termina em '{ext}' executável/script. Não abra.");
        else if (DangerousExtensions.Contains(ext))
            add("alto", "anexo-executavel",
                $"Anexo '{name}' é executável/script ({ext}). E-mail legítimo raramente envia isso; não abra.");
        else if (MacroExtensions.Contains(ext))
            add("alto", "anexo-macro",
                $"Anexo '{name}' é documento com macros ({ext}), vetor comum de malware. Não habilite macros.");
        else if (ext is ".html" or ".htm" or ".svg")
            add("alto", "anexo-html",
                $"Anexo '{name}' é página/HTML: pode imitar tela de login e roubar senha fora do navegador.");
        else if (ArchiveExtensions.Contains(ext))
            add("suspeito", "anexo-compactado",
                $"Anexo '{name}' é compactado/imagem ({ext}); o conteúdo real fica oculto até extrair.");
        if (lower.Contains("boleto") || lower.Contains("fatura") ||
            lower.Contains("nota-fiscal") || lower.Contains("nota_fiscal"))
            add("suspeito", "anexo-isca-financeira",
                $"Anexo '{name}' usa isca financeira comum em golpes; confirme pelo canal oficial antes de abrir.");
    }

    internal static EmailResult Analyze(string? raw)
    {
        var findings = new List<EmailFinding>();
        void Add(string severity, string rule, string detail) =>
            findings.Add(new EmailFinding(severity, rule, detail));

        var text = raw ?? "";
        if (string.IsNullOrWhiteSpace(text))
            return new(false, "vazio", "indisponivel", "", 0,
                Array.Empty<string>(), findings.ToArray());
        if (text.Length > MaxTextChars)
        {
            Add("suspeito", "texto-truncado",
                $"Texto maior que {MaxTextChars} caracteres; análise parcial dos primeiros trechos.");
            text = text[..MaxTextChars];
        }
        var lower = Normalize(text);

        var from = HeaderValue(text, "From");
        var fromDomain = DomainOf(from) ?? "";
        var replyToDomain = DomainOf(HeaderValue(text, "Reply-To"));
        var returnPathDomain = DomainOf(HeaderValue(text, "Return-Path"));
        if (fromDomain.Length > 0 && replyToDomain is not null &&
            !SameRegistrable(fromDomain, replyToDomain))
            Add("alto", "reply-to-divergente",
                $"Quem aparece como remetente é '@{fromDomain}', mas respostas vão para '@{replyToDomain}'.");
        if (fromDomain.Length > 0 && returnPathDomain is not null &&
            !SameRegistrable(fromDomain, returnPathDomain))
            Add("suspeito", "return-path-divergente",
                $"Return-Path '@{returnPathDomain}' difere do remetente '@{fromDomain}'.");
        var display = Normalize(DisplayNameOf(from));
        if (display.Length > 0 && fromDomain.Length > 0)
            foreach (var brand in Brands)
                if (display.Contains(brand) &&
                    !fromDomain.Contains(brand.Replace(" ", "")) &&
                    !fromDomain.Contains(brand.Split(' ')[0]))
                    Add("alto", "nome-remetente-imitado",
                        $"O nome exibido cita '{brand}', mas o domínio real do remetente é '@{fromDomain}'.");

        var auth = Normalize(HeaderValue(text, "Authentication-Results") ?? "");
        if (auth.Length > 0)
        {
            if (auth.Contains("spf=fail") || auth.Contains("spf=softfail"))
                Add("alto", "spf-falhou",
                    "Authentication-Results indica SPF falho: o servidor não é autorizado pelo domínio.");
            if (auth.Contains("dkim=fail"))
                Add("alto", "dkim-falhou",
                    "Authentication-Results indica DKIM falho: assinatura do domínio não confere.");
            if (auth.Contains("dmarc=fail"))
                Add("alto", "dmarc-falhou",
                    "Authentication-Results indica DMARC falho: o domínio não reconhece esta mensagem.");
        }
        else if (from is not null)
            Add("suspeito", "sem-autenticacao-colada",
                "Sem Authentication-Results no texto colado; não dá para confirmar SPF/DKIM/DMARC aqui.");

        var bait = BaitPhrases.Where(p => lower.Contains(p)).ToArray();
        if (bait.Length >= 2)
            Add("suspeito", "isca-urgencia",
                $"Texto de urgência/isca detectado ({string.Join(", ", bait.Take(3))}); golpe costuma apressar para não conferir.");
        if (lower.Contains("senha") && (lower.Contains("clique") ||
            lower.Contains("link") || lower.Contains("anexo")))
            Add("alto", "pedido-de-senha",
                "A mensagem fala em senha junto de link/anexo; banco/serviço legítimo não pede senha por e-mail.");

        var links = Regex.Matches(text, @"https?://[^\s<>""')\]]+")
            .Select(m => m.Value.TrimEnd('.', ',', ';'))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(MaxLinks).ToArray();
        foreach (var link in links)
        {
            var url = SafeUrl.Analyze(link);
            if (url.Verdict == "alto-risco")
                Add("alto", "link-alto-risco",
                    $"Link para '{url.Host}' com sinais de alto risco ({string.Join(", ", url.Findings.Select(f => f.Rule))}).");
            else if (url.Verdict == "suspeito")
                Add("suspeito", "link-suspeito",
                    $"Link para '{url.Host}' com sinais suspeitos ({string.Join(", ", url.Findings.Select(f => f.Rule))}).");
        }

        var attachments = ExtractAttachmentNames(text);
        foreach (var name in attachments) CheckAttachment(name, Add);
        if (attachments.Length > 0 && bait.Length > 0 &&
            !findings.Any(f => f.Severity == "alto"))
            Add("suspeito", "anexo-com-isca",
                "Há anexo junto de texto de urgência/isca; confirme a origem por outro canal antes de abrir.");

        var verdict = findings.Any(f => f.Severity == "alto") ? "alto-risco"
            : findings.Count > 0 ? "suspeito" : "sem-sinais";
        return new(true, "analisado", verdict, fromDomain, links.Length,
            attachments, findings.ToArray());
    }

    internal static EmailResult AnalyzeEmlBytes(byte[]? bytes)
    {
        if (bytes is null || bytes.Length == 0)
            return new(false, "vazio", "indisponivel", "", 0,
                Array.Empty<string>(), Array.Empty<EmailFinding>());
        if (bytes.Length > MaxEmlBytes)
            return new(false, "grande-demais", "indisponivel", "", 0,
                Array.Empty<string>(), new[]
                {
                    new EmailFinding("suspeito", "eml-grande",
                        $"Arquivo .eml maior que {MaxEmlBytes / (1024 * 1024)} MiB; análise recusada sem abrir anexos."),
                });
        // Headers/names are ASCII in practice; Latin1 keeps bytes 1:1 and
        // never throws. Attachment bodies are not decoded or extracted.
        var text = System.Text.Encoding.Latin1.GetString(bytes);
        if (!Regex.IsMatch(text, @"(?im)^(From|Subject|MIME-Version|Content-Type):"))
            return new(false, "nao-e-eml", "indisponivel", "", 0,
                Array.Empty<string>(), new[]
                {
                    new EmailFinding("suspeito", "formato-desconhecido",
                        "O arquivo não parece um e-mail .eml (sem cabeçalhos reconhecíveis); nada foi aberto."),
                });
        return Analyze(text);
    }

    internal static string Describe(EmailResult result)
    {
        if (!result.Accepted)
            return "E-mail não analisável: " + string.Join(" ",
                result.Findings.Select(f => f.Detail)) +
                " Análise local, sem enviar nem abrir anexos.";
        var lines = new List<string>
        {
            $"Veredito local: {result.Verdict}." +
            (result.FromDomain.Length > 0
                ? $" Remetente real: @{result.FromDomain}." : "") +
            $" Links conferidos: {result.LinkCount}." +
            $" Anexos declarados: {result.Attachments.Length}" +
            (result.Attachments.Length > 0
                ? $" ({string.Join(", ", result.Attachments)})." : "."),
        };
        lines.AddRange(result.Findings.Select(
            f => $"[{f.Severity}] {f.Rule}: {f.Detail}"));
        if (result.Findings.Length == 0)
            lines.Add("Nenhum sinal nas regras locais; isso não é garantia de e-mail seguro. " +
                      "Confira o remetente letra a letra e confirme pedidos de dinheiro/senha por outro canal.");
        lines.Add("Análise local, sem acessar links, sem enviar o e-mail e sem abrir/extrair anexos.");
        return string.Join("\n", lines);
    }
}
