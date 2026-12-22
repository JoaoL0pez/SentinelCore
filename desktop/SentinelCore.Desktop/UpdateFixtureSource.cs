using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

// DESK-18B: fonte declarada SOMENTE fixture. Contrato documentado
// (docs/DESK-18.md): endpoint publico de releases do GitHub seria
// GET /repos/{owner}/{repo}/releases com paginacao per_page/page,
// rate limit nao autenticado por IP e campos consumidos tag_name,
// draft, prerelease, body (projecao minimizada). Aqui NENHUMA rede
// acontece: as paginas vem de provedor fixture injetado em memoria,
// a URI e fixa/compilada e apenas entregue a fixture para prova, e
// o adaptador HTTPS de laboratorio permanece nao conectado a
// qualquer caminho de runtime (fronteira provada em teste Python).
// Sem download, instalacao, token, escrita ou persistencia.
internal sealed class UpdateFixtureSource
{
    private readonly Func<Uri, CancellationToken, UpdatePageLab> fixture;
    private readonly Func<DateTimeOffset> clock;
    private readonly Func<TimeSpan> elapsed;
    internal const int PageSize = 25, MaxPages = 3;
    internal static readonly TimeSpan Deadline = TimeSpan.FromSeconds(10);

    internal UpdateFixtureSource(
        Func<Uri, CancellationToken, UpdatePageLab> fixturePages,
        Func<DateTimeOffset>? clock = null,
        Func<TimeSpan>? elapsed = null)
    {
        fixture = fixturePages ?? throw new ArgumentNullException(nameof(fixturePages));
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
        var watch = Stopwatch.StartNew();
        this.elapsed = elapsed ?? (() => watch.Elapsed);
    }

    // URI fixa compilada: host, repositorio oficial, caminho e query
    // nunca vem de resposta, renderer ou chamador.
    internal static Uri PageUri(int page)
    {
        if (page < 1 || page > MaxPages)
            throw new ArgumentOutOfRangeException(nameof(page));
        return new Uri(FormattableString.Invariant(
            $"https://api.github.com/repos/{UpdateCatalogue.OfficialRepository}/releases?per_page={PageSize}&page={page}"));
    }

    internal Func<UpdateChannel, CancellationToken, Task<UpdateCheckSnapshot>> AsFlowSource() =>
        (_, token) => Task.FromResult(Collect(token));

    private UpdateCheckSnapshot Incomplete(string reason) =>
        new(UpdateCheckSourceKind.Fixture, false,
            ReadOnlyMemory<byte>.Empty, clock(), reason);

    internal UpdateCheckSnapshot Collect(CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(Deadline);
        var ct = deadline.Token;
        try
        {
            using var combined = new MemoryStream();
            using var writer = new Utf8JsonWriter(combined);
            writer.WriteStartArray();
            int total = 0, bytes = 0;
            bool shortPage = false;
            var seenTags = new HashSet<string>(StringComparer.Ordinal);
            for (int page = 1; page <= MaxPages; page++)
            {
                ct.ThrowIfCancellationRequested();
                if (elapsed() >= Deadline) return Incomplete(UpdateCheckReasons.DeadlineExceeded);
                var response = fixture(PageUri(page), ct);
                if (response is null) return Incomplete(UpdateCheckReasons.SourceFailed);
                using var body = response.Body;
                if (response.Status is 403 or 429)
                    return Incomplete(UpdateCheckReasons.RateLimited);
                if (response.Status is >= 300 and < 400)
                    return Incomplete(UpdateCheckReasons.RedirectRefused);
                if (response.Status != 200)
                    return Incomplete(UpdateCheckReasons.StatusRefused);
                if (response.MediaType != "application/json")
                    return Incomplete(UpdateCheckReasons.MediaRefused);
                if (!string.IsNullOrEmpty(response.ContentEncoding))
                    return Incomplete(UpdateCheckReasons.EncodingRefused);
                if (response.ContentLength is long declared
                    && (declared < 0 || declared > UpdateCatalogue.MaxBytes))
                    return Incomplete(UpdateCheckReasons.SizeLimit);
                if (body is null || !body.CanRead)
                    return Incomplete(UpdateCheckReasons.SourceFailed);

                using var buffer = new MemoryStream();
                var chunk = new byte[8192];
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    int n = body.Read(chunk, 0,
                        Math.Min(chunk.Length, UpdateCatalogue.MaxBytes - bytes + 1));
                    if (n == 0) break;
                    bytes += n;
                    if (bytes > UpdateCatalogue.MaxBytes)
                        return Incomplete(UpdateCheckReasons.SizeLimit);
                    buffer.Write(chunk, 0, n);
                }
                if (response.ContentLength is long expected && expected != buffer.Length)
                    return Incomplete(UpdateCheckReasons.SizeLimit);
                var raw = buffer.ToArray();
                try { _ = new UTF8Encoding(false, true).GetCharCount(raw); }
                catch (DecoderFallbackException)
                { return Incomplete(UpdateCheckReasons.InvalidUtf8); }

                JsonDocument doc;
                try { doc = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 16 }); }
                catch (JsonException) { return Incomplete(UpdateCheckReasons.CatalogueInvalid); }
                using (doc)
                {
                    var rows = doc.RootElement;
                    if (rows.ValueKind != JsonValueKind.Array
                        || rows.GetArrayLength() > PageSize)
                        return Incomplete(UpdateCheckReasons.PaginationInvalid);
                    // Pagina curta seguida de pagina nao vazia: snapshot
                    // instavel entre paginas, cobertura nao afirmavel.
                    if (shortPage && rows.GetArrayLength() != 0)
                        return Incomplete(UpdateCheckReasons.SnapshotUnstable);
                    shortPage = rows.GetArrayLength() < PageSize;
                    total += rows.GetArrayLength();
                    if (total > UpdateCatalogue.MaxEntries)
                        return Incomplete(UpdateCheckReasons.SizeLimit);
                    foreach (var row in rows.EnumerateArray())
                    {
                        // Mesma tag reaparecendo (igual ou divergente)
                        // entre paginas = snapshot instavel/ambiguo.
                        if (row.ValueKind == JsonValueKind.Object
                            && row.TryGetProperty("tag_name", out var tag)
                            && tag.ValueKind == JsonValueKind.String
                            && !seenTags.Add(tag.GetString()!))
                            return Incomplete(UpdateCheckReasons.SnapshotUnstable);
                        row.WriteTo(writer);
                    }
                    if (rows.GetArrayLength() != 0) continue;
                    // Pagina terminal vazia obrigatoria: so entao a
                    // cobertura pode ser declarada completa.
                    writer.WriteEndArray();
                    writer.Flush();
                    ct.ThrowIfCancellationRequested();
                    if (elapsed() >= Deadline)
                        return Incomplete(UpdateCheckReasons.DeadlineExceeded);
                    if (combined.Length > UpdateCatalogue.MaxBytes)
                        return Incomplete(UpdateCheckReasons.SizeLimit);
                    return new UpdateCheckSnapshot(
                        UpdateCheckSourceKind.Fixture, true,
                        combined.ToArray(), clock());
                }
            }
            // Sem pagina terminal vazia dentro do teto: parcial.
            return Incomplete(UpdateCheckReasons.PaginationInvalid);
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested)
        {
            return Incomplete(UpdateCheckReasons.DeadlineExceeded);
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException
            or NotSupportedException or ArgumentException)
        {
            token.ThrowIfCancellationRequested();
            return Incomplete(UpdateCheckReasons.SourceFailed);
        }
    }
}
