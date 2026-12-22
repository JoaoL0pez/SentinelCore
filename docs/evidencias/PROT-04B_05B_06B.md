# PROT-04B/05B/06B — revisão passiva de proteção

PROT-04B/05B/06B (candidato, 08/12/2026): revisão passiva da postura de proteção, sem scanner ou monitoramento comportamental de produção. PROT-04B apresenta cobertura separada de quatro regras SEC e cinco indicadores suplementares Defender (modo e quatro flags); só usa fechamento local consistente, sem timeout, com horários válidos. Regras SEC exigem horário entre consolidado menos duração e consolidado; Defender é consultado depois de report.ConsolidadoUtc e antes da mensagem terminal, exigindo horário entre consolidado e consolidado mais duração. São limites conservadores, não horários exatos de início/fim nem simultaneidade. PROT-05B destaca condições nativas adversas e lacunas separadamente; indicadores falsos no modo Normal recebem revisão, modo não Normal pode ser legítimo e WSC sem alerta não identifica o antivírus principal. Nenhum novo alerta nativo, limiar, suspeita de malware ou inferência causal. PROT-06B orientações fixas de revisão com TI, sem alteração de perfil/política, notificações de SO ou resposta. Dashboard resume cobertura; Segurança mostra motivos; oculta na nova coleta e invalidação; arquivo importado não participa. Sem nova consulta, scanner, rede, timer, persistência, permissão, alteração do Defender ou ações reais. ADR-0009 segue proposta; perfis e sinais anteriores continuam inertes; PROT-02/03 (fontes, direitos e cadeia de confiança), PROT-04/05 (inspeção e comportamento reais), PROT-06 (perfis efetivos), PROT-07/08 e gates de VM não encerrados. 7 novos testes Python de contrato, 205 testes Python desktop aprovados localmente; fixture Node com DOM fictício aprovada. Previsão Windows: 1300 testes (325 PS, 567 Python, 408 C#), 31 etapas; build .NET e homologação Windows pendentes. Node não é dependência nova da validação consolidada.

Base recebida: main `933daf576e66c01b1d258e8216afb855db825a7d`, ZIP 416 arquivos; contexto informa fingerprint técnico `da4f6e421dab2b19e1d4e4d0cd724d1b34b22c1dbd9aa9c33ab300074994437f` igual ao relatório DESK-12E. Merge observado, não nova execução dos testes.

## Homologação proposta (sem elevação)

1. Segurança apresenta Revisão passiva de proteção e Dashboard resume cobertura em grupos 4 e 5.
2. Condições não confirmadas são separadas das adversas, inclusive BitLocker quando desconhecido.
3. Modo e indicadores do Defender têm orientações coerentes quando aplicáveis; não alterar controles para provocar resultados.
4. Nova coleta oculta a revisão anterior, arquivo importado não muda revisão local.
5. As 14 regras, temas, navegação e fechamento permanecem funcionais.

Registrar confirmado/não observado/falha. Não provocar ameaças ou modificar proteção. Não é ensaio de eficácia.

## PROT-06B-CHECKPOINT — aceite registrado (08/12/2026)

PROT-04B/05B/06B: relatorio Windows UTC 2026-12-08T19:07:24.422659+00:00, SHA-256 8b0bbea426f54712c5baa937e5206aaf3471a365c3bec1b8c31df8d2aba8d124; branch feature/protecao-complementar, base 933daf576e66c01b1d258e8216afb855db825a7d. 1300 testes (325 PowerShell, 567 Python, 408 C#), 31/31 etapas, 17 arquivos consistentes, entradas estaveis, compilacao sem erros/avisos. Mantenedor confirmou 5/5 criterios funcionais. Revisao passiva de postura, sem novas consultas ou motor de deteccao; integracao pendente. Consulte `docs/validacoes/PROT-06B-CHECKPOINT.json` e `docs/evidencias/PROT-06B-CHECKPOINT.md`. O registro acima de candidato é histórico. ADR-0009 continua proposta; sem inspeção de arquivos, coleta comportamental real, perfil efetivo, inteligencia de ameacas ativa, eficacia antivirus, notificacoes do SO, resposta, quarentena, elevacao ou gate de VM. Cobertura conhecida nao significa protecao integral.
