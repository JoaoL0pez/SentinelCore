using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

// DESK-18A: modelo puro de verificacao de versao SOMENTE LEITURA, sem
// WPF, sem rede, sem download e sem instalacao. A unica fonte aceita
// neste subpasso e fixture declarada em memoria; fonte de producao
// nao existe aqui (rede real e gate separado) e qualquer outra fonte
// declarada resulta indisponivel sem ser consultada. Descoberta nao
// autoriza nada: nova_versao apenas descreve o catalogo fixture.
// Desconhecido nunca e "atualizado": sem_nova_versao exige cobertura
// completa e fresca; parcial, truncado, ambiguo, expirado ou falha
// viram indisponivel com motivo fechado. Resultado volatil por ate
// 5 minutos, sem persistencia, exportacao ou envio.
internal enum UpdateCheckState { NovaVersao, SemNovaVersao, Indisponivel }
internal enum UpdateCheckCoverage { Completa, Parcial, Indisponivel }
internal enum UpdateCheckSourceKind { Fixture }

// Motivos fechados; texto livre de fonte nunca vira motivo exibido.
internal static class UpdateCheckReasons
{
    internal const string None = "nenhum";
    internal const string PublicVersionNotAssigned = "versao-publica-nao-atribuida";
    internal const string InstalledUnknown = "versao-instalada-desconhecida";
    internal const string ChannelUnknown = "canal-desconhecido";
    internal const string SourceNotDeclared = "fonte-nao-declarada";
    internal const string PartialCoverage = "cobertura-parcial";
    internal const string CatalogueInvalid = "catalogo-invalido-ou-ambiguo";
    internal const string SourceFailed = "fonte-indisponivel";
    internal const string StaleSnapshot = "coleta-expirada-ou-futura";
    internal const string ConfirmationInvalid = "confirmacao-invalida";
    internal const string RateLimited = "limite-de-taxa-da-fonte";
    internal const string RedirectRefused = "redirecionamento-recusado";
    internal const string StatusRefused = "status-da-fonte-recusado";
    internal const string MediaRefused = "midia-da-fonte-recusada";
    internal const string EncodingRefused = "compressao-da-fonte-recusada";
    internal const string SizeLimit = "limite-de-tamanho-da-fonte";
    internal const string InvalidUtf8 = "utf8-invalido-da-fonte";
    internal const string PaginationInvalid = "paginacao-invalida-ou-sem-terminal";
    internal const string SnapshotUnstable = "snapshot-instavel-entre-paginas";
    internal const string DeadlineExceeded = "prazo-da-fonte-excedido";

    // Somente motivos fechados da fonte podem atravessar o fluxo;
    // texto livre nunca vira motivo exibido.
    internal static bool IsClosedSourceReason(string? reason) => reason is
        PartialCoverage or CatalogueInvalid or SourceFailed or RateLimited
        or RedirectRefused or StatusRefused or MediaRefused
        or EncodingRefused or SizeLimit or InvalidUtf8
        or PaginationInvalid or SnapshotUnstable or DeadlineExceeded;
}

// Snapshot fixture em memoria: bytes do catalogo ja projetado, com
// completude declarada e horario de coleta. Sem URLs/assets/comandos.
internal sealed record UpdateCheckSnapshot(
    UpdateCheckSourceKind Source,
    bool Complete,
    ReadOnlyMemory<byte> CatalogueJson,
    DateTimeOffset CollectedAt,
    string? Reason = null);

internal sealed record UpdateCheckConfirmation(
    DateTimeOffset ConfirmadoEm, string Escopo, Guid Vinculo = default);

internal sealed record UpdateCheckResult(
    UpdateCheckState State,
    UpdateCheckCoverage Coverage,
    string Reason,
    string? InstalledVersion,
    UpdateChannel Channel,
    string? FoundVersion,
    string? Notes,
    string Source,
    DateTimeOffset CollectedAt,
    DateTimeOffset CompletedAt);

internal static class UpdateCheckPresentation
{
    // Versao publica ainda nao atribuida: fonte unica declarada.
    // Enquanto for null, a verificacao de producao e indisponivel;
    // nunca comparar contra versao ficticia fora de fixture rotulada.
    internal static readonly string? PublicVersion = null;

    internal static string ScopeText(string? installed, UpdateChannel channel) =>
        "Verificacao somente leitura de versao (fixture declarada, sem rede): " +
        $"versao instalada declarada {installed ?? "nao atribuida"}, " +
        $"canal {(channel == UpdateChannel.Beta ? "beta" : "estavel")}, " +
        $"repositorio oficial declarado {UpdateCatalogue.OfficialRepository}. " +
        "Nada sera baixado, instalado, executado ou alterado; descoberta nao autoriza acao. " +
        "Resultado temporario por ate 5 minutos, sem persistencia.";

    internal static IReadOnlyList<string> Lines(UpdateCheckResult r)
    {
        var head = r.State switch
        {
            UpdateCheckState.NovaVersao =>
                $"Nova versao descrita no catalogo fixture: {r.FoundVersion} " +
                $"(instalada declarada {r.InstalledVersion}). Descoberta nao autoriza baixar nem instalar.",
            UpdateCheckState.SemNovaVersao =>
                $"Sem nova versao no catalogo fixture completo consultado " +
                $"(instalada declarada {r.InstalledVersion}). Fato de coleta, sem conclusao alem da fonte declarada.",
            _ => $"Verificacao indisponivel: {r.Reason}. Nenhuma conclusao sobre versao e extraida."
        };
        return
        [
            head,
            $"Fonte: {r.Source}; cobertura: {r.Coverage}; coleta: {r.CollectedAt:O}.",
            r.Notes is null ? "Notas: nao disponiveis." : $"Notas (texto simples da fonte): {r.Notes}"
        ];
    }
}

internal sealed class UpdateCheckFlow : IDisposable
{
    private readonly string? installed;
    private readonly Func<UpdateChannel, CancellationToken, Task<UpdateCheckSnapshot>> source;
    private readonly Func<DateTimeOffset> clock;
    private readonly object gate = new();
    private bool disposed;
    private bool running;
    private int generation;
    private UpdateCheckConfirmation? pendingConfirmation;
    private UpdateCheckResult? result;
    internal static readonly TimeSpan ConfirmationValidity = TimeSpan.FromMinutes(2);
    internal static readonly TimeSpan ResultRetention = TimeSpan.FromMinutes(5);
    internal static readonly TimeSpan SnapshotFreshness = TimeSpan.FromMinutes(5);

    internal UpdateCheckResult? Result
    {
        get
        {
            lock (gate)
            {
                if (result is not null
                    && (disposed || clock() - result.CompletedAt > ResultRetention
                        || result.CompletedAt > clock()))
                    result = null;
                return result;
            }
        }
    }
    internal bool IsDisposed { get { lock (gate) return disposed; } }

    // Somente fixture injetada; nao ha construtor de producao/rede.
    internal UpdateCheckFlow(
        string? installedVersion,
        Func<UpdateChannel, CancellationToken, Task<UpdateCheckSnapshot>> fixtureSource,
        Func<DateTimeOffset>? clock = null)
    {
        installed = installedVersion;
        source = fixtureSource ?? throw new ArgumentNullException(nameof(fixtureSource));
        this.clock = clock ?? (() => DateTimeOffset.UtcNow);
    }

    // Emitida ao exibir o escopo, vinculada a instancia/canal/versao
    // e de uso unico: forjada, de outra instancia, expirada, de outro
    // canal ou reusada nao consulta fonte alguma.
    internal UpdateCheckConfirmation CreateConfirmation(UpdateChannel channel)
    {
        lock (gate)
        {
            pendingConfirmation = new(clock(),
                UpdateCheckPresentation.ScopeText(installed, channel), Guid.NewGuid());
            return pendingConfirmation;
        }
    }

    internal void InvalidateConfirmation()
    {
        lock (gate) pendingConfirmation = null;
    }

    internal void Clear()
    {
        lock (gate)
        {
            generation++;
            pendingConfirmation = null;
            result = null;
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = true;
            generation++;
            pendingConfirmation = null;
            result = null;
        }
    }

    internal async Task<UpdateCheckResult?> RunAsync(
        UpdateCheckConfirmation? confirmation,
        UpdateChannel channel,
        CancellationToken token = default)
    {
        int runGeneration;
        lock (gate)
        {
            if (disposed || running) return null;
            var now = clock();
            bool valid = confirmation is not null
                && pendingConfirmation is not null
                && confirmation.Vinculo != Guid.Empty
                && confirmation.Vinculo == pendingConfirmation.Vinculo
                && confirmation.Escopo == UpdateCheckPresentation.ScopeText(installed, channel)
                && confirmation.ConfirmadoEm <= now
                && now - confirmation.ConfirmadoEm <= ConfirmationValidity;
            // Uso unico: consome a pendente mesmo se invalida/cancelar.
            pendingConfirmation = null;
            if (!valid) return PublishLocked(Unavailable(
                UpdateCheckReasons.ConfirmationInvalid, channel, now));
            running = true;
            runGeneration = generation;
            result = null;
        }
        try
        {
            token.ThrowIfCancellationRequested();
            var now = clock();
            if (installed is null)
                return Publish(Unavailable(
                    UpdateCheckReasons.PublicVersionNotAssigned, channel, now), runGeneration);
            if (!UpdateVersion.TryParse(installed, out _))
                return Publish(Unavailable(
                    UpdateCheckReasons.InstalledUnknown, channel, now), runGeneration);
            if (!Enum.IsDefined(channel))
                return Publish(Unavailable(
                    UpdateCheckReasons.ChannelUnknown, channel, now), runGeneration);

            UpdateCheckSnapshot snapshot;
            try
            {
                snapshot = await source(channel, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception)
            {
                return Publish(Unavailable(
                    UpdateCheckReasons.SourceFailed, channel, clock()), runGeneration);
            }
            token.ThrowIfCancellationRequested();
            now = clock();
            if (snapshot is null || !Enum.IsDefined(snapshot.Source))
                return Publish(Unavailable(
                    UpdateCheckReasons.SourceNotDeclared, channel, now), runGeneration);
            if (snapshot.CollectedAt > now
                || now - snapshot.CollectedAt > SnapshotFreshness)
                return Publish(new UpdateCheckResult(
                    UpdateCheckState.Indisponivel, UpdateCheckCoverage.Parcial,
                    UpdateCheckReasons.StaleSnapshot, installed, channel, null, null,
                    "fixture", snapshot.CollectedAt, now), runGeneration);
            if (!snapshot.Complete)
                return Publish(new UpdateCheckResult(
                    UpdateCheckState.Indisponivel, UpdateCheckCoverage.Parcial,
                    UpdateCheckReasons.IsClosedSourceReason(snapshot.Reason)
                        ? snapshot.Reason! : UpdateCheckReasons.PartialCoverage,
                    installed, channel, null, null,
                    "fixture", snapshot.CollectedAt, now), runGeneration);

            var observation = UpdateCatalogue.Evaluate(
                snapshot.CatalogueJson, installed, channel, complete: true, token);
            token.ThrowIfCancellationRequested();
            var evaluated = observation.State switch
            {
                "nova_versao" => new UpdateCheckResult(
                    UpdateCheckState.NovaVersao, UpdateCheckCoverage.Completa,
                    UpdateCheckReasons.None, installed, channel,
                    observation.Version, observation.Notes,
                    "fixture", snapshot.CollectedAt, clock()),
                "sem_nova_versao" => new UpdateCheckResult(
                    UpdateCheckState.SemNovaVersao, UpdateCheckCoverage.Completa,
                    UpdateCheckReasons.None, installed, channel, null, null,
                    "fixture", snapshot.CollectedAt, clock()),
                _ => new UpdateCheckResult(
                    UpdateCheckState.Indisponivel, UpdateCheckCoverage.Indisponivel,
                    UpdateCheckReasons.CatalogueInvalid, installed, channel, null, null,
                    "fixture", snapshot.CollectedAt, clock())
            };
            return Publish(evaluated, runGeneration);
        }
        catch (OperationCanceledException)
        {
            // Cancelar nao publica parcial nem retem resultado.
            lock (gate) { if (generation == runGeneration) result = null; }
            throw;
        }
        finally
        {
            lock (gate) running = false;
        }
    }

    private UpdateCheckResult Unavailable(string reason, UpdateChannel channel, DateTimeOffset now) =>
        new(UpdateCheckState.Indisponivel, UpdateCheckCoverage.Indisponivel,
            reason, installed, channel, null, null, "fixture", now, now);

    private UpdateCheckResult? PublishLocked(UpdateCheckResult value)
    {
        result = disposed ? null : value;
        return result;
    }

    private UpdateCheckResult? Publish(UpdateCheckResult value, int runGeneration)
    {
        lock (gate)
        {
            if (disposed || generation != runGeneration) return null;
            result = value;
            return result;
        }
    }
}
