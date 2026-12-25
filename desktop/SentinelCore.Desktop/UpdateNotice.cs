using System.IO;
using System.Text.Json;

namespace SentinelCore.Desktop;

// DESK-50: popup opcional de aviso de nova versao (roadmap DESK-47).
// Desligado por padrao: sem o aceite do usuario, nenhuma consulta de
// rede acontece ao abrir. Com a opcao ligada, no maximo uma consulta
// por dia as releases oficiais, reusando o atualizador DESK-26 (sem
// token, sem telemetria, nenhum dado do usuario enviado). O popup e
// somente informativo: nada e baixado ou instalado automaticamente;
// "Atualizar agora" entra no fluxo de duas etapas existente. Versao
// dispensada nao volta a avisar; falha de rede nao gera popup nem
// declaracao de "atualizado" (desconhecido nunca e "em dia").
internal sealed record UpdateNoticePrefs(bool Enabled, DateTimeOffset? LastCheckUtc,
    string? DismissedVersion)
{
    internal static readonly UpdateNoticePrefs Default = new(false, null, null);
}

internal static class UpdateNotice
{
    internal static readonly TimeSpan MinInterval = TimeSpan.FromHours(24);
    private const int MaxPrefsBytes = 4096;

    internal static string ProductionPrefsPath()
    {
        var local = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.DoNotVerify);
        return Path.Combine(local, "SentinelCore", "aviso-atualizacao.json");
    }

    // Consulta ao abrir somente com aceite, versao instalada conhecida
    // e intervalo minimo respeitado. Relogio para tras (ultima consulta
    // no futuro) tambem nao consulta: no maximo uma por dia.
    internal static bool ShouldCheck(UpdateNoticePrefs prefs, string? installed,
        DateTimeOffset now)
    {
        if (!prefs.Enabled || installed is null ||
            !UpdateVersion.TryParse(installed, out _)) return false;
        if (prefs.LastCheckUtc is not { } last) return true;
        return now - last >= MinInterval;
    }

    // Avisa somente versao maior valida e nao dispensada. A selecao da
    // candidata (maior, oficial, sem downgrade) e do DESK-26.
    internal static bool ShouldShow(UpdateNoticePrefs prefs, string? candidateVersion,
        string? installed)
    {
        if (candidateVersion is null || installed is null) return false;
        if (!UpdateVersion.TryParse(candidateVersion, out var candidate) ||
            !UpdateVersion.TryParse(installed, out var current)) return false;
        if (candidate.CompareTo(current) <= 0) return false;
        return !string.Equals(prefs.DismissedVersion, candidate.ToString(),
            StringComparison.Ordinal);
    }

    internal static UpdateNoticePrefs Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxPrefsBytes)
            return UpdateNoticePrefs.Default;
        try
        {
            using var doc = JsonDocument.Parse(json, new JsonDocumentOptions { MaxDepth = 8 });
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return UpdateNoticePrefs.Default;
            if (!root.TryGetProperty("enabled", out var enabled) ||
                enabled.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                return UpdateNoticePrefs.Default;
            DateTimeOffset? last = null;
            if (root.TryGetProperty("last_check_utc", out var lastProp) &&
                lastProp.ValueKind == JsonValueKind.String &&
                DateTimeOffset.TryParse(lastProp.GetString(), out var parsedLast))
                last = parsedLast.ToUniversalTime();
            string? dismissed = null;
            if (root.TryGetProperty("dismissed_version", out var dismissedProp) &&
                dismissedProp.ValueKind == JsonValueKind.String &&
                UpdateVersion.TryParse(dismissedProp.GetString(), out var parsedDismissed))
                dismissed = parsedDismissed.ToString();
            return new UpdateNoticePrefs(enabled.GetBoolean(), last, dismissed);
        }
        catch (JsonException) { return UpdateNoticePrefs.Default; }
    }

    internal static string Serialize(UpdateNoticePrefs prefs) => JsonSerializer.Serialize(new
    {
        enabled = prefs.Enabled,
        last_check_utc = prefs.LastCheckUtc?.ToUniversalTime().ToString("o"),
        dismissed_version = prefs.DismissedVersion
    });

    internal static UpdateNoticePrefs Load(string path)
    {
        try
        {
            if (!File.Exists(path) || new FileInfo(path).Length > MaxPrefsBytes)
                return UpdateNoticePrefs.Default;
            return Parse(File.ReadAllText(path));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return UpdateNoticePrefs.Default;
        }
    }

    // Escrita atomica no mesmo diretorio; falha nao interrompe o app.
    internal static bool Save(string path, UpdateNoticePrefs prefs)
    {
        try
        {
            var directory = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(directory)) return false;
            Directory.CreateDirectory(directory);
            var temp = path + ".tmp";
            File.WriteAllText(temp, Serialize(prefs));
            File.Move(temp, path, overwrite: true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
