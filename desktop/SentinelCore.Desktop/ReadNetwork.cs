using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

// No addresses, adapter names or domain names leave the collector.
internal sealed record NetworkAdapterSample(bool? IPv4, bool? Gateway, bool? Dns);
internal sealed record NetworkSample(DateTimeOffset ColetaUtc, NetworkAdapterSample[]? Interfaces);
internal static class ReadNetwork
{
    private static bool IsReadFailure(Exception ex) => ex is NetworkInformationException or
        UnauthorizedAccessException or SecurityException or InvalidOperationException or
        NotSupportedException or System.IO.IOException;

    internal static bool IsUsableIPv4(IPAddress ip)
    {
        if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
        var b = ip.GetAddressBytes();
        return b[0] > 0 && b[0] < 224 && b[0] != 127 && !(b[0] == 169 && b[1] == 254);
    }

    // Loopback DNS can be a legitimate local resolver. IPv6 DNS is allowed.
    internal static bool IsDnsAddress(IPAddress ip) => ip.AddressFamily switch
    {
        AddressFamily.InterNetwork => ip.GetAddressBytes()[0] is > 0 and < 224,
        AddressFamily.InterNetworkV6 => !ip.Equals(IPAddress.IPv6Any) && !ip.IsIPv6Multicast,
        _ => false
    };

    internal static bool? ReadFlag(Func<bool> read)
    {
        try { return read(); }
        catch (Exception ex) when (IsReadFailure(ex)) { return null; }
    }

    internal static NetworkSample Collect(Func<NetworkAdapterSample[]> read, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        NetworkAdapterSample[]? values;
        try { values = read(); }
        catch (Exception ex) when (IsReadFailure(ex)) { values = null; }
        token.ThrowIfCancellationRequested();
        return new(DateTimeOffset.UtcNow, values);
    }

    private static NetworkAdapterSample[] ReadAdapters(CancellationToken token)
    {
        var result = new List<NetworkAdapterSample>();
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (adapter.OperationalStatus == OperationalStatus.Unknown)
                { result.Add(new(null, null, null)); continue; }
                if (adapter.OperationalStatus != OperationalStatus.Up) continue;
                var props = adapter.GetIPProperties();
                result.Add(new(
                    ReadFlag(() => props.UnicastAddresses.Any(a => IsUsableIPv4(a.Address))),
                    ReadFlag(() => props.GatewayAddresses.Any(a => IsUsableIPv4(a.Address))),
                    ReadFlag(() => props.DnsAddresses.Any(IsDnsAddress))));
            }
            catch (Exception ex) when (IsReadFailure(ex)) { result.Add(new(null, null, null)); }
        }
        return result.ToArray();
    }

    internal static async Task<NetworkSample> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        var token = deadline.Token;
        var work = Task.Run(() => Collect(() => ReadAdapters(token), token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested)
        { throw new TimeoutException("Tempo limite da leitura de rede."); }
    }

    internal static EnvironmentDiagnosis Evaluate(NetworkSample s)
    {
        bool? Any(Func<NetworkAdapterSample, bool?> select, bool address = false)
        {
            if (s.Interfaces is null) return null;
            if (s.Interfaces.Length == 0) return address ? false : null;
            var flags = s.Interfaces.Select(select).ToArray();
            return flags.Any(x => x == true) ? true : flags.Any(x => x is null) ? null : false;
        }
        EnvironmentFinding Finding(string id, string title, bool? flag, string yes, string no, string note) =>
            new(id, title, flag is null ? "desconhecido" : flag.Value ? "saudavel" : "atencao",
                flag is null ? null : flag.Value ? yes : no, note);
        var items = new[] {
            Finding("NET-002", "Endereço IPv4 não APIPA", Any(a => a.IPv4, true), "Presente", "Não encontrado",
                "Avalia presença em alguma interface ativa não loopback; IPv6 exclusivo ou isolamento podem ser intencionais. Não comprova acesso."),
            Finding("NET-003", "Gateway IPv4 configurado", Any(a => a.Gateway), "Presente", "Não encontrado",
                "Avalia configuração em alguma interface ativa; não testa resposta do gateway, rota efetiva ou internet."),
            Finding("NET-004", "Servidor DNS configurado", Any(a => a.Dns), "Presente", "Não encontrado",
                "Avalia configuração IPv4/IPv6 em alguma interface ativa; não realiza resolução de nomes nem valida DNS do domínio.")
        };
        var unknown = items.Count(x => x.Estado == "desconhecido");
        return new(1, s.ColetaUtc, unknown == 0 ? "completa" : unknown == items.Length ? "indisponivel" : "parcial", items);
    }
}
