using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;

namespace SentinelCore.Desktop;

internal sealed record ReportRule(string Id, string Titulo, string Estado, DateTimeOffset? ColetaUtc, int? Percentual);
internal sealed record ReportMetric(string Nome, ulong? Valor);
internal sealed record ReportSection(string Nome, string Estado, DateTimeOffset? ColetaUtc, ReportMetric[] Metricas);
internal sealed record ReportSnapshot(int Schema, Guid IdColeta, DateTimeOffset ConsolidadoUtc, string Escopo,
    int RegrasConhecidas, ReportRule[] Regras, ReportSection[] Secoes);

// Explicit projection: never serialize raw collectors, identity, paths, command lines or event payloads.
internal static class ReadReport
{
    internal const string Scope = "Resumo local minimizado; amostras de horários diferentes; sem índice global, histórico ou testes ativos de rede.";
    private static readonly (string Id, string Title)[] Catalog = [
        ("CPU-001", "CPU (% em uso)"), ("RAM-001", "RAM (% em uso)"), ("DISK-001", "Disco do sistema (% livre)"),
        ("SVC-001", "RPC"), ("SVC-002", "Log de Eventos"), ("SVC-003", "WMI"), ("SEC-001", "Configuração EnableLUA"),
        ("NET-001", "Disponibilidade de interface"), ("SEC-002", "Antivírus (WSC)"), ("SEC-003", "Firewall (WSC)"),
        ("SEC-004", "BitLocker (volume do sistema)"), ("NET-002", "IPv4 não APIPA"), ("NET-003", "Gateway IPv4 configurado"), ("NET-004", "DNS configurado") ];

    private static string RuleState(string? state) => state is "saudavel" or "elevado" or "atencao" or "critico" ? state : "desconhecido";
    private static string Failure(string? failure) => failure is "timeout" or "skipped" ? failure : "indisponivel";
    private static string Coverage(string[] sources) => sources.Length == 0 || sources.All(s => s == "indisponivel") ? "indisponivel" :
        sources.All(s => s == "consultada") ? "consultada" : "parcial";
    private static ulong? Count(int? count, string state) => state == "indisponivel" || count is null or < 0 ? null : (ulong)count.Value;

    internal static ReportSnapshot Create(DateTimeOffset now, ReadDiagnosisResult? diagnosis, EnvironmentDiagnosis? environment,
        EnvironmentDiagnosis? security, EnvironmentDiagnosis? network, HardwareSnapshot? hardware, string? hardwareFailure,
        SoftwareSnapshot? software, string? softwareFailure, EventSnapshot? events, string? eventsFailure,
        StartupSnapshot? startup, string? startupFailure, NetworkDetailsSnapshot? details, string? detailsFailure)
    {
        var rules = new List<ReportRule>();
        foreach (var (id, title) in Catalog)
        {
            var basic = diagnosis?.Itens.Where(x => x.Id == id).ToArray() ?? [];
            var others = new[] { environment, security, network }.Where(x => x is not null)
                .SelectMany(x => x!.Itens.Where(y => y.Id == id).Select(y => (Finding: y, Time: x!.ColetaUtc))).ToArray();
            var state = "desconhecido"; DateTimeOffset? time = null; int? value = null;
            bool numeric = id is "CPU-001" or "RAM-001" or "DISK-001";
            if (numeric && basic.Length == 1 && others.Length == 0 && diagnosis!.Schema == 1 && diagnosis.ColetaUtc != default)
            {
                time = diagnosis.ColetaUtc;
                if (basic[0].Valor is >= 0 and <= 100) { state = RuleState(basic[0].Estado); if (state != "desconhecido") value = basic[0].Valor; }
            }
            else if (!numeric && basic.Length == 0 && others.Length == 1 && others[0].Time != default)
            { state = RuleState(others[0].Finding.Estado); time = others[0].Time; }
            rules.Add(new(id, title, state, time?.ToUniversalTime(), value));
        }
        string hs = hardware is null ? Failure(hardwareFailure) : hardware.RamInstaladaBytes is not null && hardware.Processadores is not null && hardware.Volumes is not null ? "consultada" : "parcial";
        string ss = software is null ? Failure(softwareFailure) : Coverage(software.Fontes.Select(x => x.Estado).ToArray());
        string es = events is null ? Failure(eventsFailure) : Coverage(events.Fontes.Select(x => x.Estado).ToArray());
        string ts = startup is null ? Failure(startupFailure) : Coverage(startup.Fontes.Select(x => x.Estado).ToArray());
        string ns = details is null ? Failure(detailsFailure) : details.Estado is "consultada" or "parcial" ? details.Estado : "indisponivel";
        var sections = new ReportSection[] {
            new("Hardware (resumo)", hs, hardware?.ColetaUtc.ToUniversalTime(), [new("RAM instalada (bytes)", hardware?.RamInstaladaBytes), new("Processadores registrados", Count(hardware?.Processadores?.Length, hs)), new("Volumes fixos com letra", Count(hardware?.Volumes?.Length, hs))]),
            new("Software (registros Uninstall)", ss, software?.ColetaUtc.ToUniversalTime(), [new("Registros encontrados", Count(software?.Programas.Length, ss))]),
            new("Eventos (amostra de até 7 dias)", es, events?.ColetaUtc.ToUniversalTime(), [new("Críticos", Count(events?.Eventos.Count(x => x.Nivel == 1), es)), new("Erros", Count(events?.Eventos.Count(x => x.Nivel == 2), es)), new("Avisos", Count(events?.Eventos.Count(x => x.Nivel == 3), es))]),
            new("Inicialização (chaves Run)", ts, startup?.ColetaUtc.ToUniversalTime(), [new("Habilitados", Count(startup?.Entradas.Count(x => x.Estado == "habilitado"), ts)), new("Desabilitados", Count(startup?.Entradas.Count(x => x.Estado == "desabilitado"), ts)), new("Desconhecidos", Count(startup?.Entradas.Count(x => x.Estado == "desconhecido"), ts))]),
            new("Rede (configuração passiva)", ns, details?.ColetaUtc.ToUniversalTime(), [new("Adaptadores encontrados", Count(details?.Adaptadores.Length, ns)), new("Adaptadores ativos", Count(details?.Adaptadores.Count(x => x.Estado == "ativa"), ns))]) };
        return new(1, Guid.NewGuid(), now.ToUniversalTime(), Scope, rules.Count(x => x.Estado != "desconhecido"), rules.ToArray(), sections);
    }

    internal static string Json(ReportSnapshot report) => JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
    internal static string Html(ReportSnapshot report)
    {
        static string E(string? text) => WebUtility.HtmlEncode(text ?? "Indisponível");
        static string Date(DateTimeOffset? date) => E(date?.ToUniversalTime().ToString("u", CultureInfo.InvariantCulture));
        static string Number(ulong? value) => E(value?.ToString(CultureInfo.InvariantCulture));
        var html = new StringBuilder("<!doctype html><html lang=\"pt-BR\"><head><meta charset=\"utf-8\"><meta http-equiv=\"Content-Security-Policy\" content=\"default-src 'none'; style-src 'unsafe-inline'; base-uri 'none'; form-action 'none'\"><title>SentinelCore - Relatório técnico</title><style>body{font:15px Arial,sans-serif;max-width:1050px;margin:32px auto;padding:0 20px;color:#183b50}table{width:100%;border-collapse:collapse;margin-bottom:24px}th,td{padding:8px;border:1px solid #ccd7df;text-align:left}th{background:#edf3f7}h1,h2{margin-bottom:12px}@media print{body{margin:0}tr{break-inside:avoid}}</style></head><body><h1>SentinelCore — Relatório técnico</h1>");
        html.Append("<p>Esquema: ").Append(report.Schema).Append(" · ID da coleta: ").Append(E(report.IdColeta.ToString())).Append(" · Consolidado (UTC): ").Append(Date(report.ConsolidadoUtc)).Append("</p><p>").Append(E(report.Escopo)).Append("</p><p>Registros minimizados; ausência de dados não comprova saúde. Revise antes de compartilhar.</p><h2>Diagnóstico: ").Append(report.RegrasConhecidas).Append("/14 regras conhecidas</h2><table><thead><tr><th>Regra</th><th>Estado</th><th>Percentual</th><th>Coleta UTC</th></tr></thead><tbody>");
        foreach (var r in report.Regras) html.Append("<tr><td>").Append(E(r.Id)).Append(" — ").Append(E(r.Titulo)).Append("</td><td>").Append(E(r.Estado)).Append("</td><td>").Append(E(r.Percentual?.ToString(CultureInfo.InvariantCulture))).Append("</td><td>").Append(Date(r.ColetaUtc)).Append("</td></tr>");
        html.Append("</tbody></table><h2>Inventários e amostras</h2><p>Totais observados, não necessariamente completos; software conta registros, não instalações únicas.</p><table><thead><tr><th>Seção</th><th>Coleta</th><th>Horário UTC</th><th>Métrica</th><th>Valor</th></tr></thead><tbody>");
        foreach (var s in report.Secoes) foreach (var m in s.Metricas) html.Append("<tr><td>").Append(E(s.Nome)).Append("</td><td>").Append(E(s.Estado)).Append("</td><td>").Append(Date(s.ColetaUtc)).Append("</td><td>").Append(E(m.Nome)).Append("</td><td>").Append(Number(m.Valor)).Append("</td></tr>");
        return html.Append("</tbody></table></body></html>").ToString();
    }

    // User-chosen path; never replace existing files. Stage in the same directory before publication.
    internal static void SaveNew(string path, bool html, ReportSnapshot report)
    {
        string full = Path.GetFullPath(path);
        if (!string.Equals(Path.GetExtension(full), html ? ".html" : ".json", StringComparison.OrdinalIgnoreCase)) throw new IOException("Extensão incompatível.");
        string root = Path.GetPathRoot(full) ?? throw new IOException("Unidade inválida.");
        if (root.StartsWith(@"\\", StringComparison.Ordinal) || new DriveInfo(root).DriveType != DriveType.Fixed)
            throw new IOException("Selecione uma unidade local fixa.");
        string directory = Path.GetDirectoryName(full) ?? throw new IOException("Diretório inválido.");
        if (File.Exists(full)) throw new IOException("Arquivo já existe.");
        string temporary = Path.Combine(directory, ".sentinelcore-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            { created = true; var bytes = new UTF8Encoding(false).GetBytes(html ? Html(report) : Json(report)); stream.Write(bytes); stream.Flush(true); }
            File.Move(temporary, full, overwrite: false);
            created = false;
        }
        finally { if (created && File.Exists(temporary)) File.Delete(temporary); }
    }
}
