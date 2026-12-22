# DESK-04C2A — Transporte Windows descartável

Estado: validação Windows aprovada em 01/12/2026 (365 testes, incluindo 10 testes reais de pipe); revisão documental e regressão breve aceitas (7/7 critérios); integrada à main em 3943cc5. Base c73c21f; C1 integrada com 352 testes e revisão 7/7. C2 foi subdividida em C2A (transporte dentro do próprio processo de testes) e C2B (prova de identidade entre processos distintos). O gate C2 não está encerrado.

## Escopo e configuração
- Execute somente em estação de desenvolvimento autorizada, sessão interativa Windows não elevada. O teste verifica TokenElevation, TokenSessionId e TokenLogonSid pelo SO; falha se indisponíveis ou inadequados. Não imprime SIDs ou tokens. SessionId não zero é condição necessária, não prova isolada do tipo de logon interativo.
- Pipe local de nome aleatório descartável; primeira instância obrigatória, máximo de uma instância, modo de byte bloqueante com I/O overlapped, PIPE_REJECT_REMOTE_CLIENTS configurado. Nome aleatório não é credencial. DACL protegida com ACE para SID de logon obtido pelo SO; sem grupos amplos. Direitos de cliente explícitos para dados, atributos, READ_CONTROL e SYNCHRONIZE, sem FILE_APPEND_DATA/FILE_CREATE_PIPE_INSTANCE. O cliente solicita SECURITY_IDENTIFICATION, sem impersonação efetiva. Não há garantia contra processos hostis com acesso ao token/processo do mesmo usuário ou ao proprietário da DACL.
- Handles não herdáveis e descartados após cada cenário; sem repetição automática ou reconexão. Nenhuma porta TCP, serviço, broker, listener permanente, integração WPF/Core de produção, leitura de dados reais ou comando. A implementação reside apenas em SentinelCore.ReadTests.
- As duas pontas pertencem ao mesmo processo. Antes de transmitir dados de aplicação, GetNamedPipeClientProcessId e GetNamedPipeServerProcessId devem corresponder ao PID atual. Isso verifica os endpoints do ensaio, não autentica processos distintos, nem prova integridade do binário. A DACL usa evidência do token do processo de teste, não do cliente remoto. A espera de conexão usa cancelamento de 5 s; codec C1 usa prazo cooperativo de 5 s por chamada; não é garantia de tempo total de sessão. Ao falhar, descartar a conexão. Não imprimir conteúdo de mensagens ou identidade.

## Aceite previsto
Dez verificações: token interativo sem elevação, colisão da primeira instância, negação de GENERIC_WRITE, PIDs locais, round-trip de getStatus com resposta simulated, comprimento inválido antes do payload, truncamento após desconexão, correlação incorreta, cancelamento de conexão, cancelamento de leitura. A validação automatizada deve exigir 80 testes C# e todos os grupos anteriores. Revisão documental e regressão de 14 regras no Desktop.

## Gate C2B pendente
Provar servidor/cliente em processos distintos com bootstrap confiável, identidade real de ambos vinculada à instância e token, proteção contra processo impostor, política de sessão/logon, falha de identidade/impersonação e testes de ACL entre usuários, sessões e de acesso remoto em laboratório autorizado. O modo de rejeição remota está configurado, mas não se tentou conexão remota neste incremento. Não usar este ensaio como transporte de produção. Não habilitar serviço, broker, autorização ou ações privilegiadas.

## Referências
Microsoft Learn: [CreateNamedPipeW](https://learn.microsoft.com/en-us/windows/win32/api/namedpipeapi/nf-namedpipeapi-createnamedpipew), [Named Pipe Security and Access Rights](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights), [TOKEN_INFORMATION_CLASS](https://learn.microsoft.com/en-us/windows/win32/api/winnt/ne-winnt-token_information_class), [CreateFileW](https://learn.microsoft.com/en-us/windows/win32/api/fileapi/nf-fileapi-createfilew), [GetNamedPipeClientProcessId](https://learn.microsoft.com/en-us/windows/win32/api/winbase/nf-winbase-getnamedpipeclientprocessid).

## Continuidade
C2B adiciona laboratório entre processos do mesmo logon; não é autenticação de produção. C3 preserva os testes reais de isolamento e os gates restantes. Ver docs/IDENTIDADE_IPC_WINDOWS_LAB.md.
