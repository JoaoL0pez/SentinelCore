using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class UpdateHttpsCandidateTests
{
    private sealed class Fixture(Func<HttpRequestMessage, CancellationToken, HttpResponseMessage> reply) : HttpMessageHandler
    {
        internal int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            return Task.FromResult(reply(request, token));
        }
    }

    internal static void Run()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/08 {label}"); }
        const string installed = "v2.1.0-beta.1", newer = "v2.1.0-beta.2";
        const string row = "[{\"tag_name\":\"v2.1.0-beta.2\",\"draft\":false,\"prerelease\":true,\"body\":\"fixture\"}]";
        HttpResponseMessage Reply(HttpRequestMessage request, string body = "[]", HttpStatusCode status = HttpStatusCode.OK,
            string type = "application/json") => new(status) { RequestMessage = request, Content = new StringContent(body, Encoding.UTF8, type) };
        UpdateObservation Run(Fixture handler, bool consent = true, CancellationToken token = default) =>
            UpdateHttpsCandidate.CheckWithHandler(consent, installed, UpdateChannel.Beta, handler, token);
        using var native = UpdateHttpsCandidate.CreateHandler();
        Check(!native.AllowAutoRedirect && !native.UseCookies && native.Credentials is null && native.DefaultProxyCredentials is null &&
              !native.PreAuthenticate && native.UseProxy && native.AutomaticDecompression == DecompressionMethods.None &&
              native.SslOptions.RemoteCertificateValidationCallback is null, "native handler defaults retain platform trust");
        using var denied = new Fixture((r, _) => Reply(r));
        Check(Run(denied, false).State == "indisponivel" && denied.Calls == 0, "no consent no HTTP request");
        int page = 0; bool fixedRequest = true;
        using var valid = new Fixture((r, _) => {
            page++;
            fixedRequest &= r.Method == HttpMethod.Get && r.RequestUri?.AbsoluteUri == $"https://api.github.com/repos/JoaoL0pez/SentinelCore/releases?per_page=25&page={page}" &&
                r.Headers.Authorization is null && !r.Headers.Contains("Cookie") && r.Headers.UserAgent.Count > 0;
            return Reply(r, page == 1 ? row : "[]");
        });
        Check(Run(valid).Version == newer && fixedRequest && valid.Calls == 2, "fixed GET requests and bounded catalogue composition");
        using var redirect = new Fixture((r, _) => { var response = Reply(r, status: HttpStatusCode.Redirect); response.Headers.Location = new Uri("https://example.invalid/"); return response; });
        Check(Run(redirect).State == "indisponivel" && redirect.Calls == 1, "redirect response never followed");
        using var wrong = new Fixture((r, _) => Reply(r, type: "text/html"));
        using var compressed = new Fixture((r, _) => { var response = Reply(r); response.Content.Headers.ContentEncoding.Add("gzip"); return response; });
        Check(Run(wrong).State == "indisponivel" && Run(compressed).State == "indisponivel", "media and unsupported encoding rejected");
        using var large = new Fixture((r, _) => Reply(r, new string(' ', UpdateCatalogue.MaxBytes + 1)));
        using var wrongLength = new Fixture((r, _) => { var response = Reply(r); response.Content.Headers.ContentLength = 3; return response; });
        Check(Run(large).State == "indisponivel" && Run(wrongLength).State == "indisponivel", "oversize and inconsistent length rejected");
        using var failed = new Fixture((_, _) => throw new HttpRequestException("fixture"));
        using var throttled = new Fixture((r, _) => Reply(r, status: HttpStatusCode.TooManyRequests));
        Check(Run(failed).State == "indisponivel" && Run(throttled).State == "indisponivel", "transport and rate failures unavailable");
        using var cts = new CancellationTokenSource();
        using var cancelled = new Fixture((r, _) => { cts.Cancel(); return Reply(r, row); });
        bool observed = false;
        try { Run(cancelled, token: cts.Token); } catch (OperationCanceledException) { observed = true; }
        Check(observed && cancelled.Calls == 1, "cancelled response cannot publish observation");
        Console.WriteLine("UPD-02B HTTPS candidate: 8 tests passed.");
    }
}
