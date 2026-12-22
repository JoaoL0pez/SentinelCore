using System.Text.Json;
using Microsoft.Win32;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class StartupTests
{
    internal static void Run()
    {
        byte[] enabled = [2,0,0,0,0,0,0,0,0,0,0,0];
        byte[] disabled = [3,0,0,0,1,2,3,4,5,6,7,8];
        var calls = new List<string>();
        StartupSnapshot Run(Func<string, StartupScan> scan, bool is64 = true) => ReadStartup.Collect((id, _) => scan(id), is64, CancellationToken.None);
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/10 {label}");
        }
        var good = Run(id => { calls.Add(id); return new([new("Example", enabled)], false); });
        Check(good.Schema == 1 && good.Entradas.Length == 3 && good.Entradas.All(x => x.Estado == "habilitado"), "typed startup metadata");
        var m32 = ReadStartup.Source("machine32", true); var user = ReadStartup.Source("user", true);
        Check(calls.SequenceEqual(new[] { "machine64", "machine32", "user" }) && m32.Hive == RegistryHive.LocalMachine && m32.RunView == RegistryView.Registry32 && m32.ApprovalView == RegistryView.Registry64 && m32.ApprovalPath.EndsWith("\\Run32") && user.Hive == RegistryHive.CurrentUser, "fixed local registry sources");
        var only32 = Run(_ => new([], false), false);
        Check(only32.Fontes.Select(x => x.Origem).SequenceEqual(new[] { "machine32", "user" }) && ReadStartup.Source("machine32", false).ApprovalPath.EndsWith("\\Run"), "32 bit system scope");
        Check(ReadStartup.ApprovalState(enabled) == "habilitado" && ReadStartup.ApprovalState(disabled) == "desabilitado" && ReadStartup.ApprovalState(null) == "desconhecido" && ReadStartup.ApprovalState(new byte[12]) == "desconhecido" && ReadStartup.ApprovalState(new byte[] { 2 }) == "desconhecido" && ReadStartup.ApprovalState(new byte[] { 6,0,0,0,0,0,0,0,0,0,0,0 }) == "desconhecido", "conservative approval metadata");
        var denied = Run(id => id == "machine64" ? throw new UnauthorizedAccessException() : new([new("Known", null)], false));
        Check(denied.Fontes[0].Estado == "indisponivel" && denied.Entradas.Length == 2 && denied.Entradas.All(x => x.Estado == "desconhecido"), "isolated source denial");
        var partial = Run(_ => new([new("Known", null),new("bad\n", enabled),new("Known", enabled)], true));
        Check(partial.Fontes.All(x => x.Estado == "parcial") && partial.Entradas.Length == 3, "partial scan rejects invalid and duplicate names");
        var limited = Run(_ => new(Enumerable.Range(0, ReadStartup.Limit + 1).Select(i => new StartupRaw($"Entry {i}", null)).ToArray(), false));
        Check(limited.Entradas.Length == 3 * ReadStartup.Limit && limited.Fontes.All(x => x.Estado == "parcial"), "bounded entries and explicit truncation");
        var sorted = Run(_ => new([new("Zeta", disabled), new("Alpha", null)], false));
        Check(sorted.Entradas.Take(3).All(x => x.Nome == "Alpha") && sorted.Entradas.Skip(3).All(x => x.Estado == "desabilitado"), "sorted distinct source records");
        var empty = Run(_ => new([], false)); var unavailable = Run(_ => throw new UnauthorizedAccessException());
        Check(empty.Entradas.Length == 0 && empty.Fontes.All(x => x.Estado == "consultada") && unavailable.Fontes.All(x => x.Estado == "indisponivel") && JsonSerializer.Serialize(good).Contains("Entradas"), "empty distinct from unavailable and JSON");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel(); bool invoked = false, stopped = false;
        try { ReadStartup.Collect((_, _) => { invoked = true; return new([], false); }, true, cancelled.Token); }
        catch (OperationCanceledException) { stopped = true; }
        Check(stopped && !invoked, "cancel before startup reads");
        Console.WriteLine("DESK-05C2 startup: 10 tests passed.");
    }
}
