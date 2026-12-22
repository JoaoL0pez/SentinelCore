using SentinelCore.Desktop;

namespace SentinelCore.ReadTests;

internal static class SecurityInspectionTests
{
    internal static void Run()
    {
        int n = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new Exception("FAIL: " + label);
            Console.WriteLine($"PASS: {++n:00}/19 {label}");
        }
        var now = DateTimeOffset.UtcNow;
        DefenderSnapshot Def(string? modo = "Normal", bool? servico = true, bool? av = true,
            bool? tempoReal = true, bool? adulteracao = true, uint? assinatura = 1,
            uint? rapida = 2, uint? completa = 10, DateTimeOffset? coleta = null) =>
            new(1, coleta ?? now, modo, servico, av, tempoReal, adulteracao,
                "1.0.0.0", assinatura, now, "1.0.0.0", "1.0.0.0", rapida, completa);
        SecurityInspectionInput Input(DefenderSnapshot? def = null, SecuritySample? sec = null,
            bool? uac = true, DateTimeOffset? uacColeta = null, string[]? fontes = null) =>
            new(def ?? Def(), sec ?? new SecuritySample(now, 0, 0, true),
                uac, uacColeta ?? now, fontes ?? ["defender", "wsc", "bitlocker", "uac"]);
        SecurityInspectionFinding Item(SecurityInspection r, string id) =>
            r.Achados.Single(a => a.Id == id);

        var ok = SecurityInspectionBuilder.Build(Input(), now);
        Check(ok.Cobertura == "completa" && ok.Achados.Length == 12
            && ok.Achados.All(a => a.Estado == "ok")
            && ok.Contagens == new SecurityInspectionCounts(12, 0, 0, 0),
            "inspection complete coverage twelve stable findings ok");
        Check(ok.Achados.Select(a => a.Id).SequenceEqual(
                Enumerable.Range(1, 12).Select(i => $"SEC-{i:000}"))
            && ok.Achados.All(a => a.Fonte.Length > 0 && a.ColetaUtc is not null && a.Motivo.Length > 0),
            "stable ids source collection time and reason on every finding");
        Check(!ok.Declaracao.Contains("limpo") && !ok.Declaracao.Contains("protegido")
            && ok.Declaracao.Contains("somente leitura") && ok.Declaracao.Contains("nao substitui"),
            "declaration read only complementary no clean verdict");
        var ages = SecurityInspectionBuilder.Build(Input(Def(assinatura: 8, rapida: 15, completa: 31)), now);
        Check(Item(ages, "SEC-010").Estado == "atencao" && Item(ages, "SEC-011").Estado == "atencao"
            && Item(ages, "SEC-012").Estado == "atencao"
            && Item(ages, "SEC-010").Orientacao.Contains("limiar declarado de 7"),
            "declared age thresholds attention above limit");
        var edge = SecurityInspectionBuilder.Build(Input(Def(assinatura: 7, rapida: 14, completa: 30)), now);
        Check(Item(edge, "SEC-010").Estado == "ok" && Item(edge, "SEC-011").Estado == "ok"
            && Item(edge, "SEC-012").Estado == "ok",
            "age exactly at declared threshold still ok");
        var unknownAge = SecurityInspectionBuilder.Build(
            Input(Def(assinatura: null, rapida: null, completa: null)), now);
        Check(new[] { "SEC-010", "SEC-011", "SEC-012" }
                .All(id => Item(unknownAge, id) is { Estado: "desconhecido", Motivo: "idade-desconhecida" }),
            "unknown age never ok");
        var flags = SecurityInspectionBuilder.Build(
            Input(Def(servico: false, av: false, tempoReal: false, adulteracao: false)), now);
        Check(new[] { "SEC-006", "SEC-007", "SEC-008", "SEC-009" }
                .All(id => Item(flags, id).Estado == "atencao"),
            "defender flags off attention in normal mode");
        var passive = SecurityInspectionBuilder.Build(
            Input(Def(modo: "Passive Mode", servico: false, tempoReal: false, assinatura: 90)), now);
        Check(Item(passive, "SEC-005") is { Estado: "desconhecido", Motivo: "modo-passivo-contexto-nao-confirmado" }
            && new[] { "SEC-006", "SEC-008", "SEC-010" }
                .All(id => Item(passive, id) is { Estado: "desconhecido", Motivo: "nao-avaliado-modo-passivo" }),
            "passive mode unknown context flags not evaluated");
        var edr = SecurityInspectionBuilder.Build(Input(Def(modo: "EDR Block Mode")), now);
        Check(Item(edr, "SEC-005") is { Estado: "desconhecido", Motivo: "modo-passivo-contexto-nao-confirmado" },
            "edr block mode unknown context not ok not failure");
        var unknownMode = SecurityInspectionBuilder.Build(Input(Def(modo: null)), now);
        Check(Item(unknownMode, "SEC-005").Estado == "desconhecido"
            && Item(unknownMode, "SEC-008").Estado == "desconhecido",
            "unknown mode unknown never healthy");
        var wsc = SecurityInspectionBuilder.Build(
            Input(sec: new SecuritySample(now, 2, 3, false)), now);
        Check(Item(wsc, "SEC-002").Motivo == "wsc-ruim" && Item(wsc, "SEC-003").Motivo == "wsc-suspenso"
            && Item(wsc, "SEC-004").Estado == "atencao",
            "wsc bad suspended and bitlocker off attention");
        var wscUnknown = SecurityInspectionBuilder.Build(
            Input(sec: new SecuritySample(now, null, 99, null, "acesso_negado")), now);
        Check(Item(wscUnknown, "SEC-002").Estado == "desconhecido"
            && Item(wscUnknown, "SEC-003").Motivo == "wsc-estado-inesperado"
            && Item(wscUnknown, "SEC-004").Motivo == "acesso_negado",
            "wsc unknown unexpected bitlocker denied explicit");
        var uacOff = SecurityInspectionBuilder.Build(Input(uac: false), now);
        Check(Item(uacOff, "SEC-001") is { Estado: "atencao", Motivo: "configurado-inativo" },
            "uac configured inactive attention");
        var none = SecurityInspectionBuilder.Build(
            new SecurityInspectionInput(null, null, null, null, []), now);
        Check(none.Cobertura == "indisponivel"
            && none.Achados.All(a => a.Estado == "indisponivel")
            && none.Contagens == new SecurityInspectionCounts(0, 0, 0, 12),
            "no sources consulted unavailable coverage never ok");
        var partial = SecurityInspectionBuilder.Build(Input(fontes: ["defender"]), now);
        Check(partial.Cobertura == "parcial"
            && Item(partial, "SEC-001").Estado == "indisponivel"
            && Item(partial, "SEC-005").Estado == "ok",
            "partial coverage unconsulted sources unavailable");
        var stale = SecurityInspectionBuilder.Build(
            Input(Def(coleta: now.AddMinutes(-6))), now);
        Check(Item(stale, "SEC-005") is { Estado: "desconhecido", Motivo: "snapshot-expirado" }
            && stale.Cobertura == "parcial"
            && stale.Contagens.Ok + stale.Contagens.Atencao
                + stale.Contagens.Desconhecido + stale.Contagens.Indisponivel == 12,
            "stale snapshot unknown counts reconciled");
        Check(passive.Cobertura == "parcial" && passive.Contagens.Ok == 4
            && passive.Contagens.Desconhecido == 8,
            "passive sec005 unknown never ok coverage partial");
        var unknownFinding = SecurityInspectionBuilder.Build(
            Input(sec: new SecuritySample(now, null, 0, true)), now);
        Check(unknownAge.Cobertura == "parcial" && unknownFinding.Cobertura == "parcial"
            && unknownMode.Cobertura == "parcial" && wscUnknown.Cobertura == "parcial",
            "any unknown finding coverage never complete");
        var attentionOnly = SecurityInspectionBuilder.Build(
            Input(Def(assinatura: 8), sec: new SecuritySample(now, 2, 0, false), uac: false), now);
        Check(attentionOnly.Cobertura == "completa"
            && attentionOnly.Contagens.Desconhecido == 0
            && attentionOnly.Contagens.Indisponivel == 0
            && attentionOnly.Contagens.Atencao > 0,
            "known attention only still complete coverage");
        Console.WriteLine("DESK-17A security inspection model: 19 tests passed.");
    }
}
