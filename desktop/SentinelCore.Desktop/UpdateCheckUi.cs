using System;
using System.Collections.Generic;

namespace SentinelCore.Desktop;

// DESK-18C: apresentacao pura da UI de verificacao de versao, sem
// WPF/rede. Textos honestos: desconhecido nunca vira conclusao de
// versao, descoberta nao oferece acao e resultado expirado some.
internal static class UpdateCheckUi
{
    internal static readonly IReadOnlyList<string> ButtonCaptions =
    [
        "Verificar versao (somente leitura)",
        "Confirmar escopo e verificar",
        "Voltar sem verificar",
        "Cancelar verificacao",
        "Fechar"
    ];

    internal static IReadOnlyList<string> InitialLines() =>
    [
        "Verificacao de versao somente leitura.",
        UpdateCheckPresentation.PublicVersion is null
            ? "Versao publica ainda nao atribuida; a verificacao real esta indisponivel e nenhuma fonte sera consultada."
            : $"Versao instalada declarada: {UpdateCheckPresentation.PublicVersion}.",
        $"Repositorio oficial declarado: {UpdateCatalogue.OfficialRepository}. Fonte deste bloco: fixture declarada, sem rede.",
        "Nenhuma verificacao feita nesta janela ainda. A versao disponivel e desconhecida; nenhuma conclusao e extraida.",
        "Descoberta nao autoriza baixar, instalar, executar ou alterar nada."
    ];

    internal static IReadOnlyList<string> ScopeLines(UpdateChannel channel) =>
    [
        UpdateCheckPresentation.ScopeText(
            UpdateCheckPresentation.PublicVersion, channel),
        "A confirmacao vale por ate 2 minutos, e de uso unico e fica vinculada a esta janela e ao canal escolhido.",
        "Trocar o canal, voltar ou fechar invalida a confirmacao e descarta o resultado exibido.",
        "O resultado e temporario por ate 5 minutos, sem persistencia, exportacao ou envio."
    ];

    internal static IReadOnlyList<string> ResultLines(
        UpdateCheckResult? result, DateTimeOffset now)
    {
        if (result is null || result.CompletedAt > now
            || now - result.CompletedAt > UpdateCheckFlow.ResultRetention)
            return
            [
                "Resultado indisponivel ou expirado e descartado.",
                "Nenhuma conclusao sobre versao e extraida; faca uma nova verificacao se quiser."
            ];
        var lines = new List<string>(UpdateCheckPresentation.Lines(result))
        {
            $"Canal: {(result.Channel == UpdateChannel.Beta ? "beta" : "estavel")}; conclusao da coleta: {result.CompletedAt:O}.",
            "Resultado temporario nesta janela por ate 5 minutos; nada foi baixado, instalado ou alterado."
        };
        return lines;
    }
}
