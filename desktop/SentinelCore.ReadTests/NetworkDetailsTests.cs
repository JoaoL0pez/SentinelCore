using System.Net;
using System.Net.NetworkInformation;
using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class NetworkDetailsTests
{
    internal static async Task RunAsync()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/10 {label}");
        }
        var adapter = new AdapterDetails("Example", "Ethernet", "ativa", "001122334455", true,
            ["192.0.2.10"], ["192.0.2.1"], ["192.0.2.53", "2001:db8::53"]);
        NetworkDetailsSnapshot Run(AdapterDetails[] rows, bool partial = false) => ReadNetworkDetails.Collect(_ => new(rows, partial), CancellationToken.None);
        var good = Run([adapter]);
        Check(good.Schema == 1 && good.Estado == "consultada" && good.EnumeracaoCompleta && good.Adaptadores[0].Dhcp == true && good.Adaptadores[0].Dns!.Length == 2 && good.Adaptadores[0].Mac == "001122334455", "typed adapter configuration");
        var mixed = Run([adapter with { Dhcp = false, Dns = [], Mac = null }, adapter with { Nome = "Unknown", IPv4 = null, Gateways = null }]);
        Check(mixed.Estado == "parcial" && mixed.EnumeracaoCompleta && mixed.Adaptadores[0].Dhcp == false && mixed.Adaptadores[0].Dns!.Length == 0 && mixed.Adaptadores[1].Gateways is null, "unknown distinct from empty and false");
        var bad = Run([adapter with { Nome = "bad\n", Estado = "other", Mac = "bad!", IPv4 = ["::1"], Dns = ["not an address"] }]);
        Check(bad.Estado == "parcial" && bad.Adaptadores[0].Nome is null && bad.Adaptadores[0].Estado == "desconhecida" && bad.Adaptadores[0].Mac is null && bad.Adaptadores[0].IPv4 is null && bad.Adaptadores[0].Dns is null && bad.Adaptadores[0].Gateways!.Length == 1, "invalid fields rejected independently");
        var limited = Run(Enumerable.Repeat(adapter, ReadNetworkDetails.AdapterLimit + 1).ToArray());
        Check(limited.Adaptadores.Length == 64 && !limited.EnumeracaoCompleta && limited.Estado == "parcial" && ReadNetworkDetails.Addresses(Enumerable.Range(1,33).Select(i => IPAddress.Parse($"192.0.2.{i}"))) is null, "bounded adapters and addresses");
        var empty = Run([]); var unavailable = ReadNetworkDetails.Collect(_ => throw new UnauthorizedAccessException(), CancellationToken.None);
        Check(empty.Estado == "consultada" && empty.Adaptadores.Length == 0 && unavailable.Estado == "indisponivel" && !unavailable.EnumeracaoCompleta && ReadNetworkDetails.Read<string>(() => throw new UnauthorizedAccessException()) is null && JsonSerializer.Serialize(good).Contains("Adaptadores"), "empty distinct from unavailable and JSON");
        Check(NetworkProbe.SelectGateway(good)?.ToString() == "192.0.2.1" && NetworkProbe.SelectGateway(Run([adapter with { Dhcp = null }]))?.ToString() == "192.0.2.1" && NetworkProbe.SelectGateway(Run([adapter with { Estado = "inativa" }])) is null && NetworkProbe.SelectGateway(Run([adapter with { Gateways = ["169.254.1.1"] }])) is null, "single configured IPv4 gateway only");
        Check(NetworkProbe.SelectGateway(Run([adapter, adapter with { Nome = "Other" }])) is null && NetworkProbe.SelectGateway(Run([adapter], true)) is null && NetworkProbe.SelectGateway(Run([adapter, adapter with { Estado = "desconhecida" }])) is null && NetworkProbe.SelectGateway(mixed) is null, "ambiguous or incomplete gateway denied");
        Check(NetworkProbe.DnsName("host.example") == "host.example." && NetworkProbe.DnsName("host.example.") == "host.example." && new[] { "", "localhost", "https://host.example", "192.0.2.1", "a..b", "a.b..", "*.example", "-a.example", "a.éxample", new string('a',64)+".example" }.All(x => NetworkProbe.DnsName(x) is null), "explicit bounded DNS hostname");
        int calls = 0;
        var sample = await NetworkProbe.MeasureAsync(_ => (++calls) switch { 1 => Task.FromResult<long?>(0), 2 => Task.FromResult<long?>(20), 3 => Task.FromResult<long?>(null), _ => Task.FromException<long?>(new PingException("fixture")) }, CancellationToken.None);
        var noReply = await NetworkProbe.MeasureAsync(_ => Task.FromResult<long?>(null), CancellationToken.None);
        Check(calls == 4 && sample.Tentativas == 4 && sample.Respostas == 2 && sample.SemResposta == 1 && sample.Erros == 1 && sample.MediaMs == 10 && noReply.MediaMs is null && noReply.SemResposta == 4 && noReply.Erros == 0, "bounded probes and separate execution errors");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool scan = false, probe = false, readStopped = false, probeStopped = false;
        try { ReadNetworkDetails.Collect(_ => { scan = true; return new([], false); }, cancelled.Token); } catch (OperationCanceledException) { readStopped = true; }
        try { await NetworkProbe.MeasureAsync(_ => { probe = true; return Task.FromResult<long?>(0); }, cancelled.Token); } catch (OperationCanceledException) { probeStopped = true; }
        Check(readStopped && probeStopped && !scan && !probe, "cancel before local reads or probes");
        Console.WriteLine("DESK-05C3 network details: 10 tests passed.");
    }
}
