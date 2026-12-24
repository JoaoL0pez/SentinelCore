using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-39: signature feed updated only by explicit user gesture.
// Fixed official source (the project repository over HTTPS/TLS); nothing
// is fetched on open, on a schedule or in the background, and no file,
// hash or personal data is sent -- the request only downloads the feed.
// The feed is data, never code: strict schema, bounded size/count, every
// entry validated, invalid or older feeds are rejected and the previous
// local feed is kept. Stored locally in the user app data and merged
// (deduplicated) with embedded and user-maintained signatures. The feed
// is not code-signed; trust rests on TLS plus the official repository,
// which is declared in the UI. Absence of a signature is not a clean
// verdict; Defender remains the primary protection.
internal sealed record SignatureFeedData(string Version, DateTimeOffset PublishedUtc,
    AntivirusSignature[] Signatures);
internal sealed record SignatureFeedStatus(bool Present, string? Version,
    DateTimeOffset? PublishedUtc, int Count, string? Warning);
internal sealed record SignatureFeedUpdateResult(bool Accepted, string State,
    string? Version, int Count, string Detail);

internal static class SignatureFeed
{
    internal const string FeedUrl =
        "https://raw.githubusercontent.com/JoaoL0pez/SentinelCore/main/assinaturas/feed.json";
    internal const int MaxFeedBytes = 4 << 20;
    internal const int MaxSignatures = 10000;

    internal static string? ProductionFeedPath()
    {
        try
        {
            var local = Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData,
                Environment.SpecialFolderOption.DoNotVerify);
            return string.IsNullOrEmpty(local) ? null
                : Path.Combine(local, "SentinelCore", "assinaturas-feed.json");
        }
        catch { return null; }
    }

    // Strict parse: any structural or entry problem rejects the whole
    // feed (fail closed), never a partial silent import.
    internal static SignatureFeedData? ParseFeed(ReadOnlyMemory<byte> bytes)
    {
        if (bytes.Length == 0 || bytes.Length > MaxFeedBytes) return null;
        try
        {
            using var doc = JsonDocument.Parse(bytes,
                new JsonDocumentOptions { MaxDepth = 16 });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return null;
            if (!root.TryGetProperty("schema", out var schema) ||
                schema.ValueKind != JsonValueKind.Number ||
                !schema.TryGetInt32(out var schemaValue) || schemaValue != 1)
                return null;
            if (!root.TryGetProperty("version", out var versionElement) ||
                versionElement.ValueKind != JsonValueKind.String)
                return null;
            var version = versionElement.GetString() ?? "";
            if (!IsValidVersion(version)) return null;
            if (!root.TryGetProperty("publishedUtc", out var publishedElement) ||
                publishedElement.ValueKind != JsonValueKind.String ||
                !DateTimeOffset.TryParse(publishedElement.GetString(),
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                    out var published))
                return null;
            if (!root.TryGetProperty("signatures", out var signatures) ||
                signatures.ValueKind != JsonValueKind.Array)
                return null;
            int count = signatures.GetArrayLength();
            if (count == 0 || count > MaxSignatures) return null;
            var list = new List<AntivirusSignature>(count);
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var item in signatures.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object) return null;
                if (!item.TryGetProperty("sha256", out var hashElement) ||
                    hashElement.ValueKind != JsonValueKind.String ||
                    !item.TryGetProperty("name", out var nameElement) ||
                    nameElement.ValueKind != JsonValueKind.String ||
                    !item.TryGetProperty("severity", out var severityElement) ||
                    severityElement.ValueKind != JsonValueKind.String)
                    return null;
                var hash = (hashElement.GetString() ?? "").ToLowerInvariant();
                var name = nameElement.GetString() ?? "";
                var severity = severityElement.GetString() ?? "";
                if (hash.Length != 64 || !hash.All(Uri.IsHexDigit) ||
                    name.Length is 0 or > 80 ||
                    name.Any(char.IsControl) ||
                    severity is not ("alto" or "suspeito") ||
                    !seen.Add(hash))
                    return null;
                list.Add(new AntivirusSignature(hash, name, severity));
            }
            return new SignatureFeedData(version, published, list.ToArray());
        }
        catch { return null; }
    }

    internal static bool IsValidVersion(string version)
    {
        var parts = version.Split('.');
        return parts.Length is >= 2 and <= 4 &&
            parts.All(p => p.Length is >= 1 and <= 9 && p.All(char.IsAsciiDigit));
    }

    // Dotted-numeric comparison; invalid versions sort below valid ones.
    internal static int CompareVersions(string? left, string? right)
    {
        if (!IsValidVersion(left ?? "")) return IsValidVersion(right ?? "") ? -1 : 0;
        if (!IsValidVersion(right ?? "")) return 1;
        var a = left!.Split('.'); var b = right!.Split('.');
        for (int i = 0; i < Math.Max(a.Length, b.Length); i++)
        {
            long x = i < a.Length ? long.Parse(a[i], CultureInfo.InvariantCulture) : 0;
            long y = i < b.Length ? long.Parse(b[i], CultureInfo.InvariantCulture) : 0;
            if (x != y) return x < y ? -1 : 1;
        }
        return 0;
    }

    internal static SignatureFeedStatus LoadStatus(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path))
                return new(false, null, null, 0, null);
            var info = new FileInfo(path);
            if (info.Length > MaxFeedBytes)
                return new(true, null, null, 0,
                    "assinaturas-feed.json grande demais; feed ignorado, usando embutidas e assinaturas.json.");
            var data = ParseFeed(File.ReadAllBytes(path));
            return data is null
                ? new(true, null, null, 0,
                    "assinaturas-feed.json inválido; feed ignorado, usando embutidas e assinaturas.json.")
                : new(true, data.Version, data.PublishedUtc, data.Signatures.Length, null);
        }
        catch
        {
            return new(true, null, null, 0,
                "assinaturas-feed.json ilegível; feed ignorado, usando embutidas e assinaturas.json.");
        }
    }

    internal static (AntivirusSignature[] Items, string? Warning) LoadFeedSignatures(string? path)
    {
        try
        {
            if (path is null || !File.Exists(path)) return ([], null);
            var info = new FileInfo(path);
            if (info.Length > MaxFeedBytes)
                return ([], "assinaturas-feed.json grande demais; feed ignorado.");
            var data = ParseFeed(File.ReadAllBytes(path));
            return data is null
                ? ([], "assinaturas-feed.json inválido; feed ignorado.")
                : (data.Signatures, null);
        }
        catch { return ([], "assinaturas-feed.json ilegível; feed ignorado."); }
    }

    // Validate, refuse downgrade, then store atomically (temp + move) so
    // a failed update never corrupts the previous local feed.
    internal static SignatureFeedUpdateResult StoreFeed(string path, byte[] bytes)
    {
        var data = ParseFeed(bytes);
        if (data is null)
            return new(false, "feed-invalido", null, 0,
                "Feed recusado: formato ou entradas inválidas; o feed local anterior foi mantido.");
        var current = LoadStatus(path);
        if (current is { Present: true, Version: not null })
        {
            int comparison = CompareVersions(data.Version, current.Version);
            if (comparison < 0)
                return new(false, "feed-mais-antigo", current.Version, current.Count,
                    $"Feed recusado: versão {data.Version} é mais antiga que a local {current.Version}; nada foi alterado.");
            if (comparison == 0)
                return new(true, "ja-atualizado", current.Version, current.Count,
                    $"Feed já está na versão {current.Version} ({current.Count} assinatura(s)); nada foi alterado.");
        }
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(path))!;
            Directory.CreateDirectory(directory);
            var temp = Path.Combine(directory,
                ".assinaturas-feed-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllBytes(temp, bytes);
                // Recheck what landed on disk before replacing the feed.
                if (ParseFeed(File.ReadAllBytes(temp)) is null)
                    return new(false, "feed-invalido", null, 0,
                        "Feed recusado na conferência local; o feed anterior foi mantido.");
                File.Move(temp, path, overwrite: true);
            }
            finally
            {
                try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            }
            var sha = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
            return new(true, "atualizado", data.Version, data.Signatures.Length,
                $"Feed atualizado para a versão {data.Version} " +
                $"({data.Signatures.Length} assinatura(s), publicado em " +
                $"{data.PublishedUtc:yyyy-MM-dd}, SHA-256 do feed {sha}). " +
                "As próximas vistorias já usam o feed local.");
        }
        catch
        {
            return new(false, "indisponivel", null, 0,
                "Não foi possível gravar o feed local; o feed anterior foi mantido.");
        }
    }

    internal static string DescribeStatus(SignatureFeedStatus status) =>
        !status.Present
            ? "Feed de assinaturas: nenhum feed local ainda (usando embutidas e assinaturas.json). Atualize pelo botão, só quando você quiser."
            : status.Warning is not null
            ? "Feed de assinaturas: " + status.Warning
            : $"Feed de assinaturas local: versão {status.Version}, " +
              $"{status.Count} assinatura(s), publicado em {status.PublishedUtc:yyyy-MM-dd}.";

    // Gesture-only download from the fixed official source. No redirects,
    // exact final host, bounded body, no cookies/credentials/telemetry.
    internal static async Task<SignatureFeedUpdateResult> UpdateProductionAsync(
        CancellationToken token)
    {
        var path = ProductionFeedPath();
        if (path is null)
            return new(false, "indisponivel", null, 0,
                "Pasta de dados do usuário indisponível; feed não atualizado.");
        var bytes = await DownloadFeedAsync(token).ConfigureAwait(false);
        if (bytes is null)
            return new(false, "indisponivel", null, 0,
                "Não foi possível baixar o feed da origem oficial; o feed local anterior foi mantido.");
        return StoreFeed(path, bytes);
    }

    internal static async Task<byte[]?> DownloadFeedAsync(CancellationToken token)
    {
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
            { Timeout = TimeSpan.FromSeconds(30) };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("SentinelCore-Feed/1.0");
            using var request = new HttpRequestMessage(HttpMethod.Get, new Uri(FeedUrl));
            request.Headers.Accept.Add(
                new MediaTypeWithQualityHeaderValue("application/json"));
            using var response = await client.SendAsync(request,
                HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (response.StatusCode != HttpStatusCode.OK) return null;
            var final = response.RequestMessage?.RequestUri;
            if (final is null || final.Scheme != Uri.UriSchemeHttps ||
                final.Host != "raw.githubusercontent.com" ||
                final.AbsoluteUri != FeedUrl)
                return null;
            if (response.Content.Headers.ContentLength is > MaxFeedBytes) return null;
            await using var source = await response.Content
                .ReadAsStreamAsync(token).ConfigureAwait(false);
            using var result = new MemoryStream();
            var buffer = new byte[8192];
            int read;
            while ((read = await source.ReadAsync(buffer, token).ConfigureAwait(false)) > 0)
            {
                if (result.Length + read > MaxFeedBytes) return null;
                result.Write(buffer, 0, read);
            }
            return result.ToArray();
        }
        catch (OperationCanceledException) { throw; }
        catch { return null; }
    }

    // Merge embedded + user + feed, deduplicated by hash keeping the
    // strongest severity, so one hash never yields duplicate findings.
    internal static AntivirusSignature[] Merge(params AntivirusSignature[][] groups)
    {
        var byHash = new Dictionary<string, AntivirusSignature>(StringComparer.Ordinal);
        foreach (var group in groups)
            foreach (var signature in group)
            {
                var hash = signature.Sha256.ToLowerInvariant();
                if (!byHash.TryGetValue(hash, out var existing) ||
                    (existing.Severity != "alto" && signature.Severity == "alto"))
                    byHash[hash] = signature with { Sha256 = hash };
            }
        return byHash.Values
            .OrderBy(s => s.Sha256, StringComparer.Ordinal).ToArray();
    }

    internal static string FeedJsonForTests(string version,
        params (string Hash, string Name, string Severity)[] signatures) =>
        JsonSerializer.Serialize(new
        {
            schema = 1,
            version,
            publishedUtc = "2026-12-24T00:00:00Z",
            signatures = signatures.Select(s => new
            { sha256 = s.Hash, name = s.Name, severity = s.Severity })
        });

    internal static byte[] Utf8(string text) => Encoding.UTF8.GetBytes(text);
}
