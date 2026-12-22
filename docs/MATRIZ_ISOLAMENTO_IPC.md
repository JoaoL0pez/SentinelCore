# DESK-04C3 — Matriz de isolamento IPC (laboratório)

Base ed91cf5; C2B integrada com 376 testes e revisão 7/7. Esta entrega acrescenta sondas descartáveis de acesso e testes negativos de processos distintos. A matriz manual foi executada e confirmada pelo mantenedor em 01/12/2026; a confiança de implantação permanece pendente. Não é um canal de produção e não encerra o gate DESK-04C por compilação ou aprovação automatizada.

## Ambiente e preparação
Somente VMs/estações de laboratório autorizadas, contas de teste sem elevação, em sessão interativa. Não usar PAs de operação, dados de clientes ou credenciais de produção. Não criar exceções de firewall, SMB, GPO, SAC, RDP, DACL ou UAC para conseguir executar a matriz. Se um cenário não estiver disponível, registrar bloqueado/não executado e o motivo; não marcar aprovado por inferência. Os testes automáticos não efetuam conexão remota; apenas validam a sintaxe do alvo e os processos locais. C3 não instala serviços nem altera a interface.

Na raiz do repositório, após validação técnica, use o executável do projeto de testes (não o Desktop). Se necessário, em terminal não elevado:

```powershell
dotnet build .\desktop\SentinelCore.ReadTests\SentinelCore.ReadTests.csproj -c Release
$lab = '.\desktop\SentinelCore.ReadTests\bin\Release\net10.0-windows\win-x64\SentinelCore.ReadTests.exe'
Test-Path $lab
```

Para outro usuário ou VM, prepare somente o diretório de saída completo do projeto de testes em local de laboratório acessível à conta de teste; use uma cópia confiável da mesma compilação. Não compartilhe repositório, tokens, logs ou dados corporativos. Se indisponível, não relaxe ACLs. Compare localmente as identidades (`whoami /user`, `whoami /logonid`, `[System.Diagnostics.Process]::GetCurrentProcess().SessionId`); não envie os valores brutos. Sessão diferente e logon diferente não são a mesma coisa; registre apenas se a diferença requerida foi observada. Não use `runas /netonly` como prova de identidade local distinta.

## Procedimento para cada linha manual
1. Terminal A: `& $lab --ipc-isolation-server`. O servidor obtém token próprio, reserva a primeira instância com a DACL de logon e PIPE_REJECT_REMOTE_CLIENTS de C2A. Exibe `LAB_READY` e um GUID descartável. Permanece até 120 s ou até uma conexão aceita. Não lê/escreve bytes de aplicação; não autentica nem autoriza um cliente para executar ações.
2. Terminal B no contexto negativo pretendido: `& $lab --ipc-isolation-probe GUID` (substitua GUID pelo localizador exato, 32 caracteres). Para cenário remoto autorizado, acrescente como último argumento o IPv4 privado da VM A, sem nomes/UNC livres. Somente um alvo específico e uma tentativa. O probe não transmite payload; o Windows pode usar a autenticação SMB existente ao tentar conexão remota. Não informe credenciais, não habilite acesso SMB para o teste.
3. Negativo esperado: `LAB_ACCESS_DENIED 5`, enquanto A continua aguardando. Qualquer `LAB_ACCESS_OPENED` no negativo é falha. Outros códigos (arquivo ausente, pipe ocupado, rede indisponível, timeout, etc.) são inconclusivos. Uma recusa remota pode ocorrer na rede/SMB/DACL antes de alcançar PIPE_REJECT_REMOTE_CLIENTS; sem evidência dessa camada, não atribuir a recusa especificamente ao flag.
4. Controle positivo: ainda dentro dos 120 s, em outro terminal **do mesmo logon de A**, rode o probe local para o mesmo GUID. Deve imprimir `LAB_ACCESS_OPENED`, e A `LAB_CONNECTION_OBSERVED`. Se o controle falhar ou A expirar, a linha negativa não está homologada. O controle demonstra acesso ao pipe, não autenticação de aplicação. Depois repita com nova instância para a próxima linha. Não reutilize o GUID.
5. Registre apenas cenário, diferença de identidade observada, resultado negativo, controle positivo, conclusão e motivo. Não exporte GUID, SID, usuário, IP, PID ou credenciais. `LAB_TIMEOUT_INCONCLUSIVE` limita a espera do processo de sonda a 8 s; não promete cancelar a chamada nativa. Encerre apenas o processo de laboratório se necessário.

## Matriz e condições de aceite
| ID | Cenário | Resultado requerido | Estado inicial |
|---|---|---|---|
| ISO-01 | Cliente separado do mesmo logon, controle positivo | Acesso aberto e servidor observa conexão; sem payload | Pendente manual |
| ISO-02 | Outro usuário local, SID/logon distintos | Acesso negado 5 e controle positivo no mesmo pipe | Pendente manual |
| ISO-03 | Mesmo usuário, novo logon real, SID de logon distinto | Acesso negado 5 e controle positivo | Pendente manual |
| ISO-04 | Outra sessão Windows real, sessão e logon distintos | Acesso negado 5 e controle positivo | Pendente manual |
| ISO-05 | Outra VM autorizada, tentativa remota | Nenhum acesso, controle local positivo; camada de rejeição demonstrada separadamente, sem alterar proteções | Pendente manual |
| ISO-06 | Processo cliente impostor real do mesmo logon | Teste automático: PID do filho esperado vivo não corresponde ao outro filho conectado, rejeitar antes do decoding | Pendente Windows |
| ISO-07 | Servidor real diferente de outro processo vivo esperado | Teste automático: cliente rejeita PID antes de preâmbulo/aplicação; sem prova de assinatura | Pendente Windows |
| ISO-08 | Bootstrap e confiança do binário, diretório, ACL e identidade do serviço | Revisão e testes no instalador/serviço futuro, incluindo sessão 0 e contas autorizadas | Bloqueado por ausência de implantação |

ISO-03/04 podem exigir ambiente que permita dois logons/sessões simultâneos. Não desabilite restrições de licenciamento ou sessão. ISO-05 sem caminho remoto previamente autorizado permanece bloqueado; erro 5 com controle positivo é evidência de não acesso naquele cenário, não prova isolada da flag. ISO-08 permanece gate explícito para SVC/SEC. Registrar separadamente aprovação técnica do harness, revisão e evidência manual. DESK-04D pode desenvolver política em simulador sem ativar transporte de produção, mas não liberar operação real enquanto qualquer gate aplicável estiver pendente.

## Resultado registrado em 01/12/2026
ISO-01 confirmado (cliente aberto e servidor observou conexão). ISO-02/03/04: acesso negado 5, diferenças de identidade observadas e controle positivo no mesmo pipe, conforme confirmação explícita do mantenedor. ISO-05: tentativa de outro computador negada com código 5 e controle local positivo; a camada exata de rejeição não foi isolada. ISO-06/07 aprovados na validação automatizada Windows. ISO-08 pendente de implantação. Mantenedor confirmou ausência de alterações nas proteções e regressão breve do Desktop. Ver evidência DESK-04C3; não liberar produção.

## Referências
[Named Pipe Security and Access Rights](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights); [CreateNamedPipeW](https://learn.microsoft.com/en-us/windows/win32/api/namedpipeapi/nf-namedpipeapi-createnamedpipew). Ver ADR-0007, docs/TRANSPORTE_IPC_LAB.md e docs/IDENTIDADE_IPC_WINDOWS_LAB.md.
