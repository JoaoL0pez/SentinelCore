using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

internal sealed record DefenderHistoryEntry(DateTimeOffset HorarioUtc, string? NomeAmeaca,
    string Severidade, string Estado, string AcaoDefender, bool? AcaoSucesso);
internal sealed record DefenderHistorySnapshot(int Schema, DateTimeOffset ColetaUtc, DateTimeOffset InicioUtc,
    string FonteEstado, string? Motivo, bool Truncado, DefenderHistoryEntry[] Itens);

// DESK-17B: historico de deteccoes do Defender, somente leitura, fixture primeiro.
// Fonte documentada antes de codificar (ver docs/evidencias/DESK-17B.md):
// WMI local fixo root\Microsoft\Windows\Defender, classes MSFT_MpThreatDetection
// (deteccoes ativas e passadas) e MSFT_MpThreat (nome/severidade por ThreatID).
// Projecao fechada e minimizada nas duas consultas: nunca Resources, DomainUser
// ou ProcessName (caminho pessoal/usuario/processo nao entram por padrao).
// Nenhuma escrita, verificacao iniciada, remocao, quarentena ou rede neste coletor.
internal static class ReadDefenderHistory
{
    internal const string Namespace = @"\\.\root\Microsoft\Windows\Defender";
    internal const string DetectionQuery =
        "SELECT ThreatID, InitialDetectionTime, ThreatStatusID, CleaningActionID, ActionSuccess " +
        "FROM MSFT_MpThreatDetection";
    internal const string ThreatQuery =
        "SELECT ThreatID, ThreatName, SeverityID FROM MSFT_MpThreat";
    internal const int WindowDays = 30;
    internal const int Limit = 50;
    private const int RawCap = 500;
    private static readonly string[] DetectionFields =
        ["ThreatID", "InitialDetectionTime", "ThreatStatusID", "CleaningActionID", "ActionSuccess"];
    private static readonly string[] ThreatFields = ["ThreatID", "ThreatName", "SeverityID"];

    private static bool IsDenied(Exception ex) => ex is UnauthorizedAccessException or SecurityException;
    private static bool IsReadFailure(Exception ex) => IsDenied(ex) || ex is ManagementException or
        COMException or TimeoutException or InvalidOperationException;

    private static string Severity(object? value) => value switch
    {
        byte 1 => "baixa", byte 2 => "moderada", byte 3 => "alta", byte 4 => "grave",
        _ => "desconhecida"
    };

    // ThreatStatusID documentado: 0 desconhecido, 1 detectada, 2 limpa, 3 quarentena,
    // 4 removida, 5 permitida, 6 bloqueada, 102/103/104/107 falhas, 105 abandonada.
    private static string State(object? value) => value switch
    {
        byte 1 => "detectada", byte 2 => "limpa", byte 3 => "quarentena",
        byte 4 => "removida", byte 5 => "permitida", byte 6 => "bloqueada",
        byte 102 => "falha-quarentena", byte 103 => "falha-remocao",
        byte 104 => "falha-permissao", byte 105 => "abandonada",
        byte 107 => "falha-bloqueio", _ => "desconhecido"
    };

    // CleaningActionID: so 1/2/3 sao inequivocos entre as enumeracoes publicadas
    // (limpar/quarentena/remover); demais valores nao sao traduzidos por chute.
    private static string Action(object? value) => value switch
    {
        byte 1 => "limpar", byte 2 => "quarentena", byte 3 => "remover",
        _ => "desconhecida"
    };

    private static string? ThreatName(object? value) =>
        value is string s && s.Length is > 0 and <= 128 && !s.Any(char.IsControl) &&
        !s.Contains('\\') && !s.Contains('/') ? s : null;

    internal static DefenderHistorySnapshot Collect(
        Func<Dictionary<string, object?>[]?> detections,
        Func<Dictionary<string, object?>[]?> threats,
        string? defenderMode, DateTimeOffset now, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        now = DateTimeOffset.FromUnixTimeMilliseconds(now.ToUnixTimeMilliseconds());
        var from = now.AddDays(-WindowDays);
        DefenderHistorySnapshot Unavailable(string motivo) =>
            new(1, now, from, "indisponivel", motivo, false, []);

        // Antivirus de terceiros: Defender passivo pode nao ter historico proprio.
        // Isso e indisponivel declarado, nunca "sem ameacas".
        if (defenderMode is "Passive Mode" or "EDR Block Mode" or "SxS Passive Mode")
            return Unavailable("defender-passivo-antivirus-terceiros");
        if (defenderMode is not "Normal")
            return Unavailable("modo-defender-desconhecido");

        Dictionary<string, object?>[]? rows;
        try { rows = detections(); }
        catch (Exception ex) when (IsDenied(ex))
        { return Unavailable("acesso-negado-elevacao-nao-solicitada"); }
        catch (Exception ex) when (IsReadFailure(ex))
        { return Unavailable("fonte-indisponivel"); }
        token.ThrowIfCancellationRequested();
        if (rows is null) return Unavailable("fonte-indisponivel");

        bool partial = rows.Length > RawCap;
        var catalog = new Dictionary<long, (string? Name, string Severity)>();
        try
        {
            var threatRows = threats();
            token.ThrowIfCancellationRequested();
            if (threatRows is null) partial = true;
            else foreach (var row in threatRows.Take(RawCap))
            {
                token.ThrowIfCancellationRequested();
                if (row is not null && row.TryGetValue("ThreatID", out var id) && id is long key && key > 0)
                {
                    var entry = (ThreatName(row.GetValueOrDefault("ThreatName")),
                        Severity(row.GetValueOrDefault("SeverityID")));
                    // Identidade ambigua no catalogo: mesmo ThreatID com
                    // nome/severidade divergentes nao e resolvido por
                    // ultimo-vence silencioso; mantem o primeiro e marca
                    // a fonte parcial.
                    if (catalog.TryGetValue(key, out var existing))
                    {
                        if (existing != entry) partial = true;
                    }
                    else catalog[key] = entry;
                }
                else partial = true;
            }
            if (threatRows is { Length: > RawCap }) partial = true;
        }
        catch (Exception ex) when (IsReadFailure(ex)) { partial = true; }
        token.ThrowIfCancellationRequested();

        var entries = new List<DefenderHistoryEntry>();
        foreach (var row in rows.Take(RawCap))
        {
            token.ThrowIfCancellationRequested();
            if (row is null) { partial = true; continue; }
            var at = ReadDefender.UpdateDate(row.GetValueOrDefault("InitialDetectionTime"), now);
            if (at is not DateTimeOffset when) { partial = true; continue; }
            if (when < from) continue;
            long? threatId = row.GetValueOrDefault("ThreatID") is long id && id > 0 ? id : null;
            if (threatId is null) partial = true;
            // Deteccao na janela sem identidade no catalogo (ThreatID
            // ausente do MSFT_MpThreat) e fonte parcial declarada,
            // nunca item normal com nome nao informado silencioso.
            bool identified = threatId is long key && catalog.TryGetValue(key, out var found);
            if (!identified) partial = true;
            (string? Name, string Severity) known = identified ? found : (null, "desconhecida");
            entries.Add(new(when, known.Name, known.Severity,
                State(row.GetValueOrDefault("ThreatStatusID")),
                Action(row.GetValueOrDefault("CleaningActionID")),
                row.GetValueOrDefault("ActionSuccess") is bool ok ? ok : null));
        }
        token.ThrowIfCancellationRequested();
        var ordered = entries.OrderByDescending(x => x.HorarioUtc)
            .ThenBy(x => x.NomeAmeaca, StringComparer.Ordinal)
            .ThenBy(x => x.Estado, StringComparer.Ordinal).ToArray();
        bool truncated = ordered.Length > Limit;
        return new(1, now, from, partial || truncated ? "parcial" : "consultada",
            truncated ? "limite-de-itens" : partial ? "linhas-invalidas-ou-catalogo-parcial" : null,
            truncated, ordered.Take(Limit).ToArray());
    }

    private static Dictionary<string, object?>[] ReadLocal(string query, string[] fields, CancellationToken token)
    {
        using var search = new ManagementObjectSearcher(new ManagementScope(Namespace), new ObjectQuery(query),
            new System.Management.EnumerationOptions { ReturnImmediately = true, Rewindable = false, Timeout = TimeSpan.FromSeconds(8) });
        using var rows = search.Get();
        var result = new List<Dictionary<string, object?>>();
        foreach (ManagementObject row in rows)
        {
            using (row)
            {
                token.ThrowIfCancellationRequested();
                if (result.Count > RawCap) break;
                var item = new Dictionary<string, object?>(StringComparer.Ordinal);
                foreach (var field in fields)
                {
                    try { item[field] = row[field]; }
                    catch (ManagementException) { /* optional property unavailable */ }
                }
                result.Add(item);
            }
        }
        return result.ToArray();
    }

    internal static async Task<DefenderHistorySnapshot> CollectAsync(string? defenderMode, CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(12));
        var token = deadline.Token;
        var work = Task.Run(() => Collect(
            () => ReadLocal(DetectionQuery, DetectionFields, token),
            () => ReadLocal(ThreatQuery, ThreatFields, token),
            defenderMode, DateTimeOffset.UtcNow, token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite da coleta do historico do Defender."); }
    }
}
