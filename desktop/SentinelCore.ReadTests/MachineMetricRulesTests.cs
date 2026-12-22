using SentinelCore.Core;
using SentinelCore.Desktop;
using System.Text.Json;

namespace SentinelCore.ReadTests;

internal static class MachineMetricRulesTests
{
    internal static void Run()
    {
        int count = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++count:00}/08 {label}");
        }
        var good = MachineMetricRules.Evaluate(0, 74, 20);
        Check(good.Cpu.Id == "CPU-001" && good.Ram.Id == "RAM-001" && good.Disk.Id == "DISK-001", "fixed machine rule ids");
        Check(good.Coverage == "completa" && good.KnownState == "saudavel" && good.Cpu.Value == 0 && MachineMetricRules.Evaluate(0, 77, 20) is { Ram.State: "elevado", KnownState: "elevado" } && MachineMetricRules.Evaluate(85, 77, 20).KnownState == "atencao", "known zero and complete coverage");
        Check(Enumerable.Range(0, 101).All(v => { var m = MachineMetricRules.Evaluate(v, v, 20); return m.Cpu.State == (v >= 85 ? "atencao" : "saudavel") && m.Ram.State == (v >= 85 ? "atencao" : v >= 75 ? "elevado" : "saudavel"); }), "all CPU and RAM percentage boundaries");
        Check(Enumerable.Range(0, 101).All(v => MachineMetricRules.Evaluate(0, 0, v).Disk.State == (v < 10 ? "critico" : v < 20 ? "atencao" : "saudavel")), "all disk percentage boundaries");
        var missing = MachineMetricRules.Evaluate(null, -1, 101);
        Check(missing.Coverage == "indisponivel" && missing.KnownState == "desconhecido" && missing.Cpu.Value is null && missing.Ram.Value is null && missing.Disk.Value is null, "invalid and missing metrics unknown");
        var partial = MachineMetricRules.Evaluate(null, 85, 0);
        Check(partial.Coverage == "parcial" && partial.KnownState == "critico" && partial.Disk.Value == 0, "partial preserves adverse severity");
        int?[] values = [null, -1, 0, 9, 10, 19, 20, 74, 75, 77, 84, 85, 100, 101];
        bool same = true;
        var utc = new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
        foreach (var c in values) foreach (var r in values) foreach (var d in values)
        {
            var m = MachineMetricRules.Evaluate(c, r, d);
            var x = ReadDiagnosis.Evaluate(new StatusSnapshot(1, "fixture", "fixture", "fixture", "", "", "", null, utc, c, r, null, d, null));
            var items = new[] { m.Cpu, m.Ram, m.Disk };
            same &= x.Schema == 1 && x.ColetaUtc == utc && x.Cobertura == m.Coverage && x.EstadoConhecido == m.KnownState
                && x.Itens.Select(y => (y.Id, y.Valor, y.Estado)).SequenceEqual(items.Select(y => (y.Id, y.Value, y.State)))
                && x.Itens.Select(y => y.Unidade).SequenceEqual(new[] { "% em uso", "% em uso", "% livre" });
        }
        Check(same, "desktop projection parity over metric combinations");
        var json = JsonSerializer.Serialize(good);
        Check(!json.Contains("Usuario") && !json.Contains("Estacao") && !json.Contains("Dominio") && JsonSerializer.Deserialize<MachineMetricAssessment>(json) == good, "minimized typed assessment roundtrip");
        if (count != 8) throw new Exception("Incomplete machine metric ledger.");
        Console.WriteLine("SVC-02A machine metric rules: 8 tests passed.");
    }
}
