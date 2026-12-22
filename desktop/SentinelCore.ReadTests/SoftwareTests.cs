using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class SoftwareTests
{
    internal static void Run()
    {
        var calls = new List<string>();
        var row = new SoftwareRaw(" App ", "1.0", "Lab", "20260228", 0);
        SoftwareSnapshot Run(Func<string, SoftwareScan> fake, bool x64 = true) => ReadSoftware.Collect((id, _) => fake(id), x64, CancellationToken.None);
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/10 {label}");
        }
        var good = Run(id => { calls.Add(id); return new([row], false); });
        Check(good.Schema == 1 && good.Programas.Length == 3 && good.Programas.All(x => x.Nome == "App" && x.Versao == "1.0" && x.Fabricante == "Lab" && x.DataInstalacao == "2026-02-28"), "typed metadata and date");
        Check(calls.SequenceEqual(new[] { "machine64", "machine32", "user" }) && good.Fontes.All(x => x.Estado == "consultada"), "fixed machine and current user scopes");
        calls.Clear(); var x86 = Run(id => { calls.Add(id); return new([], false); }, false);
        Check(calls.SequenceEqual(new[] { "machine32", "user" }) && x86.Programas.Length == 0, "32 bit view and known empty");
        var invalid = Run(_ => new([row with { Name = null }, row with { Name = "hidden", SystemComponent = 1 }, row with { Name = "x\n" }, row with { Version = 7, Publisher = new string('x', 513), Date = "20260230" }], false));
        Check(invalid.Programas.Length == 3 && invalid.Programas.All(x => x.Versao is null && x.Fabricante is null && x.DataInstalacao is null) && invalid.Fontes.All(x => x.Estado == "parcial"), "hidden and malformed metadata");
        var denied = Run(id => id == "machine64" ? throw new UnauthorizedAccessException() : new([row], false));
        Check(denied.Fontes[0].Estado == "indisponivel" && denied.Programas.Length == 2, "isolated source denial");
        var partial = Run(_ => new([row], true));
        Check(partial.Fontes.All(x => x.Estado == "parcial") && partial.Programas.Length == 3, "partial source preserves valid entries");
        var limited = Run(_ => new(Enumerable.Repeat(row, ReadSoftware.Limit + 1).ToArray(), false));
        Check(limited.Programas.Length == 3 * ReadSoftware.Limit && limited.Fontes.All(x => x.Estado == "parcial"), "bounded entries and explicit truncation");
        var sorted = Run(_ => new([row with { Name = "Zulu" }, row, row], false));
        Check(sorted.Programas.Length == 9 && sorted.Programas.Take(6).All(x => x.Nome == "App") && sorted.Programas.Select(x => x.Origem).Distinct().Count() == 3, "sorted entries preserve distinct records");
        var unavailable = Run(_ => throw new System.IO.IOException());
        Check(unavailable.Programas.Length == 0 && unavailable.Fontes.All(x => x.Estado == "indisponivel") && JsonSerializer.Serialize(good).Contains("DataInstalacao"), "unavailable distinct from empty and JSON");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        bool invoked = false, stopped = false;
        try { ReadSoftware.Collect((_, _) => { invoked = true; return new([], false); }, true, cancelled.Token); }
        catch (OperationCanceledException) { stopped = true; }
        Check(stopped && !invoked, "cancel before registry reads");
        Console.WriteLine("DESK-05B2 software: 10 tests passed.");
    }
}
