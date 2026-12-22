using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace SentinelCore.Desktop;

internal sealed record EnvironmentSample(DateTimeOffset ColetaUtc, string? Rpc, string? EventLog,
    string? Wmi, bool? UacConfigured, bool? LocalNetwork);
internal sealed record EnvironmentFinding(string Id, string Titulo, string Estado, string? Valor, string Orientacao);
internal sealed record EnvironmentDiagnosis(int Schema, DateTimeOffset ColetaUtc, string Cobertura, EnvironmentFinding[] Itens);

internal static class ReadEnvironment
{
    // Fixed local queries; each failure is independent. No writes, elevation or external probes.
    internal static EnvironmentSample Collect(Func<string, string[], Dictionary<string, object?>?> query,
        Func<bool?> uac, Func<bool?> network, CancellationToken token)
    {
        bool? Read(Func<bool?> get)
        {
            token.ThrowIfCancellationRequested();
            bool? value;
            try { value = get(); }
            catch (Exception ex) when (IsReadFailure(ex)) { value = null; }
            token.ThrowIfCancellationRequested();
            return value;
        }
        string? Service(string name)
        {
            token.ThrowIfCancellationRequested();
            string? state;
            try
            {
                var row = query("SELECT State FROM Win32_Service WHERE Name='" + name + "'", ["State"]);
                state = row is not null && row.TryGetValue("State", out var value) ? value as string : null;
            }
            catch (Exception ex) when (IsReadFailure(ex)) { state = null; }
            token.ThrowIfCancellationRequested();
            return state is "Running" or "Stopped" or "Start Pending" or "Stop Pending" or
                "Continue Pending" or "Pause Pending" or "Paused" ? state : null;
        }
        var rpc = Service("RpcSs"); var events = Service("EventLog"); var wmi = Service("Winmgmt");
        var configured = Read(uac); var available = Read(network);
        return new(DateTimeOffset.UtcNow, rpc, events, wmi, configured, available);
    }

    private static bool IsReadFailure(Exception ex) => ex is ManagementException or COMException or
        UnauthorizedAccessException or SecurityException or TimeoutException or InvalidOperationException or
        System.IO.IOException or NetworkInformationException;

    internal static bool? UacValue(object? value) => value switch { int n when n == 0 => false, int n when n == 1 => true, _ => null };

    private static bool? ReadUac()
    {
        using var hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", writable: false);
        return UacValue(key?.GetValue("EnableLUA"));
    }

    internal static async Task<EnvironmentSample> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(35));
        var token = deadline.Token;
        var work = Task.Run(() => Collect(ReadStatus.QueryLocal, ReadUac, () => NetworkInterface.GetIsNetworkAvailable(), token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite da coleta de ambiente."); }
    }

    // Pure rules: do not infer internet access, effective UAC state, or global health.
    internal static EnvironmentDiagnosis Evaluate(EnvironmentSample s)
    {
        EnvironmentFinding Service(string id, string title, string? state)
        {
            var known = state is "Running" or "Stopped" or "Start Pending" or "Stop Pending" or
                "Continue Pending" or "Pause Pending" or "Paused";
            return new(id, title, !known ? "desconhecido" : state == "Running" ? "saudavel" : "atencao",
                known ? state : null, !known ? "Verifique a disponibilidade da consulta local; não foi possível confirmar o estado." :
                state == "Running" ? "Serviço em execução nesta amostra; não comprova funcionamento integral." :
                "Confirme o estado e a política corporativa antes de qualquer intervenção; não reinicie serviços automaticamente.");
        }
        EnvironmentFinding Flag(string id, string title, bool? value, string yes, string no, string adviceYes, string adviceNo) =>
            new(id, title, value is null ? "desconhecido" : value.Value ? "saudavel" : "atencao",
                value is null ? null : value.Value ? yes : no,
                value is null ? "Não foi possível verificar esta configuração ou condição." : value.Value ? adviceYes : adviceNo);
        var items = new[] {
            Service("SVC-001", "RPC (RpcSs)", s.Rpc),
            Service("SVC-002", "Log de Eventos (EventLog)", s.EventLog),
            Service("SVC-003", "WMI (Winmgmt)", s.Wmi),
            Flag("SEC-001", "UAC — configuração EnableLUA", s.UacConfigured, "Configurado ativo", "Configurado inativo",
                "A configuração não comprova o estado efetivo do UAC nem dispensa outras verificações de segurança.",
                "Revise a configuração com o administrador. Não altere a política; pode haver reinício pendente."),
            Flag("NET-001", "Disponibilidade de interface de rede", s.LocalNetwork, "Disponível", "Indisponível",
                "Interface local disponível; não comprova acesso à internet, DNS ou gateway.",
                "Confirme se a ausência de rede é esperada; não execute reparos automaticamente.")
        };
        var unknown = items.Count(x => x.Estado == "desconhecido");
        return new(1, s.ColetaUtc, unknown == 0 ? "completa" : unknown == items.Length ? "indisponivel" : "parcial", items);
    }
}
