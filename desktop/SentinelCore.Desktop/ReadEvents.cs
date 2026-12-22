using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Linq;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

internal sealed record EventRaw(int Id, int? Level, string? Provider, DateTimeOffset? Time);
internal sealed record EventScan(EventRaw[] Rows, bool Partial);
internal sealed record EventSource(string Canal, string Estado);
internal sealed record EventEntry(string Canal, int Id, int Nivel, string Provedor, DateTimeOffset HorarioUtc, string? Interpretacao);
internal sealed record EventSnapshot(int Schema, DateTimeOffset ColetaUtc, DateTimeOffset InicioUtc, EventSource[] Fontes, EventEntry[] Eventos);

internal static class ReadEvents
{
    internal const int Limit = 100;
    private static readonly string[] Channels = ["System", "Application"];
    private static bool ReadFailure(Exception ex) => ex is EventLogException or UnauthorizedAccessException or SecurityException;

    internal static string Query(DateTimeOffset from, DateTimeOffset until) =>
        "*[System[(Level=1 or Level=2 or Level=3) and TimeCreated[@SystemTime >= '" +
        from.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) + "' and @SystemTime <= '" +
        until.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture) + "']]]";

    private static EventScan Scan(string channel, DateTimeOffset from, DateTimeOffset until, CancellationToken token)
    {
        if (!Channels.Contains(channel)) throw new ArgumentException("Canal desconhecido.", nameof(channel));
        var rows = new List<EventRaw>();
        bool partial = false;
        token.ThrowIfCancellationRequested();
        using var reader = new EventLogReader(new EventLogQuery(channel, PathType.LogName, Query(from, until))
        { ReverseDirection = true, TolerateQueryErrors = false });
        try
        {
            while (true)
            {
                token.ThrowIfCancellationRequested();
                using var entry = reader.ReadEvent(TimeSpan.FromSeconds(2));
                if (entry is null) break;
                if (rows.Count == Limit) { partial = true; break; }
                try
                {
                    var at = entry.TimeCreated;
                    rows.Add(new(entry.Id, entry.Level, entry.ProviderName, at.HasValue ? new DateTimeOffset(at.Value).ToUniversalTime() : null));
                }
                catch (Exception ex) when (ReadFailure(ex)) { partial = true; break; }
            }
        }
        catch (Exception ex) when (ReadFailure(ex) && rows.Count > 0) { partial = true; }
        token.ThrowIfCancellationRequested();
        return new(rows.ToArray(), partial);
    }

    private static string? Hint(string channel, string provider, int id) => (channel, provider, id) switch
    {
        ("System", "Microsoft-Windows-Kernel-Power", 41) => "Reinicialização sem desligamento adequado; não determina a causa.",
        ("System", "EventLog", 6008) => "Desligamento anterior registrado como inesperado; investigar eventos correlatos.",
        ("System", "Microsoft-Windows-WER-SystemErrorReporting", 1001) => "Relato de erro do sistema; consultar o evento original para investigar.",
        ("System", "Service Control Manager", 7000 or 7001 or 7009 or 7011 or 7023 or 7024 or 7031 or 7034) => "Falha, atraso ou encerramento de serviço registrado; consultar o evento original.",
        ("Application", "Application Error", 1000) => "Erro de aplicativo registrado; consultar o evento original.",
        ("Application", "Application Hang", 1002) => "Aplicativo deixou de responder; consultar o evento original.",
        _ => null
    };

    internal static EventSnapshot Collect(Func<string, DateTimeOffset, DateTimeOffset, CancellationToken, EventScan> scan,
        DateTimeOffset until, CancellationToken token)
    {
        until = DateTimeOffset.FromUnixTimeMilliseconds(until.ToUnixTimeMilliseconds());
        var from = until.AddDays(-7);
        var sources = new List<EventSource>();
        var entries = new List<EventEntry>();
        foreach (var channel in Channels)
        {
            token.ThrowIfCancellationRequested();
            EventScan result;
            try { result = scan(channel, from, until, token); }
            catch (Exception ex) when (ReadFailure(ex)) { sources.Add(new(channel, "indisponivel")); continue; }
            token.ThrowIfCancellationRequested();
            bool partial = result.Partial || result.Rows.Length > Limit;
            foreach (var row in result.Rows.Take(Limit))
            {
                token.ThrowIfCancellationRequested();
                if (row.Id < 0 || row.Id > 65535 || row.Level is not (1 or 2 or 3) ||
                    row.Time is not DateTimeOffset at || at < from || at > until ||
                    row.Provider is not string provider || provider.Length > 256 || string.IsNullOrWhiteSpace(provider) || provider.Any(char.IsControl))
                { partial = true; continue; }
                entries.Add(new(channel, row.Id, row.Level.Value, provider, at.ToUniversalTime(), Hint(channel, provider, row.Id)));
            }
            sources.Add(new(channel, partial ? "parcial" : "consultada"));
        }
        token.ThrowIfCancellationRequested();
        return new(1, until, from, sources.ToArray(), entries.OrderByDescending(x => x.HorarioUtc).ThenBy(x => x.Canal, StringComparer.Ordinal).ThenBy(x => x.Id).ToArray());
    }

    internal static async Task<EventSnapshot> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(20));
        var token = deadline.Token;
        var work = Task.Run(() => Collect(Scan, DateTimeOffset.UtcNow, token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite da consulta de eventos."); }
    }
}
