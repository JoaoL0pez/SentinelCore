using System;
using System.Linq;

namespace SentinelCore.Desktop;

// AUD-71: estado principal de protecao calculado pelo host, nunca pelo
// renderer. "Protegido" somente quando todos os sinais ja coletados
// concordam: Central de Seguranca (WSC, categoria antivirus) em estado
// bom E Defender em modo Normal com todos os indicadores ativos e
// idades dentro dos limiares declarados da vistoria (SEC-010..012).
// Qualquer sinal adverso conhecido => AtencaoNecessaria. Qualquer sinal
// desconhecido (ausente, expirado, modo passivo sem principal
// confirmado, indicador ou idade nao confirmados) => Desconhecido
// explicito. Ausencia de dado nunca e Protegido. Isto nao e antivirus
// completo, nao substitui o Defender nem o antivirus principal e nao
// comprova ausencia de ameacas; e somente a leitura honesta dos sinais
// ja coletados, sem nova coleta, escrita, processo ou rede.
internal enum ProtectionState
{
    Protegido,
    AtencaoNecessaria,
    Desconhecido,
}

internal static class ProtectionStateEvaluator
{
    private static readonly string[] PassiveModes =
        ["Passive Mode", "EDR Block Mode", "SxS Passive Mode"];

    // Nome fechado enviado ao renderer; a pagina so exibe, nunca deriva
    // "Protegido" de um sinal isolado.
    internal static string WireName(ProtectionState state) => state switch
    {
        ProtectionState.Protegido => "protegido",
        ProtectionState.AtencaoNecessaria => "atencao",
        _ => "desconhecido",
    };

    internal static ProtectionState Evaluate(
        int? wscAntivirusHealth, DefenderSnapshot? defender, DateTimeOffset agora)
    {
        bool adverse = false;
        bool unknown = false;

        // WSC: 0 bom, 2 ruim, 3 suspenso; qualquer outro valor (incl.
        // NOTMONITORED e ausencia) e desconhecido, nunca bom.
        if (wscAntivirusHealth is 2 or 3) adverse = true;
        else if (wscAntivirusHealth is not 0) unknown = true;

        // Defender: snapshot ausente, expirado ou do futuro nao e
        // estado atual (mesma validade curta da vistoria).
        bool fresh = defender is not null
            && defender.ColetaUtc <= agora
            && agora - defender.ColetaUtc <= SecurityInspectionBuilder.MaxSnapshotAge;
        if (!fresh)
        {
            unknown = true;
        }
        else if (defender!.Modo == "Normal")
        {
            foreach (bool? flag in new bool?[]
                { defender.Servico, defender.Antivirus, defender.TempoReal, defender.Adulteracao })
            {
                if (flag is false) adverse = true;
                else if (flag is null) unknown = true;
            }
            void Age(uint? days, uint threshold)
            {
                if (days is null) unknown = true;
                else if (days.Value > threshold) adverse = true;
            }
            Age(defender.IdadeAssinaturaDias, SecurityInspectionBuilder.SignatureAttentionDays);
            Age(defender.IdadeVerificacaoRapidaDias, SecurityInspectionBuilder.QuickScanAttentionDays);
            Age(defender.IdadeVerificacaoCompletaDias, SecurityInspectionBuilder.FullScanAttentionDays);
        }
        else if (defender.Modo is not null && PassiveModes.Contains(defender.Modo))
        {
            // Modo passivo pode ser legitimo com outro antivirus
            // principal, mas esse contexto nao foi confirmado: contexto
            // desconhecido honesto; indicadores do Defender nao sao
            // avaliados nem promovem o estado.
            unknown = true;
        }
        else
        {
            unknown = true;
        }

        return adverse ? ProtectionState.AtencaoNecessaria
            : unknown ? ProtectionState.Desconhecido
            : ProtectionState.Protegido;
    }
}
