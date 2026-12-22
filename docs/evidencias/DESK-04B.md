# DESK-04B — Contrato de IPC em memória

## Escopo
Base main ec9db031fd61f4907f2269012fe8ef345b6dc340; branch prevista feature/desk-04b-contrato-ipc. ADR-0007 aceito em DESK-04A. Implementação de biblioteca Core e contrato tipado, sem transporte real ou alterações do runtime. Especificação em docs/CONTRATO_IPC.md.

## Testes e aceite previsto
- Executar validação consolidada no Windows; exigir todos os grupos anteriores e dez testes C# adicionais com marcador DESK-04B IPC.
- Verificar o ledger completo, ausência de avisos/erros, estabilidade das entradas e integridade do pacote desktop.
- Revisar especificação, escopo restrito de leitura, limites, rejeição e distinção entre correlação e identidade.
- Regressão breve: aplicativo abre e conserva quatorze regras; sem instalação ou comunicação privilegiada.
- Registrar resultados reais por manifesto ativo somente após aceite do mantenedor.

## Limites e aceite
Não comprova segurança do transporte, autenticação, ACL, autorização, sessão, revogação, anti-replay ou auditoria. Sem serviços, broker, execução privilegiada, remediação ou coleta de dados por IPC. Smart App Control ativado, licença e assinatura permanecem pendentes.

<!-- validacao:DESK-04B -->
## Validacao registrada — DESK-04B

**Data:** 2026-12-01  
**Estado:** Validação técnica aprovada e revisão documental e regressão funcional confirmadas (6/6 critérios); evidência pré-commit  
**Branch e base antes do commit:** feature/desk-04b-contrato-ipc / ec9db031fd61f4907f2269012fe8ef345b6dc340  
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Validação UTC 2026-12-01T14:59:48.319940+00:00: 18/18 etapas aprovadas; 339 testes (191 PowerShell, 88 Python, 60 C#); build PowerShell 3093 linhas, PSCheck, PS5.1 e parser aprovados; compilação desktop com 0 erros e 0 avisos.
- SHA-256 técnico abf3e0444eab226428611cab75581d0b8a1935c79d55683baa5edcb843c6c2c8; entradas antes/depois d169260d6a19277a65ab596aabeaf5871ea6213b62c45722699080d879a9441a; contexto UTC 2026-12-01T14:59:52.769474+00:00 confirma branch, HEAD e impressão digital. Cópia local reconstruída corresponde aos hashes técnico e de entradas.
- SHA-256 StationCare.ps1 580271742d5b18cb515557f51b222a0784a8ff7b4e88e91ab3a6c4538515c532; executável 6a3921b072116d433826125cc02fb273da939d3004322c7f87b41fff9ef3bfca; pacote desktop 47d13878926164c378266e0218dc7033349a03f853384844b16c6abe1209676a. Hashes do executável e pacote declarados no relatório Windows, não comprovam assinatura ou confiança.
- Dez novos testes IPC aprovados: versão e framing; resposta simulada correlacionada; versões inválidas; operações e parâmetros desconhecidos; duplicidade e IDs não canônicos; truncamento, concatenação e limites; UTF-8 e JSON inválidos; separação request/response e status fechado; correlação e simulação; cancelamento.
- Revisão 1/6 confirmada pelo mantenedor: Concordo com o contrato IPC versionado e as mensagens tipadas.
- Revisão 2/6 confirmada pelo mantenedor: Concordo com os limites de tamanho e a rejeição de mensagens inválidas.
- Revisão 3/6 confirmada pelo mantenedor: Concordo com a restrição atual à comunicação simulada, sem operações privilegiadas.
- Revisão 4/6 confirmada pelo mantenedor: Aplicativo abre normalmente, sem elevação administrativa.
- Revisão 5/6 confirmada pelo mantenedor: As 14 regras nativas de diagnóstico permanecem disponíveis.
- Revisão 6/6 confirmada pelo mantenedor: Aplicativo fecha sem erros.
- Contrato aceito documentalmente, regressão breve confirmada; nenhuma homologação dinâmica de transporte ou privilégios.

**Pendencias e limites:**

- Confirmar integração à main; DESK-04B não encerra DESK-04. DESK-04C a E pendentes: transporte local, identidade, ACL, sessão, autorização, replay, revogação, auditoria e limites operacionais.
- Sem serviço Windows, broker, IPC real, operações privilegiadas ou remediação real; contrato não autentica remetentes nem retorna dados reais de diagnóstico.
- FND-03E adiada; backup e rollback reais pendentes em estação reserva isolada e autorizada. Testes ativos de rede, histórico e índice global pendentes.
- SVC e SEC planejados; Smart App Control ativado, assinatura, WDAC/AppLocker, licença/autorização, nome e elegibilidade SignPath pendentes. Manter projeto privado e sem release oficial.

**Proxima acao:** Registrar DESK-04B, revisar diff, realizar commit e merge e confirmar integração pelo Git. DESK-04C: protótipo local de leitura, identidade mútua, ACL, isolamento de sessão e testes negativos, conforme ADR-0007; sem operações privilegiadas reais. DESK-04D/E, SVC, SEC e gates Foundation permanecem pendentes.
<!-- /validacao:DESK-04B -->
