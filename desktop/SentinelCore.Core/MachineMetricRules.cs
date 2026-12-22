using System.Linq;

namespace SentinelCore.Core;

// SVC-02A: pure machine metrics, no provider, session identity, I/O or UI.
public sealed record MachineMetricFinding(string Id, int? Value, string State);
public sealed record MachineMetricAssessment(string Coverage, string KnownState,
    MachineMetricFinding Cpu, MachineMetricFinding Ram, MachineMetricFinding Disk);

public static class MachineMetricRules
{
    // DESK-14A: RAM 75-84% is "elevado" (informative, not an alert and no score
    // penalty); >=85% stays "atencao". CPU and disk thresholds are unchanged.
    private static MachineMetricFinding Rule(string id, int? value, bool disk, bool ram = false)
    {
        if (value is not (>= 0 and <= 100)) value = null;
        string state = value is not int v ? "desconhecido" : disk
            ? (v < 10 ? "critico" : v < 20 ? "atencao" : "saudavel")
            : ram
                ? (v >= 85 ? "atencao" : v >= 75 ? "elevado" : "saudavel")
                : (v >= 85 ? "atencao" : "saudavel");
        return new(id, value, state);
    }

    public static MachineMetricAssessment Evaluate(int? cpu, int? ram, int? disk)
    {
        var c = Rule("CPU-001", cpu, false);
        var r = Rule("RAM-001", ram, false, ram: true);
        var d = Rule("DISK-001", disk, true);
        var items = new[] { c, r, d };
        int unknown = items.Count(x => x.Value is null);
        string coverage = unknown == 0 ? "completa" : unknown == 3 ? "indisponivel" : "parcial";
        string known = items.Any(x => x.State == "critico") ? "critico" :
            items.Any(x => x.State == "atencao") ? "atencao" :
            items.Any(x => x.State == "elevado") ? "elevado" :
            unknown == 3 ? "desconhecido" : "saudavel";
        return new(coverage, known, c, r, d);
    }
}
