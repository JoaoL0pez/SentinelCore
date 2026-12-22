# Evidências técnicas — diagnóstico de ambiente

## Escopo
Base 14f7efd; branch feature/desk-03c-ambiente. Cinco regras adicionais, sem alterações de estado, privilégios, IPC, probes externos, serviço Windows ou assinatura. Validação Windows pendente.

## Roteiro funcional
1. Abrir sem elevação, Restricted, estado atual do Smart App Control registrado; não modificar proteções.
2. Visão geral e três regras básicas permanecem reais e coerentes.
3. Página Diagnóstico básico mostra seção Ambiente Windows com cinco IDs SVC-001/002/003, SEC-001, NET-001.
4. Conferir RPC, EventLog e Winmgmt com console de serviços (somente leitura); não parar serviços.
5. Conferir EnableLUA somente por leitura, sem alterar registro; texto não afirma UAC efetivo.
6. Disponibilidade de interface local coerente; não confundir com acesso à internet, DNS ou gateway.
7. Horários das duas amostras explícitos; alternar páginas não inicia outra coleta.
8. Falhas naturais ou ausência de dados não aparecem saudáveis; não forçar falha em estação real.
9. Sem correções, índice global ou alegação de diagnóstico integral; outros módulos continuam simulados ou indisponíveis.
10. Reabertura atualiza amostras, funciona offline em ambiente autorizado e fechamento sem erro.

## Limites e aceite
Testar erros por fixtures; não modificar configuração, desativar proteção ou parar serviços. WMI pode bloquear ou não ter permissão; a segunda coleta não apaga a primeira. A homologação com Smart App Control ativado, IPC, serviço, assinatura e remediação continuam pendentes. Registrar apenas verificações efetivamente realizadas.

<!-- validacao:DESK-03C -->
## Validacao registrada — DESK-03C

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 13/13 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03c-ambiente / 14f7efd867a92cd808758666a51856058f924871  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T12:17:46.437862+00:00: 18/18 etapas aprovadas; 303 testes (191 PowerShell, 82 Python, 30 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; build desktop 0 erros e 0 avisos. Dez novos testes de ambiente C# e vinte anteriores aprovados.
- SHA-256 técnico 3612431b12b352622ab3fac074b4ecd9ebfad866587948f6e798f0f37a90d293; entradas antes/depois 01736e11b6240706f9aaaf73b77d3a6ed7ddda64c5aa0792022cd7c8129a96a8. Contexto UTC 2026-12-01T12:17:51.036764+00:00 confirma branch, HEAD e igualdade das impressões digitais. Fontes reconstruídos localmente correspondem aos hashes de entradas e técnico.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost 1b0c03f4996fd73f54c995414341607bc9c05375597fbfab2d2f591f07864312; pacote desktop 6e0df73c147e6fd11a2c6440dfa8ffcf9915deee6cbda348c5acbaa62b02bab2. Hashes não comprovam assinatura digital ou confiança.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: abertura sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; regras CPU, RAM e disco disponíveis; oito regras no total.
- Verificações funcionais 05 a 08 confirmadas: estados coerentes de RPC, Log de Eventos e WMI; configuração do UAC apresentada corretamente.
- Verificações funcionais 09 a 13 confirmadas: disponibilidade de interface local correta; distinção de acesso à internet; classificações, recomendações e horários coerentes; nenhuma ação de remediação real disponível; funcionamento offline e fechamento sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Reconhecimento automático do merge DESK-03B corrigido no contexto. Coleta de ambiente separada da visão geral; falhas independentes e estados desconhecidos testados com fixtures. Não foi confirmada a execução de testes adicionais não enumerados pelo mantenedor.

**Pendencias e limites:**

- Confirmar integração à main. DESK-03 não está completa; diagnóstico avançado, IPC, histórico e tendências pendentes.
- Serviço em execução não comprova funcionamento integral; EnableLUA não comprova estado efetivo do UAC; interface disponível não comprova internet, DNS ou gateway. Sem índice global de saúde.
- Homologação com Smart App Control ativado em SEC-01F e pacote confiável; AppLocker/WDAC e versões Windows suportadas ainda pendentes. Não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais e operações privilegiadas não homologados. Nenhuma remediação real autorizada nesta entrega.
- SVC e SEC planejados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; sem release oficial.

**Proxima acao:** Registrar DESK-03C, revisar diff, realizar commit/merge e confirmar integração pelo Git. Próximos incrementos propostos: DESK-03D segurança (antivírus, firewall e BitLocker) e DESK-03E conectividade e DNS, somente leitura. DESK-04 antes de operações privilegiadas; SVC/SEC conforme ADR-0006; FND-03E adiada; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03C -->
