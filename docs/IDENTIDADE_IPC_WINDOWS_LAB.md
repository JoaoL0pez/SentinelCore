# DESK-04C2B — Identidade Windows entre processos de teste

Estado: implementação em validação; base 3943cc5, C2A integrada. Não é um canal de produção. O objetivo é provar uma troca local fictícia entre pai e filho não elevados do mesmo logon, com evidência do SO, antes de avançar à matriz de isolamento.

## Protocolo de ensaio e limites
O pai reserva a primeira instância de um pipe aleatório e descartável com a DACL e a rejeição remota de C2A. Inicia somente o próprio host de testes com a opção fixa `--ipc-lab-child`, sem shell. O stdin redirecionado fornece 21 bytes: GUID da instância, PID esperado do pai e cenário fechado. Não contém credencial nem comando. O filho não recebe executável, script ou caminho por essa entrada. A confiança do bootstrap é limitada ao contexto do ensaio e ao processo iniciado pelo próprio pai; não é uma prova de origem do binário, nem de integridade contra malware do mesmo usuário.

1. O filho obtém seu token de processo (SID de usuário, SID de logon, sessão não zero e não elevação). Abre handle do processo esperado com consulta limitada/sincronização; confirma PID e sessão do servidor informados pelo pipe, token do processo esperado e liveness antes de qualquer byte de aplicação. O PID não é aceito isoladamente.
2. Envia um byte público de preâmbulo. O pai lê apenas esse byte antes da identificação; verifica PID e sessão de cliente do pipe, handle vivo do filho que iniciou e token primário esperado. Obtém token de identificação do cliente com RunAsClient/OpenThreadToken, exige nível Identification e confere os mesmos atributos. Não executa I/O, callbacks externos, ações ou async no contexto do cliente. Confere ausência de token de thread antes/depois; falha nega troca. Nenhum fallback de identidade.
3. Somente se aceito envia o byte público de confirmação. O filho revalida servidor e envia getStatus v1; o pai revalida PID, handle e token associado à mensagem antes de responder simulated. O framing e a correlação são os de C1/B. Nenhum dado do computador, SID, token, payload ou segredo é impresso. Os bytes públicos não são prova criptográfica nem novo contrato de produção.
4. Uma troca por cenário; pipe e handles descartados, sem reconexão. Limites cooperativos de 15 s (pai), 12 s (filho), 5 s por operação de framing; limite externo do validador permanece 120 s. Em falha, o pai fecha o pipe e espera o filho; finaliza somente o filho de teste que iniciou, caso ainda esteja vivo. Sem listener permanente ou alteração de política.

## Aceite previsto
Oito testes Windows com processo filho real: round-trip simulado; PID esperado de servidor divergente; PID esperado de cliente divergente; sessão esperada divergente; usuário esperado divergente; preâmbulo inválido; desconexão; token anônimo. Nos cenários de PID, usuário e sessão divergentes, altera-se a expectativa de teste, não a conta/sessão real. Exigir saídas específicas, não aceitar timeout ou erro genérico como sucesso. Revisão documental e regressão de 14 regras no Desktop.

## Gate restante — DESK-04C3
Testes reais de outros usuários/logons/sessões, acesso remoto e processos impostores, bootstrap de implantação, confiança de binário e diretórios, e identidade/ACL entre serviço de sessão 0 e usuários interativos permanecem pendentes. Este teste não é prova de isolamento de conta/sessão ou autenticação de serviço/broker. Não ativar runtime, serviço, broker, remediação ou autorização real. Preservar ADR-0007; não elevar nem relaxar proteções para passar os testes.

Referências: [RunAsClient](https://learn.microsoft.com/dotnet/api/system.io.pipes.namedpipeserverstream.runasclient), [Impersonation Levels](https://learn.microsoft.com/en-us/windows/win32/secauthz/impersonation-levels), [ImpersonateNamedPipeClient](https://learn.microsoft.com/en-us/windows/win32/api/namedpipeapi/nf-namedpipeapi-impersonatenamedpipeclient), [Pipe Functions](https://learn.microsoft.com/en-us/windows/win32/ipc/pipe-functions).

## Continuidade
C2B integrada em ed91cf5. A matriz e o harness de C3 estão em docs/MATRIZ_ISOLAMENTO_IPC.md; resultados de outros usuários, logons, sessões, clientes remotos e confiança de implantação ainda pendentes.
