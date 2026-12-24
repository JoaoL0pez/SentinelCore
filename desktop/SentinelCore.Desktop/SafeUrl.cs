using System.Globalization;
using System.Net;

namespace SentinelCore.Desktop;

// DESK-34: local-only URL analysis for a link the user pasted.
// No network, no DNS, no fetching, no reputation service. Heuristics
// flag common phishing shapes; "sem-sinais" is never a safety verdict.
internal sealed record SafeUrlFinding(string Severity, string Rule, string Detail);
internal sealed record SafeUrlResult(
    bool Accepted, string State, string Verdict, string Host,
    string Scheme, SafeUrlFinding[] Findings)
{
    // DESK-35 review fix: credentials or local/private IP never openable,
    // even after confirmation.
    internal bool CanOpen => Accepted && Scheme is "http" or "https" &&
        !Findings.Any(f => f.Rule is "credenciais-na-url" or "ip-local");
}

internal static class SafeUrl
{
    internal const int MaxUrlChars = 2048;

    private static readonly string[] Shorteners =
        { "bit.ly", "tinyurl.com", "t.co", "goo.gl", "ow.ly", "is.gd",
          "buff.ly", "cutt.ly", "rebrand.ly", "shorturl.at", "rb.gy" };

    // Brand token -> official registrable domains (suffix match).
    private static readonly (string Brand, string[] Official)[] Brands =
    {
        ("paypal", new[] { "paypal.com", "paypal.com.br" }),
        ("microsoft", new[] { "microsoft.com", "microsoftonline.com", "live.com", "office.com" }),
        ("google", new[] { "google.com", "google.com.br", "gmail.com", "youtube.com" }),
        ("apple", new[] { "apple.com", "icloud.com" }),
        ("amazon", new[] { "amazon.com", "amazon.com.br" }),
        ("netflix", new[] { "netflix.com" }),
        ("facebook", new[] { "facebook.com", "fb.com" }),
        ("instagram", new[] { "instagram.com" }),
        ("whatsapp", new[] { "whatsapp.com", "whatsapp.net" }),
        ("itau", new[] { "itau.com.br" }),
        ("bradesco", new[] { "bradesco.com.br" }),
        ("santander", new[] { "santander.com.br" }),
        ("caixa", new[] { "caixa.gov.br" }),
        ("gov", new[] { "gov.br" }),
    };

    private static readonly string[] ExecutableExtensions =
        { ".exe", ".msi", ".scr", ".bat", ".cmd", ".ps1", ".vbs", ".js",
          ".jar", ".apk", ".com", ".pif", ".hta", ".lnk" };

    internal static SafeUrlResult Analyze(string? raw)
    {
        var findings = new List<SafeUrlFinding>();
        void Add(string severity, string rule, string detail) =>
            findings.Add(new SafeUrlFinding(severity, rule, detail));

        var text = (raw ?? "").Trim();
        if (text.Length == 0)
            return new(false, "vazia", "indisponivel", "", "", findings.ToArray());
        if (text.Length > MaxUrlChars || text.Any(char.IsControl) ||
            text.Any(char.IsWhiteSpace))
        {
            Add("alto", "url-malformada",
                "URL longa demais ou com espaços/caracteres de controle; não abra.");
            return new(false, "malformada", "alto-risco", "", "", findings.ToArray());
        }
        // A bare host typed by the user is treated as https for analysis.
        var candidate = text.Contains("://", StringComparison.Ordinal)
            ? text : "https://" + text;
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out var uri) ||
            string.IsNullOrWhiteSpace(uri.Host))
        {
            Add("alto", "url-invalida", "Não foi possível interpretar a URL; não abra.");
            return new(false, "invalida", "alto-risco", "", "", findings.ToArray());
        }

        var scheme = uri.Scheme.ToLowerInvariant();
        var host = uri.Host.ToLowerInvariant().TrimEnd('.');
        if (scheme is not ("http" or "https"))
        {
            Add("alto", "esquema-nao-web",
                $"Esquema '{scheme}:' não é navegação web comum; bloqueado para abertura.");
            return new(true, "analisada", "alto-risco", host, scheme, findings.ToArray());
        }
        if (scheme == "http")
            Add("suspeito", "sem-https",
                "HTTP sem criptografia: dados digitados podem ser lidos na rede.");
        if (!string.IsNullOrEmpty(uri.UserInfo))
            Add("alto", "credenciais-na-url",
                "A URL traz usuário/senha antes do '@'; o destino real é o que vem depois do '@'.");
        if (uri.Port is not (80 or 443) && !uri.IsDefaultPort)
            Add("suspeito", "porta-incomum",
                $"Porta {uri.Port} incomum para site comum.");

        var isIp = IPAddress.TryParse(host.Trim('[', ']'), out var ip);
        if (isIp)
        {
            Add("suspeito", "host-ip",
                "Destino é um endereço IP, sem nome de domínio para conferir.");
            if (ip is not null && IsLocalOrPrivate(ip))
                Add("alto", "ip-local",
                    "IP local/privado: pode apontar para aparelho da sua rede.");
        }
        else
        {
            var labels = host.Split('.', StringSplitOptions.RemoveEmptyEntries);
            if (labels.Length < 2)
                Add("suspeito", "host-sem-dominio",
                    "Host sem domínio completo para conferir.");
            if (labels.Any(l => l.StartsWith("xn--", StringComparison.Ordinal)))
                Add("suspeito", "punycode",
                    "Domínio em punycode (xn--): pode imitar letras de outro alfabeto.");
            if (host.Any(c => c > 127))
                Add("suspeito", "homografo",
                    "Domínio com caracteres não latinos/acentuados: confira letra a letra.");
            if (labels.Length >= 5)
                Add("suspeito", "subdominios-demais",
                    "Muitos subdomínios; o domínio real são os últimos trechos.");
            var registrable = labels.Length >= 2
                ? string.Join(".", labels.TakeLast(
                    labels[^1].Length == 2 && labels[^2].Length <= 3 ? 3 : 2))
                : host;
            foreach (var (brand, official) in Brands)
            {
                if (!host.Contains(brand, StringComparison.Ordinal)) continue;
                if (official.Any(o => host == o ||
                    host.EndsWith("." + o, StringComparison.Ordinal))) continue;
                Add("alto", "marca-imitada",
                    $"O endereço cita '{brand}', mas o domínio real é '{registrable}', " +
                    "que não é o domínio oficial conhecido.");
            }
            if (Shorteners.Any(s => host == s ||
                host.EndsWith("." + s, StringComparison.Ordinal)))
                Add("suspeito", "encurtador",
                    "Link encurtado: o destino final fica oculto até abrir.");
            var letters = host.Count(char.IsLetter);
            var digits = host.Count(char.IsDigit);
            if (digits >= 4 && digits > letters / 2)
                Add("suspeito", "dominio-numerico",
                    "Domínio com muitos números, padrão comum em páginas falsas descartáveis.");
        }

        var path = Uri.UnescapeDataString(uri.AbsolutePath).ToLowerInvariant();
        if (ExecutableExtensions.Any(e => path.EndsWith(e, StringComparison.Ordinal)))
            Add("alto", "download-executavel",
                "O link baixa diretamente um arquivo executável/script.");
        else if (path.EndsWith(".zip", StringComparison.Ordinal) ||
                 path.EndsWith(".rar", StringComparison.Ordinal) ||
                 path.EndsWith(".iso", StringComparison.Ordinal) ||
                 path.EndsWith(".img", StringComparison.Ordinal))
            Add("suspeito", "download-compactado",
                "O link baixa arquivo compactado/imagem; confira a origem antes de abrir.");
        if (text.Length > 200)
            Add("suspeito", "url-muito-longa",
                "URL muito longa pode esconder o destino real entre parâmetros.");
        var bait = new[] { "login", "verificar", "atualizar-cadastro",
            "premio", "gratis", "pix", "boleto", "senha" };
        if (bait.Any(b => (host + path).Contains(b, StringComparison.Ordinal)) &&
            findings.Count > 0)
            Add("suspeito", "isca",
                "Texto de urgência/prêmio/login combinado com outro sinal acima.");

        var verdict = findings.Any(f => f.Severity == "alto") ? "alto-risco"
            : findings.Count > 0 ? "suspeito" : "sem-sinais";
        return new(true, "analisada", verdict, host, scheme, findings.ToArray());
    }

    internal static bool IsLocalOrPrivate(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6) ip = ip.MapToIPv4();
        var b = ip.GetAddressBytes();
        if (b.Length == 4)
            return b[0] == 10 || b[0] == 127 ||
                (b[0] == 172 && b[1] >= 16 && b[1] <= 31) ||
                (b[0] == 192 && b[1] == 168) ||
                (b[0] == 169 && b[1] == 254) ||
                (b[0] == 100 && b[1] >= 64 && b[1] <= 127) ||
                b[0] == 0;
        return IPAddress.IsLoopback(ip) || ip.IsIPv6LinkLocal ||
            ip.IsIPv6SiteLocal || (b.Length == 16 && (b[0] & 0xfe) == 0xfc);
    }

    internal static string Describe(SafeUrlResult result)
    {
        if (!result.Accepted)
            return "URL não analisável: " + string.Join(" ",
                result.Findings.Select(f => f.Detail));
        var lines = new List<string>
        {
            $"Destino real: {result.Scheme}://{result.Host} — {result.Verdict}.",
        };
        lines.AddRange(result.Findings.Select(
            f => $"[{f.Severity}] {f.Rule}: {f.Detail}"));
        if (result.Findings.Length == 0)
            lines.Add("Nenhum sinal nas regras locais; isso não é garantia de site seguro. " +
                      "Confira o domínio letra a letra antes de digitar senha ou dados.");
        if (!result.CanOpen && result.Scheme is "http" or "https")
            lines.Add("Abertura bloqueada: URL com credenciais ou IP local/privado não é aberta pelo SentinelCore.");
        lines.Add("Análise local, sem acessar o site nem enviar a URL.");
        return string.Join("\n", lines);
    }
}
