using System;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace SentinelCore.Desktop;

// Explicitly invoked from the native dialog, never at startup or from the renderer.
internal sealed record GatewayProbeResult(int Tentativas, int Respostas, int SemResposta, int Erros, double? MediaMs);
internal static class NetworkProbe
{
    internal const int Attempts = 4, PingTimeoutMs = 1000;
    internal static IPAddress? SelectGateway(NetworkDetailsSnapshot snapshot)
    {
        // Unrelated fields (MAC/DHCP) may be unknown; an incomplete enumeration or gateway is not safe to guess.
        if (!snapshot.EnumeracaoCompleta || snapshot.Estado == "indisponivel" || snapshot.Adaptadores.Any(a => a.Estado == "desconhecida")) return null;
        var active = snapshot.Adaptadores.Where(a => a.Estado == "ativa").ToArray();
        if (active.Any(a => a.Gateways is null)) return null;
        var candidates = active.SelectMany(a => a.Gateways!.Select(s => IPAddress.TryParse(s, out var ip) ? ip : null)
            .Where(ip => ip is not null && ReadNetwork.IsUsableIPv4(ip))).ToArray();
        return candidates.Length == 1 ? candidates[0] : null;
    }
    internal static string? DnsName(string? input)
    {
        // Explicit ASCII FQDN only; no IP literals, URL, wildcard, search suffix or arbitrary commands.
        var value = input?.Trim();
        if (value?.EndsWith('.') == true) value = value[..^1];
        if (string.IsNullOrEmpty(value) || value.Length > 253 || !value.Contains('.') || IPAddress.TryParse(value, out _)) return null;
        var labels = value.Split('.');
        if (labels.Any(l => l.Length is < 1 or > 63 || l[0] == '-' || l[^1] == '-' || l.Any(c => !(char.IsAsciiLetterOrDigit(c) || c == '-')))) return null;
        return value + ".";
    }
    internal static async Task<GatewayProbeResult> MeasureAsync(Func<CancellationToken, Task<long?>> send, CancellationToken token)
    {
        int ok = 0, missing = 0, errors = 0; double sum = 0;
        for (int i = 0; i < Attempts; i++)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                long? ms = await send(token);
                if (ms is >= 0 and <= PingTimeoutMs) { ok++; sum += ms.Value; }
                else if (ms is null) missing++;
                else errors++;
            }
            catch (Exception ex) when (ex is PingException or SocketException or InvalidOperationException or UnauthorizedAccessException or System.Security.SecurityException) { errors++; }
        }
        token.ThrowIfCancellationRequested();
        return new(Attempts, ok, missing, errors, ok == 0 ? null : sum / ok);
    }
    internal static async Task<GatewayProbeResult> PingGatewayAsync(IPAddress gateway, CancellationToken token)
    {
        if (!ReadNetwork.IsUsableIPv4(gateway)) throw new ArgumentException("Gateway IPv4 inválido.");
        return await MeasureAsync(async ct => {
            ct.ThrowIfCancellationRequested();
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(gateway, PingTimeoutMs);
            return reply.Status == IPStatus.Success ? reply.RoundtripTime : null;
        }, token);
    }
    internal static async Task<string[]> ResolveAsync(string input, CancellationToken token)
    {
        string name = DnsName(input) ?? throw new ArgumentException("Nome DNS inválido.");
        token.ThrowIfCancellationRequested();
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        try
        {
            var ips = await Dns.GetHostAddressesAsync(name, deadline.Token);
            return ips.Select(ip => ip.ToString()).Distinct(StringComparer.Ordinal).Take(32).ToArray();
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { throw new TimeoutException("Tempo limite da resolução."); }
    }
}
