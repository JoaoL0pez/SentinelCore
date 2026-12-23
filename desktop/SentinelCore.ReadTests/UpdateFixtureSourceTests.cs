using System.Text;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class UpdateFixtureSourceTests
{
    internal static async Task RunAsync()
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new Exception("FAIL: " + label); Console.WriteLine($"PASS: {++count:00}/12 {label}"); }
        var now = new DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
        string Row(string tag) =>
            $"{{\"tag_name\":\"{tag}\",\"draft\":false,\"prerelease\":false,\"body\":\"nota fixture\"}}";
        string Rows(int n, int from = 0) =>
            "[" + string.Join(",", Enumerable.Range(from, n).Select(i => Row($"v1.{i}.0"))) + "]";
        UpdatePageLab Page(string body, int status = 200, string media = "application/json",
            string? encoding = null, long? length = null) =>
            new(status, media, new MemoryStream(Encoding.UTF8.GetBytes(body)), encoding, length);
        UpdateFixtureSource Source(params UpdatePageLab[] pages)
        {
            int i = 0;
            return new UpdateFixtureSource((_, _) => pages[Math.Min(i++, pages.Length - 1)], () => now);
        }

        // 1 URI fixa oficial e paginacao terminal vazia completa
        var uris = new List<string>();
        var paged = new UpdateFixtureSource((uri, _) =>
        {
            uris.Add(uri.AbsoluteUri);
            return uris.Count == 1 ? Page(Rows(25)) : Page("[]");
        }, () => now);
        var snap = paged.Collect();
        Check(snap.Complete && snap.Source == UpdateCheckSourceKind.Fixture
            && uris.Count == 2
            && uris[0] == "https://api.github.com/repos/JoaoL0pez/SentinelCore/releases?per_page=25&page=1"
            && uris[1].EndsWith("page=2", StringComparison.Ordinal),
            "fixture uri fixa oficial paginacao terminal vazia completa");
        // 2 sem terminal vazia no teto parcial
        var noTerminal = Source(Page(Rows(25)), Page(Rows(25, 25)), Page("[]")).Collect();
        // 25+25 atinge limite de entradas; terminal na 3a pagina completa.
        // 25+24+1 sem terminal: a pagina curta (24) seguida de pagina
        // nao vazia e snapshot instavel, detectado antes do teto de
        // paginas (mesma regra do caso 7); incompleto, nunca completo.
        var overPages = Source(Page(Rows(25)), Page(Rows(24, 25)), Page(Rows(1, 49))).Collect();
        Check(noTerminal.Complete
            && overPages is { Complete: false, Reason: UpdateCheckReasons.SnapshotUnstable },
            "sem pagina terminal vazia cobertura parcial nunca completa");
        // 3 limites agregados entradas e bytes
        var tooMany = Source(Page(Rows(25)), Page(Rows(25, 25)), Page(Rows(1, 50))).Collect();
        var tooBig = Source(Page("[" + new string(' ', UpdateCatalogue.MaxBytes) + "]")).Collect();
        Check(tooMany.Reason == UpdateCheckReasons.SizeLimit
            && tooBig.Reason == UpdateCheckReasons.SizeLimit,
            "limites agregados entradas e bytes indisponivel");
        // 4 rate limit simulado motivo fechado
        Check(Source(Page("[]", 429)).Collect().Reason == UpdateCheckReasons.RateLimited
            && Source(Page("[]", 403)).Collect().Reason == UpdateCheckReasons.RateLimited,
            "rate limit simulado indisponivel motivo fechado");
        // 5 redirect status midia compressao recusados
        Check(Source(Page("[]", 301)).Collect().Reason == UpdateCheckReasons.RedirectRefused
            && Source(Page("[]", 500)).Collect().Reason == UpdateCheckReasons.StatusRefused
            && Source(Page("[]", media: "text/html")).Collect().Reason == UpdateCheckReasons.MediaRefused
            && Source(Page("[]", encoding: "gzip")).Collect().Reason == UpdateCheckReasons.EncodingRefused,
            "redirect status midia compressao recusados sem seguir");
        // 6 tamanho declarado divergente e utf8 invalido
        var badUtf8 = new UpdateFixtureSource((_, _) => new UpdatePageLab(200,
            "application/json", new MemoryStream(new byte[] { 0x5b, 0xff, 0x5d })), () => now);
        Check(Source(Page("[]", length: 99)).Collect().Reason == UpdateCheckReasons.SizeLimit
            && badUtf8.Collect().Reason == UpdateCheckReasons.InvalidUtf8,
            "tamanho declarado divergente e utf8 invalido recusados");
        // 7 snapshot instavel duplicado entre paginas
        var unstable = Source(Page(Rows(25)), Page($"[{Row("v1.0.0")}]"), Page("[]")).Collect();
        var shortThenMore = Source(Page(Rows(2)), Page(Rows(1, 30)), Page("[]")).Collect();
        Check(unstable.Reason == UpdateCheckReasons.SnapshotUnstable
            && shortThenMore.Reason == UpdateCheckReasons.SnapshotUnstable,
            "snapshot instavel entre paginas indisponivel sem cobertura");
        // 8 prazo excedido cooperativo
        var slow = new UpdateFixtureSource((_, _) => Page("[]"), () => now,
            () => TimeSpan.FromSeconds(11));
        Check(slow.Collect().Reason == UpdateCheckReasons.DeadlineExceeded,
            "prazo dez segundos excedido indisponivel");
        // 9 cancelamento propaga sem snapshot
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        bool cancelled = false;
        try { Source(Page("[]")).Collect(cts.Token); }
        catch (OperationCanceledException) { cancelled = true; }
        Check(cancelled, "cancelamento cooperativo propaga sem publicar");
        // 10 integracao fluxo nova versao so fixture completa
        using (var flow = new UpdateCheckFlow("v1.0.0",
            Source(Page($"[{Row("v1.1.0")}]"), Page("[]")).AsFlowSource(), () => now))
        {
            var r = await flow.RunAsync(flow.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.NovaVersao, Coverage: UpdateCheckCoverage.Completa, Source: "fixture" },
                "fluxo com fonte fixture declarada nova versao completa");
        }
        // 11 integracao parcial rate limit nunca sem nova
        using (var flow = new UpdateCheckFlow("v1.0.0",
            Source(Page("[]", 429)).AsFlowSource(), () => now))
        {
            var r = await flow.RunAsync(flow.CreateConfirmation(UpdateChannel.Stable), UpdateChannel.Stable);
            Check(r is { State: UpdateCheckState.Indisponivel, Coverage: UpdateCheckCoverage.Parcial,
                Reason: UpdateCheckReasons.RateLimited, FoundVersion: null },
                "fluxo parcial rate limit nunca sem nova versao");
        }
        // 12 pagina maior que tamanho e json invalido
        Check(Source(Page(Rows(26))).Collect().Reason == UpdateCheckReasons.PaginationInvalid
            && Source(Page("{")).Collect().Reason == UpdateCheckReasons.CatalogueInvalid,
            "pagina acima do tamanho e json invalido recusados");
        Console.WriteLine("DESK-18B update fixture source: 12 tests passed.");
    }
}
