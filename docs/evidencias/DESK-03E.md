# Evidências técnicas — configuração de rede e DNS

## Escopo
Base d2caf97; branch feature/desk-03e-rede. NET-002 a NET-004, leitura passiva, sem tráfego de teste, sem elevação ou remediação. Validação Windows pendente.

## Roteiro funcional
1. Abrir sem elevação, Restricted, registrar estado Smart App Control.
2. Preservar visão geral e onze regras anteriores; quatorze se todas as coletas concluírem.
3. Conferir NET-002, NET-003, NET-004 com configuração local (ipconfig /all, sem compartilhar endereços). Presença em alguma interface ativa não loopback; regras podem corresponder a interfaces diferentes.
4. Ausência e desconhecido distintos; IPv6 exclusivo pode ser intencional. Sem afirmação de internet, resposta do gateway ou resolução DNS.
5. Horário, orientações e navegação coerentes; sem correções, sem índice global; funciona offline e fecha sem erro.

## Limites e aceite
Não testar desconectando rede corporativa, alterando DNS ou gateway. Sem teste ativo de conectividade ou resolução DNS; futuro incremento com alvos autorizados. Sem coleta de endereços para interface, sem serviço ou IPC. Assinatura e homologação Smart App Control ativado pendentes. Mensagem de build não encerra processos automaticamente nem altera permissões.

<!-- validacao:DESK-03E -->
## Validacao registrada — DESK-03E

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e homologação funcional local 13/13 com Restricted e Smart App Control desativado; evidência pré-commit  
**Branch e base antes do commit:** feature/desk-03e-rede / d2caf97776027b42daf33f265185f652912e21d8  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T13:58:30.127820+00:00: 18/18 etapas aprovadas; 325 testes (191 PowerShell, 84 Python, 50 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; build desktop 0 erros e 0 avisos. Dez novos testes C# de rede e quarenta anteriores aprovados.
- SHA-256 técnico 3950a79ff5209098d7895bf839015547eb17e91bf5745e33c62cc2c2446df85f; entradas antes/depois 8336fb5774e992be34877db3927de96701fbdad3c392db832f029adddc036a60. Contexto UTC 2026-12-01T13:58:37.562941+00:00 confirma branch, HEAD e igualdade das impressões digitais; cópia reconstruída corresponde aos hashes técnico e de entradas.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável d7b9432db09aa25d295eb7882100dd6202a98403e0b89b313d779867ec0fb044; pacote desktop 4a5417c50c0161b7de6e0bf4175b7707d07067691efcb3939172afb988a0054d. Hashes não comprovam assinatura ou confiança.
- Verificações funcionais 01 a 04 confirmadas pelo mantenedor: abertura sem elevação com Restricted e Smart App Control desativado; visão geral real preservada; onze regras anteriores disponíveis; quatorze regras no total.
- Verificações 05 a 07 confirmadas: NET-002 presença de IPv4 não APIPA, NET-003 presença de gateway IPv4 e NET-004 presença de servidores DNS apresentadas corretamente.
- Verificações 08 a 10 confirmadas: classificações e recomendações coerentes, configuração de rede diferenciada de conectividade efetiva, desconhecidos não classificados como saudáveis.
- Verificações 11 a 13 confirmadas: nenhuma remediação real disponível, funcionamento sem internet e fechamento sem erros. Aceite manual posterior ao relatório automatizado, que mantém homologacao_funcional nao executada.
- Build desktop passou a orientar fechamento do aplicativo diante de PermissionError, sem encerrar processos ou alterar permissões. Não houve nova homologação manual do bloqueio do executável.

**Pendencias e limites:**

- Confirmar integração à main; DESK-03 não está completa, diagnóstico avançado e IPC permanecem pendentes.
- Configurações podem pertencer a interfaces diferentes; IPv6 exclusivo pode ser intencional. Sem ping, teste de gateway, resolução DNS ou conectividade externa; futuros testes ativos somente com destinos autorizados.
- Sem índice global, histórico/tendências, serviço Windows ou remediações reais. DESK-04 antes de habilitar ações privilegiadas.
- Homologação com Smart App Control ativado em SEC-01F e pacote confiável, AppLocker/WDAC e versões Windows suportadas pendentes; não exigir desativação de proteções como requisito do produto.
- FND-03E adiada; backup/rollback reais não homologados. SVC e SEC planejados; licença/autorização, nome, elegibilidade SignPath e assinatura pendentes. Manter privado; sem release oficial.

**Proxima acao:** Registrar DESK-03E, revisar diff, realizar commit/merge e confirmar integração pelo Git. Próximo incremento proposto DESK-04: segurança e separação de privilégios, começar pelo desenho de fronteiras e contratos sem habilitar ações privilegiadas. Testes ativos de rede com destinos autorizados permanecem pendentes; SVC/SEC conforme ADR-0006; FND-03E adiada; publicação condicionada à licença e confiança.
<!-- /validacao:DESK-03E -->
