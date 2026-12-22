# SentinelCore — contrato IPC v1 (DESK-04B)

Estado: implementação em memória, validação Windows aprovada e revisão do mantenedor aceita em 01/12/2026; integrada à main em ae93656. Complementa ADR-0007; não cria endpoints, não altera o runtime.

## Escopo e limites
Core é uma biblioteca .NET 10 sem dependências externas. Nesta etapa apenas `SentinelCore.ReadTests` a referencia; não há integração WPF, serviço, broker, named pipe, HTTP, autenticação real, autorização ou remediação. O simulador não consulta o computador. O identificador de correlação não é credencial. Não transmitir mensagens a processos reais até aprovação dos controles de DESK-04C.

## Framing v1
Um frame contém exatamente quatro bytes de comprimento uint32 little-endian (não inclui o cabeçalho), seguidos de 1 a 4096 bytes de JSON UTF-8 válido. O decodificador recebe um frame completo em memória, confere comprimento antes de analisar o JSON e rejeita truncamento, sobra, concatenação e comprimento fora da faixa. O teto de 4096 bytes é provisório para o contrato mínimo; ampliar exige revisão de versão, limites e testes. O futuro leitor de stream deverá validar o cabeçalho antes de alocar o payload, ler exatamente o comprimento declarado, limitar tempo e conexões e fechar o canal em caso de framing inválido. Este incremento não implementa o leitor de stream.

## Solicitação
Campos obrigatórios exatos (nomes sensíveis a maiúsculas/minúsculas). `version` deve ser o inteiro JSON 1, `kind` deve ser `request`, `requestId` deve ser UUID não vazio no formato D canônico minúsculo, `operation` deve ser um dos valores listados. Ordem de propriedades irrelevante. Não há campo de parâmetros, SID, caminho, script ou comando.

```json
{"version":1,"kind":"request","requestId":"f2bcac47-90bd-4cf7-8418-3e1c23456789","operation":"getStatus"}
```

| Operação | Finalidade futura | Resultado nesta etapa |
|---|---|---|
| getStatus | Solicitar estado de leitura | Apenas resposta simulada |
| getCapabilities | Solicitar capacidades de leitura | Apenas resposta simulada |

Não há dados de diagnóstico ou lista real de capacidades na resposta v1 deste incremento. Nenhuma operação administrativa é definida.

## Resposta
Acrescenta apenas `status` ao envelope; `kind` passa a `response`. Operação e requestId devem corresponder à solicitação esperada. A resposta de fixture é sempre `simulated`, nunca apresentada como coleta real.

```json
{"version":1,"kind":"response","requestId":"f2bcac47-90bd-4cf7-8418-3e1c23456789","operation":"getStatus","status":"simulated"}
```

Estados fechados: `simulated` (fixture), `unavailable`, `cancelled` e `rejected` (reservados para respostas explícitas do protocolo; sem implementação de autorização ou transporte). Nenhum texto arbitrário, stack trace ou dado pessoal. Não existe estado de sucesso de remediação.

## Validação
Rejeitar campo ausente, extra, duplicado (inclusive após decodificação de escape JSON), versão, tipo, operação, status e ID inválidos; não aceitar comentário, vírgula final, JSON malformado, UTF-8 inválido ou múltiplos documentos. Profundidade máxima do parser: quatro. Em falha de decode retornar false e referência nula, sem ecoar conteúdo recebido. Codificação de objeto inválido lança ArgumentException. Cancelamento cooperativo do processamento em memória usa CancellationToken e lança OperationCanceledException, sem construir uma resposta de sucesso. Um frame inválido não vira autorização ou chamada. A comparação de correlação valida ID e operação, não autentica remetente, não gerencia sessão e não impede replay.

## Gates seguintes
DESK-04C valida transporte local, identidade mútua, DACL, sessão e rejeição de clientes remotos; DESK-04D autorização, parâmetros, expiração, replay e revogação; DESK-04E auditoria, concorrência, desconexão, limites operacionais e testes negativos. O contrato poderá evoluir após esses testes. Não habilitar operações reais sem gates e autorização de laboratório.

## Complemento DESK-04C1
O codec `IpcFrameStream` lê um frame por chamada em stream e valida o comprimento antes de alocar payload; frames sucessivos são mensagens distintas, não uma autorização para processá-los. Escritas são tipadas e a leitura da resposta exige correlação. Prazo cooperativo de 5 s por chamada, não garantia de interrupção de stream que ignore cancelamento. Em qualquer erro, o futuro transporte deve descartar o canal sem tentar ressincronizar. C1 usa exclusivamente memória e evidência sintética; C2 ainda deve provar identidade mútua, DACL, sessão e rejeição remota antes de qualquer conexão real. Ver `docs/IDENTIDADE_IPC_LAB.md`.

## Complemento DESK-04C2A (validado em laboratório; integrado em 3943cc5)
O projeto de testes utiliza o codec v1 com um pipe Windows real, apenas entre duas pontas do mesmo processo e mensagens fictícias. A prova de identidade de processos distintos e os gates de autorização permanecem pendentes; ver docs/TRANSPORTE_IPC_LAB.md. Não há ligação ao Desktop.

## Complemento DESK-04C2B
O codec v1 continua inalterado. O teste usa um byte público de preâmbulo e outro de aceite antes de uma única solicitação fictícia; não são credenciais nem parte do framing v1. Bootstrap por stdin do filho, prova de identidade Windows restrita ao mesmo logon, nenhuma autorização de produção. Ver docs/IDENTIDADE_IPC_WINDOWS_LAB.md.

## SVC-03C/05I/01F — composição do serviço de leitura (candidato)

O contrato v1 permanece inalterado. O adaptador `ServiceReadChannelLab` valida a evidência fictícia antes da leitura do stream e usa o codec com prazo cooperativo de cinco segundos para uma única troca. GetStatus retorna envelope Simulated quando há uma amostra aceita com leitura, ou Unavailable caso contrário. A observação tipada existe apenas no retorno local do teste; nunca é incluída no frame. GetCapabilities continua fictício. Não há autenticação real, identidade obtida do Windows, canal de produção, dados de usuário, comandos ou transporte de métricas.
