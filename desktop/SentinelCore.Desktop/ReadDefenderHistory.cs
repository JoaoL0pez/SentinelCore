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

    // WMI pode entregar inteiros em larguras distintas (byte/int/uint/
    // long/ulong conforme a classe); identidade e codigos aceitam
    // qualquer integral dentro da faixa, nunca texto convertido.
    private static long? Integral(object? value) => value switch
    {
        byte v => v, sbyte v => v, short v => v, ushort v => v,
        int v => v, uint v => v, long v => v,
        ulong v when v <= long.MaxValue => (long)v,
        _ => null
    };
    private static int? Code(object? value) =>
        Integral(value) is long v && v is >= 0 and <= 255 ? (int)v : null;

    private static string Severity(object? value) => Code(value) switch
    {
        1 => "baixa", 2 => "moderada", 3 => "alta", 4 => "grave",
        _ => "desconhecida"
    };

    // ThreatStatusID documentado: 0 desconhecido, 1 detectada, 2 limpa, 3 quarentena,
    // 4 removida, 5 permitida, 6 bloqueada, 102/103/104/107 falhas, 105 abandonada.
    private static string State(object? value) => Code(value) switch
    {
        1 => "detectada", 2 => "limpa", 3 => "quarentena",
        4 => "removida", 5 => "permitida", 6 => "bloqueada",
        102 => "falha-quarentena", 103 => "falha-remocao",
        104 => "falha-permissao", 105 => "abandonada",
        107 => "falha-bloqueio", _ => "desconhecido"
    };

    // CleaningActionID: so 1/2/3 sao inequivocos entre as enumeracoes publicadas
    // (limpar/quarentena/remover); demais valores nao sao traduzidos por chute.
    private static string Action(object? value) => Code(value) switch
    {
        1 => "limpar", 2 => "quarentena", 3 => "remover",
        _ => "desconhecida"
    };

    // Nome de ameaca do Defender tem formato fechado
    // Categoria:Plataforma/Familia (ex.: Trojan:Win32/Exemplo.B!ml).
    // Barra comum so separa plataforma/familia: caminho com barra
    // (C:/Users/...), familia com subpastas, categoria de uma letra
    // (unidade), barra invertida, espaco e ".." sao caminho-like e o
    // nome e descartado (minimizacao), nunca exibido como identidade.
    internal static bool IsValidThreatName(string? s)
    {
        if (s is null || s.Length is < 8 or > 128) return false;
        int colon = s.IndexOf(':');
        int slash = s.IndexOf('/');
        if (colon < 2 || slash != s.LastIndexOf('/') || slash <= colon + 1
            || slash == s.Length - 1 || s.Contains("..")) return false;
        string category = s[..colon], platform = s[(colon + 1)..slash];
        string family = s[(slash + 1)..];
        bool Word(string w) => w.Length >= 2 && char.IsAsciiLetter(w[0])
            && w.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');
        if (!Word(category) || !Word(platform)) return false;
        int bang = family.IndexOf('!');
        string main = bang < 0 ? family : family[..bang];
        string suffix = bang < 0 ? "" : family[(bang + 1)..];
        if (bang >= 0 && (suffix.Length is 0 or > 8
            || !suffix.All(char.IsAsciiLetterOrDigit))) return false;
        return main.Length >= 2 && char.IsAsciiLetterOrDigit(main[0])
            && !main.EndsWith('.')
            && main.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '_'
                or '+' or '-');
    }
    private static string? ThreatName(object? value) =>
        value is string s && IsValidThreatName(s) ? s : null;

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
        bool identityPartial = false;
        var catalog = new Dictionary<long, (string? Name, string Severity)>();
        try
        {
            var threatRows = threats();
            token.ThrowIfCancellationRequested();
            if (threatRows is null) partial = true;
            else foreach (var row in threatRows.Take(RawCap))
            {
                token.ThrowIfCancellationRequested();
                if (row is not null && row.TryGetValue("ThreatID", out var id) && Integral(id) is long key && key > 0)
                {
                    var entry = (ThreatName(row.GetValueOrDefault("ThreatName")),
                        Severity(row.GetValueOrDefault("SeverityID")));
                    // Identidade ambigua no catalogo: mesmo ThreatID com
                    // nome/severidade divergentes nao e resolvido por
                    // ultimo-vence silencioso; mantem o primeiro e marca
                    // a fonte parcial.
                    if (catalog.TryGetValue(key, out var existing))
                    {
                        // Duplicado, mesmo identico, e identidade
                        // ambigua: primeiro mantido, fonte parcial.
                        identityPartial = true;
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
        var seenDetections = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows.Take(RawCap))
        {
            token.ThrowIfCancellationRequested();
            if (row is null) { partial = true; continue; }
            var at = ReadDefender.UpdateDate(row.GetValueOrDefault("InitialDetectionTime"), now);
            if (at is not DateTimeOffset when) { partial = true; continue; }
            if (when < from) continue;
            if (when > now) { partial = true; continue; }
            long? threatId = Integral(row.GetValueOrDefault("ThreatID")) is long id && id > 0 ? id : null;
            if (threatId is null) identityPartial = true;
            // Deteccao na janela sem identidade no catalogo (ThreatID
            // ausente do MSFT_MpThreat) e fonte parcial declarada,
            // nunca item normal com nome nao informado silencioso.
            (string? Name, string Severity) found = (null, "desconhecida");
            bool inCatalog = threatId is long key && catalog.TryGetValue(key, out found);
            (string? Name, string Severity) known = inCatalog ? found : (null, "desconhecida");
            // Identidade completa exige nome valido E severidade
            // conhecida; catalogo presente mas incompleto tambem e
            // parcial declarado, nunca item normal silencioso.
            bool identified = inCatalog && known.Name is not null
                && known.Severity != "desconhecida";
            if (!identified) identityPartial = true;
            string estado = State(row.GetValueOrDefault("ThreatStatusID"));
            string acao = Action(row.GetValueOrDefault("CleaningActionID"));
            bool? sucesso = row.GetValueOrDefault("ActionSuccess") is bool ok ? ok : null;
            if (estado == "desconhecido" || acao == "desconhecida" || sucesso is null)
                partial = true;
            // Linha de deteccao duplicada exata e ambigua: mantem a
            // primeira, nao infla contagem/alerta/truncamento e marca
            // a fonte parcial declarada.
            string detectionKey = $"{threatId}|{when.UtcTicks}|{estado}|{acao}|{sucesso}";
            if (!seenDetections.Add(detectionKey)) { partial = true; continue; }
            entries.Add(new(when, known.Name, known.Severity, estado, acao, sucesso));
        }
        token.ThrowIfCancellationRequested();
        var ordered = entries.OrderByDescending(x => x.HorarioUtc)
            .ThenBy(x => x.NomeAmeaca, StringComparer.Ordinal)
            .ThenBy(x => x.Estado, StringComparer.Ordinal).ToArray();
        bool truncated = ordered.Length > Limit;
        return new(1, now, from,
            partial || identityPartial || truncated ? "parcial" : "consultada",
            truncated ? "limite-de-itens"
                : identityPartial ? "identidade-ameaca-incompleta-ou-ambigua"
                : partial ? "linhas-invalidas-ou-catalogo-parcial" : null,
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
