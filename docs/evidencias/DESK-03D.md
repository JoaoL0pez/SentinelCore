# Evidências técnicas — leitura de proteções Windows

## Escopo
Base 372ae55; branch feature/desk-03d-seguranca. Regras SEC-002, SEC-003 e SEC-004. Validação Windows pendente. Não executa alterações, comandos, coleta de chaves, remediações, serviço ou IPC.

## Roteiro funcional
1. Abrir sem elevação, Restricted, estado Smart App Control registrado.
2. Confirmar visão geral e oito regras anteriores preservadas; onze regras se todas as coletas concluírem.
3. Seção Proteções do Windows apresenta três IDs; horário da amostra e cobertura explícitos.
4. Comparar antivírus e firewall com Segurança do Windows, sem alterar configurações; estado WSC agregado não equivale a todos os perfis/produtos.
5. BitLocker somente volume do sistema; confrontar com interface disponível sem elevar; se acesso negado ou consulta indisponível, aceitar desconhecido sem alegar proteção inativa.
6. Ausência de dados não vira estado saudável; não forçar falhas no Windows.
7. Alternar páginas mantém amostras; reabrir atualiza; fechamento sem erro.
8. Sem índice global, correções ou alegação de diagnóstico integral. Funciona offline em ambiente autorizado.

## Limites e aceite
Não desativar proteções ou modificar políticas para teste. WSC pode não estar disponível, e BitLocker pode exigir privilégios; desconhecido é esperado nesses casos. Se a coleta nativa exceder o prazo, interface indica indisponibilidade; chamadas nativas podem continuar temporariamente. Não afirmar proteção de todos os volumes, perfis ou segurança integral. Homologação com Smart App Control ativado, assinatura, serviço Windows e remediação pendentes.

<!-- validacao:DESK-03D -->
## Validacao registrada — DESK-03D

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 12/12 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03d-seguranca / 372ae556418e2811b5b9be3b4fd4a67f9604b422  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T12:41:49.330942+00:00: 18/18 etapas aprovadas; 314 testes (191 PowerShell, 83 Python, 40 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; build desktop 0 erros e 0 avisos. Dez novos testes de segurança C# e trinta anteriores aprovados.
- SHA-256 técnico bd3131731089852b58692ef829998711d7a8f9767234994513388c54dddbd2f1; entradas antes/depois 41b9ad93ce4cfbe94f62bb9b321f9540ac1318cf7e312ab6d96582f5bf374db3. Contexto UTC 2026-12-01T12:41:53.596532+00:00 confirma branch, HEAD e igualdade das impressões digitais. Fontes reconstruídos localmente correspondem aos hashes de entradas e técnico.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; apphost 834579bfde0d17899a28e638912cd5306e7db7f284ef2a81f2992c6649650dc4; pacote desktop 88315591db75d926da26eb3577f8ee5ad09c164857e7f7cd83b881e48ba55a2c. Hashes não comprovam assinatura ou confiança.
- Primeira tentativa UTC 2026-12-01T12:39:27.708704+00:00 falhou por WinError 5 no executável; testes C# bloqueados. Nova execução aprovada com mesmo hash técnico; causa específica do bloqueio não comprovada.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: abertura sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; oito regras anteriores disponíveis; onze regras no total.
- Verificações 05 a 08 confirmadas: SEC-002 antivírus e SEC-003 firewall coerentes com Segurança do Windows; SEC-004 apresenta estado BitLocker ou desconhecido quando indisponível (estado concreto não informado); desconhecidos não apresentados como saudáveis.
- Verificações 09 a 12 confirmadas: classificações e recomendações coerentes; sem remediação real disponível; funcionamento offline; fechamento sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Reconhecimento automático do merge DESK-03C corrigido no contexto. Não foram confirmadas verificações funcionais adicionais além das doze declaradas.

**Pendencias e limites:**

- Confirmar integração à main. DESK-03 não está completa; conectividade/DNS, IPC, histórico e tendências pendentes.
- WSC agregado não comprova proteção integral, todos os produtos ou perfis. BitLocker restringe-se ao volume do sistema, pode exigir privilégios; não coletar chaves. Sem índice global de saúde.
- Homologação com Smart App Control ativado em SEC-01F e pacote confiável; AppLocker/WDAC e versões Windows suportadas pendentes. Não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais e operações privilegiadas não homologados. Nenhuma remediação real autorizada nesta entrega.
- SVC e SEC planejados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; sem release oficial.
- Melhoria proposta: detectar executável em uso antes de build, sem encerrar processos automaticamente; não implementada nesta entrega.

**Proxima acao:** Registrar DESK-03D, revisar diff, realizar commit/merge e confirmar integração pelo Git. Próximo incremento proposto DESK-03E: conectividade e DNS somente leitura, com limites explícitos. DESK-04 antes de operações privilegiadas; SVC/SEC conforme ADR-0006; FND-03E adiada; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03D -->
