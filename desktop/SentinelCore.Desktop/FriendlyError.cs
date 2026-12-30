using System.IO;
using System.Net.Http;

namespace SentinelCore.Desktop;

// AUD-76 (DESK-67): erro para o usuario nunca e o texto cru da
// excecao (a mensagem crua traz caminho, jargao .NET e detalhe interno).
// A superficie mostra causa provavel + proximo passo, por categoria
// fechada da excecao; o texto original nao e exibido nem embutido.
internal static class FriendlyError
{
    internal static string Describe(Exception ex) => ex switch
    {
        OperationCanceledException =>
            "A operação foi cancelada. Tente novamente quando quiser.",
        HttpRequestException =>
            "Não foi possível falar com o serviço oficial agora. " +
            "Confira a conexão com a internet e tente novamente.",
        TimeoutException =>
            "A operação demorou demais e foi interrompida. " +
            "Confira a conexão e tente novamente.",
        UnauthorizedAccessException =>
            "O Windows não permitiu o acesso necessário. Feche o " +
            "programa que possa estar usando o arquivo e tente " +
            "novamente, sem executar como administrador.",
        IOException =>
            "Um arquivo ou pasta necessário não pôde ser lido ou " +
            "gravado. Confira o espaço livre e se outro programa " +
            "está usando o arquivo, e tente novamente.",
        _ =>
            "Algo inesperado aconteceu nesta etapa. Feche e reabra " +
            "o SentinelCore e tente novamente; se repetir, anote " +
            "o que você estava fazendo."
    };
}
