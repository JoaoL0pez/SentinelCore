using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;

namespace SentinelCore.Desktop;

// Native HTTPS candidate, intentionally not connected to any runtime action.
// Only the injected fake HTTP handler is exercised by automated tests.
internal static class UpdateHttpsCandidate
{
    internal static SocketsHttpHandler CreateHandler() => new()
    {
        AllowAutoRedirect = false,
        AutomaticDecompression = DecompressionMethods.None,
        UseCookies = false,
        Credentials = null,
        DefaultProxyCredentials = null,
        PreAuthenticate = false,
        UseProxy = true,
        ConnectTimeout = TimeSpan.FromSeconds(5),
        MaxResponseHeadersLength = 16
        // Default platform TLS/certificate validation; no override or policy bypass.
    };

    internal static UpdateObservation CheckWithHandler(bool consent, string installed, UpdateChannel channel,
        HttpMessageHandler handler, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!consent) return new UpdateObservation("indisponivel");
        // Handler lifetime belongs to caller. A live composition requires a separate gate.
        using var client = new HttpClient(handler, disposeHandler: false) { Timeout = Timeout.InfiniteTimeSpan };
        return UpdateTransportLab.Check(consent, installed, channel,
            (uri, ct) => ReadPageAsync(client, uri, ct).GetAwaiter().GetResult(), token);
    }

    private static async Task<UpdatePageLab> ReadPageAsync(HttpClient client, Uri uri, CancellationToken token)
    {
        // Even internal callers cannot supply a host, asset URL or arbitrary query.
        if (!Enumerable.Range(1, UpdateTransportLab.MaxPages).Any(page => uri.AbsoluteUri ==
            FormattableString.Invariant($"https://api.github.com/repos/{UpdateCatalogue.OfficialRepository}/releases?per_page={UpdateTransportLab.PageSize}&page={page}")))
            throw new IOException("Unexpected catalogue URI");
        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        request.Headers.UserAgent.ParseAdd("SentinelCore-Update-Candidate/1.0");
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
        request.Headers.Add("X-GitHub-Api-Version", "2022-11-28");
        try
        {
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            var content = response.Content;
            if (response.StatusCode != HttpStatusCode.OK || response.RequestMessage?.RequestUri != uri ||
                content.Headers.ContentType?.MediaType != "application/json" || content.Headers.ContentEncoding.Count != 0 ||
                content.Headers.ContentLength > UpdateCatalogue.MaxBytes)
                return new UpdatePageLab((int)response.StatusCode, "rejected", Stream.Null);
            using var body = await content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var result = new MemoryStream();
            var buffer = new byte[8192];
            while (true)
            {
                token.ThrowIfCancellationRequested();
                int count = await body.ReadAsync(buffer.AsMemory(0, Math.Min(buffer.Length,
                    UpdateCatalogue.MaxBytes - (int)result.Length + 1)), token).ConfigureAwait(false);
                if (count == 0) break;
                if (result.Length + count > UpdateCatalogue.MaxBytes) throw new IOException("Page byte limit");
                result.Write(buffer, 0, count);
            }
            token.ThrowIfCancellationRequested();
            if (content.Headers.ContentLength is long expected && expected != result.Length)
                throw new IOException("Content length mismatch");
            return new UpdatePageLab(200, "application/json", new MemoryStream(result.ToArray(), writable: false));
        }
        catch (HttpRequestException ex) { throw new IOException("Catalogue transport failed", ex); }
    }
}
