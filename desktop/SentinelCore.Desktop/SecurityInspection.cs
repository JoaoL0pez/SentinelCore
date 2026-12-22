using System;
using System.Collections.Generic;
using System.Linq;

namespace SentinelCore.Desktop;

// DESK-17A: modelo fechado de vistoria de seguranca SOMENTE LEITURA.
// Consolida snapshots ja existentes (Defender, WSC, BitLocker, UAC) sem
// nova coleta: nenhuma escrita, nenhum processo, nenhuma rede, nenhuma
// verificacao iniciada, nenhuma acao sobre ameaca. Junto com o Defender
// ou antivirus principal, nunca no lugar: este modelo nao detecta nada
// por conta propria. Taxonomia fechada ok/atencao/desconhecido/
// indisponivel; ausencia de dado nunca e ok e desconhecido nunca vira
// saudavel. Sem pontuacao, sem percentual e sem veredito global.
internal sealed record SecurityInspectionInput(
    DefenderSnapshot? Defender,
    SecuritySample? Security,
    bool? UacConfigured,
    DateTimeOffset? UacColetaUtc,
    string[] FontesConsultadas);

internal sealed record SecurityInspectionFinding(
    string Id, string Titulo, string Estado, string Fonte,
    DateTimeOffset? ColetaUtc, string Motivo, string Orientacao);

internal sealed record SecurityInspectionCounts(
    int Ok, int Atencao, int Desconhecido, int Indisponivel);

internal sealed record SecurityInspection(
    int Schema,
    DateTimeOffset AvaliadoEm,
    string Cobertura,
    string[] FontesConsultadas,
    SecurityInspectionFinding[] Achados,
    SecurityInspectionCounts Contagens,
    string Declaracao);

internal static class SecurityInspectionBuilder
{
    // Limiares sao escolhas de produto declaradas e revisadas, nao fatos
    // do Windows: idade acima do limiar gera atencao, nunca diagnostico.
    internal const uint SignatureAttentionDays = 7;
    internal const uint QuickScanAttentionDays = 14;
    internal const uint FullScanAttentionDays = 30;
    // Validade curta: snapshot velho ou do futuro nao e estado atual.
    internal static readonly TimeSpan MaxSnapshotAge = TimeSpan.FromMinutes(5);

    internal const string Declaration =
        "Vistoria somente leitura complementar ao Defender ou antivirus principal; " +
        "nao substitui a verificacao do antivirus e nao comprova ausencia de ameacas.";

    private static readonly string[] KnownSources =
        ["defender", "wsc", "bitlocker", "uac"];

    private static readonly string[] PassiveModes =
        ["Passive Mode", "EDR Block Mode", "SxS Passive Mode"];

    internal static SecurityInspection Build(SecurityInspectionInput input, DateTimeOffset agora)
    {
        var consulted = new HashSet<string>(input.FontesConsultadas, StringComparer.Ordinal);
        var findings = new List<SecurityInspectionFinding>();

        bool Fresh(DateTimeOffset? coleta) =>
            coleta is not null && coleta.Value <= agora && agora - coleta.Value <= MaxSnapshotAge;

        SecurityInspectionFinding Finding(string id, string title, string state, string source,
            DateTimeOffset? coleta, string reason, string guidance) =>
            new(id, title, state, source, coleta, reason, guidance);

        // Fonte nao consultada: indisponivel. Consultada sem dado ou com
        // snapshot expirado: desconhecido. Nunca ok por ausencia.
        string MissingState(string source) =>
            consulted.Contains(source) ? "desconhecido" : "indisponivel";
        string MissingReason(string source, bool present, DateTimeOffset? coleta) =>
            !consulted.Contains(source) ? "fonte-nao-consultada"
            : !present ? "sem-dado-na-fonte"
            : !Fresh(coleta) ? "snapshot-expirado"
            : "sem-dado-na-fonte";

        // SEC-001 UAC (EnableLUA configurado, nao estado efetivo).
        {
            var coleta = input.UacColetaUtc;
            bool usable = consulted.Contains("uac") && input.UacConfigured is not null && Fresh(coleta);
            findings.Add(usable
                ? Finding("SEC-001", "UAC — configuracao EnableLUA",
                    input.UacConfigured!.Value ? "ok" : "atencao", "uac", coleta,
                    input.UacConfigured.Value ? "configurado-ativo" : "configurado-inativo",
                    input.UacConfigured.Value
                        ? "Configuracao ativa nesta amostra; nao comprova o estado efetivo do UAC."
                        : "Revise a configuracao com o administrador; nao altere a politica.")
                : Finding("SEC-001", "UAC — configuracao EnableLUA",
                    MissingState("uac"), "uac", coleta,
                    MissingReason("uac", input.UacConfigured is not null, coleta),
                    "Nao foi possivel confirmar esta configuracao; consulte o administrador."));
        }

        // SEC-002/003 WSC e SEC-004 BitLocker, sem inferencia causal e
        // sem identificar o antivirus principal.
        var sec = input.Security;
        var secColeta = sec?.ColetaUtc;
        bool secUsable = consulted.Contains("wsc") && sec is not null && Fresh(secColeta);
        SecurityInspectionFinding Wsc(string id, string title, int? health)
        {
            if (!secUsable || health is null)
                return Finding(id, title, MissingState("wsc"), "wsc", secColeta,
                    MissingReason("wsc", sec is not null && health is not null, secColeta),
                    "A Central de Seguranca nao confirmou o estado desta categoria; consulte o administrador.");
            return health switch
            {
                0 => Finding(id, title, "ok", "wsc", secColeta, "wsc-bom",
                    "Estado bom informado nesta categoria; nao comprova cobertura integral."),
                2 => Finding(id, title, "atencao", "wsc", secColeta, "wsc-ruim",
                    "Revise o estado na Seguranca do Windows e a politica corporativa; nao altere protecoes automaticamente."),
                3 => Finding(id, title, "atencao", "wsc", secColeta, "wsc-suspenso",
                    "Confirme o motivo da suspensao com o administrador; nao altere a politica."),
                _ => Finding(id, title, "desconhecido", "wsc", secColeta, "wsc-estado-inesperado",
                    "Estado nao reconhecido nesta categoria; consulte o administrador.")
            };
        }
        findings.Add(Wsc("SEC-002", "Antivirus — Central de Seguranca", sec?.Antivirus));
        findings.Add(Wsc("SEC-003", "Firewall — Central de Seguranca", sec?.Firewall));
        {
            bool usable = consulted.Contains("bitlocker") && sec?.BitLocker is not null && Fresh(secColeta);
            findings.Add(usable
                ? Finding("SEC-004", "BitLocker — volume do sistema",
                    sec!.BitLocker!.Value ? "ok" : "atencao", "bitlocker", secColeta,
                    sec.BitLocker.Value ? "protecao-ativa-informada" : "protecao-inativa-informada",
                    sec.BitLocker.Value
                        ? "Protecao informada para o volume do sistema nesta amostra; nao avalia outros volumes nem custodia de chaves."
                        : "Revise com o administrador: protecao inativa pode indicar suspensao ou criptografia incompleta. Nao altere o BitLocker.")
                : Finding("SEC-004", "BitLocker — volume do sistema",
                    MissingState("bitlocker"), "bitlocker", secColeta,
                    sec?.BitLockerReason is not null && consulted.Contains("bitlocker")
                        ? sec.BitLockerReason
                        : MissingReason("bitlocker", sec?.BitLocker is not null, secColeta),
                    "Estado nao confirmado; nao presuma falta de criptografia."));
        }

        // SEC-005..012 Defender. Modo passivo pode ser legitimo (outro
        // antivirus principal), mas sem confirmar esse principal nao e
        // ok: contexto desconhecido honesto, nao falha automatica nem
        // saudavel; flags e idades do Defender nao sao avaliadas.
        var def = input.Defender;
        var defColeta = def?.ColetaUtc;
        bool defUsable = consulted.Contains("defender") && def is not null && Fresh(defColeta);
        bool passive = defUsable && def!.Modo is not null && PassiveModes.Contains(def.Modo);
        bool normal = defUsable && def!.Modo == "Normal";

        SecurityInspectionFinding DefenderMissing(string id, string title) =>
            Finding(id, title, MissingState("defender"), "defender", defColeta,
                MissingReason("defender", def is not null, defColeta),
                "Nao foi possivel confirmar este item do Defender; revise na Seguranca do Windows.");

        findings.Add(!defUsable
            ? DefenderMissing("SEC-005", "Defender — modo de execucao")
            : normal
                ? Finding("SEC-005", "Defender — modo de execucao", "ok", "defender", defColeta,
                    "modo-normal", "Modo normal informado nesta amostra; nao comprova cobertura integral.")
                : passive
                    ? Finding("SEC-005", "Defender — modo de execucao", "desconhecido", "defender", defColeta,
                        "modo-passivo-contexto-nao-confirmado",
                        "Modo passivo pode ser legitimo com outro antivirus principal, mas esse contexto nao foi confirmado; confirme qual e o antivirus principal na Seguranca do Windows.")
                    : Finding("SEC-005", "Defender — modo de execucao", "desconhecido", "defender", defColeta,
                        "modo-desconhecido", "Modo nao confirmado; consulte o administrador."));

        SecurityInspectionFinding Flag(string id, string title, bool? value,
            string okReason, string attentionReason, string attentionGuidance)
        {
            if (!defUsable) return DefenderMissing(id, title);
            if (passive)
                return Finding(id, title, "desconhecido", "defender", defColeta,
                    "nao-avaliado-modo-passivo",
                    "Item do Defender nao avaliado em modo passivo; avalie o antivirus principal.");
            if (!normal || value is null)
                return Finding(id, title, "desconhecido", "defender", defColeta,
                    normal ? "sem-dado-na-fonte" : "modo-desconhecido",
                    "Nao foi possivel confirmar este item; revise na Seguranca do Windows.");
            return Finding(id, title, value.Value ? "ok" : "atencao", "defender", defColeta,
                value.Value ? okReason : attentionReason,
                value.Value
                    ? "Informado ativo nesta amostra; nao comprova cobertura integral."
                    : attentionGuidance);
        }

        findings.Add(Flag("SEC-006", "Defender — servico", def?.Servico,
            "servico-ativo", "servico-inativo",
            "Revise o servico na Seguranca do Windows com o administrador; nao altere protecoes automaticamente."));
        findings.Add(Flag("SEC-007", "Defender — antivirus", def?.Antivirus,
            "antivirus-ativo", "antivirus-inativo",
            "Revise na Seguranca do Windows com o administrador; nao altere protecoes automaticamente."));
        findings.Add(Flag("SEC-008", "Defender — tempo real", def?.TempoReal,
            "tempo-real-ativo", "tempo-real-inativo",
            "Revise na Seguranca do Windows com o administrador; nao altere protecoes automaticamente."));
        findings.Add(Flag("SEC-009", "Defender — protecao contra adulteracao", def?.Adulteracao,
            "adulteracao-ativa", "adulteracao-inativa",
            "Revise na Seguranca do Windows com o administrador; nao altere protecoes automaticamente."));

        SecurityInspectionFinding Age(string id, string title, uint? days, uint threshold,
            string okReason, string attentionReason)
        {
            if (!defUsable) return DefenderMissing(id, title);
            if (passive)
                return Finding(id, title, "desconhecido", "defender", defColeta,
                    "nao-avaliado-modo-passivo",
                    "Idade do Defender nao avaliada em modo passivo; avalie o antivirus principal.");
            if (!normal || days is null)
                return Finding(id, title, "desconhecido", "defender", defColeta,
                    normal ? "idade-desconhecida" : "modo-desconhecido",
                    "Idade nao confirmada; nunca presuma atualizacao recente.");
            bool attention = days.Value > threshold;
            return Finding(id, title, attention ? "atencao" : "ok", "defender", defColeta,
                attention ? attentionReason : okReason,
                attention
                    ? $"Idade de {days.Value} dia(s), acima do limiar declarado de {threshold} dia(s); revise na Seguranca do Windows."
                    : $"Idade de {days.Value} dia(s), dentro do limiar declarado de {threshold} dia(s); nao comprova cobertura integral.");
        }

        findings.Add(Age("SEC-010", "Defender — idade da assinatura",
            def?.IdadeAssinaturaDias, SignatureAttentionDays,
            "assinatura-dentro-do-limiar", "assinatura-acima-do-limiar"));
        findings.Add(Age("SEC-011", "Defender — idade da verificacao rapida",
            def?.IdadeVerificacaoRapidaDias, QuickScanAttentionDays,
            "verificacao-rapida-dentro-do-limiar", "verificacao-rapida-acima-do-limiar"));
        findings.Add(Age("SEC-012", "Defender — idade da verificacao completa",
            def?.IdadeVerificacaoCompletaDias, FullScanAttentionDays,
            "verificacao-completa-dentro-do-limiar", "verificacao-completa-acima-do-limiar"));

        // Cobertura derivada das fontes realmente consultadas e frescas
        // com dado utilizavel; fonte declarada sem dado nao completa.
        bool SourceCovered(string source) => source switch
        {
            "defender" => defUsable,
            "wsc" => secUsable && (sec!.Antivirus is not null || sec.Firewall is not null),
            "bitlocker" => consulted.Contains("bitlocker") && sec?.BitLocker is not null && Fresh(secColeta),
            "uac" => consulted.Contains("uac") && input.UacConfigured is not null && Fresh(input.UacColetaUtc),
            _ => false
        };
        int covered = KnownSources.Count(SourceCovered);
        var counts = new SecurityInspectionCounts(
            findings.Count(f => f.Estado == "ok"),
            findings.Count(f => f.Estado == "atencao"),
            findings.Count(f => f.Estado == "desconhecido"),
            findings.Count(f => f.Estado == "indisponivel"));
        // Completa exige todas as fontes cobertas E nenhum achado
        // desconhecido/indisponivel: fonte fresca com dado parcial ou
        // item nao avaliado (ex.: modo passivo) e cobertura parcial.
        // Atencao conhecida nao reduz cobertura.
        string coverage = covered == 0 ? "indisponivel"
            : covered == KnownSources.Length
                && counts.Desconhecido == 0 && counts.Indisponivel == 0
                ? "completa" : "parcial";

        return new(1, agora, coverage,
            KnownSources.Where(consulted.Contains).ToArray(),
            findings.ToArray(), counts, Declaration);
    }
}
