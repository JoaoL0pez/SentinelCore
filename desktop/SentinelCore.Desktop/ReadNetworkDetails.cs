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

// Local display only. Null means unavailable; an empty array means no entries reported.
internal sealed record AdapterDetails(string? Nome, string? Tipo, string Estado, string? Mac, bool? Dhcp,
    string[]? IPv4, string[]? Gateways, string[]? Dns, long? VelocidadeMbps = null);
internal sealed record NetworkDetailsSnapshot(int Schema, DateTimeOffset ColetaUtc, string Estado, bool EnumeracaoCompleta, AdapterDetails[] Adaptadores);
internal sealed record AdapterScan(AdapterDetails[] Rows, bool Partial);
internal static class ReadNetworkDetails
{
    internal const int AdapterLimit = 64, AddressLimit = 32;
    internal static bool ReadFailure(Exception ex) => ex is NetworkInformationException or UnauthorizedAccessException
        or SecurityException or InvalidOperationException or NotSupportedException or System.IO.IOException;

    internal static T? Read<T>(Func<T?> read) where T : class
    { try { return read(); } catch (Exception ex) when (ReadFailure(ex)) { return null; } }
    internal static bool? ReadDhcp(Func<bool?> read)
    { try { return read(); } catch (Exception ex) when (ReadFailure(ex)) { return null; } }
    internal static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) || value.Length > 256 || value.Any(char.IsControl) ? null : value;
    internal static string[]? Addresses(IEnumerable<IPAddress>? addresses)
    {
        if (addresses is null) return null;
        var items = addresses.Select(x => x.ToString()).Distinct(StringComparer.Ordinal).Take(AddressLimit + 1).ToArray();
        return items.Length > AddressLimit ? null : items;
    }
    internal static AdapterDetails Normalize(AdapterDetails a)
    {
        string[]? Validate(string[]? items, bool ipv4 = false)
        {
            if (items is null || items.Length > AddressLimit || items.Any(x => x is null || x.Length > 80 || !IPAddress.TryParse(x, out var ip) || (ipv4 && ip.AddressFamily != AddressFamily.InterNetwork))) return null;
            return items.Select(x => IPAddress.Parse(x).ToString()).Distinct(StringComparer.Ordinal).ToArray();
        }
        string? mac = Clean(a.Mac);
        if (mac is not null && (mac.Length > 64 || mac.Length % 2 != 0 || !mac.All(Uri.IsHexDigit))) mac = null;
        return new(Clean(a.Nome), Clean(a.Tipo), a.Estado is "ativa" or "inativa" ? a.Estado : "desconhecida", mac, a.Dhcp,
            Validate(a.IPv4, true), Validate(a.Gateways), Validate(a.Dns),
            a.VelocidadeMbps is > 0 and <= 1_000_000 ? a.VelocidadeMbps : null);
    }
    internal static NetworkDetailsSnapshot Collect(Func<CancellationToken, AdapterScan> scan, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        AdapterScan raw;
        try { raw = scan(token); }
        catch (Exception ex) when (ReadFailure(ex)) { return new(1, DateTimeOffset.UtcNow, "indisponivel", false, []); }
        token.ThrowIfCancellationRequested();
        var rows = raw.Rows.Take(AdapterLimit).Select(Normalize).ToArray();
        bool complete = !raw.Partial && raw.Rows.Length <= AdapterLimit;
        bool partial = !complete || rows.Any(a => a.Nome is null || a.Tipo is null || a.Estado == "desconhecida" || a.Mac is null || a.Dhcp is null || a.IPv4 is null || a.Gateways is null || a.Dns is null);
        return new(1, DateTimeOffset.UtcNow, partial ? "parcial" : "consultada", complete, rows);
    }
    private static AdapterScan Scan(CancellationToken token)
    {
        var rows = new List<AdapterDetails>(); bool partial = false;
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                if (rows.Count >= AdapterLimit) { partial = true; break; }
                var props = Read(adapter.GetIPProperties);
                string state = adapter.OperationalStatus switch {
                    OperationalStatus.Up => "ativa", OperationalStatus.Unknown => "desconhecida", _ => "inativa" };
                rows.Add(new(Read(() => adapter.Name), Read(() => adapter.NetworkInterfaceType.ToString()), state,
                    Read(() => adapter.GetPhysicalAddress().ToString()), ReadDhcp(() => props?.GetIPv4Properties()?.IsDhcpEnabled),
                    Read(() => Addresses(props?.UnicastAddresses.Where(x => x.Address.AddressFamily == AddressFamily.InterNetwork).Select(x => x.Address))),
                    Read(() => Addresses(props?.GatewayAddresses.Select(x => x.Address))), Read(() => Addresses(props?.DnsAddresses)),
                    ReadSpeed(adapter)));
            }
            catch (Exception ex) when (ReadFailure(ex)) { partial = true; }
        }
        return new(rows.ToArray(), partial);
    }
    private static long? ReadSpeed(NetworkInterface adapter)
    { try { long mbps = adapter.Speed / 1_000_000; return mbps > 0 ? mbps : null; } catch (Exception ex) when (ReadFailure(ex)) { return null; } }
    internal static async Task<NetworkDetailsSnapshot> CollectAsync(CancellationToken closing)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(closing);
        deadline.CancelAfter(TimeSpan.FromSeconds(10)); var token = deadline.Token;
        var work = Task.Run(() => Collect(Scan, token), token);
        _ = work.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
            TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        try { return await work.WaitAsync(token); }
        catch (OperationCanceledException) when (!closing.IsCancellationRequested) { throw new TimeoutException("Tempo limite da configuração de rede."); }
    }
}
