using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace SentinelCore.Desktop;

// A release identifier, not the legacy engine or assembly version. Closed subset of SemVer.
internal readonly record struct UpdateVersion(int Major, int Minor, int Patch, int? Beta, bool Rc = false) : IComparable<UpdateVersion>
{
    private static readonly Regex Pattern = new(@"\Av(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})\.(0|[1-9][0-9]{0,5})(?:-(beta|rc)\.([1-9][0-9]{0,5}))?\z", RegexOptions.CultureInvariant | RegexOptions.NonBacktracking);
    internal static bool TryParse(string? value, out UpdateVersion version)
    {
        version = default;
        if (value is null || value.Length > 40) return false;
        var m = Pattern.Match(value);
        if (!m.Success) return false;
        int N(int i) => int.Parse(m.Groups[i].Value, CultureInfo.InvariantCulture);
        version = new(N(1), N(2), N(3), m.Groups[5].Success ? N(5) : null, m.Groups[4].Value == "rc");
        return true;
    }
    public int CompareTo(UpdateVersion other)
    {
        int c = Major.CompareTo(other.Major);
        if (c == 0) c = Minor.CompareTo(other.Minor);
        if (c == 0) c = Patch.CompareTo(other.Patch);
        if (c == 0) c = StageRank.CompareTo(other.StageRank);
        if (c == 0) c = (Beta ?? 0).CompareTo(other.Beta ?? 0);
        return c;
    }
    private int StageRank => Beta is null ? 2 : Rc ? 1 : 0;
    public override string ToString() => FormattableString.Invariant($"v{Major}.{Minor}.{Patch}") + (Beta is int b ? FormattableString.Invariant($"-{(Rc ? "rc" : "beta")}.{b}") : "");
}
internal enum UpdateChannel { Stable, Beta }
internal sealed record UpdateObservation(string State, string? Version = null, string? Notes = null);

// Untrusted discovery data only. No URLs, assets, commands, credentials or installation authority.
internal static class UpdateCatalogue
{
    internal const int MaxBytes = 256 * 1024, MaxEntries = 50, MaxNotes = 1200;
    internal const string OfficialRepository = "JoaoL0pez/SentinelCore";
    internal static UpdateObservation Evaluate(ReadOnlyMemory<byte> json, string installed, UpdateChannel channel, bool complete, CancellationToken token = default)
    {
        token.ThrowIfCancellationRequested();
        if (!complete || !UpdateVersion.TryParse(installed, out var current) || !Enum.IsDefined(channel) || json.Length == 0 || json.Length > MaxBytes)
            return new("indisponivel");
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 16 });
            var list = doc.RootElement;
            if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() > MaxEntries) return new("indisponivel");
            var seen = new HashSet<UpdateVersion>();
            UpdateVersion? best = null;
            string? notes = null;
            foreach (var row in list.EnumerateArray())
            {
                token.ThrowIfCancellationRequested();
                if (row.ValueKind != JsonValueKind.Object) return new("indisponivel");
                var keys = new HashSet<string>(StringComparer.Ordinal);
                foreach (var p in row.EnumerateObject()) if (!keys.Add(p.Name)) return new("indisponivel");
                if (!row.TryGetProperty("draft", out var draft) || draft.ValueKind is not (JsonValueKind.True or JsonValueKind.False) ||
                    !row.TryGetProperty("prerelease", out var pre) || pre.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) return new("indisponivel");
                if (draft.GetBoolean()) continue;
                if (!row.TryGetProperty("tag_name", out var tag) || tag.ValueKind != JsonValueKind.String ||
                    !UpdateVersion.TryParse(tag.GetString(), out var v) || pre.GetBoolean() != v.Beta.HasValue || !seen.Add(v)) return new("indisponivel");
                if (!row.TryGetProperty("body", out var body) || body.ValueKind is not (JsonValueKind.String or JsonValueKind.Null)) return new("indisponivel");
                if (channel == UpdateChannel.Stable && v.Beta.HasValue) continue;
                if (v.CompareTo(current) <= 0 || (best is UpdateVersion old && v.CompareTo(old) <= 0)) continue;
                best = v; notes = PlainNotes(body.GetString());
            }
            token.ThrowIfCancellationRequested();
            return best is UpdateVersion newer ? new("nova_versao", newer.ToString(), notes) : new("sem_nova_versao");
        }
        catch (JsonException) { return new("indisponivel"); }
        catch (InvalidOperationException) { return new("indisponivel"); }
    }
    // Native plain text only; strip control and formatting characters (including bidi overrides).
    private static string PlainNotes(string? input)
    {
        if (string.IsNullOrEmpty(input)) return "Notas não disponíveis.";
        var output = new StringBuilder();
        foreach (var rune in input.EnumerateRunes())
        {
            if (rune.Value == '\r') continue;
            if (rune.Value != '\n' && Rune.GetUnicodeCategory(rune) is UnicodeCategory.Control or UnicodeCategory.Format or UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) continue;
            if (output.Length + rune.Utf16SequenceLength > MaxNotes) break;
            output.Append(rune.ToString());
        }
        return output.Length == 0 ? "Notas não disponíveis." : output.ToString();
    }
}

// Only compiled synthetic examples; never a real release or a remote response.
internal static class UpdatePreview
{
    internal const string FixtureInstalled = "v2.1.0-beta.1";
    internal static UpdateObservation Check(int scenario, UpdateChannel channel, CancellationToken token = default)
    {
        var json = scenario switch
        {
            0 => """[{"tag_name":"v2.1.0-beta.2","draft":false,"prerelease":true,"body":"Exemplo: melhorias na inspeção e na interface."},{"tag_name":"v2.0.0","draft":false,"prerelease":false,"body":null}]""",
            1 => """[{"tag_name":"v2.1.0-beta.1","draft":false,"prerelease":true,"body":null}]""",
            _ => "[]"
        };
        return UpdateCatalogue.Evaluate(Encoding.UTF8.GetBytes(json), FixtureInstalled, channel, scenario is 0 or 1, token);
    }
}
