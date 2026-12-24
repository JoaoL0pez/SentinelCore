using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-40: optional network reputation, only by explicit user gesture and
// only after a confirmation that shows the exact SHA-256 and destination.
// The file itself is never sent -- no content, name or path leaves the
// machine; the single request carries only the hash in the URL path to
// the fixed CIRCL hashlookup service (public known-file database, no
// account or API key). Nothing is queried on open, on a schedule or in
// the background, and one gesture queries one chosen file. The service
// may log/count queries and a hash can identify a known file, which the
// confirmation declares; confidential files should not be queried.
// Verdicts are honest: "conhecido" is a known file, never a safe/clean
// guarantee; "desconhecido" (404) is neither malicious nor clean; a
// KnownMalicious record is high risk regardless of the source trust
// value (trust rates the source, not the file's safety). Any error,
// malformed or mismatched response is unavailable, never presumed.
// Defender remains the primary protection.
internal sealed record NetworkReputationResult(bool Accepted, string State,
    string Verdict, string Sha256, string? FileName, string? Source,
    int? Trust, string Detail);

internal static class NetworkReputation
{
    internal const string ServiceHost = "hashlookup.circl.lu";
    internal const string ServiceBaseUrl = "https://" + ServiceHost + "/lookup/sha256/";
    internal const int MaxResponseBytes = 256 << 10;

    internal static bool IsValidSha256(string? hash) =>
        hash is { Length: 64 } && hash.All(Uri.IsHexDigit);

    // The URL carries only the hash; an invalid hash never builds a URL,
    // so nothing else can be smuggled into the request path.
    internal static string? LookupUrl(string? hash) =>
        IsValidSha256(hash) ? ServiceBaseUrl + hash!.ToLowerInvariant() : null;

    private static string? Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        var clean = new string(value.Where(c => !char.IsControl(c)).ToArray()).Trim();
        if (clean.Length == 0) return null;
        return clean.Length <= 120 ? clean : clean[..120];
    }

    private static NetworkReputationResult Unavailable(string hash, string detail) =>
        new(false, "indisponivel", "indisponivel", hash, null, null, null, detail);

    // Strict parse: the returned SHA-256 must match the queried hash and
    // every used field must be well-formed; anything else is unavailable.
    internal static NetworkReputationResult ParseResponse(
        string hash, int statusCode, ReadOnlyMemory<byte> bytes)
    {
        if (!IsValidSha256(hash))
            return Unavailable(hash ?? "", "Hash inválido; nenhuma consulta foi feita.");
        var queried = hash.ToLowerInvariant();
        if (statusCode == 404)
            return new(true, "desconhecido", "desconhecido", queried, null, null, null,
                "Reputação de rede: hash desconhecido na base CIRCL hashlookup. " +
                "Desconhecido não é malicioso nem é garantia de arquivo limpo.");
        if (statusCode != 200 || bytes.Length == 0 || bytes.Length > MaxResponseBytes)
            return Unavailable(queried,
                "Reputação de rede indisponível; nada foi presumido sobre o arquivo.");
        try
        {
            using var doc = JsonDocument.Parse(bytes,
                new JsonDocumentOptions { MaxDepth = 16 });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
                return Unavailable(queried,
                    "Resposta de reputação inválida; nada foi presumido.");
            if (!root.TryGetProperty("SHA-256", out var hashElement) ||
                hashElement.ValueKind != JsonValueKind.String ||
                !string.Equals(hashElement.GetString(), queried,
                    StringComparison.OrdinalIgnoreCase))
                return Unavailable(queried,
                    "Resposta de reputação não confere com o hash consultado; nada foi presumido.");
            int? trust = null;
            if (root.TryGetProperty("hashlookup:trust", out var trustElement))
            {
                if (trustElement.ValueKind != JsonValueKind.Number ||
                    !trustElement.TryGetInt32(out var trustValue) ||
                    trustValue is < 0 or > 100)
                    return Unavailable(queried,
                        "Resposta de reputação inválida; nada foi presumido.");
                trust = trustValue;
            }
            var fileName = root.TryGetProperty("FileName", out var nameElement) &&
                           nameElement.ValueKind == JsonValueKind.String
                ? Sanitize(nameElement.GetString()) : null;
            var source = root.TryGetProperty("source", out var sourceElement) &&
                         sourceElement.ValueKind == JsonValueKind.String
                ? Sanitize(sourceElement.GetString()) : null;
            var knownMalicious = root.TryGetProperty("KnownMalicious", out var maliciousElement) &&
                                 maliciousElement.ValueKind == JsonValueKind.String
                ? Sanitize(maliciousElement.GetString()) : null;
            if (knownMalicious is not null)
                return new(true, "conhecido-malicioso", "alto-risco", queried,
                    fileName, source, trust,
                    $"Reputação de rede: ALTO RISCO — hash registrado como conhecido " +
                    $"malicioso ({knownMalicious}) na base CIRCL hashlookup" +
                    (fileName is null ? "." : $", arquivo conhecido como {fileName}.") +
                    " Não execute; quarentena reversível só com sua confirmação e o Defender continua sendo a proteção principal.");
            return new(true, "conhecido", "conhecido", queried, fileName, source, trust,
                "Reputação de rede: arquivo conhecido na base CIRCL hashlookup" +
                (fileName is null ? "" : $" como {fileName}") +
                (source is null ? "" : $" (fonte {source})") +
                (trust is null ? "" : $", confiança da fonte {trust}/100") +
                ". Conhecido não é garantia de arquivo seguro ou limpo; o Defender continua sendo a proteção principal.");
        }
        catch
        {
            return Unavailable(queried,
                "Resposta de reputação inválida; nada foi presumido.");
        }
    }

    internal static string Describe(NetworkReputationResult result) =>
        result.Detail +
        $"\nSHA-256 consultado: {result.Sha256}. Somente o SHA-256 foi enviado " +
        $"para {ServiceHost}; o arquivo não foi enviado (sem conteúdo, nome ou caminho).";

    // Gesture-only lookup of one hash against the fixed service. No
    // redirects, exact final host/URL, bounded body, no cookies,
    // credentials or telemetry beyond the hash in the path itself.
    internal static async Task<NetworkReputationResult> LookupProductionAsync(
        string hash, CancellationToken token)
    {
        var url = LookupUrl(hash);
        if (url is null)
            return Unavailable(hash ?? "", "Hash inválido; nenhuma consulta foi feita.");
        var queried = hash.ToLowerInvariant();
        try
        {
            var handler = new SocketsHttpHandler
            {
                AllowAutoRedirect = false,
                AutomaticDecompression = DecompressionMethods.None,
                UseCookies = false,
                Credentials = null,
                DefaultProxyCredentials = null,
                PreAuthenticate = false,
                UseProxy = true,
                ConnectTimeout = TimeSpan.FromSeconds(10),
                MaxResponseHeadersLength = 32
                // System TLS validation, no override.
            };
            using var client = new HttpClient(handler)
            { Timeout = TimeSpan.FromSeconds(20) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SentinelCore-Reputation/1.0");
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(url));
            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await client.SendAsync(request,
                HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            var final = response.RequestMessage?.RequestUri;
            if (final is null || final.Scheme != Uri.UriSchemeHttps ||
                final.Host != ServiceHost || final.AbsoluteUri != url)
                return Unavailable(queried,
                    "Reputação de rede indisponível; nada foi presumido sobre o arquivo.");
            if (response.Content.Headers.ContentLength is > MaxResponseBytes)
                return Unavailable(queried,
                    "Resposta de reputação grande demais; nada foi presumido.");
            await using var source = await response.Content
                .ReadAsStreamAsync(token).ConfigureAwait(false);
            using var result = new MemoryStream();
            var buffer = new byte[8192];
            int read;
            while ((read = await source.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
            {
                if (result.Length + read > MaxResponseBytes)
                    return Unavailable(queried,
                        "Resposta de reputação grande demais; nada foi presumido.");
                result.Write(buffer, 0, read);
            }
            return ParseResponse(queried, (int)response.StatusCode, result.ToArray());
        }
        catch (OperationCanceledException) { throw; }
        catch
        {
            return Unavailable(queried,
                "Não foi possível consultar a reputação de rede; nada foi presumido sobre o arquivo.");
        }
    }

    internal static string ResponseJsonForTests(string hash, string? fileName,
        string? source, int? trust, string? knownMalicious)
    {
        var fields = new Dictionary<string, object?>
        {
            ["SHA-256"] = hash.ToUpperInvariant(),
            ["FileName"] = fileName,
            ["source"] = source,
            ["hashlookup:trust"] = trust,
            ["KnownMalicious"] = knownMalicious,
        };
        return JsonSerializer.Serialize(
            fields.Where(f => f.Value is not null)
                  .ToDictionary(f => f.Key, f => f.Value));
    }

    internal static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);
}
