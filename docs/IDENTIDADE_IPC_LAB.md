# DESK-04C1 — Identidade simulada e framing de stream

Estado: implementação de laboratório em memória, validação Windows aprovada e revisão aceita em 01/12/2026; integrada à main em c73c21f. Base `ae93656`; complementa ADR-0007 e contrato IPC v1. **Não é autenticação real.**

## Escopo
DESK-04C permanece aberta. C1 introduz uma política pura de comparação de evidências fictícias e um codec de stream independente; C2 deverá implementar e homologar o transporte com identidade comprovada pelo sistema operacional. Nenhum endpoint, listener, serviço, broker, integração com WPF ou operação privilegiada é criado. Core continua referenciado apenas pelo projeto de testes. O identificador de solicitação e a marca fictícia de instância não são credenciais.

## Política de laboratório
A simulação considera dois processos distintos, não elevados, do mesmo usuário, SID de logon e sessão interativa. Cada ponta tem expectativa própria, identidade observada e cinco indicadores sintéticos positivos: localidade, token verificado, vínculo com instância do processo, ACL verificada e ausência de elevação. Qualquer valor ausente, negativo, divergente ou expectativa inválida rejeita a troca simulada. SID de logon tem forma canônica sintética S-1-5-5-X-Y; a comparação textual não valida tokens ou tipos de grupos do Windows. O GUID da instância apenas representa uma fixture, não prova continuidade de processo. Nenhum desses campos vem de mensagem IPC, e nenhum resultado habilita operação real. A restrição à mesma sessão não é a política final para Service em sessão 0 ou Broker elevado.

## Codec de stream
`IpcFrameStream` lê exatamente quatro bytes de cabeçalho, interpreta o comprimento little-endian e exige 1–4096 bytes antes de alocar o frame. Lê exatamente o payload com `ReadExactlyAsync` e reutiliza os decodificadores tipados existentes. Não interpreta JSON adicional como parte do mesmo frame; frames sucessivos são lidos individualmente. O escritor aceita apenas objetos tipados e a leitura da resposta valida ID e operação esperados. Prazo cooperativo de cinco segundos por chamada, com token de cancelamento vinculado; um stream que ignore cancelamento não é interrompido à força. Não é timeout de conexão ou de sessão completa. O chamador futuro deve serializar leituras/escritas, controlar tempo total e concorrência, descartar a conexão após qualquer falha/cancelamento, não tentar ressincronizar nem tratar escrita concluída como confirmação de entrega. Sem retransmissão automática.

## Gate C2 — ainda pendente
- Abrir Named Pipe somente local, em laboratório sem elevação; rejeitar clientes remotos explicitamente, reservar primeira instância, aplicar DACL com direitos individuais mínimos e SID de logon. Não usar FILE_GENERIC_WRITE como substituto indiscriminado: inclui direito de criação de instância.
- Obter identidade de ambos os lados pelo SO, vincular ao processo/instância esperados, token e sessão; validar caminho/integridade e estratégia de bootstrap. PID, SID declarado, GUID, nome do pipe e comparação de strings não bastam. Não transmitir payload de aplicação antes de verificar servidor; definir handshake de identidade seguro sem confiar em cliente. Falha de impersonação deve negar acesso e nunca continuar com token mais privilegiado.
- Testar cliente/servidor falsos, sessão e usuário diferentes, acesso remoto, permissões e falhas do SO em ambiente autorizado. Se não houver evidência, não aprovar o gate; dividir C2 se necessário. Serviço real, autorização, replay, auditoria e operações privilegiadas continuam condicionados aos gates do ADR-0007.

Referências: [Stream.ReadExactlyAsync (.NET 10)](https://learn.microsoft.com/en-us/dotnet/api/system.io.stream.readexactlyasync?view=net-10.0), [Named Pipe Security and Access Rights](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights). Nenhuma API de segurança Windows foi implementada em C1.

## Subdivisão de C2
C2A testa o transporte real no mesmo processo, DACL de logon, direitos individuais e configuração de rejeição remota. C2B deve provar o vínculo entre processos distintos e seus tokens, bootstrap, identidade mútua e testes negativos em ambiente autorizado. Nenhuma fixture de C1 será convertida em credencial.

C2B testa processos reais do mesmo logon, sem reutilizar fixtures como credenciais. A matriz com logons e usuários diferentes, clientes remotos e impostores reais permanece em C3. Ver docs/IDENTIDADE_IPC_WINDOWS_LAB.md.
