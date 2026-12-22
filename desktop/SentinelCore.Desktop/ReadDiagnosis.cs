using System;
using SentinelCore.Core;

namespace SentinelCore.Desktop;

internal sealed record ReadFinding(string Id, string Titulo, string Estado, int? Valor, string Unidade, string Orientacao);
internal sealed record ReadDiagnosisResult(int Schema, DateTimeOffset ColetaUtc, string Cobertura,
    string EstadoConhecido, ReadFinding[] Itens);

// Pure rules over an existing sample: no WMI, side effects, privileges or UI dependency.
internal static class ReadDiagnosis
{
    private static ReadFinding Rule(MachineMetricFinding finding, string title, string unit,
        Func<string, string> advice) =>
        new(finding.Id, title, finding.State, finding.Value, unit, advice(finding.State));

    internal static ReadDiagnosisResult Evaluate(StatusSnapshot sample)
    {
        var assessment = MachineMetricRules.Evaluate(sample.CpuPct, sample.RamPct, sample.DiscoPctLivre);
        var items = new[] {
            Rule(assessment.Cpu, "Uso de CPU", "% em uso",
                s => s == "desconhecido" ? "Verifique a disponibilidade da coleta WMI." :
                     s == "atencao" ? "Confirme se o uso elevado persiste no Gerenciador de Tarefas. Uma amostra não identifica a causa." :
                     "Sem alerta neste instante; uma amostra não comprova desempenho sustentado."),
            Rule(assessment.Ram, "Uso de memória RAM", "% em uso",
                s => s == "desconhecido" ? "Verifique a disponibilidade da coleta WMI." :
                     s == "atencao" ? "Observe o uso de memória ao longo do tempo e investigue os processos consumidores." :
                     s == "elevado" ? "Uso de memória elevado nesta amostra, ainda sem alerta; observe se persiste antes de agir." :
                     "Sem alerta de uso de memória nesta amostra."),
            Rule(assessment.Disk, "Espaço livre do disco do sistema", "% livre",
                s => s == "desconhecido" ? "Verifique a disponibilidade da coleta do volume do sistema." :
                     s == "saudavel" ? "Sem alerta percentual de espaço livre nesta amostra." :
                     "Revise o consumo de armazenamento e planeje a liberação segura de espaço; não exclua arquivos automaticamente.")
        };
        return new(1, sample.ColetaUtc, assessment.Coverage, assessment.KnownState, items);
    }
}
