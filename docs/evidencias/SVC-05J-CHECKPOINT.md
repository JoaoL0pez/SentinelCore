# SVC-05J-CHECKPOINT — Checkpoint de integração do host e armazenamento de laboratório

<!-- validacao:SVC-05J-CHECKPOINT -->
## Validacao registrada — SVC-05J-CHECKPOINT

**Data:** 2026-12-07\
**Estado:** Validação técnica Windows aprovada; regressão 3/3 declarada no SVC-01C; integração Git pendente\
**Branch e base antes do commit:** feature/servico-windows / 03e77863ed70c29e9866a25cacc20422da168c5f\
**Origem:** resultados declarados pelo mantenedor; esta ferramenta nao executa testes.

**Resultados:**

- Relatório Windows UTC 2026-12-07T20:06:25.549097+00:00, SHA-256 2d7a09e08ca61015b7e8c421fae6f741f6b84b16ca19da2bd174d7bf1757da2e: 1230 testes (325 PowerShell, 505 Python, 400 C#), 30/30 etapas, 46 arquivos antes do fechamento, entradas e Git estáveis, build desktop sem erros/avisos e reproduzível (SDK 10.0.404). Oito casos físicos SVC-05J aprovados. Integração Git pendente.
- SHA-256 técnico 95100638e6dc00f4d71bed64014b8f11784b3ec8c5850ee707b5fede1c6da29a; entradas 88592814a0ebd83c51d83ac2e93b5bb5d9d5952fa45b90180e8513854d830968.
- Motor 56f444df92745d5395f824c772deed4467917f3ad5c72311a7b21d7e775986c0; apphost desktop dfac9615ffa0c02c2ddade3a9e033fc68563a1fcd2efa54e0830c060ee896328; bundle 2b9658f4c6935d24456b91752beb2d4c28dd1f4cf0f2c2fdfa7ada00e0e6e96e.
- Série acumulada: 1159 (DESK-10C), 1170 (SVC-01C), 1179 (SVC-01D/E), 1190 (SVC-03A/B), 1207 (SVC-03C/05I/01F), 1219 (SVC-01G/02H-FIX1), 1230 (SVC-05J). Acréscimo de 71, não somar totais.
- Falha MSB3024 no build ReadTests do primeiro SVC-01G/02H, corrigida pelo FIX1 e revalidada com 1219 testes.
- Oito casos SVC-05J: estado vazio, reabertura exata, predecessor, terceira geração, candidatos inválidos, âncora antiga/relógio regressivo, staging interrompido, corrupção sem promoção do predecessor.
- Homologação 1/3: SVC-01C — SentinelCore abriu normalmente.
- Homologação 2/3: SVC-01C — diagnóstico executado normalmente.
- Homologação 3/3: SVC-01C — aplicativo fechou normalmente.
- O campo homologacao_funcional do relatório final permanece nao executada; a regressão acima foi declarada separadamente pelo mantenedor no SVC-01C.

**Pendencias e limites:**

- Aprovação restrita a fixtures e processo finito de laboratório. Sem WMI real, token dedicado, sessão 0, transporte autenticado, ACL de produção, âncora durável, crash real, SCM, remediação ou publicação. Gates SVC-G02 a G07 permanecem abertos. O hash do bundle desktop não cobre ServiceLab.
- SVC-02G/H: ensaio interativo em VM não executado; argumento explícito não comprova isolamento. WMI pode bloquear além do prazo cooperativo.
- SVC-05J: arquivos temporários fictícios em ReadTests, sem integração com ServiceLab, ACL, concorrência entre processos, resistência a reparse/corridas ou durabilidade em crash.
- SVC-03: evidência de identidade sintética; IPC v1 não carrega métricas; streams herdados não são transporte autenticado de produção.
- Licença, marca, assinatura e distribuição pendentes; sem push.
- Cópia reconstruída do ZIP e patches tem fingerprint técnica diferente do Windows; lista de arquivos coincide, não prova igualdade de bytes. Validar vínculo do relatório original pelo registrador no Windows antes de integrar.

**Proxima acao:** Registrar manifesto no Windows original e integrar na main local sem push. Gerar ZIP e contexto pós-merge. Retomar SVC-02G/H em VM autorizada com snapshot e conta padrão, antes de identidade dedicada, IPC, ACL, consumo e instalação; não executar ensaio WMI na estação real.
<!-- /validacao:SVC-05J-CHECKPOINT -->
