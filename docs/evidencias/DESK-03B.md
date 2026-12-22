# Evidências técnicas — diagnóstico básico desktop

## Escopo
Base main 00c04ba; revisão em feature/desk-03b-diagnostico. Regras puras C# sobre amostra DESK-03A. Três regras CPU/RAM/disco, sem novo WMI, score global, relatórios, IPC, serviço ou mutação. Limiares provisórios documentados na arquitetura. Aguardando validação no Windows; não declarar homologação.

## Roteiro funcional
1. Abrir com usuário comum, Restricted, sem nova alteração de proteção. Registrar estado do Smart App Control existente.
2. Visão geral real preservada; abrir Diagnóstico básico.
3. Exibir exatamente CPU-001, RAM-001 e DISK-001, com percentuais iguais à amostra da visão geral.
4. Estado e recomendações correspondem aos limiares; desconhecido explícito se ocorrer naturalmente (não forçar falha real).
5. Horário da amostra coerente entre páginas; alternar páginas sem iniciar coleta nova.
6. Sem índice global ou alegação de diagnóstico integral.
7. Nenhum botão de correção na página; demais módulos simulados ou indisponíveis.
8. Reabrir gera nova amostra; funcionar offline em máquina autorizada; fechar sem erro.

## Limites e aceite
Testar limiares e falhas por fixtures, não por sobrecarga ou alteração do Windows. Aprovação com Smart App Control ativado permanece pendente. Não publicar nem executar remediação real. Registrar resultados reais via manifesto após validação.

<!-- validacao:DESK-03B -->
## Validacao registrada — DESK-03B

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 11/11 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03b-diagnostico / 00c04ba51a7584c8409e327d1cb55d8d3a3355a4  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório UTC 2026-12-01T12:06:39.078052+00:00: 18/18 etapas aprovadas, códigos de saída zero; 191 testes PowerShell, 81 Python e 20 C# (292). Build PowerShell 3093 linhas, PSCheck, PS5.1, parser e build desktop aprovados; compilação 0 erros e 0 avisos. Dez novos testes C# de regras e dez anteriores de coleta aprovados.
- SHA-256 técnico d291a842c6d769da924e7423d63d5a40bcca5f5f8209f79f9ab4ce821a80623f; entradas antes/depois 814b57abca90f52470bc2672bb529ba8fc363d4c7c1f9b0da09012d87260be80; contexto UTC 2026-12-01T12:06:47.848276+00:00 confirma branch, HEAD e igualdade das impressões digitais. Cópia local dos fontes também corresponde a essas impressões.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost f7e4ca09efe29a94549ec90e928656ecc6a7998ac263146f43ef044cf92e7a4d; pacote desktop 76e6c82f116661732b4e4e891a28d29e21952f2c25f309bcd35a9b00e96cfc55. Hash não comprova assinatura digital ou confiança do Windows.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: aplicação abre sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; menu Diagnóstico básico abre corretamente; regras CPU-001, RAM-001 e DISK-001 apresentadas.
- Verificações funcionais 05 a 08 confirmadas: percentuais correspondem à visão geral; classificações e recomendações coerentes; horário da amostra coerente ao alternar páginas; ausência de índice global e de alegação de diagnóstico completo.
- Verificações funcionais 09 a 11 confirmadas: nenhuma ação de correção na página e demais módulos simulados ou indisponíveis; reabertura gera nova amostra; funciona offline e fecha sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Regras puras C# sobre amostra DESK-03A: limiar de atenção CPU/RAM >=85%; disco livre crítico <10%, atenção >=10% e <20%; valores ausentes ou inválidos desconhecidos. Cenários de limiar e falhas testados por fixtures, sem provocar sobrecarga real. Motor PowerShell preservado.

**Pendencias e limites:**

- Confirmar integração após commit/merge; DESK-03 não está completa. Diagnóstico avançado, regras adicionais, histórico e IPC pendentes; limiares provisórios, sem avaliação de tendência ou índice global de saúde.
- Homologação com Smart App Control ativado e pacote confiável em SEC-01F; AppLocker/WDAC autorizados e versões Windows suportadas ainda pendentes. Não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais e operações privilegiadas ainda não homologados. Nenhuma remediação real autorizada nesta entrega.
- SVC e SEC planejados, não implementados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; não há release oficial.

**Proxima acao:** Registrar DESK-03B, revisar diff, realizar commit/merge e confirmar integração pelo Git. Prosseguir DESK-03 com diagnóstico avançado somente de leitura em incrementos revisáveis; DESK-04 antes de habilitar operações privilegiadas. SVC/SEC conforme ADR-0006; FND-03E adiada; DESK-06 visual final; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03B -->
