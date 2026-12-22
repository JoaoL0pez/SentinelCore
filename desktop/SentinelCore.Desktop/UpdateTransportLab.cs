using System.Diagnostics;
using System.IO;
using System.Text.Json;
using System.Text;

namespace SentinelCore.Desktop;

// Offline transport contract only. No HTTP client, credentials or live provider.
internal sealed record UpdatePageLab(int Status, string MediaType, Stream Body,
    string? ContentEncoding = null, long? ContentLength = null);
internal static class UpdateTransportLab
{
    internal const int PageSize = 25, MaxPages = 3;
    internal static UpdateObservation Check(bool consent, string installed, UpdateChannel channel,
        Func<Uri, CancellationToken, UpdatePageLab> fixture, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        var unavailable = new UpdateObservation("indisponivel");
        if (!consent || !UpdateVersion.TryParse(installed, out _) || !Enum.IsDefined(channel)) return unavailable;
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        var ct = deadline.Token;
        var elapsed = Stopwatch.StartNew();
        try
        {
            using var combined = new MemoryStream();
            using var writer = new Utf8JsonWriter(combined);
            writer.WriteStartArray();
            int total = 0, bytes = 0;
            bool shortPage = false;
            for (int page = 1; page <= MaxPages; page++)
            {
                ct.ThrowIfCancellationRequested();
                var uri = new Uri(FormattableString.Invariant($"https://api.github.com/repos/{UpdateCatalogue.OfficialRepository}/releases?per_page={PageSize}&page={page}"));
                var response = fixture(uri, ct);
                using var body = response.Body;
                if (response.Status != 200 || response.MediaType != "application/json" || !body.CanRead) return unavailable;
                using var buffer = new MemoryStream();
                var chunk = new byte[8192];
                while (true)
                {
                    ct.ThrowIfCancellationRequested();
                    int n = body.Read(chunk, 0, Math.Min(chunk.Length, UpdateCatalogue.MaxBytes - bytes + 1));
                    if (n == 0) break;
                    bytes += n;
                    if (bytes > UpdateCatalogue.MaxBytes) return unavailable;
                    buffer.Write(chunk, 0, n);
                }
                var raw = buffer.ToArray();
                _ = new UTF8Encoding(false, true).GetCharCount(raw);
                using var doc = JsonDocument.Parse(raw, new JsonDocumentOptions { MaxDepth = 16 });
                var rows = doc.RootElement;
                if (rows.ValueKind != JsonValueKind.Array || rows.GetArrayLength() > PageSize) return unavailable;
                if (shortPage && rows.GetArrayLength() != 0) return unavailable;
                shortPage = rows.GetArrayLength() < PageSize;
                total += rows.GetArrayLength();
                if (total > UpdateCatalogue.MaxEntries) return unavailable;
                foreach (var row in rows.EnumerateArray()) row.WriteTo(writer);
                // Always require an empty terminal page. No remote pagination URLs followed.
                if (rows.GetArrayLength() != 0) continue;
                writer.WriteEndArray(); writer.Flush();
                ct.ThrowIfCancellationRequested();
                if (elapsed.Elapsed >= TimeSpan.FromSeconds(10) || combined.Length > UpdateCatalogue.MaxBytes) return unavailable;
                var result = UpdateCatalogue.Evaluate(combined.ToArray(), installed, channel, true, ct);
                ct.ThrowIfCancellationRequested();
                return result;
            }
            return unavailable;
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return unavailable; }
        catch (Exception ex) when (ex is IOException or JsonException or InvalidOperationException or NotSupportedException or ArgumentException) { token.ThrowIfCancellationRequested(); return unavailable; }
    }
}
