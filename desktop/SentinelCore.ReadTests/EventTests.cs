using System.Text.Json;
using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class EventTests
{
    internal static void Run()
    {
        var now = new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);
        var row = new EventRaw(41, 1, "Microsoft-Windows-Kernel-Power", now.AddHours(-1));
        var calls = new List<string>();
        EventSnapshot Run(Func<string, EventScan> fake) => ReadEvents.Collect((id, _, _, _) => fake(id), now, CancellationToken.None);
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/10 {label}");
        }
        var good = ReadEvents.Collect((id, start, end, _) => { calls.Add(id); if (start != now.AddDays(-7) || end != now) throw new Exception("window"); return new([row], false); }, now, CancellationToken.None);
        Check(good.Schema == 1 && good.Eventos.Length == 2 && good.Eventos.All(x => x.Id == 41 && x.Nivel == 1 && x.HorarioUtc == row.Time), "typed event metadata");
        Check(calls.SequenceEqual(new[] { "System", "Application" }) && good.InicioUtc == now.AddDays(-7) && ReadEvents.Query(good.InicioUtc, now).Contains("Level=1 or Level=2 or Level=3") && ReadEvents.Query(good.InicioUtc, now).Contains("2026-11-24T12:00:00.000Z"), "fixed channels and UTC query window");
        Check(good.Eventos.Single(x => x.Canal == "System").Interpretacao is not null && good.Eventos.Single(x => x.Canal == "Application").Interpretacao is null && Run(_ => new([row with { Provider = "Other" }], false)).Eventos.All(x => x.Interpretacao is null), "hints bound to channel provider and id");
        var invalid = Run(_ => new([row, row with { Level = 4 }, row with { Time = null }, row with { Time = now.AddDays(-8) }, row with { Time = now.AddSeconds(1) }, row with { Id = -1 }, row with { Provider = "bad\n" }], false));
        Check(invalid.Eventos.Length == 2 && invalid.Fontes.All(x => x.Estado == "parcial"), "invalid metadata and window rejected");
        var denied = Run(id => id == "System" ? throw new UnauthorizedAccessException() : new([row], false));
        Check(denied.Fontes[0].Estado == "indisponivel" && denied.Eventos.Length == 1, "isolated event source denial");
        var partial = Run(_ => new([row], true));
        Check(partial.Fontes.All(x => x.Estado == "parcial") && partial.Eventos.Length == 2, "partial scan preserves valid events");
        var limited = Run(_ => new(Enumerable.Repeat(row, ReadEvents.Limit + 1).ToArray(), false));
        Check(limited.Eventos.Length == 2 * ReadEvents.Limit && limited.Fontes.All(x => x.Estado == "parcial"), "bounded events and explicit truncation");
        var sorted = Run(_ => new([row, row with { Time = now, Level = 3 }], false));
        Check(sorted.Eventos.Length == 4 && sorted.Eventos.Take(2).All(x => x.HorarioUtc == now) && sorted.Eventos.Skip(2).All(x => x.HorarioUtc == row.Time), "newest first and distinct channels");
        var empty = Run(_ => new([], false)); var unavailable = Run(_ => throw new UnauthorizedAccessException());
        Check(empty.Eventos.Length == 0 && empty.Fontes.All(x => x.Estado == "consultada") && unavailable.Fontes.All(x => x.Estado == "indisponivel") && JsonSerializer.Serialize(good).Contains("HorarioUtc"), "empty distinct from unavailable and JSON");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        bool invoked = false, stopped = false;
        try { ReadEvents.Collect((_, _, _, _) => { invoked = true; return new([], false); }, now, cancelled.Token); }
        catch (OperationCanceledException) { stopped = true; }
        Check(stopped && !invoked, "cancel before event reads");
        Console.WriteLine("DESK-05C1 events: 10 tests passed.");
    }
}
